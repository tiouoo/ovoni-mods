#requires -Version 7.0
param([Parameter(Mandatory)][string]$Save)

$ErrorActionPreference = 'Stop'
function Test-GameRunning {
    return [bool](Get-Process OniMoono,OxygenNotIncluded -ErrorAction Ignore)
}

if (Test-GameRunning) { throw 'Exit the game first.' }
$steam = (Get-Process steam | Select-Object -First 1).Path
$root = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Klei/OxygenNotIncluded'
$mod = Join-Path $root 'mods/Local/camera-zoom'
$probe = Join-Path $mod 'GalaxyProbe.dll'
$marker = Join-Path $mod 'GalaxyProbe.run'
$configs = @("$root/mods/mods.json", "$root/kplayerprefs.yaml")
$player = "$env:USERPROFILE/AppData/LocalLow/Klei/Oxygen Not Included/Player.log"
if ((Test-Path $probe) -or (Test-Path $marker)) { throw 'Check the previous GalaxyProbe installation.' }
$list = Get-Content -LiteralPath $configs[0] -Raw | ConvertFrom-Json
$enabled = $list.mods | Where-Object {
    $_.staticID -eq 'OvoniCameraZoom' -and $_.label.distribution_platform -eq 0 -and
    $_.label.id -eq 'camera-zoom' -and $_.enabledForDlc -contains 'EXPANSION1_ID'
}
if (!$enabled -or !(Test-Path "$mod/OvoniCameraZoom.dll")) { throw 'Enable local camera-zoom for Spaced Out! first.' }
dotnet build "$PSScriptRoot/GalaxyProbe.csproj" -c Release --nologo
if ($LASTEXITCODE) { throw 'Probe build failed.' }

$run = (New-Item -ItemType Directory -Path (Join-Path $env:TEMP "ovoni-endless-galaxy-$([guid]::NewGuid())")).FullName
Write-Host "Test directory $run"
$hash = (Get-FileHash -LiteralPath $Save).Hash
Write-Host "Input SHA256 $hash"
Copy-Item -LiteralPath $Save -Destination "$run/input.sav"
Copy-Item -LiteralPath $configs -Destination $run
if ((Get-FileHash "$run/input.sav").Hash -ne $hash) { throw 'Input copy failed.' }
if (Test-GameRunning) { throw 'Exit the game first.' }
[IO.File]::Copy("$PSScriptRoot/bin/Release/net48/GalaxyProbe.dll", $probe)
try {
    Set-Content -LiteralPath $marker -Value $run -Encoding utf8NoBOM
    Start-Process -FilePath $steam -ArgumentList '-applaunch 457140' -WindowStyle Hidden
    $deadline = (Get-Date).AddMinutes(5)
    do {
        Start-Sleep -Seconds 2
        if ((Get-Date) -gt $deadline) { throw "Test timed out. Check Player.log and $run." }
    } while ((Test-GameRunning) -or !(Test-Path "$run/result.log"))
    Get-Content "$run/result.log"
    if ((Get-Content "$run/result.log" -Tail 1) -cne 'PASS') { throw 'Game test failed.' }
}
finally {
    if (Test-Path $marker) { Remove-Item -LiteralPath $marker }
    if (Test-GameRunning) {
        Write-Warning "After game exit remove $probe and restore mods.json and kplayerprefs.yaml from $run."
    }
    else {
        Remove-Item -LiteralPath $probe
        foreach ($file in $configs) {
            $backup = Join-Path $run (Split-Path $file -Leaf)
            Copy-Item -LiteralPath $backup -Destination $file -Force
        }
        Copy-Item -LiteralPath $player -Destination $run
        foreach ($file in $configs) {
            $backup = Join-Path $run (Split-Path $file -Leaf)
            if ((Get-FileHash $file).Hash -ne (Get-FileHash $backup).Hash) { throw "Restore failed for $file" }
        }
        if ((Get-FileHash -LiteralPath $Save).Hash -ne $hash -or (Get-FileHash "$run/input.sav").Hash -ne $hash) {
            throw 'Save hash mismatch.'
        }
        Write-Host 'Game exited, probe removed, configuration and save hashes verified.'
    }
}
