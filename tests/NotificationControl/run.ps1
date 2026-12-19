#requires -Version 7.0
param([Parameter(Mandatory)][string]$Save)

$ErrorActionPreference = 'Stop'
function Test-GameRunning {
    return [bool](Get-Process OniMoono,OxygenNotIncluded -ErrorAction Ignore)
}

if (Test-GameRunning) { throw 'Exit the game first.' }
$steam = (Get-Process steam | Select-Object -First 1).Path
$root = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Klei/OxygenNotIncluded'
$mod = Join-Path $root 'mods/Local/notification-control'
$probe = Join-Path $mod 'NotificationProbe.dll'
$marker = Join-Path $mod 'NotificationProbe.run'
if ((Test-Path $probe) -or (Test-Path $marker)) { throw 'Check the previous probe installation.' }
if (!(Test-Path "$mod/OvoniNotificationControl.dll")) { throw 'Install and enable the local mod first.' }
dotnet build "$PSScriptRoot/NotificationProbe.csproj" -c Release --nologo "-p:ModDir=$mod"
if ($LASTEXITCODE) { throw 'Probe build failed.' }

$run = (New-Item -ItemType Directory -Path (Join-Path $env:TEMP "ovoni-notifications-$([guid]::NewGuid())")).FullName
Write-Host "Test directory $run"
Copy-Item -LiteralPath $Save -Destination "$run/input.sav"
if ((Split-Path $Save -Leaf) -eq "muted.sav") { New-Item -ItemType File "$run/reload" | Out-Null }
Copy-Item -LiteralPath "$root/mods/mods.json","$root/kplayerprefs.yaml" -Destination $run
$config = "$root/mods/config/OvoniNotificationControl/config.json"
if (Test-Path $config) { Copy-Item $config $run }
try {
    $list = Get-Content "$root/mods/mods.json" -Raw | ConvertFrom-Json
    $entry = $list.mods | Where-Object staticID -eq OvoniNotificationControl
    if (!$entry) {
        $entry = [pscustomobject]@{
            label = @{ distribution_platform = 0; id = "notification-control"; title = "Ovoni 通知管理 (Notification Control)"; version = 0 }
            status = 1; enabled = $false; enabledForDlc = @(); crash_count = 0
            reinstall_path = $null; staticID = "OvoniNotificationControl"
        }
        $list.mods += $entry
    }
    $entry.enabledForDlc = @("", "EXPANSION1_ID")
    $list | ConvertTo-Json -Depth 50 | Set-Content "$root/mods/mods.json" -Encoding utf8NoBOM
    Copy-Item "$PSScriptRoot/bin/Release/net48/NotificationProbe.dll" $probe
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
