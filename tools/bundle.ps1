[CmdletBinding()]
param([switch]$AuditOnly)
$ErrorActionPreference='Stop'
Set-Location (Split-Path -Parent $PSScriptRoot)
. ./tools/player-files.ps1
& python tools/check_locales.py
if($LASTEXITCODE){throw 'Player bundles require complete, valid translations in every supported language'}
$motion=if(Test-Path -LiteralPath '.work/data/motion'){'--check'}else{'--check-compiled'}
& python tools/motion.py $motion
if($LASTEXITCODE){throw 'Action index validation failed'}
$source=Join-Path $PWD 'build\player'
$built=Get-Content -LiteralPath 'build\player-sources.txt'
$current=@(Get-PlayerDigest $PWD.Path (Get-PlayerSources))
if(Compare-Object $built $current -CaseSensitive){throw 'Player sources changed since the last build.'}
foreach($doc in Get-PlayerDocs) {
    $local=Join-Path 'docs/player' $doc
    if((Get-FileHash -LiteralPath $local).Hash -ne (Get-FileHash -LiteralPath (Join-Path $source $doc)).Hash) {
        throw "Rebuild for changed player documentation. $doc"
    }
}
$files=@(Get-PlayerBundle)
$present=@(Get-ChildItem -LiteralPath $source -Force -File -Recurse | ForEach-Object {$_.FullName.Substring($source.Length+1)})
$differences=Compare-Object -ReferenceObject $files -DifferenceObject $present -CaseSensitive
if($differences){throw "Unexpected or missing files in the player directory. $($differences.InputObject -join ', ')"}
$ids=@(Get-PlayerDigest $source $files)
foreach($file in @('Prepare.exe','DoNotFeedTheAccess.dll','DoNotFeedTheAccess\MonkeySpeech.exe')){
    $bytes=[IO.File]::ReadAllBytes((Join-Path $source $file))
    $ascii=[Text.Encoding]::ASCII.GetString($bytes)
    foreach($marker in 'TestSave','TestPrefs','SmokeProfile','ReconnectForTest','PrismTest','stage:','voice.test','Dispatched ','Spoke: ','input.txt','TestCaptureFeeds'){
        if($ascii.Contains($marker) -or $ascii.Contains(($marker.ToCharArray() -join [char]0))){throw "Private test marker in $file. $marker"}
    }
}
foreach($file in 'DoNotFeedTheAccess.dll','DoNotFeedTheAccess\MonkeySpeech.exe','DoNotFeedTheAccess\CueMix.dll','DoNotFeedTheAccess\prism.dll'){
    $bytes=[IO.File]::ReadAllBytes((Join-Path $source $file))
    $offset=[BitConverter]::ToInt32($bytes,60)
    $machine=[BitConverter]::ToUInt16($bytes,$offset+4)
    $expected=if($file -in 'DoNotFeedTheAccess\MonkeySpeech.exe','DoNotFeedTheAccess\prism.dll'){0x8664}else{0x14c}
    if($machine -ne $expected){throw "Unexpected target architecture. $file"}
}
foreach($name in (Get-PlayerPayload)){
    if($name -like 'DoNotFeedTheAccess\Locale\*' -or $name -like 'DoNotFeedTheAccess\cues\*' -or $name -eq 'DoNotFeedTheAccess\Actions.tsv'){
        $local=Join-Path 'src' $name.Substring('DoNotFeedTheAccess\'.Length)
        if((Get-FileHash -LiteralPath $local).Hash -ne (Get-FileHash -LiteralPath (Join-Path $source $name)).Hash){throw "Rebuild for changed source. $name"}
    }
}
Write-Output "Player audit passed for $($files.Count) allowlisted files."
if($AuditOnly){return}
$dist=Join-Path $PWD 'dist'
New-Item -ItemType Directory -Force -Path $dist | Out-Null
$version=(Get-Content -Raw -LiteralPath 'VERSION').Trim()
if($version -cnotmatch '^\d+\.\d+\.\d+$'){throw 'Expected a semantic version in VERSION.'}
$name="DoNotFeedTheAccess-v$version.zip"
$zip=Join-Path $dist $name
$staged=Join-Path $dist ('.release-'+[Guid]::NewGuid().ToString('N')+'.zip')
try {
    $stream=[IO.Compression.ZipFile]::Open($staged,'Create')
    try {
        foreach($file in $files){
            $entry=$stream.CreateEntry((Get-ArchiveName $file).Replace('\','/'),[IO.Compression.CompressionLevel]::Optimal)
            $entry.LastWriteTime=[DateTimeOffset]::new(2026,12,18,0,0,0,[TimeSpan]::Zero)
            $write=$entry.Open()
            try {
                $read=[IO.File]::OpenRead((Join-Path $source $file))
                try { $read.CopyTo($write) } finally { $read.Dispose() }
            } finally { $write.Dispose() }
        }
    } finally { $stream.Dispose() }
    $test=[IO.Compression.ZipFile]::OpenRead($staged)
    try {
        if($test.Entries.Count -ne $files.Count){throw 'Unexpected entry count'}
        for($i=0;$i -lt $files.Count;$i++){
            $entry=$test.Entries[$i]
            $stream=$entry.Open()
            try { $sha=(Get-FileHash -InputStream $stream).Hash } finally { $stream.Dispose() }
            if($entry.FullName -cne (Get-ArchiveName $files[$i]).Replace('\','/') -or "$sha  $($entry.Length)  $($files[$i])" -cne $ids[$i]){
                throw "Archive check failed on $($entry.FullName)"
            }
        }
    } finally { $test.Dispose() }
    Move-Item -LiteralPath $staged -Destination $zip -Force
    $sum=(Get-FileHash -LiteralPath $zip).Hash
    "$sum  $name" | Set-Content -LiteralPath "$zip.sha256" -Encoding ascii
    Write-Output "Verified $zip ($sum)"
} finally {
    if(Test-Path -LiteralPath $staged){Remove-Item -LiteralPath $staged}
}
