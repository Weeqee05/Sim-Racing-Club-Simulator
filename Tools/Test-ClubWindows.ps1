# Prepare a Windows test project without running Unity or touching the live profile.
param([Parameter(Mandatory)][string]$Editor, [switch]$Prepare)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
function Read-ClubHead([string]$path) {
    $lines=git -C $root show ("HEAD:"+$path)
    if ($LASTEXITCODE) { throw "Cannot read $path" }
    return ($lines -join [Environment]::NewLine)
}
$version=Read-ClubHead 'ProjectSettings/ProjectVersion.txt'
if ($version -notmatch '(?m)^m_EditorVersion: ([^\s]+)') { throw 'Missing Unity version' }
$editorDir=Split-Path (Resolve-Path -LiteralPath $Editor).Path
if ((Split-Path (Split-Path $editorDir) -Leaf) -ne $Matches[1] -or
    (Split-Path $Editor -Leaf) -ne 'Unity.exe') { throw 'Check the versioned Unity Editor path' }
$modules=Join-Path $editorDir 'Data/PlaybackEngines/WindowsStandaloneSupport/Variations/win64_player_nondevelopment_mono'
foreach ($file in 'UnityPlayer.dll','WindowsPlayer.exe') {
    if (!(Test-Path -LiteralPath (Join-Path $modules $file) -PathType Leaf)) { throw "Missing x64 Mono $file" }
}
$scene=Read-ClubHead 'ProjectSettings/EditorBuildSettings.asset'
if ($scene -notmatch 'enabled: 1\s+path: Assets/Scenes/Club\.unity\s+guid: ([a-f0-9]+)') { throw 'Check Club scene' }
$guid=$Matches[1]
if (!(Read-ClubHead 'Assets/Scenes/Club.unity.meta').Contains("guid: $guid")) { throw 'Scene mismatch' }
$settings='ProjectSettings/ProjectSettings.asset'
$original=Read-ClubHead $settings
$live='  productName: Sim Racing Club Simulator'
$test='  productName: Sim Racing Club Simulator Playtest'
if (($original -split '\r?\n') -cnotcontains $live -or $original -notmatch 'activeInputHandler: [02]') { throw 'Check product and legacy controls' }
$axes=Read-ClubHead 'ProjectSettings/InputManager.asset'
foreach ($axis in 'Horizontal','Vertical','Mouse X','Mouse Y') {
    if (!$axes.Contains("m_Name: $axis")) { throw "Missing $axis" }
}
$sha=git -C $root rev-parse --verify HEAD
if ($LASTEXITCODE) { throw 'Missing HEAD' }
"Checked $sha for Windows x64 Mono"
if (!$Prepare) { return }
$dest=Join-Path $root ('Builds/QA-'+[guid]::NewGuid().ToString('N'))
$project=Join-Path $dest 'Project'
$zip=Join-Path $dest 'source.zip'
New-Item -ItemType Directory -Path $dest | Out-Null
git -C $root archive --format=zip -o $zip $sha Assets Packages ProjectSettings
if ($LASTEXITCODE) { throw 'Export failed' }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::ExtractToDirectory($zip,$project)
$p=Join-Path $project $settings
$yaml=[IO.File]::ReadAllText($p)
if (($yaml -split '\r?\n') -cnotcontains $live) { throw 'Unexpected product' }
[IO.File]::WriteAllText($p,$yaml.Replace($live,$test),[Text.UTF8Encoding]::new($false))
if (([IO.File]::ReadAllText($p) -split '\r?\n') -cnotcontains $test -or
    !(Test-Path (Join-Path $project 'Assets/Scenes/Club.unity'))) { throw 'Invalid staging project' }
"Open only this Playtest project for the test build: $project"
