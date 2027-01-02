#requires -Version 7.0
param([Parameter(Mandatory)][string]$Save, [switch]$FavoriteResources, [switch]$Reload, [switch]$InspectInlets, [switch]$InspectRepairs, [switch]$Profile,
    [ValidateRange(1,128)][int]$ArmLimit, [switch]$RocketDocks, [switch]$SolidSupply, [switch]$Transfers, [switch]$Insulation, [switch]$NativeSave)

$ErrorActionPreference = 'Stop'
function Test-GameRunning {
    return [bool](Get-Process OniMoono,OxygenNotIncluded -ErrorAction Ignore)
}

if (Test-GameRunning) { throw 'Exit the game first.' }
$steam = (Get-Process steam | Select-Object -First 1).Path
$root = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Klei/OxygenNotIncluded'
$mod = Join-Path $root 'mods/Local/dimensional-vault'
$probe = Join-Path $mod 'VaultProbe.dll'
$marker = Join-Path $mod 'VaultProbe.run'
if ((Test-Path $probe) -or (Test-Path $marker)) { throw 'Check the previous probe installation.' }
if (!(Test-Path "$mod/OvoniDimensionalVault.dll")) { throw 'Install and enable the local mod first.' }
dotnet build "$PSScriptRoot/VaultProbe.csproj" -c Release --nologo
if ($LASTEXITCODE) { throw 'Probe build failed.' }

$run = (New-Item -ItemType Directory -Path (Join-Path $env:TEMP "ovoni-vault-$([guid]::NewGuid())")).FullName
Write-Host "Test directory $run"
Copy-Item -LiteralPath $Save -Destination "$run/input.sav"
Copy-Item -LiteralPath "$root/mods/mods.json","$root/kplayerprefs.yaml" -Destination $run
$config = Join-Path $root 'mods/config/OvoniDimensionalVault/config.json'
if (Test-Path -LiteralPath $config) { Copy-Item -LiteralPath $config -Destination $run }
try {
    $state = Get-Content "$run/mods.json" -Raw | ConvertFrom-Json
    $favorite = $state.mods | Where-Object staticID -eq 'FavoriteResources'
    if ($FavoriteResources -and !$favorite) { throw 'Install Favorite Resources first.' }
    if ($favorite) {
        $dlc = ($state.mods | Where-Object staticID -eq 'OvoniDimensionalVault').enabledForDlc
        $favorite.enabledForDlc = @($dlc | Where-Object { $FavoriteResources })
    }
    if ($NativeSave) {
        # Exercise vanilla serialization even when a replacement save writer is installed.
        foreach ($writer in $state.mods | Where-Object staticID -eq 'BetterSave') {
            $writer.enabledForDlc = @()
        }
    }
    if ($favorite -or $NativeSave) {
        $state | ConvertTo-Json -Depth 30 | Set-Content "$root/mods/mods.json" -Encoding utf8NoBOM
    }
    if ($Profile) { New-Item -ItemType File "$run/profile" | Out-Null }
    if ($Transfers) { New-Item -ItemType File "$run/transfers" | Out-Null }
    if ($Insulation) { New-Item -ItemType File "$run/insulation" | Out-Null }
    if ($SolidSupply) { New-Item -ItemType File "$run/solid-supply" | Out-Null }
    if ($Profile -and $RocketDocks) { New-Item -ItemType File "$run/rocket-docks" | Out-Null }
    if ($Profile -and $ArmLimit) { Set-Content "$run/arm-limit" $ArmLimit }
    if ($InspectRepairs) { New-Item -ItemType File "$run/repairs" | Out-Null }
    if ($InspectInlets) { New-Item -ItemType File "$run/inlets" | Out-Null }
    if ($Reload) {
        $previous = Get-Content -LiteralPath (Join-Path (Split-Path -Parent $Save) 'result.log')
        if ($previous -contains 'Manual supply checks complete') { New-Item -ItemType File "$run/supply" | Out-Null }
        if ($previous -contains 'Radbolt checks complete') { New-Item -ItemType File "$run/radbolts" | Out-Null }
        if ($previous -contains 'Temperature sensor checks complete') { New-Item -ItemType File "$run/temperature-sensors" | Out-Null }
        if ($previous -contains 'Network checks complete') { New-Item -ItemType File "$run/networks" | Out-Null }
        if ($previous -contains 'Variant checks complete') { New-Item -ItemType File "$run/variants" | Out-Null }
        if ($previous -contains 'Copy both outlet filters' -or $previous -contains 'Copy mixed outlet filters') {
            New-Item -ItemType File "$run/multiselect" | Out-Null
        }
        if ($previous -contains 'Copy mixed outlet filters') { New-Item -ItemType File "$run/mixed" | Out-Null }
        $cells = foreach ($port in 'SolidIn','SolidOut') {
            $built = $previous | Select-String "^Built OvoniDimensionalVault$port at (\d+)$" | Select-Object -First 1
            if (!$built) { throw "Cannot locate the original test $port in result.log." }
            $built.Matches[0].Groups[1].Value
        }
        Set-Content "$run/ports.txt" -Value $cells -Encoding utf8NoBOM
        New-Item -ItemType File "$run/reload" | Out-Null
    }
    if ($FavoriteResources) { New-Item -ItemType File "$run/favorite" | Out-Null }
    Copy-Item "$PSScriptRoot/bin/Release/net48/VaultProbe.dll" $probe
    Set-Content -LiteralPath $marker -Value $run -Encoding utf8NoBOM
    Start-Process -FilePath $steam -ArgumentList '-applaunch 457140' -WindowStyle Hidden
    $deadline = (Get-Date).AddMinutes(5)
    do {
        Start-Sleep -Seconds 2
        if ((Get-Date) -gt $deadline) { throw "Test timed out. Check Player.log and $run." }
    } while ((Test-GameRunning) -or !(Test-Path "$run/result.log"))
    Get-Content "$run/result.log"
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
        Copy-Item "$run/mods.json" "$root/mods"
        Copy-Item "$run/kplayerprefs.yaml" $root
        if (Test-Path "$run/config.json") { Copy-Item "$run/config.json" $config }
        elseif (Test-Path -LiteralPath $config) { Remove-Item -LiteralPath $config }
    }
}
