param([Parameter(Mandatory=$true)][string]$GamePath)
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
Add-Type -Path (Join-Path $GamePath 'BepInEx/core/Mono.Cecil.dll')
$runtime=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $GamePath 'TheBazaar_Data/Managed/TheBazaarRuntime.dll'))
$built=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $repo 'BepInEx/plugins/PigCardArt/PigCardArt.dll'))
$checks=[Collections.Generic.List[string]]::new()
function Assert-Client([bool]$Condition,[string]$Name){if(-not $Condition){throw $Name};$checks.Add($Name)}
function Type-Named([string]$Name){@($runtime.MainModule.Types | Where-Object Name -eq $Name)[0]}
function Get-AsyncCalls([string]$ClassName,[string]$MethodName){
 $root=Type-Named $ClassName
 foreach($type in $root.NestedTypes|Where-Object {$_.Name.StartsWith('<'+$MethodName+'>d__')}){
  foreach($method in $type.Methods|Where-Object Name -eq 'MoveNext'){
   $method.Body.Instructions|Where-Object {$_.OpCode.Name -in 'call','callvirt','newobj'}|ForEach-Object {$_.Operand.ToString()}
  }
 }
}
function Method-Matching($Type,[string]$Name,[string[]]$ParameterTypes){
 $signature=$ParameterTypes -join '|'
 @($Type.Methods|Where-Object {$_.Name -eq $Name -and (($_.Parameters.ParameterType.FullName) -join '|') -eq $signature})
}
try{
 $v=Type-Named 'ItemVisualsController';$p=Type-Named 'CardPreviewItem'
 Assert-Client (@(Method-Matching $v 'Setup' @('UnityEngine.Material','BazaarGameShared.Domain.Core.Types.ETier','TheBazaar.Assets.Scripts.ScriptableObjectsScripts.CardBackAssetDataSO','System.Boolean','System.Nullable`1<BazaarGameShared.Domain.Core.Types.EEnchantmentType>')).Count -eq 1) 'Board accepts asynchronously loaded material'
 Assert-Client (@(Method-Matching $v 'Setup' @('BazaarGameShared.Domain.Cards.ITCard')).Count -eq 1) 'Template card identity context exists'
 Assert-Client (@(Method-Matching $v 'Setup' @('BazaarGameClient.Domain.Models.Cards.Card','BazaarGameShared.TempoNet.Models.BazaarCollectionLoadout')).Count -eq 1) 'Live card identity context exists'
 $preview=@(Method-Matching $p 'UpdateCardImageMaterial' @('TheBazaar.Assets.Scripts.ScriptableObjectsScripts.CardAssetDataSO','System.Boolean','System.Nullable`1<BazaarGameShared.Domain.Core.Types.EEnchantmentType>','System.Threading.CancellationToken'))
 Assert-Client ($preview.Count -eq 1) 'Preview includes cancellation token'
 $attr=@($preview[0].CustomAttributes|Where-Object {$_.AttributeType.FullName -eq 'System.Runtime.CompilerServices.AsyncStateMachineAttribute'})[0]
 $state=$attr.ConstructorArguments[0].Value.Resolve()
 $move=@($state.Methods|Where-Object Name -eq 'MoveNext')[0]
 $awaits=@($move.Body.Instructions|Where-Object {$_.Operand -and $_.Operand.ToString() -eq '!0 System.Runtime.CompilerServices.TaskAwaiter`1<UnityEngine.Material>::GetResult()'})
 Assert-Client ($awaits.Count -eq 1) 'Preview transpiler has one exact material await insertion point'
 $tile=@(Get-AsyncCalls 'AtlasItemTileView' 'SpawnCard')
 $slot=@(Get-AsyncCalls 'AtlasCardSlot' 'Spawn')
 $loader=@(Get-AsyncCalls 'AssetLoader' 'InstantiateUICardAsync')
 $loadArt=@(Get-AsyncCalls 'CardPreviewItem' 'LoadArt')
 $mat=(Get-AsyncCalls 'CardPreviewItem' 'UpdateCardImageMaterial') -join ' '
 $instance='AssetLoader::InstantiateUICardAsync\(BazaarGameShared.Domain.Cards.TCardInstance,'
 $template='AssetLoader::InstantiateUICardAsync\(BazaarGameShared.Domain.Cards.TCardBase,'
 Assert-Client (($tile -match $instance).Count -eq 1 -and ($tile -match 'CardPreviewBase::Show\(').Count -eq 1) 'Atlas item tile loads and shows a card instance'
 Assert-Client (($slot -match $template).Count -eq 1 -and ($slot -match $instance).Count -eq 1 -and ($slot -match 'CardPreviewBase::Show\(').Count -eq 1) 'Atlas slots use the instance and template paths'
 Assert-Client (($loader -match 'CardPreviewBase::SetUp\(').Count -eq 2) 'Both Atlas loading paths set up the native preview'
 Assert-Client (($loadArt -match 'CardPreviewItem::UpdateCardImageMaterial\(').Count -eq 1) 'Item art is rendered through the patched material method'
 Assert-Client ($mat -match 'Material>::GetResult\(\).*Material::\.ctor\(UnityEngine.Material\).*::SetIsTiny\(.*::ApplyEnchantment\(.*Graphic::set_material\(') 'Native sizing and enchantments run after the preview hook and before drawing'
 Assert-Client (@((Type-Named 'CardPreviewBase').Fields|Where-Object {$_.Name -eq '_cardData' -and $_.FieldType.FullName -eq 'BazaarGameShared.Domain.Cards.TCardBase'}).Count -eq 1) 'Preview resolves logical card ID rather than shared ArtKey'
 Assert-Client (@(Method-Matching (Type-Named 'AssetLoader') 'ConstructAndInstantiateCardVisuals' @('BazaarGameShared.Domain.Cards.ITCard','UnityEngine.GameObject','TheBazaar.Assets.Scripts.ScriptableObjectsScripts.CardAssetDataSO','System.Boolean')).Count -eq 1) 'Collection construction identity context exists'
 Assert-Client (@(Method-Matching $v 'ShowEnchantment' @('System.Nullable`1<BazaarGameShared.Domain.Core.Types.EEnchantmentType>')).Count -eq 1) 'Native live enchantment updates remain present'
 Assert-Client (@(Method-Matching (Type-Named 'SkinAssetDataSO') 'LoadPortrait' @('System.Boolean','System.Nullable`1<AssetScope>')).Count -eq 1) 'Hero portrait includes new asset scope argument'
 Assert-Client (@(Method-Matching (Type-Named 'SkinAssetDataSO') 'LoadPortraitSpriteAsync' @('System.Threading.CancellationToken')).Count -eq 1) 'Hero sprite hook compatible'
 Assert-Client (@(Method-Matching (Type-Named 'EncounterController') 'SetupEncounterController' @('TheBazaar.Assets.Scripts.ScriptableObjectsScripts.EncounterAssetDataSO')).Count -eq 1) 'Encounter hook compatible'
 Assert-Client (@(Method-Matching (Type-Named 'CardPreviewEncounter') 'LoadArt' @('System.Boolean','System.Threading.CancellationToken')).Count -eq 1) 'Encounter preview hook compatible'
 Assert-Client (@(Method-Matching (Type-Named 'StoragePortraitController') 'Setup' @('UnityEngine.AddressableAssets.AssetReferenceSprite','UnityEngine.AddressableAssets.AssetReferenceTexture2D')).Count -eq 1) 'Storage hook compatible'
 $helper=$built.MainModule.Types|Where-Object FullName -eq 'PigCardArt.NativeArtMaterial'
 $create=$helper.Methods|Where-Object Name -eq 'Create'
 $calls=@($create.Body.Instructions|Where-Object {$_.OpCode.Name -in @('call','callvirt','newobj')}|ForEach-Object {$_.Operand.ToString()})
 Assert-Client (@($calls|Where-Object {$_ -eq 'System.Void UnityEngine.Material::.ctor(UnityEngine.Material)'}).Count -eq 1) 'Original per-card material cloned'
 $mutations=@($calls|Where-Object {$_ -match 'UnityEngine.Material::(Set|Enable|Disable|Copy|Lerp)'})
 Assert-Client ($mutations.Count -eq 1 -and $mutations[0] -eq 'System.Void UnityEngine.Material::SetTexture(System.String,UnityEngine.Texture)') 'Only art texture changes; masks, keywords, colours and timing retained'
 $fields=@($built.MainModule.Types|Where-Object FullName -eq 'PigCardArt.Plugin')[0].Fields
 Assert-Client (@($fields|Where-Object {$_.Name -eq 'logicalCardId' -and $_.FieldType.FullName -eq 'System.Threading.AsyncLocal`1<System.String>'}).Count -eq 1) 'Logical card context uses AsyncLocal across asynchronous loads'
 $report=[ordered]@{checkedAt=(Get-Date -Format o);passed=$checks.Count;checks=$checks.ToArray();runtimeSha256=(Get-FileHash -LiteralPath (Join-Path $GamePath 'TheBazaar_Data/Managed/TheBazaarRuntime.dll') -Algorithm SHA256).Hash;scope='Actual client IL signatures and compiled plugin material policy; not an in-game visual test'}
 $report|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $PSScriptRoot 'client-compatibility-report.json') -Encoding UTF8
 $report|ConvertTo-Json -Depth 5
}finally{$runtime.Dispose();$built.Dispose()}
