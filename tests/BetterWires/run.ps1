#requires -Version 7.0
param([Parameter(Mandatory)][string]$Save)

$ErrorActionPreference = 'Stop'
function Test-GameRunning {
    return [bool](Get-Process OniMoono,OxygenNotIncluded -ErrorAction Ignore)
}

if (Test-GameRunning) { throw 'Exit the game first.' }
$steam = (Get-Process steam | Select-Object -First 1).Path
$root = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Klei/OxygenNotIncluded'
$mod = Join-Path $root 'mods/Local/better-wires'
$probe = Join-Path $mod 'WireProbe.dll'
$marker = Join-Path $mod 'WireProbe.run'
if ((Test-Path $probe) -or (Test-Path $marker)) { throw 'Check the previous probe installation.' }
if (!(Test-Path "$mod/OvoniBetterWires.dll")) { throw 'Install and enable the local mod first.' }
dotnet build "$PSScriptRoot/WireProbe.csproj" -c Release --nologo
if ($LASTEXITCODE) { throw 'Probe build failed.' }

$run = (New-Item -ItemType Directory -Path (Join-Path $env:TEMP "ovoni-wire-$([guid]::NewGuid())")).FullName
Write-Host "Test directory $run"
Copy-Item -LiteralPath $Save -Destination "$run/input.sav"
$config = Join-Path $root 'mods/config/OvoniBetterWires/config.json'
if (Test-Path "$config.tmp") { throw 'Check the previous temporary wire settings.' }
if (Test-Path $config) { Copy-Item -LiteralPath $config -Destination $run }
Copy-Item -LiteralPath "$root/mods/mods.json","$root/kplayerprefs.yaml" -Destination $run
try {
    Copy-Item "$PSScriptRoot/bin/Release/net48/WireProbe.dll" $probe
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
        if (Test-Path "$run/config.json") { Copy-Item "$run/config.json" $config }
        elseif (Test-Path $config) { Remove-Item -LiteralPath $config }
        Copy-Item "$run/mods.json" "$root/mods"
        Copy-Item "$run/kplayerprefs.yaml" $root
    }
}
