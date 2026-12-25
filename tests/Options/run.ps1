#requires -Version 7.0
param([Parameter(Mandatory)][string]$Save, [switch]$CheckRestart, [switch]$LocalOnly)

$ErrorActionPreference = 'Stop'
function Test-GameRunning {
    return [bool](Get-Process OniMoono,OxygenNotIncluded -ErrorAction Ignore)
}

if (Test-GameRunning) { throw 'Exit the game first.' }
$steam = (Get-Process steam | Select-Object -First 1).Path
$root = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Klei/OxygenNotIncluded'
$mod = Join-Path $root 'mods/Local/camera-zoom'
$probe = Join-Path $mod 'OptionsProbe.dll'
$marker = Join-Path $mod 'OptionsProbe.run'
if ((Test-Path $probe) -or (Test-Path $marker)) { throw 'Check the previous probe installation.' }
# Enable the six mods below, optionally PiTweak, and use a test colony containing a geyser.
$ids = 'OvoniBetterWires','OvoniCameraZoom','OvoniDimensionalVault','OvoniGeyserCracking','OvoniNotificationControl','OvoniUnlimitedMop'
foreach ($id in $ids) {
    if (!(Test-Path "$root/mods/Local/*/$id.dll")) { throw "Install $id first." }
    if (Test-Path "$root/mods/config/$id/config.json.tmp") { throw "Check temporary settings for $id." }
}
dotnet build "$PSScriptRoot/OptionsProbe.csproj" -c Release --nologo "-p:ModDir=$mod"
if ($LASTEXITCODE) { throw 'Probe build failed.' }

$run = (New-Item -ItemType Directory -Path (Join-Path $env:TEMP "ovoni-options-$([guid]::NewGuid())")).FullName
Write-Host "Test directory $run"
Copy-Item -LiteralPath $Save -Destination "$run/input.sav"
Copy-Item -LiteralPath "$root/mods/mods.json","$root/kplayerprefs.yaml" -Destination $run
foreach ($id in $ids) {
    $config = "$root/mods/config/$id/config.json"
    if (Test-Path $config) { Copy-Item $config "$run/$id.json" }
}
function Invoke-OptionsProbe {
    Set-Content -LiteralPath $marker -Value $run -Encoding utf8NoBOM
    Start-Process -FilePath $steam -ArgumentList '-applaunch 457140' -WindowStyle Hidden
    $deadline = (Get-Date).AddMinutes(5)
    do {
        Start-Sleep -Seconds 2
        if ((Get-Date) -gt $deadline) { throw "Test timed out. Check Player.log and $run." }
    } while ((Test-GameRunning) -or !(Test-Path "$run/result.log"))
    Get-Content "$run/result.log"
    if ((Get-Content "$run/result.log" -Tail 1) -ne 'PASS') { throw 'Game test failed.' }
}

try {
    if ($LocalOnly) {
        $list = Get-Content "$run/mods.json" -Raw | ConvertFrom-Json
        foreach ($other in $list.mods) {
            if ($other.label.distribution_platform -eq 0) { continue }
            $other.enabledForDlc = @()
            $other.enabled = $false
        }
        $list | ConvertTo-Json -Depth 50 | Set-Content "$root/mods/mods.json" -Encoding utf8NoBOM
    }
    Copy-Item "$PSScriptRoot/bin/Release/net48/OptionsProbe.dll" $probe
    Invoke-OptionsProbe
    if ($CheckRestart) {
        Move-Item -LiteralPath "$run/result.log" -Destination "$run/first.log"
        New-Item -ItemType File -Path "$run/restart" | Out-Null
        Invoke-OptionsProbe
    }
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
        foreach ($id in $ids) {
            $config = "$root/mods/config/$id/config.json"
            if (Test-Path "$run/$id.json") { Copy-Item "$run/$id.json" $config }
            elseif (Test-Path $config) { Remove-Item -LiteralPath $config }
        }
        Copy-Item "$run/mods.json" "$root/mods"
        Copy-Item "$run/kplayerprefs.yaml" $root
    }
}
