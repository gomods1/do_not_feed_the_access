# Build the player files, pack the release ZIP and check it.
# The installer comes from the shared project in ../installer.
[CmdletBinding()]
param(
    [string]$Game,
    [string]$Prism="$HOME\code\libs\prism\prism-windows-x64",
    [string]$Cecil="$HOME\.nuget\packages\mono.cecil\0.11.4\lib\net40\Mono.Cecil.dll"
)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    $version=(Get-Content -LiteralPath 'VERSION' -Raw).Trim()
    if($version -cnotmatch '^\d+\.\d+\.\d+$'){throw 'Invalid VERSION.'}
    $where=@{}
    if($Game){$where.Game=$Game}
    & ./build.ps1 @where -Prism $Prism -Cecil $Cecil
    & ./tools/bundle.ps1
    & python tools/audit_release.py "dist/DoNotFeedTheAccess-v$version.zip" "v$version"
    if($LASTEXITCODE){throw 'Release audit failed.'}
} finally {Pop-Location}
