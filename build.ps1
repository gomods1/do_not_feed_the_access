[CmdletBinding()]
param(
    # Use the saved originals while the Steam game is patched (tools/steam.ps1).
    [string]$Game=$(if(Test-Path -LiteralPath "$PSScriptRoot\.work\steam-originals\4480036\dnftm.exe"){"$PSScriptRoot\.work\steam-originals\4480036"}else{'S:\steam\steamapps\common\DNFTM'}),
    [string]$Prism="$HOME\code\libs\prism\prism-windows-x64",
    [string]$Cecil="$HOME\.nuget\packages\mono.cecil\0.11.4\lib\net40\Mono.Cecil.dll",
    [switch]$Test,
    [switch]$TestVoice,
    [switch]$CompileOnly
)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
if($TestVoice -and !$Test){throw 'TestVoice is only available in a private test build.'}
if($Test -and !(Test-Path -LiteralPath 'tools/playtest/guard.py')){throw 'The private development harness is required for -Test. Use build.ps1 without -Test for a player build.'}
$cs="$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
function Invoke-Compiler {
    & $cs /nologo /utf8output /optimize+ /codepage:65001 @args
    if($LASTEXITCODE){throw "Compilation failed ($LASTEXITCODE)"}
}
$managed=Join-Path $Game 'dnftm_Data\Managed'
$flavor=if($Test){'test'}else{'player'}
$out=Join-Path $PWD "build\$flavor"
$package="$out\DoNotFeedTheAccess"
New-Item -ItemType Directory -Force -Path $package | Out-Null
$mix='build\native\CueMix.dll'
$dependencies=@('src/Native/CueMix.cpp','src/Native/vendor/miniaudio/miniaudio.h','tools/build-cues.ps1')
if(!(Test-Path $mix) -or (Get-Item $dependencies|Where-Object LastWriteTimeUtc -gt (Get-Item $mix).LastWriteTimeUtc)) {
    & pwsh -NoProfile -File tools/build-cues.ps1
    if($LASTEXITCODE){throw 'Unable to build x86 cue mixer'}
}
New-Item -ItemType Directory -Force -Path "$package\cues"|Out-Null
Copy-Item -LiteralPath $mix -Destination $package -Force
Copy-Item -Path src/cues/*.wav,src/cues/cues.tsv -Destination "$package\cues" -Force
Copy-Item -LiteralPath src/Native/vendor/miniaudio/LICENSE -Destination "$package\LICENSE-miniaudio.txt" -Force
$flags=@()
if ($Test) {$flags+='/define:TEST'}
$refs='mscorlib','System','System.Core','UnityEngine','UnityEngine.UI','Assembly-CSharp-firstpass','Assembly-CSharp','Assembly-UnityScript','Assembly-UnityScript-firstpass','Boo.Lang','UnityScript.Lang' | ForEach-Object { "/reference:$managed\$_.dll" }
$sources=Get-ChildItem src/Mod -File -Recurse -Filter *.cs | ForEach-Object FullName
Invoke-Compiler /noconfig /nostdlib /target:library "/out:$out\DoNotFeedTheAccess.dll" @flags @refs @sources
$hostSource=@("$PWD\src\SpeechHost\SpeechHost.cs")
if($TestVoice) {
    $hostSource+="$PWD\tools\playtest\PrismTest.cs"
    $hostSource+='/define:TESTVOICE'
}
Invoke-Compiler /platform:x64 /target:winexe "/out:$package\MonkeySpeech.exe" @flags @hostSource
Copy-Item -LiteralPath "$Prism\dynamic\release\bin\prism.dll","$Prism\NOTICE" -Destination $package -Force
Copy-Item -LiteralPath "$Prism\LICENSES" -Destination $package -Recurse -Force
Copy-Item -LiteralPath $Cecil -Destination $out -Force
$setup=@(Get-ChildItem src/Setup -Filter *.cs | ForEach-Object FullName)
if(Test-Path src/Actions.tsv){Copy-Item -LiteralPath src/Actions.tsv -Destination $package -Force}
if(Test-Path src/Locale) {Copy-Item src/Locale -Destination $package -Force -Recurse}
if(!$Test) {
    . ./tools/player-files.ps1
    foreach($doc in Get-PlayerDocs) {
        Copy-Item -LiteralPath (Join-Path 'docs/player' $doc) -Destination $out -Force
    }
    $files="$PWD\build\player-files.txt"
    Get-PlayerDigest $out (Get-PlayerPayload) | Set-Content -LiteralPath $files -Encoding ascii
    $setup+="/resource:$files,payload"
}
Invoke-Compiler /target:exe "/out:$out\Prepare.exe" "/reference:$Cecil" @flags @setup
if(!$Test) {
    Get-PlayerDigest $PWD.Path (Get-PlayerSources) | Set-Content -LiteralPath 'build\player-sources.txt' -Encoding utf8NoBOM
}
if ($Test -and !$CompileOnly) {
    $target=Join-Path $PWD '.work\test'
    python tools/playtest/guard.py
    if ($LASTEXITCODE){throw 'Close the development session before deploying.'}
    if (!(Test-Path "$target\dnftm.exe")) {
        New-Item -ItemType Directory -Force -Path $target | Out-Null
        Copy-Item -LiteralPath "$Game\dnftm.exe","$Game\dnftm_Data" -Destination $target -Recurse
    }
    $dest="$target\dnftm_Data\Managed"
    $woven="$out\stage-$([Guid]::NewGuid().ToString('N')).dll"
    & "$out\Prepare.exe" $Game $woven "$out\DoNotFeedTheAccess.dll"
    if($LASTEXITCODE){throw 'Failed to prepare local test copy'}
    Move-Item -LiteralPath $woven -Destination "$dest\Assembly-UnityScript.dll" -Force
    Move-Item -LiteralPath "$woven.tiles" -Destination "$dest\Assembly-CSharp.dll" -Force
    Copy-Item -LiteralPath "$out\DoNotFeedTheAccess.dll" -Destination $dest -Force
    Copy-Item -LiteralPath $package -Destination $target -Recurse -Force
    [IO.File]::WriteAllText("$target\steam_appid.txt","658850")
}
Write-Output "Built $flavor in $out"


