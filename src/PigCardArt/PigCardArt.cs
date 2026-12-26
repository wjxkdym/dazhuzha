using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using BazaarGameShared.Domain.Cards;
using BazaarGameShared.Domain.Core.Types;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using UnityEngine;
using TheBazaar.Assets.Scripts.ScriptableObjectsScripts;

namespace PigCardArt
{
    // Built against the 21.0 Windows client. Native materials load asynchronously.
    // Hooks only presentation methods; the game's data files are never written.
    [BepInPlugin(PluginId, "大猪扎 · 卡牌", "1.3.0")]
    [BepInDependency("BazaarPlusPlus", BepInDependency.DependencyFlags.SoftDependency)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string PluginId = "local.pigcardart";
        private static Plugin instance;
        private ConfigEntry<bool> enabledSetting;
        private bool suiteEnabled;
        private Harmony boardHooks;
        private Harmony previewHooks;
        private readonly Dictionary<string, string> files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Replacement> replacements = new Dictionary<string, Replacement>();
        private static readonly AsyncLocal<string> logicalCardId = new AsyncLocal<string>();
        private static FieldInfo previewCardData;
        private readonly HashSet<string> failed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private sealed class Replacement
        {
            internal Material Original;
            internal Material Material;
        }

        private PigModSuite.SuiteSettings suite;
        private void Awake()
        {
            suite = PigModSuite.SuiteSettings.Load(BepInEx.Paths.ConfigPath, delegate(string message) { Logger.LogWarning(message); });
            instance = this;
            enabledSetting = Config.Bind("General", "Enabled", true, "Enable local card art. Restart the game after changing this setting or images.");
            suiteEnabled = suite.ModuleEnabled("cards", enabledSetting.Value);
            if (!suiteEnabled) return;
            try
            {
                string folder = Path.GetDirectoryName(Info.Location);
                LoadManifest(folder);
                if (files.Count == 0)
                {
                    Logger.LogWarning("No images available. Add PNG/JPG files listed in cards.json to art, then restart. Original artwork remains active.");
                    return;
                }
            }
            catch (Exception error)
            {
                Logger.LogError("Cannot load the card artwork manifest. " + error);
                return;
            }

            Action<string> warn = delegate(string message) { Logger.LogWarning(message); };
            boardHooks = InstallDisplayHooks("board", PatchBoard, warn);
            previewHooks = InstallDisplayHooks("preview", PatchPreview, warn);
            if (previewHooks != null) PatchCollectionCache(previewHooks);
            if (boardHooks == null && previewHooks == null)
                Logger.LogError("Card art unavailable on both board and preview. See compatibility warnings above.");
            else
                Logger.LogInfo("Ready: " + files.Count + " redrawn cards. Board=" + (boardHooks != null) + ", preview=" + (previewHooks != null) + ".");
        }

        // Different owner IDs let an incompatible preview roll back all its own
        // patches without removing the board's material and logical-ID hooks.
        internal static Harmony InstallDisplayHooks(string surface, Action<Harmony> install, Action<string> warn)
        {
            Harmony hooks = new Harmony(PluginId + "." + surface);
            try
            {
                install(hooks);
                return hooks;
            }
            catch (Exception error)
            {
                hooks.UnpatchSelf();
                warn("Card art unavailable on " + surface + ": " + error);
                return null;
            }
        }

        private static void PatchPreview(Harmony hooks)
        {
            Assembly game = typeof(CardAssetDataSO).Assembly;
            MethodInfo preview = FindPresentationMethod(game, "TheBazaar.UI.CardPreviewItem", "UpdateCardImageMaterial", 4, typeof(CardAssetDataSO));
            previewCardData = AccessTools.Field(game.GetType("TheBazaar.UI.CardPreviewBase", true), "_cardData");
            if (previewCardData == null || previewCardData.FieldType != typeof(TCardBase)) throw new MissingFieldException("CardPreviewBase", "_cardData");
            AsyncStateMachineAttribute state = (AsyncStateMachineAttribute)Attribute.GetCustomAttribute(preview, typeof(AsyncStateMachineAttribute));
            if (state == null) throw new MissingMethodException("Preview material async state machine missing.");
            hooks.Patch(preview,
                prefix: new HarmonyMethod(typeof(Plugin), "EnterPreviewContext"),
                finalizer: new HarmonyMethod(typeof(Plugin), "LeaveCardContext"));
            hooks.Patch(AccessTools.Method(state.StateMachineType, "MoveNext"),
                transpiler: new HarmonyMethod(typeof(Plugin), "ReplaceLoadedPreviewMaterial"));
        }

        private static void PatchBoard(Harmony hooks)
        {
            Assembly gameAssembly = typeof(CardAssetDataSO).Assembly;
            MethodInfo board = FindPresentationMethod(gameAssembly, "TheBazaar.Game.CardFrames.ItemVisualsController", "Setup", 5, typeof(Material));
            hooks.Patch(board, prefix: new HarmonyMethod(typeof(Plugin), "ReplaceArt"));
            Type visuals = gameAssembly.GetType("TheBazaar.Game.CardFrames.ItemVisualsController", true);
            Type clientCard = Type.GetType("BazaarGameClient.Domain.Models.Cards.Card, BazaarGameClient", true);
            int count = 0;
            foreach (MethodInfo method in visuals.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                ParameterInfo[] p = method.GetParameters();
                if (method.Name != "Setup" || method.ReturnType != typeof(Task) || p.Length == 0) continue;
                if (!(p.Length == 1 && p[0].ParameterType == typeof(ITCard)) && !(p.Length == 2 && p[0].ParameterType == clientCard)) continue;
                hooks.Patch(method,
                    prefix: new HarmonyMethod(typeof(Plugin).GetMethod("EnterCardContext", BindingFlags.NonPublic | BindingFlags.Static)),
                    finalizer: new HarmonyMethod(typeof(Plugin).GetMethod("LeaveCardContext", BindingFlags.NonPublic | BindingFlags.Static)));
                count++;
            }
            if (count != 2) throw new MissingMethodException("Expected both logical ItemVisualsController.Setup overloads.");
            MethodInfo construct = AccessTools.Method(gameAssembly.GetType("AssetLoader", true), "ConstructAndInstantiateCardVisuals", new Type[] { typeof(ITCard), typeof(GameObject), typeof(CardAssetDataSO), typeof(bool) });
            if (construct == null || construct.ReturnType != typeof(Task<GameObject>)) throw new MissingMethodException("AssetLoader", "ConstructAndInstantiateCardVisuals");
            hooks.Patch(construct,
                prefix: new HarmonyMethod(typeof(Plugin).GetMethod("EnterCardContext", BindingFlags.NonPublic | BindingFlags.Static)),
                finalizer: new HarmonyMethod(typeof(Plugin).GetMethod("LeaveCardContext", BindingFlags.NonPublic | BindingFlags.Static)));
        }

        // AsyncLocal flows into each async Setup continuation, while the finalizer restores
        // its caller immediately. Concurrent card loads cannot overwrite each other's IDs.
        private static void EnterCardContext(object __0, out string __state)
        {
            __state = logicalCardId.Value;
            ITCard template = __0 as ITCard;
            if (template != null) logicalCardId.Value = template.Id.ToString("D");
            else
            {
                PropertyInfo property = __0 == null ? null : __0.GetType().GetProperty("TemplateId");
                object id = property == null ? null : property.GetValue(__0, null);
                logicalCardId.Value = id is Guid ? ((Guid)id).ToString("D") : null;
            }
        }

        private static void LeaveCardContext(string __state) { logicalCardId.Value = __state; }

        private static string PreviewId(object preview)
        {
            ITCard data = preview == null || previewCardData == null ? null : previewCardData.GetValue(preview) as ITCard;
            return data == null ? null : data.Id.ToString("D");
        }

        private static void EnterPreviewContext(object __instance, out string __state)
        {
            __state = logicalCardId.Value;
            logicalCardId.Value = PreviewId(__instance);
        }

        // Replace the loaded material before the game clones it and applies premium,
        // enchantment and Tiny keywords. Never patch the shared generic asset loader.
        private static IEnumerable<CodeInstruction> ReplaceLoadedPreviewMaterial(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo getResult = typeof(TaskAwaiter<Material>).GetMethod("GetResult");
            MethodInfo replace = AccessTools.Method(typeof(Plugin), "ReplaceMaterial");
            List<CodeInstruction> output = new List<CodeInstruction>();
            int matches = 0;
            foreach (CodeInstruction instruction in instructions)
            {
                output.Add(instruction);
                if (instruction.Calls(getResult))
                {
                    output.Add(new CodeInstruction(OpCodes.Call, replace));
                    matches++;
                }
            }
            if (matches != 1) throw new MissingMethodException("Expected one preview material await result; original artwork remains active.");
            return output;
        }

        private void PatchCollectionCache(Harmony hooks)
        {
            // BazaarPlusPlus 5.7 uses its own material cache in the encyclopedia.
            // It is optional; failure here must not disable the native display hooks.
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly.GetName().Name != "BazaarPlusPlus") continue;
                try
                {
                    Type type = assembly.GetType("BazaarPlusPlus.Patches.CollectionPanel.CollectionItemLoadArtPatch", true);
                    MethodInfo method = type.GetMethod("Prefix", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                    if (method == null || method.ReturnType != typeof(bool) || method.GetParameters().Length != 3) throw new MissingMethodException(type.FullName, "Prefix");
                    hooks.Patch(method, prefix: new HarmonyMethod(typeof(Plugin).GetMethod("UseNativeCollectionArt", BindingFlags.NonPublic | BindingFlags.Static)));
                    Logger.LogInfo("BazaarPlusPlus: mapped cards use native preview loading to preserve per-card identity.");
                }
                catch (Exception error) { Logger.LogWarning("Encyclopedia compatibility unavailable: " + error.Message); }
                break;
            }
        }

