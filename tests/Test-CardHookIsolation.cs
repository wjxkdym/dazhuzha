using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;

// Run outside the game with its installed Harmony library and the built plugin.
internal static class CardHookIsolationTest
{
    private delegate Harmony Install(string surface, Action<Harmony> setup, Action<string> warn);
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Board() { return 1; }
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Preview() { return 1; }
    private static void AddArt(ref int __result) { __result++; }

    private static void Assert(bool condition, string description)
    {
        if (!condition) throw new Exception(description);
        Console.WriteLine(description);
    }

    private static void CheckPair(Install install, bool failBoard)
    {
        var warnings = new List<string>();
        var methods = BindingFlags.NonPublic | BindingFlags.Static;
        var patch = new HarmonyMethod(typeof(CardHookIsolationTest).GetMethod("AddArt", methods));
        Harmony board = null, preview = null;
        try
        {
            board = install("board", delegate(Harmony h) {
                h.Patch(typeof(CardHookIsolationTest).GetMethod("Board", methods), postfix: patch);
                if (failBoard) throw new MissingMethodException("changed board context");
            }, warnings.Add);
            preview = install("preview", delegate(Harmony h) {
                h.Patch(typeof(CardHookIsolationTest).GetMethod("Preview", methods), postfix: patch);
                if (!failBoard) throw new MissingMethodException("changed preview material");
            }, warnings.Add);
            Assert((board == null) == failBoard && (preview == null) != failBoard, "Only the incompatible display opts out");
            Assert(Board() == (failBoard ? 1 : 2) && Preview() == (failBoard ? 2 : 1), "Working display stays patched and partial hooks roll back");
            Assert(warnings.Count == 1 && warnings[0].Contains(failBoard ? "changed board" : "changed preview"), "Failure identifies the incompatible display");
        }
        finally
        {
            if (board != null) board.UnpatchSelf();
            if (preview != null) preview.UnpatchSelf();
        }
        Assert(Board() == 1 && Preview() == 1, "Disposing the surviving display restores both originals");
    }

    private static void Run(string plugin)
    {
        var type = Assembly.LoadFrom(plugin).GetType("PigCardArt.Plugin", true);
        var method = type.GetMethod("InstallDisplayHooks", BindingFlags.NonPublic | BindingFlags.Static);
        var install = (Install)Delegate.CreateDelegate(typeof(Install), method);
        CheckPair(install, false);
        CheckPair(install, true);
    }

    private static void Main(string[] args)
    {
        string[] roots = {Path.Combine(args[0], @"BepInEx\core"), Path.Combine(args[0], @"TheBazaar_Data\Managed")};
        AppDomain.CurrentDomain.AssemblyResolve += delegate(object sender, ResolveEventArgs e) {
            string file = new AssemblyName(e.Name).Name + ".dll";
            foreach (string root in roots)
            {
                string path = Path.Combine(root, file);
                if (File.Exists(path)) return Assembly.LoadFrom(path);
            }
            return null;
        };
        Run(args[1]);
    }
}
