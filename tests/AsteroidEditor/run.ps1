#Requires -Version 7.3
# Generate into a temporary worldgen file without opening a player save.
param([switch]$WithoutWGSM)
$ErrorActionPreference = 'Stop'
function GameRunning { return [bool](Get-Process OniMoono,OxygenNotIncluded -ErrorAction Ignore) }
if (GameRunning) { throw 'Exit the game first.' }
$steam = (Get-Process steam | Select-Object -First 1).Path
$root = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Klei/OxygenNotIncluded'
$mod = Join-Path $root 'mods/Local/camera-zoom'
$configs = @("$root/mods/mods.json", "$root/kplayerprefs.yaml")
$player = "$env:USERPROFILE/AppData/LocalLow/Klei/Oxygen Not Included/Player.log"
$marker = "$mod/AsteroidProbe.run"
$files = @("$PSScriptRoot/../../dist/mods/asteroid-editor/OvoniAsteroidEditor.dll", "$PSScriptRoot/bin/Release/net48/AsteroidProbe.dll")
if (!(Test-Path "$mod/OvoniCameraZoom.dll") -or (Test-Path $marker)) { throw 'Check local camera-zoom and probe marker.' }
$enabled = (Get-Content $configs[0] -Raw | ConvertFrom-Json).mods | Where-Object { $_.enabledForDlc -contains 'EXPANSION1_ID' }
if ('OvoniCameraZoom' -notin $enabled.staticID -or 'OvoniAsteroidEditor' -in $enabled.staticID) { throw 'Enable local camera-zoom only as probe host.' }
foreach ($file in $files) {
    if (Test-Path (Join-Path $mod (Split-Path $file -Leaf))) { throw "Check previous probe: $file" }
}
dotnet build "$PSScriptRoot/AsteroidProbe.csproj" -c Release --nologo
if ($LASTEXITCODE -or (GameRunning)) { throw 'Build failed or game started.' }
$run = [IO.Directory]::CreateTempSubdirectory('ovoni-asteroids-').FullName
Write-Host $run
Copy-Item -LiteralPath $configs -Destination $run
$installed = @()
$game = $null
try {
    if ($WithoutWGSM) {
        $config = Get-Content $configs[0] -Raw | ConvertFrom-Json -AsHashtable
        foreach ($entry in $config.mods) {
            if ($entry.staticID -eq 'WGSM') {
                $entry.enabledForDlc = @($entry.enabledForDlc | Where-Object { $_ -ne 'EXPANSION1_ID' })
            }
        }
        [IO.File]::WriteAllText($configs[0], (ConvertTo-Json $config -Depth 100))
    }
    foreach ($file in $files) {
        $target = Join-Path $mod (Split-Path $file -Leaf)
        [IO.File]::Copy($file, $target)
        $installed += $target
    }
    [IO.File]::WriteAllText($marker, $run)
    Start-Process -FilePath $steam -ArgumentList '-applaunch 457140' -WindowStyle Hidden
    $deadline = (Get-Date).AddMinutes(5)
    do {
        Start-Sleep -Seconds 1
        if (!$game -and (Test-Path "$run/process.txt")) {
            $game = Get-Process -Id (Get-Content "$run/process.txt" -First 1)
            $null = $game.Handle
        }
        if ((Get-Date) -gt $deadline) { throw 'Game test timed out.' }
    } while (!$game -or (GameRunning))
    Get-Content "$run/result.log"
    if ($game.ExitCode -ne 0 -or (Get-Content "$run/result.log" -Tail 1) -cne 'PASS') { throw 'Game test failed.' }
    $wgsm = Select-String -LiteralPath $player -SimpleMatch 'Loading MOD dll: WGSM.dll' -Quiet
    if ($wgsm -ne (!$WithoutWGSM -and 'WGSM' -in $enabled.staticID)) { throw 'Unexpected WGSM load state.' }
    foreach ($dll in $installed) {
        if (!(Select-String -LiteralPath $player -SimpleMatch "Loading MOD dll: $(Split-Path $dll -Leaf)" -Quiet)) { throw "Missing $dll" }
    }
}
finally {
    if ($game) { $game.Dispose() }
    if (Test-Path $marker) { Remove-Item -LiteralPath $marker }
    if (GameRunning) { Write-Warning "After exit remove $installed and restore configs from $run" }
    else {
        foreach ($dll in $installed) { Remove-Item -LiteralPath $dll }
        if (Test-Path -LiteralPath ($installed + $marker) | Where-Object { $_ }) { throw 'Probe cleanup failed.' }
        foreach ($file in $configs) {
            $backup = Join-Path $run (Split-Path $file -Leaf)
            Copy-Item -LiteralPath $backup -Destination $file -Force
            if ((Get-FileHash $file).Hash -ne (Get-FileHash $backup).Hash) { throw "Restore failed: $file" }
        }
        Copy-Item -LiteralPath $player -Destination $run
    }
}