        private static bool UseNativeCollectionArt(object __0, ref bool __result)
        {
            Plugin current = instance;
            string id = PreviewId(__0);
            if (current == null || !current.suiteEnabled || id == null || !current.files.ContainsKey(id)) return true;
            // BPP's cache is keyed by shared ArtKey, not logical card ID. Returning true
            // from its prefix lets the game's normal loader reach ReplacePreviewArt.
            __result = true;
            return false;
        }

        private static MethodInfo FindPresentationMethod(Assembly assembly, string typeName, string methodName, int count, Type firstParameter)
        {
            Type type = assembly.GetType(typeName, true);
            MethodInfo found = null;
            foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                ParameterInfo[] parameters = method.GetParameters();
                if (method.Name != methodName || method.ReturnType != typeof(Task) || parameters.Length != count || parameters[0].ParameterType != firstParameter) continue;
                if (found != null) throw new InvalidOperationException("Ambiguous presentation method: " + typeName + "." + methodName);
                found = method;
            }
            if (found == null) throw new MissingMethodException(typeName, methodName);
            return found;
        }

        private void LoadManifest(string folder)
        {
            string manifestPath = Path.Combine(folder, "cards.json");
            if (!File.Exists(manifestPath)) throw new FileNotFoundException("cards.json must be next to PigCardArt.dll", manifestPath);
            JObject manifest = JObject.Parse(File.ReadAllText(manifestPath));
            if ((int?)manifest["schemaVersion"] != 1) throw new InvalidDataException("Unsupported cards.json schemaVersion.");
            JArray entries = manifest["cards"] as JArray;
            if (entries == null) throw new InvalidDataException("cards must be an array.");
            string artFolder = Path.Combine(folder, "art");
            foreach (JToken entry in entries)
            {
                if ((bool?)entry["enabled"] == false || !suite.ItemEnabled("cards", (string)entry["cardId"])) continue;
                Guid id;
                string key = (string)entry["cardId"];
                string fileName = (string)entry["file"];
                if (!Guid.TryParse(key, out id) || id == Guid.Empty || string.IsNullOrEmpty(fileName))
                    throw new InvalidDataException("Each enabled entry requires a cardId and image file name.");
                // Only direct files inside the art directory are allowed.
                if (fileName != Path.GetFileName(fileName) || fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                    throw new InvalidDataException("Use an image file name without directory components: " + fileName);
                string extension = Path.GetExtension(fileName).ToLowerInvariant();
                if (extension != ".png" && extension != ".jpg" && extension != ".jpeg")
                    throw new InvalidDataException("Only PNG and JPG images are supported: " + fileName);
                string path = Path.Combine(artFolder, fileName);
                if (!File.Exists(path)) { Logger.LogWarning("Missing image: " + fileName); continue; }
                string canonicalId = id.ToString("D");
                if (files.ContainsKey(canonicalId)) throw new InvalidDataException("Duplicate cardId: " + canonicalId);
                files.Add(canonicalId, path);
            }
        }

        // Swap a cloned material so the game's shared addressable asset stays untouched.
        private static void ReplaceArt(ref Material __0)
        {
            __0 = ReplaceMaterial(__0);
        }

        private static Material ReplaceMaterial(Material original)
        {
            Plugin current = instance;
            string cardId = logicalCardId.Value;
            if (current == null || current.enabledSetting == null || !current.suiteEnabled || original == null || cardId == null) return original;
            try { return current.GetReplacement(original, cardId); }
            catch (Exception error)
            {
                if (current.failed.Add(cardId)) current.Logger.LogError("Using original art for " + cardId + ": " + error.Message);
                return original;
            }
        }

        private Material GetReplacement(Material original, string cardId)
        {
            if (original.name.StartsWith("PigCardArt/", StringComparison.Ordinal)) return original;
            Guid id;
            if (!Guid.TryParse(cardId, out id)) return original;
            string key = id.ToString("D");
            string path;
            if (!files.TryGetValue(key, out path) || failed.Contains(key)) return original;
            string instanceId = key + "/" + original.GetInstanceID();
            Replacement cached;
            if (replacements.TryGetValue(instanceId, out cached) && cached.Original == original && cached.Material != null) return cached.Material;
            Material originalMaterial = original;
            if (originalMaterial == null || !originalMaterial.HasProperty("_MainTex"))
                throw new InvalidOperationException("The current card shader has no _MainTex; this game version needs adaptation.");
            Texture2D texture;
            if (!textures.TryGetValue(path, out texture))
            {
                FileInfo file = new FileInfo(path);
                if (file.Length > 16 * 1024 * 1024) throw new InvalidDataException("Image exceeds 16 MiB: " + file.Name);
                texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                try
                {
                    if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(path), true)) throw new InvalidDataException("Unable to decode " + file.Name);
                    if (texture.width > 4096 || texture.height > 4096) throw new InvalidDataException("Image dimensions exceed 4096 pixels: " + file.Name);
                    texture.name = "PigCardArt/" + file.Name;
                    texture.wrapMode = TextureWrapMode.Clamp;
                    texture.filterMode = FilterMode.Bilinear;
                    texture.hideFlags = HideFlags.HideAndDontSave;
                    textures.Add(path, texture);
                }
                catch { UnityEngine.Object.Destroy(texture); throw; }
            }
            Material material = null;
            try
            {
                material = NativeArtMaterial.Create(originalMaterial, texture);
                if (cached != null) UnityEngine.Object.Destroy(cached.Material);
                replacements[instanceId] = new Replacement { Original = original, Material = material };
                Logger.LogInfo("Art prepared: " + key + " -> " + Path.GetFileName(path));
                return material;
            }
            catch
            {
                if (material != null) UnityEngine.Object.Destroy(material);
                throw;
            }
        }

        private void OnDestroy()
        {
            if (previewHooks != null) previewHooks.UnpatchSelf();
            if (boardHooks != null) boardHooks.UnpatchSelf();
            foreach (Replacement replacement in replacements.Values)
            {
                if (replacement.Material != null) UnityEngine.Object.Destroy(replacement.Material);
            }
            foreach (Texture2D texture in textures.Values) if (texture != null) UnityEngine.Object.Destroy(texture);
            replacements.Clear();
            textures.Clear();
            if (instance == this) instance = null;
        }
    }
}
