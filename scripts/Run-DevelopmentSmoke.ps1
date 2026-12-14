[CmdletBinding()]
param([Parameter(Mandatory)][string]$GameDir,
    [int]$TimeoutSeconds = 720, [switch]$CaptureGraphics, [bool]$UdpEnabled = $true, [switch]$NoBuild, [switch]$FocusedGraphics, [switch]$CheckpointsOnly, [switch]$VehiclesOnly,
    [switch]$OuijaOnly, [switch]$CarryOnly, [switch]$SpacewarFixture)
$ErrorActionPreference = 'Stop'
if (@($OuijaOnly, $CarryOnly, $FocusedGraphics, $CheckpointsOnly, $VehiclesOnly | Where-Object { $_ }).Count -gt 1) { throw 'Select only one development route.' }
if (Get-Process | Where-Object ProcessName -eq 'Fears to Fathom - Woodbury Getaway') { throw 'Close the game before running this paired test.' }
if ($SpacewarFixture) { $UdpEnabled = $false }
$repo = Split-Path -Parent $PSScriptRoot
$run = Join-Path $repo ('build/development-smoke/' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
New-Item -ItemType Directory -Force $run | Out-Null
$prefs = 'HKCU:\Software\Rayll Studios\Fears to Fathom - Woodbury Getaway'
$nativeKey = 'HKCU\Software\Rayll Studios\Fears to Fathom - Woodbury Getaway'
$hadPrefs = Test-Path $prefs
$names = if ($hadPrefs) { @((Get-Item $prefs).GetValueNames()) } else { @() }
if ($hadPrefs) { & reg.exe export $nativeKey (Join-Path $run 'playerprefs-before.reg') /y | Out-Null; if ($LASTEXITCODE -ne 0) { throw 'Cannot back up PlayerPrefs' } }
$prior = @{}; $launch = $null; $failure = ''; $complete = $false
try {
    foreach ($name in @('WSS_DEV_OUIJA','WSS_DEV_CARRY')) { $prior[$name] = [Environment]::GetEnvironmentVariable($name,'Process') }
    $env:WSS_DEV_OUIJA = if ($OuijaOnly) { '1' } else { '' }
    $env:WSS_DEV_CARRY = if ($CarryOnly) { '1' } else { '' }
    foreach ($name in @('WSS_DEV_PROBE','WSS_DEV_FOCUS','WSS_DEV_CHECKPOINTS','WSS_DEV_VEHICLES','WSS_CHECKPOINT_PATH','WSS_ANIMATION_PROBE','WSS_CAPTURE_MENU','WSS_CAPTURE_AVATARS')) { $prior[$name] = [Environment]::GetEnvironmentVariable($name,'Process') }
    $env:WSS_DEV_VEHICLES = if ($VehiclesOnly) { '1' } else { '' }
    $env:WSS_DEV_CHECKPOINTS = if ($CheckpointsOnly) { '1' } else { '' }
    $env:WSS_DEV_FOCUS = if ($FocusedGraphics) { '1' } else { '' };
    $env:WSS_DEV_PROBE = '1'; $env:WSS_ANIMATION_PROBE = '1'; $env:WSS_CHECKPOINT_PATH = Join-Path $run 'test-checkpoint.dat'
    if ($CaptureGraphics) { $env:WSS_CAPTURE_MENU = Join-Path $run 'images'; $env:WSS_CAPTURE_AVATARS = if ($VehiclesOnly) { '' } else { $env:WSS_CAPTURE_MENU } }
    & "$PSScriptRoot/Deploy-Coop.ps1" -GameDir $GameDir -Build:(-not $NoBuild) | Out-Null
    $hash = (Get-FileHash "$GameDir/BepInEx/plugins/WoodburySpectatorSync.dll").Hash
    # Validate native checkpoint startup in rendered game windows, including
    # its frame-dependent UI setup, rather than checking only scene handshakes.
    $launch = & "$PSScriptRoot/Launch-CoopPair.ps1" -GameDir $GameDir -HostConfig "$run/host.cfg" -ClientConfig "$run/client.cfg" -SpacewarFixture:$SpacewarFixture -HostPort 27165 -UdpPort 27166 -UdpEnabled $UdpEnabled -StartupDelaySeconds 3 -AutoStartHost -AutoConnectClient -EnableSessionLog -Headless:(-not ($CaptureGraphics -or $CheckpointsOnly -or $VehiclesOnly)) -GraphicsBatch:($CaptureGraphics -and -not $FocusedGraphics -and -not $CheckpointsOnly -and -not $VehiclesOnly) -WindowWidth 1280 -WindowHeight 720
    $launch | ConvertTo-Json -Depth 4 | Set-Content "$run/launch.json"
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        foreach ($processId in @($launch.HostPid,$launch.ClientPid)) { if (-not (Get-Process -Id $processId -ErrorAction SilentlyContinue)) { throw "Test process exited: $processId" } }
        if ((Test-Path $launch.HostSessionLog) -and (Select-String -LiteralPath $launch.HostSessionLog -Pattern 'DevelopmentProbe (PASS|FAIL) complete' -Quiet)) { $complete = $true; break }
        Start-Sleep -Seconds 3
    }
    if (-not $complete) { $failure = 'Development route timed out.' }
} catch { $failure = $_.Exception.Message }
finally {
    foreach ($name in $prior.Keys) { [Environment]::SetEnvironmentVariable($name,$prior[$name],'Process') }
    if ($launch) {
        # Unity can still hold logs, PlayerPrefs and the helper for several seconds after Stop-Process.
        $children = foreach ($processId in @($launch.HostPid,$launch.ClientPid)) {
            $process = Get-Process -Id $processId -ErrorAction SilentlyContinue
            if ($process -and $process.Path -eq $launch.ExePath) {
                Stop-Process -InputObject $process -Force -PassThru
            }
        }
        foreach ($child in $children) {
            if (-not $child.WaitForExit(15000)) { $failure = "Game process $($child.Id) did not finish shutting down." }
        }
        foreach ($file in @($launch.HostSessionLog,$launch.ClientSessionLog,$launch.HostUnityLog,$launch.ClientUnityLog)) { if ($file -and (Test-Path $file)) { Copy-Item $file $run } }
    }
    if (Test-Path $prefs) { foreach ($name in (Get-Item $prefs).GetValueNames()) { if ($names -notcontains $name) { Remove-ItemProperty -LiteralPath $prefs -Name $name } } }
    if ($hadPrefs) { & reg.exe import "$run/playerprefs-before.reg" | Out-Null; if ($LASTEXITCODE -ne 0) { $failure += ' PlayerPrefs restore failed.' } }
}
if (-not $launch) { throw "Launch failed: $failure" }
$logs = @($launch.HostSessionLog,$launch.ClientSessionLog | ForEach-Object { Join-Path $run (Split-Path $_ -Leaf) })
$events = @($logs | ForEach-Object { Get-Content $_ } | Where-Object { $_ -match 'DevelopmentProbe|Checkpoint resume|Co-op death diag|EndingParity|VehicleProbe|NpcRendererParity' })
$errors = & "$PSScriptRoot/Classify-UnityLogErrors.ps1" -LogPaths @($launch.HostUnityLog,$launch.ClientUnityLog | ForEach-Object { Join-Path $run (Split-Path $_ -Leaf) })
$hostPanels = @($events | Where-Object { $_ -match 'EndingParity role=host panels=([01]+)' -and $Matches[1] -match '1' } | ForEach-Object { ($_ -split 'panels=')[1] } | Select-Object -Unique)
$clientPanels = @($events | Where-Object { $_ -match 'EndingParity role=client panels=([01]+)' -and $Matches[1] -match '1' } | ForEach-Object { ($_ -split 'panels=')[1] } | Select-Object -Unique)
$missingPanels = @($hostPanels | Where-Object { $clientPanels -notcontains $_ })
$missingVariants = @(1,2,3 | Where-Object { -not ($events -match "native-death-start.*variant=$_ ") })
$missingCheckpoints = @()
if ($CheckpointsOnly) {
    # These exact lines are emitted by the game's native StartGame branch, not
    # by the mirrored CurrentSequence field. Require them separately on both PCs.
    $nativeDarkEntries = @('StartOnBed','StartWhenHikerKnocks','StartHostAtDoor','StartHostInBasement')
    foreach ($unityLog in @($launch.HostUnityLog,$launch.ClientUnityLog)) {
        $nativeLines = Get-Content -LiteralPath (Join-Path $run (Split-Path $unityLog -Leaf))
        foreach ($entry in $nativeDarkEntries) {
            if (-not ($nativeLines -cmatch ('^' + $entry + '$'))) { $missingCheckpoints += "native/$entry/$(Split-Path $unityLog -Leaf)" }
        }
    }
    foreach ($scene in @('OfficeLayout','ParkingLotScene','RoadTripLoop','Pizzeria','CabinScene','CabinSceneDark')) {
        $sequences = if ($scene -eq 'CabinScene') { @(0,6,10,15) } elseif ($scene -eq 'CabinSceneDark') { @(0,2,3,5) } else { @(0) }
        foreach ($sequence in $sequences) {
            $peerPattern = if ($scene -like 'CabinScene*') { "PASS client-live scene=$scene gen=\d+ entrySequence=$sequence fromMenu=1$" } else { "PASS client-live scene=$scene gen=\d+ " }
            if (-not ($events -match "PASS checkpoint loaded scene=$scene sequence=$sequence$") -or
                -not ($events -match "PASS native checkpoint setup scene=$scene sequence=$sequence$") -or
                -not ($events -match "PASS client-native-checkpoint scene=$scene sequence=$sequence$") -or
                -not ($events -match $peerPattern)) { $missingCheckpoints += "$scene/$sequence" }
        }
    }
}
$endingPass = ($VehiclesOnly -and @($events -match 'VehicleProbe performance').Count -ge 6) -or $FocusedGraphics -or ($CheckpointsOnly -and $missingCheckpoints.Count -eq 0) -or (-not $CheckpointsOnly -and $hostPanels.Count -gt 0 -and $missingVariants.Count -eq 0 -and $missingPanels.Count -eq 0)
$graphics = [ordered]@{ Required=[bool]($CaptureGraphics -and $FocusedGraphics); Passed=$true; VisibleSamples=0 }
if ($graphics.Required) {
    $imagePath = Join-Path $run 'images/developer-menu.png'
    $graphics.Passed = $false
    if (Test-Path -LiteralPath $imagePath) {
        Add-Type -AssemblyName System.Drawing
        $bitmap = [System.Drawing.Bitmap]::new($imagePath)
        try {
            for ($y=0; $y -lt $bitmap.Height; $y+=8) { for ($x=0; $x -lt $bitmap.Width; $x+=8) {
                $pixel = $bitmap.GetPixel($x,$y)
                if ([int]$pixel.R + [int]$pixel.G + [int]$pixel.B -gt 160) { $graphics.VisibleSamples++ }
            } }
            $graphics.Passed = $graphics.VisibleSamples -ge 50
        } finally { $bitmap.Dispose() }
    }
}
$rendererErrors = @($launch.HostUnityLog,$launch.ClientUnityLog | ForEach-Object { Join-Path $run (Split-Path $_ -Leaf) } | ForEach-Object { Select-String -LiteralPath $_ -Pattern 'NpcRendererParity FAIL' | ForEach-Object Line })
if ($VehiclesOnly -and $CaptureGraphics) {
    Add-Type -AssemblyName System.Drawing
    $graphics.Required = $true
    foreach ($sceneName in @('RoadTripLoop','Pizzeria','CabinScene')) { foreach ($roleName in @('host','client')) { foreach ($viewName in @('native','BackLeft','BackRight','dialogue')) {
        $imagePath = Join-Path $run ("images/$sceneName-$roleName-$viewName.png")
        if (-not (Test-Path $imagePath)) { $graphics.Passed=$false; continue }
        $bitmap = [System.Drawing.Bitmap]::new($imagePath)
        try {
            $visible=0
            for ($y=100; $y -lt $bitmap.Height-130; $y+=8) { for ($x=480; $x -lt $bitmap.Width-40; $x+=8) {
                $pixel=$bitmap.GetPixel($x,$y); if ([int]$pixel.R+[int]$pixel.G+[int]$pixel.B -gt 80) { $visible++ }
            } }
            if ($visible -lt 50) { $graphics.Passed=$false; $failure += " Black vehicle view: $sceneName/$roleName/$viewName." }
        } finally { $bitmap.Dispose() }
    } } }
}
$missingMarkers = @()
if ($OuijaOnly -and $CaptureGraphics) {
    Add-Type -AssemblyName System.Drawing
    $graphics.Required = $true
    foreach ($role in 'host','client') {
        $imagePath = Join-Path $run "images/ouija-$role.png"
        if (!(Test-Path -LiteralPath $imagePath)) { $graphics.Passed = $false; $failure += " Missing $role board image."; continue }
        $bitmap = [System.Drawing.Bitmap]::new($imagePath)
        try {
            # The planchette can project on screen while the board light is off.
            $visible = 0
            for ($y=180; $y -lt 540; $y+=8) { for ($x=320; $x -lt 960; $x+=8) {
                $pixel = $bitmap.GetPixel($x,$y)
                if ([int]$pixel.R + [int]$pixel.G + [int]$pixel.B -gt 120) { $visible++ }
            } }
            $graphics.VisibleSamples += $visible
            if ($visible -lt 450) { $graphics.Passed = $false; $failure += " Dark $role board ($visible of 3600 samples)." }
        } finally { $bitmap.Dispose() }
    }
}
if ($OuijaOnly -or $CarryOnly) {
    $markers = if ($OuijaOnly) { @('ouija-host-input','ouija-client-follow','ouija-host-yes','ouija-host-round=1','ouija-host-round=2','ouija-host-scare','ouija-client-release','ouija-host-release') }
               else { @('carry-host-dispenser','carry-host-pickup','carry-client-pickup','carry-client-grip','carry-host-consumed','carry-client-consumed','carry-host-can','carry-client-can','carry-client-removed') }
    foreach ($marker in $markers) {
        $side = if ($marker -like '*-host-*') { 0 } else { 1 }
        if (!(Select-String -LiteralPath $logs[$side] -SimpleMatch "DevelopmentProbe PASS $marker" -Quiet)) { $missingMarkers += $marker }
    }
    $endingPass = $missingMarkers.Count -eq 0
}
$passed = $rendererErrors.Count -eq 0 -and $graphics.Passed -and $endingPass -and $complete -and !$failure -and !($events -match 'DevelopmentProbe FAIL') -and $errors.RuntimeErrors.Count -eq 0
$result = [ordered]@{Passed=$passed; Failure=$failure; Graphics=$graphics; HostCreditPanels=$hostPanels; MissingCreditPanels=$missingPanels; MissingDeathVariants=$missingVariants; MissingCheckpoints=$missingCheckpoints; CheckpointsOnly=[bool]$CheckpointsOnly; VehiclesOnly=[bool]$VehiclesOnly; PluginSha256=$hash; UdpEnabled=$UdpEnabled; FocusedGraphics=[bool]$FocusedGraphics; Events=$events; RendererErrors=$rendererErrors; RuntimeErrors=$errors.RuntimeErrors; EnvironmentErrors=$errors.EnvironmentErrors; Archive=$run}
$result.SpacewarFixture = [bool]$SpacewarFixture
$result.OuijaOnly = [bool]$OuijaOnly
$result.CarryOnly = [bool]$CarryOnly
$result.MissingMarkers = $missingMarkers
$result | ConvertTo-Json -Depth 7 | Set-Content "$run/summary.json"
Write-Host "Development smoke passed=$passed archive=$run"
if (-not $passed) { throw 'Development smoke failed; inspect summary.json.' }
