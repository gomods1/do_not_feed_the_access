# Explicit player file list. Never discover distributable content in a game folder.
function Get-PlayerPayload {
    'DoNotFeedTheAccess.dll'
    foreach ($name in @(
        'Actions.tsv', 'CueMix.dll', 'MonkeySpeech.exe', 'prism.dll', 'NOTICE', 'LICENSE-miniaudio.txt',
        'cues\cues.tsv', 'cues\paper.wav', 'cues\pulse.wav', 'cues\relay.wav',
        'LICENSES\concurrentqueue\LICENSE.md', 'LICENSES\djinni\LICENSE', 'LICENSES\dr_wav\LICENSE',
        'LICENSES\fmt\LICENSE', 'LICENSES\highway\LICENSE', 'LICENSES\moderncom\AUTHORS.md',
        'LICENSES\moderncom\LICENSE', 'LICENSES\nvdaController\lgpl-2.1.txt', 'LICENSES\nvgt\LICENSE.md',
        'LICENSES\prism\mpl-2.0.txt', 'LICENSES\simdutf\apache-2.0.txt', 'LICENSES\wayland-protocols\LICENSE'
    )) { "DoNotFeedTheAccess\$name" }
    foreach ($name in @(
        'apps', 'art-face', 'art-other', 'art-portrait', 'art-small', 'art-wide', 'base', 'browser',
        'clips', 'cues', 'endings', 'gifts', 'monitor', 'motionA', 'motionG', 'motionS', 'motionShort',
        'notebook', 'room', 'scenes', 'talk', 'tiles', 'world'
    )) { "DoNotFeedTheAccess\Locale\$name.txt" }
}
function Get-PlayerDocs {
    'LICENSE-Cecil.txt'
    'README.txt'
    foreach($code in 'es','de','ru','zh-CN','ko'){"README.$code.txt"}
}
function Get-PlayerSources {
    'build.ps1'
    'tools\player-files.ps1'
    'tools\build-cues.ps1'
    'src\Native\CueMix.cpp'
    'src\Native\vendor\miniaudio\miniaudio.h'
    'src\Native\vendor\miniaudio\LICENSE'
    $src=Get-ChildItem -LiteralPath 'src\Mod','src\Setup','src\SpeechHost' -Recurse -File -Filter '*.cs'
    foreach($file in ($src | Sort-Object FullName)){$file.FullName.Substring($PWD.Path.Length+1)}
}
# Where a built file goes inside the ZIP, which unpacks into the game folder.
function Get-ArchiveName([string]$Name) {
    if($Name -eq 'DoNotFeedTheAccess.dll'){"dnftm_Data\Managed\$Name"}
    elseif($Name -in 'Prepare.exe','Mono.Cecil.dll'){"DoNotFeedTheAccess\Setup\$Name"}
    elseif($Name -notlike '*\*'){"DoNotFeedTheAccess\$Name"}
    else{$Name}
}
function Get-PlayerBundle {
    'Prepare.exe'
    'Mono.Cecil.dll'
    Get-PlayerDocs
    Get-PlayerPayload
}
function Get-PlayerDigest {
    param([string]$Root,[string[]]$Names)
    foreach ($name in $Names) {
        $path = Join-Path $Root $name
        $file = Get-Item -LiteralPath $path
        if($file.PSIsContainer -or $file.LinkType) { throw "Expected an ordinary file in the bundle. $name" }
        $hash = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
        "$hash  $($file.Length)  $name"
    }
}
