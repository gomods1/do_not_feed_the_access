# Run the real setup program on small disposable game folders. No game is started.
# They hold only the four libraries and the program that the setup looks at.
[CmdletBinding()]
param([string]$Game,[string]$Package='build\player')
$ErrorActionPreference='Stop'
$PSNativeCommandUseErrorActionPreference=$false
Set-Location (Split-Path -Parent $PSScriptRoot)
. ./tools/player-files.ps1
if(!$Game){$Game='.work\steam-originals\4480036'}
$Game=(Get-Item -LiteralPath $Game).FullName
$Package=(Get-Item -LiteralPath $Package).FullName
$work=(Get-Item -LiteralPath '.work').FullName
$root=Join-Path $work ('SetupTest-'+[guid]::NewGuid().ToString('N'))
$managed='dnftm_Data\Managed'
$libs='Assembly-CSharp.dll','Assembly-UnityScript.dll'
$script:checks=0
function Confirm-That([bool]$Ok,[string]$What){if(!$Ok){throw "Failed. $What"};$script:checks++}
function Get-Sha([string]$Path){(Get-FileHash -LiteralPath $Path).Hash}
function New-Fixture([string]$Name,[switch]$NoMod) {
    $dir=Join-Path $root $Name
    New-Item -ItemType Directory -Force -Path $dir | Out-Null
    Copy-Item -LiteralPath (Join-Path $Game 'dnftm.exe') -Destination $dir
    Copy-Item -LiteralPath (Join-Path $Game 'dnftm_Data') -Destination $dir -Recurse
    if(!$NoMod){Copy-Mod $dir}
    $dir
}
function Copy-Mod([string]$Dir) {
    foreach($name in Get-PlayerBundle) {
        $target=Join-Path $Dir (Get-ArchiveName $name)
        New-Item -ItemType Directory -Force -Path (Split-Path -Parent $target) | Out-Null
        Copy-Item -LiteralPath (Join-Path $Package $name) -Destination $target -Force
    }
}
# The default folder is the one the program sits in, so no path is given.
function Invoke-Setup([string]$Dir,[int]$Exit,[string]$Match,[string[]]$Arguments) {
    $log='' | & (Join-Path $Dir 'DoNotFeedTheAccess\Setup\Prepare.exe') @Arguments 2>&1 | Out-String
    Confirm-That ($LASTEXITCODE -eq $Exit -and $log -match $Match) "$Arguments gave $LASTEXITCODE, $log"
}
function Test-Libraries([string]$Dir,[bool]$Original) {
    foreach($name in $libs) {
        $same=(Get-Sha "$Dir\$managed\$name") -eq (Get-Sha "$Game\$managed\$name")
        Confirm-That ($same -eq $Original) "$name original $same in $Dir"
    }
}
New-Item -ItemType Directory -Path $root | Out-Null
$done=$false
try {
    # Install, repeat, status, remove, in a path with a space and an accent.
    $a=New-Fixture 'Prueba ñ'
    Invoke-Setup $a 0 'not active' @('status')
    Invoke-Setup $a 0 'is installed' @()
    Test-Libraries $a $false
    foreach($name in $libs){Confirm-That ((Get-Sha "$a\DoNotFeedTheAccess\Original\$name") -eq (Get-Sha "$Game\$managed\$name")) "kept $name"}
    $first=$libs | ForEach-Object {Get-Sha "$a\$managed\$_"}
    Invoke-Setup $a 0 'is installed' @('install')
    Confirm-That (!(Compare-Object $first ($libs | ForEach-Object {Get-Sha "$a\$managed\$_"}))) 'repeating gives the same files'
    Invoke-Setup $a 0 'is installed' @('status')
    $changed=Get-ChildItem -LiteralPath $Game -Recurse -File | Where-Object {(Get-Sha $_.FullName) -ne (Get-Sha (Join-Path $a $_.FullName.Substring($Game.Length+1)))}
    Confirm-That (!(Compare-Object $libs @($changed.Name))) "only two game files change, $($changed.Name)"
    Confirm-That (!(Get-ChildItem -LiteralPath $a -Recurse -Filter '*.new')) 'no temporary files'
    Invoke-Setup $a 0 'are back' @('uninstall')
    Test-Libraries $a $true
    Confirm-That (!(Test-Path "$a\$managed\DoNotFeedTheAccess.dll")) 'plugin removed'
    Invoke-Setup $a 1 'missing or damaged' @('install')
    Test-Libraries $a $true

    # Steam verified the game files, so the mod is off. Installing again works.
    $b=New-Fixture 'verified'
    Invoke-Setup $b 0 'is installed' @('install')
    Copy-Item -LiteralPath "$Game\$managed\Assembly-UnityScript.dll" -Destination "$b\$managed" -Force
    Invoke-Setup $b 0 'not active' @('status')
    Invoke-Setup $b 0 'is installed' @('install')
    Test-Libraries $b $false
    # The kept originals are gone. Nothing may be touched.
    Remove-Item -LiteralPath "$b\DoNotFeedTheAccess\Original\Assembly-CSharp.dll"
    $before=Get-Sha "$b\$managed\Assembly-CSharp.dll"
    Invoke-Setup $b 1 'original Assembly-CSharp.dll is missing' @('install')
    Invoke-Setup $b 1 'Nothing was removed' @('uninstall')
    Confirm-That ($before -eq (Get-Sha "$b\$managed\Assembly-CSharp.dll")) 'left as it was'
    Test-Libraries $b $false

    # Another game version, a damaged download, another folder.
    $c=New-Fixture 'other version'
    $dll="$c\$managed\Assembly-UnityScript.dll"
    $bytes=[IO.File]::ReadAllBytes($dll);$bytes[-1]=$bytes[-1] -bxor 1;[IO.File]::WriteAllBytes($dll,$bytes)
    $before=Get-Sha $dll
    Invoke-Setup $c 1 'needs the Windows game build' @('install')
    Confirm-That ($before -eq (Get-Sha $dll) -and !(Test-Path "$c\DoNotFeedTheAccess\Original")) 'other version untouched'
    $d=New-Fixture 'damaged'
    Add-Content -LiteralPath "$d\DoNotFeedTheAccess\Locale\room.txt" -Value 'x'
    Invoke-Setup $d 1 'missing or damaged' @('install')
    Test-Libraries $d $true
    Invoke-Setup $d 1 'not the folder of the game' @('install',$root)
    Invoke-Setup $d 2 'Prepare.exe uninstall' @('remove')
    # A game update with new libraries must survive removing the mod.
    $e=New-Fixture 'updated'
    Invoke-Setup $e 0 'is installed' @('install')
    [IO.File]::WriteAllBytes("$e\$managed\Assembly-UnityScript.dll",$bytes)
    Invoke-Setup $e 0 'are back' @('uninstall')
    Confirm-That ($before -eq (Get-Sha "$e\$managed\Assembly-UnityScript.dll")) 'the updated library stays'
    $done=$true
} finally {
    if($done -and (Split-Path -Parent $root) -eq $work){Remove-Item -LiteralPath $root -Recurse -Force}
}
"$script:checks setup checks passed."
