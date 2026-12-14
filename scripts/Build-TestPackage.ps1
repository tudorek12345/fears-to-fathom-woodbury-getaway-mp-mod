[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)] [string]$LoaderRoot,
    [string]$SpacewarDirectory = (Join-Path $PSScriptRoot '../build/spacewar-package/Spacewar'),
    [string]$TestedPluginPath,
    [string[]]$SceneSmokeReports = @(),
    [string[]]$DevelopmentReports = @(),
    [string]$SevenZip = 'C:\Program Files\7-Zip\7z.exe'
)
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$loader = (Resolve-Path -LiteralPath $LoaderRoot).Path
if (-not (Test-Path -LiteralPath $SevenZip)) { $SevenZip = (Get-Command 7z -ErrorAction Stop).Source }
foreach ($required in @('winhttp.dll','doorstop_config.ini','BepInEx/core/BepInEx.dll','BepInEx/core/0Harmony.dll','BepInEx/core/Mono.Cecil.dll')) {
    if (-not (Test-Path -LiteralPath (Join-Path $loader $required))) { throw "Missing loader file: $required" }
}
if ($TestedPluginPath) {
    # A Git commit changes Source Link metadata on rebuild. Keep the exact DLL
    # tested by Unity, still requiring a full matching sweep and all checks below.
    if (!$SceneSmokeReports.Count) { throw 'A tested DLL requires a full scene report.' }
    $dllPath = (Resolve-Path -LiteralPath $TestedPluginPath).Path
} else {
    & (Join-Path $PSScriptRoot 'Build.ps1')
    $dllPath = Join-Path $repoRoot 'src/WoodburySpectatorSync/bin/Release/net472/WoodburySpectatorSync.dll'
}
& (Join-Path $PSScriptRoot 'Test-SyncRegression.ps1')
$dllHash = (Get-FileHash -LiteralPath $dllPath -Algorithm SHA256).Hash.ToLowerInvariant()
$runtimeValidation = @()
$developmentValidation = @()
foreach ($reportPath in $DevelopmentReports) {
    $report = Get-Content -LiteralPath $reportPath -Raw | ConvertFrom-Json
    if (-not $report.Passed -or $report.PluginSha256 -ne $dllHash) { throw "Development evidence does not match this DLL: $reportPath" }
    $developmentValidation += [ordered]@{
        transport = if ($report.SpacewarFixture) { 'Spacewar local test peer (no Steam network)' } elseif ($report.UdpEnabled) { 'LAN TCP+UDP' } else { 'LAN TCP only' }
        graphicsChecked = [bool]$report.Graphics.Required
        route = if ($report.OuijaOnly) { 'Basement Ouija, guest movement, YES, both rounds, scare and exit' } elseif ($report.CarryOnly) { 'Office cup, lid, consumption and vending clone' } elseif ($report.VehiclesOnly) { 'Vehicle frames, attachment and renderer parity' } elseif ($report.CheckpointsOnly) { '12 native checkpoint resumes' } elseif ($report.FocusedGraphics) { 'F5/freecam/checkpoint graphics' } else { 'Passenger/death/credits development route' }
        reportSha256 = (Get-FileHash -LiteralPath $reportPath -Algorithm SHA256).Hash.ToLowerInvariant()
        fullStory = $false
    }
}
foreach ($reportPath in $SceneSmokeReports) {
    $report = Get-Content -LiteralPath $reportPath -Raw | ConvertFrom-Json
    if (-not $report.Passed -or $report.PluginSha256 -ne $dllHash -or
        @($report.BuildSceneCoverage).Count -ne 10 -or @($report.BuildSceneCoverage | Where-Object { -not $_.Covered }).Count -gt 0) {
        throw "Scene smoke evidence does not cover all ten build scenes with this DLL: $reportPath"
    }
    $runtimeValidation += [ordered]@{
        transport = if ($report.UdpEnabled) { 'LAN TCP+UDP' } else { 'LAN TCP only' }
        buildScenes = 10; gameplayScenes = 6; fullStory = $false
        nativeMenuAndAnimations = [bool]$report.ProbeMenuAndAnimations
        nativeStoryParity = [bool]$report.ProbeStoryParity
        characterAppearance = [bool]$report.ProbeCharacterAppearance
        reportSha256 = (Get-FileHash -LiteralPath $reportPath -Algorithm SHA256).Hash.ToLowerInvariant()
        environmentErrors = @($report.EnvironmentErrors)
    }
}
[void][Reflection.Assembly]::LoadFrom((Join-Path $loader 'BepInEx/core/Mono.Cecil.dll'))
$assembly = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($dllPath)
try {
    $plugin = $assembly.MainModule.Types | Where-Object FullName -eq 'WoodburySpectatorSync.Plugin'
    $attribute = $plugin.CustomAttributes | Where-Object { $_.AttributeType.Name -eq 'BepInPlugin' }
    $version = [string]$attribute.ConstructorArguments[2].Value
    $wire = $assembly.MainModule.Types | Where-Object FullName -eq 'WoodburySpectatorSync.Net.Protocol'
    $protocol = [int]($wire.Fields | Where-Object Name -eq 'Version').Constant
    $wirePlugin = [string]($wire.Fields | Where-Object Name -eq 'PluginVersion').Constant
} finally { $assembly.Dispose() }
$source = Get-Content -LiteralPath (Join-Path $repoRoot 'src/WoodburySpectatorSync/Plugin.cs') -Raw
if ($source -notmatch '\[BepInPlugin\([^\r\n]*"([0-9]+\.[0-9]+\.[0-9]+)"\)' -or
    $version -ne $Matches[1] -or $version -ne $wirePlugin) { throw 'Built DLL version does not match source/protocol metadata.' }

