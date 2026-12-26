param(
 [Parameter(Mandatory=$true)][string]$GamePath,
 [Parameter(Mandatory=$true)][string]$CandidatePath,
 [Parameter(Mandatory=$true)][string]$BaselinePath,
 [Parameter(Mandatory=$true)][string]$ReportPath
)
$ErrorActionPreference='Stop'
Add-Type -Path (Join-Path $GamePath 'BepInEx/core/Mono.Cecil.dll')
$engine=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $GamePath 'TheBazaar_Data/Managed/UnityEngine.CoreModule.dll'))
$candidate=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($CandidatePath)
$baseline=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($BaselinePath)
$checks=[Collections.Generic.List[string]]::new()
function Check([bool]$Value,[string]$Name){if(-not $Value){throw $Name};$checks.Add($Name)}
function Calls($Method){@($Method.Body.Instructions | Where-Object {$_.OpCode.Name -in @('call','callvirt')} | ForEach-Object {$_.Operand.ToString()})}
try {
 $type=@($candidate.MainModule.Types | Where-Object FullName -eq 'PigMainMenuArt.Plugin')[0]
 $resolve=@($type.Methods | Where-Object Name -eq 'Resolve')[0]
 $verify=@($type.Methods | Where-Object Name -eq 'VerifyGeometry')[0]
 $verifyChannel=@($type.Methods | Where-Object Name -eq 'VerifyChannel')[0]
 $calls=Calls $resolve
 $oldType=@($baseline.MainModule.Types | Where-Object FullName -eq 'PigMainMenuArt.Plugin')[0]
 $oldCalls=Calls (@($oldType.Methods | Where-Object Name -eq 'Resolve')[0])
 Check (@($oldCalls | Where-Object {$_ -match 'Sprite::OverrideGeometry'}).Count -eq 1) 'Baseline exercises the pixel-space API regression'
 Check (@($calls | Where-Object {$_ -match 'Sprite::OverrideGeometry'}).Count -eq 0) 'Candidate never passes local positions into OverrideGeometry'
 Check (@($calls | Where-Object {$_ -match 'SpriteDataAccessExtensions::SetVertexCount'}).Count -eq 1) 'Target native buffer is resized before copying attributes'
 Check (@($calls | Where-Object {$_ -match 'SpriteDataAccessExtensions::SetIndices'}).Count -eq 1) 'Original triangle indices are explicitly copied'
 Check (($calls -join '`n') -match 'CopyChannel<UnityEngine.Vector3>') 'Original local vertex positions are copied as Vector3'
 Check (@($calls | Where-Object {$_ -match 'NativeArray`1<System.UInt16>::Dispose'}).Count -eq 1) 'Owned index array is disposed'
 Check (@($resolve.Body.ExceptionHandlers | Where-Object HandlerType -eq 'Finally').Count -ge 2) 'Index and UV allocations have finally cleanup'
 $instructionList=@($resolve.Body.Instructions)
 $resize=@($instructionList | Where-Object {$_.Operand -and $_.Operand.ToString() -match 'SpriteDataAccessExtensions::SetVertexCount'})[0].Offset
 $copy=@($instructionList | Where-Object {$_.Operand -and $_.Operand.ToString() -match 'CopyChannel<UnityEngine.Vector3>'})[0].Offset
 $verified=@($instructionList | Where-Object {$_.Operand -and $_.Operand.ToString() -match 'Plugin::VerifyGeometry'})[0].Offset
 $prepared=@($instructionList | Where-Object {$_.OpCode.Name -eq 'ldstr' -and $_.Operand -eq 'Prepared '})[0].Offset
 Check ($resize -lt $copy) 'Buffer sizing precedes unsafe native attribute copy'
 Check ($verified -lt $prepared) 'Successful preparation is logged only after readback validation'
 $verifyCalls=Calls $verify
 Check (($verifyCalls -join '`n') -match 'Sprite::get_triangles') 'Topology validation reads back actual target indices'
 Check (($verifyCalls -join '`n') -match 'GetVertexAttribute<UnityEngine.Vector2>') 'UV validation reads back actual target coordinates'
 Check (($verifyCalls -join '`n') -match 'VerifyChannel<UnityEngine.BoneWeight>') 'Skin weight validation reads actual copied weights'
 Check (@($verifyCalls | Where-Object {$_ -match 'SpriteDataAccessExtensions::GetBindPoses'}).Count -eq 2) 'Bind poses are validated against the original sprite'
 Check (@($verifyCalls | Where-Object {$_ -match 'SpriteDataAccessExtensions::GetBones'}).Count -eq 2) 'Bones are validated against the original sprite'
 Check (@((Calls $verifyChannel) | Where-Object {$_ -match 'GetVertexAttribute'}).Count -eq 2) 'Channel comparison reads both original and replacement data'
 Check (@($calls | Where-Object {$_ -match 'UnityEngine.Object::Destroy'}).Count -eq 1) 'Failed candidate is destroyed before retaining original art'
 $version=@($type.CustomAttributes | Where-Object {$_.AttributeType.FullName -eq 'BepInEx.BepInPlugin'})[0].ConstructorArguments[2].Value
 Check ($version -eq '1.0.1') 'Candidate has distinct module version 1.0.1'
 $extension=@($engine.MainModule.Types | Where-Object FullName -eq 'UnityEngine.U2D.SpriteDataAccessExtensions')[0]
 foreach($name in @('SetVertexCount','GetVertexCount','SetIndices','GetVertexAttribute','SetVertexAttribute','GetBones','SetBones','GetBindPoses','SetBindPoses')) {
  Check (@($extension.Methods | Where-Object {$_.Name -eq $name -and $_.IsPublic}).Count -gt 0) ('Actual installed Unity API available: '+$name)
 }
 $report=[ordered]@{passed=$checks.Count;checks=$checks.ToArray();moduleVersion=$version;candidateSha256=(Get-FileHash -LiteralPath $CandidatePath -Algorithm SHA256).Hash;baselineSha256=(Get-FileHash -LiteralPath $BaselinePath -Algorithm SHA256).Hash;scope='Compiled plugin IL and actual installed Unity API checks; not a live Unity or replay test'}
 $report | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $ReportPath -Encoding UTF8
 [pscustomobject]$report | Select-Object passed,moduleVersion,candidateSha256,scope | ConvertTo-Json -Compress
} finally {$engine.Dispose();$candidate.Dispose();$baseline.Dispose()}
