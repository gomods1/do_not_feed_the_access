[CmdletBinding()]
param([string]$DevShell="C:\Program Files\Microsoft Visual Studio\2022\Community\Common7\Tools\Launch-VsDevShell.ps1")
$ErrorActionPreference='Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
$out=Join-Path $PWD 'build\native'
New-Item -ItemType Directory -Force -Path $out | Out-Null
& $DevShell -SkipAutomaticLocation -Arch x86 -HostArch amd64 | Out-Null
cl.exe /nologo /experimental:deterministic "/pathmap:$($PWD.Path)=." /std:c++17 /EHsc /O2 /MT /LD /utf-8 /Fo"$out\CueMix.obj" /Fe"$out\CueMix.dll" src\Native\CueMix.cpp /link "/IMPLIB:$out\CueMix.lib" /NOLOGO
if ($LASTEXITCODE){throw "Native audio build failed ($LASTEXITCODE)"}
dumpbin.exe /exports "$out\CueMix.dll" | Select-String 'CueLoad|CuePlay|CueClose|CueStatus|CueOpen|CueStop' | ForEach-Object {$_.Line}