$work = Join-Path $repoRoot ('build/package-' + [guid]::NewGuid().ToString('N'))
$stage = Join-Path $work 'overlay'
New-Item -ItemType Directory -Path (Join-Path $stage 'BepInEx/plugins'),(Join-Path $stage 'BepInEx/config') -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $loader 'BepInEx/core') -Destination (Join-Path $stage 'BepInEx/core') -Recurse
foreach ($name in @('winhttp.dll','doorstop_config.ini','.doorstop_version')) {
    $path = Join-Path $loader $name
    if (Test-Path -LiteralPath $path) { Copy-Item -LiteralPath $path -Destination (Join-Path $stage $name) }
}
Copy-Item -LiteralPath $dllPath -Destination (Join-Path $stage 'BepInEx/plugins/WoodburySpectatorSync.dll')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Collect-CoopDiagnostics.ps1') -Destination (Join-Path $stage 'Collect-CoopDiagnostics.ps1')
Copy-Item -LiteralPath (Join-Path $repoRoot 'docs/DEVELOPER-TOOLS.md') -Destination (Join-Path $stage 'DEVELOPER-TOOLS.md')
# Never distribute a regression helper or its marker library from a scratch run.
$fixture = Join-Path $repoRoot 'tests/FakeSpacewar/bin/Release/net472/Woodbury.Spacewar.exe'
$helperHash = (Get-FileHash -LiteralPath (Join-Path $SpacewarDirectory 'Woodbury.Spacewar.exe')).Hash.ToLowerInvariant()
if ($helperHash -eq (Get-FileHash -LiteralPath $fixture).Hash -or (Get-Item (Join-Path $SpacewarDirectory 'steam_api64.dll')).Length -lt 1024) {
    throw 'Test-only Spacewar fixture detected in the package input.'
}
$spacewarTarget = Join-Path $stage 'BepInEx/plugins/Spacewar'
New-Item -ItemType Directory -Path $spacewarTarget -Force | Out-Null
foreach ($name in @('Woodbury.Spacewar.exe','steam_api64.dll','steam_appid.txt')) {
    $path = Join-Path $SpacewarDirectory $name
    if (-not (Test-Path -LiteralPath $path)) { throw "Build tools/SpacewarHelper first. Missing: $path" }
    Copy-Item -LiteralPath $path -Destination (Join-Path $spacewarTarget $name)
}
$avatars = Join-Path $repoRoot 'output/avatars/woodbury_avatars.bundle'
if (Test-Path -LiteralPath $avatars) {
    $avatarDir = Join-Path $stage 'BepInEx/plugins/WoodburySpectatorSync/avatars'
    New-Item -ItemType Directory -Path $avatarDir -Force | Out-Null
    Copy-Item -LiteralPath $avatars -Destination $avatarDir
}
@'
[General]
Mode = CoopHost
[Host]
HostBindIP = 0.0.0.0
HostPort = 27055
[Spectator]
SpectatorHostIP = 127.0.0.1
[Network]
UdpEnabled = true
UdpPort = 27056
[Coop]
Transport = Lan
AutoStartHost = false
AutoConnectClient = false
HostWaitForClient = true
ForceCabinStartSequence = false
RemotePlayerAvatarSource = Auto
[UI]
CoopMenuEnabled = true
OverlayEnabled = true
[Debug]
VerboseLogging = false
SceneDiscoveryDump = false
[Steamworks]
AppIdMode = Disabled
'@ | Set-Content -LiteralPath (Join-Path $stage 'BepInEx/config/com.woodbury.spectatorsync.cfg') -Encoding UTF8
@"
Woodbury Co-op $version - development test build / protocol $protocol

1. Each player needs their own valid game installation.
2. Extract the CONTENTS of this archive into the game root. winhttp.dll and
   doorstop_config.ini must sit next to Fears to Fathom - Woodbury Getaway.exe.
