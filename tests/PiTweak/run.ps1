#requires -Version 7.0
param([Parameter(Mandatory)][string]$Save, [switch]$Standalone, [switch]$Defaults, [switch]$Workshop, [switch]$Coexist,
    [switch]$Paintings, [switch]$Pressure)

$ErrorActionPreference = 'Stop'
function Test-GameRunning {
    return [bool](Get-Process OniMoono,OxygenNotIncluded -ErrorAction Ignore)
}

if (Test-GameRunning) { throw 'Exit the game first.' }
if ($Pressure -and ($Standalone -or $Defaults -or $Workshop -or $Coexist -or $Paintings)) { throw 'Use -Pressure alone.' }
if ($Paintings -and ($Standalone -or $Defaults -or $Workshop -or $Coexist)) { throw 'Use -Paintings alone with the current mod set.' }
$steam = (Get-Process steam | Select-Object -First 1).Path
$root = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Klei/OxygenNotIncluded'
$mod = Join-Path $root 'mods/Local/pi-tweak'
$probe = Join-Path $mod 'PiProbe.dll'
$marker = Join-Path $mod 'PiProbe.run'
if ((Test-Path $probe) -or (Test-Path $marker)) { throw 'Check the previous probe installation.' }
if (!(Test-Path "$mod/OvoniPiTweak.dll")) { throw 'Install and enable the local mod first.' }
dotnet build "$PSScriptRoot/PiProbe.csproj" -c Release --nologo
if ($LASTEXITCODE) { throw 'Probe build failed.' }

