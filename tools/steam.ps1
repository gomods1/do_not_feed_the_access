# Put the player build into the real Steam game, put the original files back, or
# show the state. Uses the same Prepare.exe as the players' installer.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('install','restore','status')][string]$Action,
    [string]$Game='S:\steam\steamapps\common\DNFTM'
)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
. "$PSScriptRoot\player-files.ps1"
$source=Join-Path $root 'build\player'
$prepare=Join-Path $Game 'DoNotFeedTheAccess\Setup\Prepare.exe'
if(!(Test-Path -LiteralPath (Join-Path $Game 'dnftm.exe'))){throw "The game is not in $Game"}
if($Action -eq 'install') {
    if(Get-Process dnftm,MonkeySpeech -ErrorAction SilentlyContinue | Where-Object {$_.Path -like "$Game\*"}){throw 'Close the game first.'}
    foreach($name in Get-PlayerBundle) {
        $target=Join-Path $Game (Get-ArchiveName $name)
        New-Item -ItemType Directory -Force -Path (Split-Path -Parent $target) | Out-Null
        Copy-Item -LiteralPath (Join-Path $source $name) -Destination $target -Force
    }
}
if(!(Test-Path -LiteralPath $prepare)){'The mod is not in this game folder.';return}
$command=@{install='install';restore='uninstall';status='status'}[$Action]
& $prepare $command $Game
if($LASTEXITCODE){throw "Prepare.exe $command failed."}