3. Launch the game and click Multiplayer on its main menu (or press F11).
4. For LAN / IP, one player clicks Host game; the friend enters the host PC's IP
   and matching TCP port, then clicks Join game (default TCP 27055 + UDP 27056).
   For Spacewar, select it on both PCs with Steam running. The host clicks Host game,
   then Copy lobby ID; the friend enters that ID and clicks Join game.
   Each PC needs a different Steam account for Spacewar.
   The host can use Start story, or Back to select a native episode/checkpoint.
5. Both players should use this same package. F8 shows diagnostics; F10 dumps state.
6. Multiplayer > Character offers a rotating 3D preview and face, hair, clothing,
   color and accessory choices. Apply look saves and shares; Discard or Back cancels
   unapplied edits. Customization uses the default Auto avatar source. Explicit
   GameModel/AssetBundle/Capsule overrides keep their own appearance.

BepInEx is included. No separate SDK, source build, or game files are included.
This package disables the forced Cabin test start and Steamworks test-app override.
Spacewar uses an isolated App ID 480 helper with Steam P2P/relay. Two-account
Internet gameplay validation is pending; LAN paired testing uses Transport=Lan.
Back up an existing custom mod config before replacing it with this test config.

Validation: Release build and pose/protocol/presentation/Steam-stream/snapshot/log checks passed.
BUILD_INFO.json records any complete all-scene smoke reports verified against this DLL.
A complete two-player story run of this build is still pending.
If a join fails, keep the error shown in Multiplayer and run Collect-CoopDiagnostics.ps1
from this game folder after reproducing it. It creates a local ZIP of recent logs and
installed DLL/helper hashes; nothing is uploaded. Collect it on both PCs.
F5 opens developer tools: freecam, host checkpoint Save/Resume, scene dumps and
armed native catch/credits tests. F12 toggles ride-along; Shift+F12 changes side.
Resume names a supported native checkpoint; exact moments and puzzle moves are
not restored. See DEVELOPER-TOOLS.md for controls and checkpoint behavior.
Known gaps: complete story paths, gameplay reconnect and all-scene visual calibration.
"@ | Set-Content -LiteralPath (Join-Path $stage 'README_INSTALL.txt') -Encoding UTF8

$commit = (git -C $repoRoot rev-parse HEAD).Trim()
$dirty = -not [string]::IsNullOrWhiteSpace((git -C $repoRoot status --porcelain -- src scripts tests tools/SpacewarHelper | Out-String))
$manifest = [ordered]@{
    plugin = $version; protocol = $protocol; builtAtUtc = [DateTime]::UtcNow.ToString('o')
    sourceCommit = $commit; sourceHasLocalChanges = $dirty
    packagingInput = if ($TestedPluginPath) { 'Verified scene-tested DLL' } else { 'Fresh release build' }
    pluginSha256 = $dllHash
    helperSha256 = $helperHash
    validation = 'Release build and pose/protocol/presentation/Steam-stream/snapshot/log regression checks passed; full gameplay pass pending.'
    runtimeValidation = $runtimeValidation
    developmentValidation = $developmentValidation
}
if ($runtimeValidation.Count -gt 0) {
    $manifest.validation = 'Paired LAN checks covered all ten build scenes (Disclaimer at boot only). A full story run and two-account Spacewar play remain unverified.'
}
$manifest | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $stage 'BUILD_INFO.json') -Encoding UTF8
$checksums = Get-ChildItem -LiteralPath $stage -Recurse -File | Sort-Object FullName | ForEach-Object {
    (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash + '  ' + $_.FullName.Substring($stage.Length + 1)
}
$checksums | Set-Content -LiteralPath (Join-Path $stage 'CHECKSUMS_SHA256.txt') -Encoding UTF8
$archive = Join-Path $work 'woodbury-coop-latest.7z'
Push-Location -LiteralPath $stage
try {
    & $SevenZip a -t7z $archive '*' | Out-Null
    if ($LASTEXITCODE -ne 0) { throw '7-Zip packaging failed.' }
    & $SevenZip t $archive | Out-Null
    if ($LASTEXITCODE -ne 0) { throw '7-Zip integrity check failed.' }
} finally { Pop-Location }
$manifest['archiveSha256'] = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()
$manifest['sizeBytes'] = (Get-Item -LiteralPath $archive).Length
$downloads = Join-Path $repoRoot 'site/downloads'
Copy-Item -LiteralPath $archive -Destination (Join-Path $downloads 'woodbury-coop-latest.7z') -Force
$manifest | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $downloads 'build-info.json') -Encoding UTF8
Write-Host "Packaged $version / protocol $protocol with loader files at archive root."