$run = (New-Item -ItemType Directory -Path (Join-Path $env:TEMP "ovoni-pi-$([guid]::NewGuid())")).FullName
Write-Host "Test directory $run"
Copy-Item -LiteralPath $Save -Destination "$run/input.sav"
$config = Join-Path $root 'mods/config/OvoniPiTweak/config.json'
if (Test-Path "$config.tmp") { throw 'Check the previous temporary PiTweak settings.' }
if (Test-Path $config) { Copy-Item -LiteralPath $config -Destination $run }
Copy-Item -LiteralPath "$root/mods/mods.json","$root/kplayerprefs.yaml" -Destination $run
function Set-PiProbeOptions {
    # Limit the temporary mod set to the requested test combination.
    $list = Get-Content "$run/mods.json" -Raw | ConvertFrom-Json
    $list.mods = @($list.mods | Where-Object staticID -ne 'OvoniPiTweak')
    $compatibility = @{
        '3460554894' = 'VignetteBegone.dll'
        '3406758275' = 'ResizeDupUiMerged.dll'
        '3670726296' = 'ControlledBuildings.dll'
        '1872105871' = 'DrywallHidesPipes.dll'
    }
    if ($Coexist) { New-Item "$run/coexist" -ItemType File | Out-Null }
    foreach ($item in $list.mods) {
        $item.enabledForDlc = @()
        if ($Pressure) {
            if ($item.label.id -in 'dimensional-vault', '3557584850') { $item.enabledForDlc = @('EXPANSION1_ID') }
            continue
        }
        if ($Coexist -and $compatibility.ContainsKey($item.label.id)) {
            if ($item.status -ne 1) { throw "Missing $($item.label.id)" }
            $item.enabledForDlc = @('EXPANSION1_ID')
        }
        if ($Workshop -and $item.label.id -eq '3280056840') {
            $item.enabledForDlc = @('EXPANSION1_ID')
            New-Item "$run/workshop" -ItemType File | Out-Null
        }
        if (!$Standalone -and $item.staticID -eq 'OvoniBetterWires' -and $item.label.distribution_platform -eq 0) {
            $item.enabledForDlc = @('EXPANSION1_ID')
        }
    }
    if ($Workshop -and !(Test-Path "$run/workshop")) { throw 'Workshop item 3280056840 is not installed.' }
    $list.mods += @{
        label = @{ distribution_platform = 0; id = 'pi-tweak'; title = 'Ovoni 殖民地调校台 (PiTweak)'; version = 1 }
        enabledForDlc = @('EXPANSION1_ID'); status = 1; staticID = 'OvoniPiTweak'; enabled = $false; crash_count = 0
    }
    $list | ConvertTo-Json -Depth 25 | Set-Content "$root/mods/mods.json" -Encoding utf8NoBOM
    $settings = @{}
    if ($Pressure) {
        New-Item "$run/pressure" -ItemType File | Out-Null
        $settings = @{
            BigPipes = $true; GasPacket = 50; LiquidPacket = 100
            AutoAdvancedRefinery = $true; AutoArcFurnace = $true; AutoPlasmaFurnace = $true
            AutoMixingUnit = $true; AutoAdvancedKiln = $true; AutoCementMixer = $true
        }
    }
    elseif (!$Defaults) {
        foreach ($match in (Select-String -Path "$PSScriptRoot/../../src/Mods/pi-tweak/PiOptions.cs" -Pattern 'public bool (\w+) ')) {
            $settings[$match.Matches[0].Groups[1].Value] = $true
        }
        foreach ($name in 'LiquidFrames','GasFrames','WireFrames','RefinedFrames','TubeLayers','TubeTurns',
            'TubeEntranceOverlap','MouldingOverlap',
            'SmallJuicer','PlateCover','DrywallCover','MiniPod','LargeDrainer','DreckoScales','AutoGene','AutoWarp',
            'LoaderGate','LoaderFlush','WideSensors','LongTimers','MoreCritters','DigWalls','DigNeutronium','DigFallen') {
            $settings[$name] = $true
        }
        foreach ($name in 'NaturalTile','NaturalWall','WildPlant','TallMenu','SplitPanel','TallVitals','TallFood','TallSchedule','TallJobs',
            'CleanFloor','NoInner','NoOuter','SortTrim') { $settings[$name] = $true }
        $settings.Sun = 125
        $settings.Move = 100
        $settings.Work = 100
        $settings.Output = 100
        $settings.Stats = 100
        $settings.WireWatts = 43210
        $settings.WireBridgeWatts = 12345
        $settings.LiquidPacket = 137
        $settings.GasPacket = 23
        $settings.Unlimited = [bool]$Standalone
    }
    if ((Split-Path $Save -Leaf) -eq 'printed.sav') { New-Item "$run/reload" -ItemType File | Out-Null }
    if ($Defaults) { New-Item "$run/defaults" -ItemType File | Out-Null }
    if ($Standalone) { New-Item "$run/standalone" -ItemType File | Out-Null }
    New-Item (Split-Path $config) -ItemType Directory -Force | Out-Null
    $settings | ConvertTo-Json | Set-Content $config -Encoding utf8NoBOM
}
try {
    if ($Paintings) {
        # Preserve the save's modded buildings, artwork and current cover settings.
        New-Item "$run/paintings" -ItemType File | Out-Null
    }
    else { Set-PiProbeOptions }
    Copy-Item "$PSScriptRoot/bin/Release/net48/PiProbe.dll" $probe
    Set-Content -LiteralPath $marker -Value $run -Encoding utf8NoBOM
    Start-Process -FilePath $steam -ArgumentList '-applaunch 457140' -WindowStyle Hidden
    $deadline = (Get-Date).AddMinutes(5)
    do {
        Start-Sleep -Seconds 2
        if ((Get-Date) -gt $deadline) { throw "Test timed out. Check Player.log and $run." }
    } while ((Test-GameRunning) -or !(Test-Path "$run/result.log"))
    Get-Content "$run/result.log"
    Copy-Item "$env:USERPROFILE/AppData/LocalLow/Klei/Oxygen Not Included/Player.log" $run
    $required = @('OvoniPiTweak.dll', 'PiProbe.dll')
    if ($Pressure) { $required += 'OvoniDimensionalVault.dll', 'RonivansLegacy_ChemicalProcessing.dll' }
    elseif (!$Standalone -and !$Paintings) { $required += 'OvoniBetterWires.dll' }
    if ($Coexist) { $required += $compatibility.Values }
    foreach ($dll in $required) {
        if (!(Select-String -Path "$run/Player.log" -SimpleMatch "Loading MOD dll: $dll" -Quiet)) {
            throw "Missing DLL in Player.log: $dll"
        }
    }
    if ($Workshop -and !(Select-String -Path "$run/Player.log" -Pattern 'Loading MOD dll: SelectLastCarePackage.dll' -Quiet)) {
        throw 'Workshop printing mod was not loaded.'
    }
    $errors = Select-String -Path "$run/Player.log" -Pattern '\[ERROR\]|Exception:' |
        Where-Object { $_.Line -notmatch '^\[engine\] update check: no answer \(HttpRequestException: .*403 \(rate limit exceeded\)\.\)$' }
    if ($errors) {
        $errors | Write-Host
        throw "Game logged errors. Check $run/Player.log"
    }
    if ((Get-Content "$run/result.log" -Tail 1) -ne 'PASS') { throw 'Game test failed.' }
    if ((Get-FileHash -LiteralPath $Save).Hash -ne (Get-FileHash "$run/input.sav").Hash) {
        throw 'Save file hash mismatch.'
    }
}
finally {
    if (Test-Path $marker) { Remove-Item -LiteralPath $marker }
    if (Test-GameRunning) {
        Write-Warning "Game still running. After exit remove $probe and restore backups from $run."
    }
    else {
        if (Test-Path $probe) { Remove-Item -LiteralPath $probe }
        if (Test-Path "$run/config.json") { Copy-Item "$run/config.json" $config }
        elseif (Test-Path $config) { Remove-Item -LiteralPath $config }
        Copy-Item "$run/mods.json" "$root/mods"
        Copy-Item "$run/kplayerprefs.yaml" $root
    }
}
