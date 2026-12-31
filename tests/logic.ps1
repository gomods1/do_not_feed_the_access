$ErrorActionPreference='Stop'
Set-Location (Split-Path -Parent $PSScriptRoot)
$null=New-Item -ItemType Directory -Force -Path build/check
$cs="$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $cs /nologo /utf8output /optimize+ /codepage:65001 /out:build\check\Logic.exe tests\Logic.cs src\Mod\Core\Words.cs src\Mod\Core\Scheduler.cs src\Mod\Core\Schedule.cs src\Mod\Core\Review.cs src\Mod\Core\Activity.cs src\Mod\Core\Preferences.cs src\Mod\Navigation\Model.cs
if($LASTEXITCODE){throw 'Logic test compile failed'}
& ./build/check/Logic.exe src
if($LASTEXITCODE){throw 'Logic tests failed'}
