param([Parameter(Mandatory=$true)][string]$Repository,[Parameter(Mandatory=$true)][string]$Artifacts)
$ErrorActionPreference='Stop'
if($Repository -notmatch '^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$'){throw 'Use owner/repository.'}
if(-not (Get-Command gh -ErrorAction SilentlyContinue)){throw 'Install GitHub CLI and run gh auth login first.'}
$releaseRoot=[IO.Path]::GetFullPath($Artifacts)
$report=Get-Content -LiteralPath (Join-Path $releaseRoot 'release-report.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$files=@()
$entries=@($report.archives)
if($report.updateArchive){$entries+=$report.updateArchive}
$listed=Get-Content -LiteralPath (Join-Path $releaseRoot 'SHA256SUMS.txt') -Encoding UTF8
if(@($listed).Count -ne $entries.Count){throw 'Checksum count mismatch.'}
foreach($entry in $entries){
 $file=[IO.Path]::GetFullPath((Join-Path $releaseRoot $entry.file))
 if(-not $file.StartsWith($releaseRoot.TrimEnd('\')+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Invalid archive path'}
 if((Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -ne $entry.sha256 -or $listed -notcontains ($entry.sha256+'  '+$entry.file)){throw ('Hash mismatch: '+$entry.file)}
 $files+=$file
}
$files+=Join-Path $releaseRoot 'SHA256SUMS.txt'
$files+=Join-Path $releaseRoot 'release-report.json'
foreach($extra in 'INSTALL.txt','RELEASE_NOTES.md'){
 $path=Join-Path $releaseRoot $extra
 if(Test-Path -LiteralPath $path -PathType Leaf){$files+=$path}
}
$tag='v'+$report.version
& gh release create $tag @files --repo $Repository --draft --verify-tag --title ('大猪扎 '+$tag) --notes-file (Join-Path $releaseRoot 'RELEASE_NOTES.md')
if($LASTEXITCODE -ne 0){throw 'GitHub draft creation failed.'}
