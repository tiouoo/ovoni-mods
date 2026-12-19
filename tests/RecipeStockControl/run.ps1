#requires -Version 7.0
param(
    [Parameter(Mandatory, ParameterSetName='Game')][string]$Save,
    [Parameter(Mandatory, ParameterSetName='Logic')][switch]$LogicOnly
)

$ErrorActionPreference = 'Stop'
if ($LogicOnly) {
    $dist = Join-Path $PSScriptRoot '../../dist/mods/recipe-stock-control'
    dotnet build "$PSScriptRoot/StockProbe.csproj" -c Release --nologo
    if ($LASTEXITCODE) { throw 'Probe build failed.' }
    $managed = Join-Path (& "$PSScriptRoot/../../scripts/game-dir.ps1") 'OxygenNotIncluded_Data/Managed'
    foreach ($lib in '0Harmony','UnityEngine.CoreModule','Assembly-CSharp-firstpass','Assembly-CSharp') {
        [void][Reflection.Assembly]::LoadFrom("$managed/$lib.dll")
    }
    [void][Reflection.Assembly]::LoadFrom("$dist/OvoniRecipeStockControl.dll")
    $assembly = [Reflection.Assembly]::LoadFrom("$PSScriptRoot/bin/Release/net48/StockProbe.dll")
    $assembly.GetType('StockProbe', $true).GetMethod('Logic').Invoke($null, $null)
    Write-Host 'PASS'
    return
}

function Test-GameRunning {
    return [bool](Get-Process OniMoono,OxygenNotIncluded -ErrorAction Ignore)
}

if (Test-GameRunning) { throw 'Exit the game first.' }
$steam = (Get-Process steam | Select-Object -First 1).Path
$root = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Klei/OxygenNotIncluded'
$mod = Join-Path $root 'mods/Local/recipe-stock-control'
$probe = Join-Path $mod 'StockProbe.dll'
$marker = Join-Path $mod 'StockProbe.run'
if ((Test-Path $probe) -or (Test-Path $marker)) { throw 'Check the previous probe installation.' }
if (!(Test-Path "$mod/OvoniRecipeStockControl.dll")) { throw 'Install and enable the local mod first.' }
dotnet build "$PSScriptRoot/StockProbe.csproj" -c Release --nologo "-p:ModDir=$mod"
if ($LASTEXITCODE) { throw 'Probe build failed.' }

$run = (New-Item -ItemType Directory -Path (Join-Path $env:TEMP "ovoni-stock-$([guid]::NewGuid())")).FullName
Write-Host "Test directory $run"
Copy-Item -LiteralPath $Save -Destination "$run/input.sav"
Copy-Item -LiteralPath "$root/mods/mods.json","$root/kplayerprefs.yaml" -Destination $run
try {
    Copy-Item "$PSScriptRoot/bin/Release/net48/StockProbe.dll" $probe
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
    }
}
