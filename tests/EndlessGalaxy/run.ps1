#requires -Version 7.0
param(
    [Parameter(Mandatory)][string]$Save,
    [ValidateSet('Layout','Commit','Control','Physics','Allocation','Surface','Rocket','Board','Flight','Return','Mine','Build',
        'Store','Manual','Auto','Reload','Fault','Retry','Reopen','Catalog','Eligibility','Transport','Tasks','Survey','Region',
        'Freeze','Thaw','Passengers','Access','Menu','Reclaim','Detach','Rollback','Isolate','Dual','Rebind','Exchange','Reswap','Offload','Reattach','Vacate','Refill','Stacks','Materials',
        'Cargo','History','Unpack','Quarantine','Freight','Relocate','Reverse','Locker','Dig','Bins','Rebuild',
        'BinReuse','BinMove','BinSwap','BinLoad','BinClock','BinWake','Pipes','PipeLoad','PipeCopy','PipePhysics',
        'PipeArchive','PipeWake','PipeReload','PipeMixed','PipeReuse','PipeMove','PipeSwap','PipePairLoad','PipeClock','PipeDay',
        'Nature','NatureLoad','NatureCopy')]
    [string]$Case = 'Layout',
    [ValidateSet('Allocate','Bind','Cells','Objects','Save')][string]$Stage
)

$ErrorActionPreference = 'Stop'
$caseSet = $MyInvocation.MyCommand.Parameters['Case'].Attributes | Where-Object { $_ -is [System.Management.Automation.ValidateSetAttribute] }
$Case = $caseSet.ValidValues | Where-Object { $_ -eq $Case }
if (($Case -eq 'Fault') -ne [bool]$Stage) { throw 'Specify -Stage only and always for Fault.' }
function Test-GameRunning {
    return [bool](Get-Process OniMoono,OxygenNotIncluded -ErrorAction Ignore)
}

function Wait-TestGame([string]$Directory) {
    $deadline = (Get-Date).AddMinutes(5)
    $game = $null
    $resultFile = Join-Path $Directory 'result.log'
    try {
        do {
            Start-Sleep -Seconds 1
            # The probe closes process.txt before creating its first log entry.
            if (!$game -and (Test-Path -LiteralPath $resultFile)) {
                $gameId = [int](Get-Content -LiteralPath "$Directory/process.txt" -First 1)
                $game = Get-Process -Id $gameId
                if ($game.ProcessName -notin 'OniMoono','OxygenNotIncluded') { throw 'Unexpected game process.' }
                # Keep the actual player handle until shutdown, including failures after the last assertion.
                $null = $game.Handle
            }
            if ((Get-Date) -gt $deadline) { throw "Test timed out. Check Player.log and $Directory." }
        } while (!$game -or (Test-GameRunning))
        if (!$game.HasExited -or $null -eq $game.ExitCode) { throw 'Missing game exit status.' }
        $status = "Game PID $gameId exit code $($game.ExitCode)"
        Set-Content -LiteralPath "$Directory/exit.txt" -Value $status
        Write-Host $status
        if ($game.ExitCode -ne 0) { throw $status }
    }
    finally {
        if ($game) { $game.Dispose() }
    }
}

if (Test-GameRunning) { throw 'Exit the game first.' }
$steam = (Get-Process steam | Select-Object -First 1).Path
$root = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Klei/OxygenNotIncluded'
$mod = Join-Path $root 'mods/Local/camera-zoom'
$probe = Join-Path $mod 'GalaxyProbe.dll'
$marker = Join-Path $mod 'GalaxyProbe.run'
$formal = Join-Path $mod 'EndlessGalaxy.dll'
$t02 = $Case -ne 'Layout'
$configs = @("$root/mods/mods.json", "$root/kplayerprefs.yaml")
$player = "$env:USERPROFILE/AppData/LocalLow/Klei/Oxygen Not Included/Player.log"
if ((Test-Path $probe) -or (Test-Path $marker)) { throw 'Check the previous GalaxyProbe installation.' }
$list = Get-Content -LiteralPath $configs[0] -Raw | ConvertFrom-Json
$enabled = $list.mods | Where-Object {
    $_.staticID -eq 'OvoniCameraZoom' -and $_.label.distribution_platform -eq 0 -and
    $_.label.id -eq 'camera-zoom' -and $_.enabledForDlc -contains 'EXPANSION1_ID'
}
if (!$enabled -or !(Test-Path "$mod/OvoniCameraZoom.dll")) { throw 'Enable local camera-zoom for Spaced Out! first.' }
$build = "$PSScriptRoot/bin/Release"
if ($t02) {
    $build = Join-Path $build 'T02'
    $conflicts = Get-ChildItem "$root/mods" -Filter EndlessGalaxy.dll -File -Recurse -Force
    if ($conflicts -or ($list.mods | Where-Object { $_.staticID -eq 'OvoniEndlessGalaxy' -and $_.enabledForDlc -contains 'EXPANSION1_ID' })) {
        throw 'Check existing EndlessGalaxy installation.'
    }
    $managed = Join-Path (& "$PSScriptRoot/../../scripts/game-dir.ps1") 'OxygenNotIncluded_Data/Managed'
    if ((Get-FileHash "$managed/Assembly-CSharp.dll").Hash -ne 'CBA727D58FBF6DEB267BAE45FA79F00F1138C24B594902308DA1EE90794EF9E5' -or
        (Get-FileHash "$managed/Assembly-CSharp-firstpass.dll").Hash -ne '1D90137AFE1B61BA2C195FF53B0FB622AD6DBBF5615D24BCC775A3D2A7772154') {
        throw 'Recheck T02 interfaces for this build.'
    }
    & "$PSScriptRoot/../../scripts/build.ps1" -Mod endless-galaxy
    if ($LASTEXITCODE) { throw 'Formal mod build failed.' }
}
dotnet build "$PSScriptRoot/GalaxyProbe.csproj" -c Release --nologo "-p:T02=$t02"
if ($LASTEXITCODE) { throw 'Probe build failed.' }

$run = (New-Item -ItemType Directory -Path (Join-Path $env:TEMP "ovoni-endless-galaxy-$([guid]::NewGuid())")).FullName
Write-Host "Test directory $run"
$hash = (Get-FileHash -LiteralPath $Save).Hash
Write-Host "Input SHA256 $hash"
$retryInput = $Case -in 'Reopen','Catalog','Transport','Tasks','Passengers','Stacks','Materials','Cargo','History','Dig'
$frozenInput = $Case -in 'Thaw','Access','Menu','Reclaim','Detach','Rollback','Isolate','Dual','Exchange','Offload','Bins','Pipes','Nature'
$checkpointSource = @{
    NatureCopy = 'Nature'
    NatureLoad = 'Nature'
    BinReuse = 'Bins'
    BinMove = 'BinReuse'
    BinSwap = 'BinMove'
    BinLoad = 'BinSwap'
    BinClock = 'BinMove'
    BinWake = 'BinClock'
    PipeLoad = 'Pipes'
    PipeCopy = 'Pipes'
    PipePhysics = 'Pipes'
    PipeArchive = 'Pipes'
    PipeWake = 'PipeArchive'
    PipeReload = 'PipeWake'
    PipeMixed = 'PipeReload'
    PipeReuse = 'PipeReload'
    PipeMove = 'PipeReuse'
    PipeSwap = 'PipeMove'
    PipePairLoad = 'PipeSwap'
    PipeClock = 'PipeMove'
    PipeDay = 'PipeClock'
}
$saveNext = $Case -in 'Reattach','Vacate','Cargo','History','Freight','Relocate','Bins','BinReuse','BinMove','BinSwap','BinClock','Pipes','PipeArchive','PipeWake','PipeReload','PipeReuse','PipeMove','PipeSwap','PipeClock','Nature'
if ($Case -in 'Reload','Locker','Rebind','Reswap','Reattach','Vacate','Refill','Unpack','Quarantine','Freight','Relocate','Reverse','Rebuild' -or $frozenInput -or $retryInput -or $checkpointSource.ContainsKey($Case)) {
    $checkpoint = Get-Item -LiteralPath $Save
    $automatic = $checkpoint.Directory.Name -eq 'auto_save'
    $source = if ($automatic) { $checkpoint.Directory.Parent.FullName } else { $checkpoint.DirectoryName }
    $mode = if ($retryInput) { 'Retry' }
            elseif ($frozenInput) { 'Freeze','Menu' }
            elseif ($Case -in 'Unpack','Quarantine','Freight') { 'Cargo','History' }
            elseif ($Case -eq 'Relocate') { 'Freight' }
            elseif ($Case -eq 'Rebuild') { 'Bins' }
            elseif ($checkpointSource.ContainsKey($Case)) { $checkpointSource[$Case] }
            elseif ($Case -eq 'Reverse') { 'Relocate' }
            elseif ($Case -eq 'Rebind') { 'Dual' }
            elseif ($Case -eq 'Reswap') { 'Exchange','Reattach' }
            elseif ($Case -in 'Reattach','Vacate') { 'Offload' }
            elseif ($Case -eq 'Refill') { 'Vacate' }
            elseif ($automatic) { 'Auto' }
            else { 'Manual' }
    $sourceCase = Get-Content -LiteralPath "$source/case.txt" -First 1
    $manifest = Get-Content -LiteralPath "$source/output.json" -Raw | ConvertFrom-Json
    if ($sourceCase -cnotin $mode -or
        (Get-Content -LiteralPath "$source/result.log" -Tail 1) -cne 'PASS' -or $checkpoint.Extension -ne '.sav' -or
        $hash -ne ($manifest | Where-Object File -eq $checkpoint.Name).Hash) { throw "Invalid $mode checkpoint." }
    Set-Content -LiteralPath "$run/source.txt" -Value $sourceCase
    $hasCatalog = $sourceCase -notin 'Manual','Auto','Retry' -or
        (Select-String -LiteralPath "$source/result.log" -SimpleMatch 'Catalog migrated=' -Quiet)
    Set-Content -LiteralPath "$run/expect-migration.txt" -Value (!$hasCatalog)
    $comparison = if ($saveNext) { 'source-expected.json' } else { 'expected.json' }
    Copy-Item -LiteralPath "$source/expected.json" -Destination "$run/$comparison"
    if ((Get-FileHash "$run/$comparison").Hash -ne ($manifest | Where-Object File -eq 'expected.json').Hash) {
        throw 'Checkpoint fingerprint mismatch.'
    }
}
elseif ($t02 -and $hash -ne '0AA1FF30E9F82B82CB03F933E84EDA5548CAE30C4634033F2288D0BE6C3C86D0') {
    throw 'T02 requires the dedicated T01 input.'
}
Copy-Item -LiteralPath $Save -Destination "$run/input.sav"
Copy-Item -LiteralPath $configs -Destination $run
if ((Get-FileHash "$run/input.sav").Hash -ne $hash) { throw 'Input copy failed.' }
if (Test-GameRunning) { throw 'Exit the game first.' }
$installed = @()
try {
    if ($t02) {
        [IO.File]::Copy("$PSScriptRoot/../../dist/mods/endless-galaxy/EndlessGalaxy.dll", $formal)
        $installed += $formal
    }
    [IO.File]::Copy("$build/net48/GalaxyProbe.dll", $probe)
    $installed += $probe
    Get-FileHash -LiteralPath $installed | Format-Table Hash,Path -AutoSize | Out-String -Width 300 | Set-Content "$run/build.txt"
    Set-Content -LiteralPath "$run/case.txt" -Value $Case
    if ($Stage) { Set-Content -LiteralPath "$run/stage.txt" -Value ((Get-Culture).TextInfo.ToTitleCase($Stage.ToLowerInvariant())) }
    [IO.File]::WriteAllText($marker, $run)
    Start-Process -FilePath $steam -ArgumentList '-applaunch 457140' -WindowStyle Hidden
    Wait-TestGame $run
    Get-Content "$run/result.log"
    if ((Get-Content "$run/result.log" -Tail 1) -cne 'PASS') { throw 'Game test failed.' }
    if (Select-String -LiteralPath "$run/result.log" -SimpleMatch 'Unexpected save blocked' -Quiet) {
        throw 'Unexpected save request.'
    }
    foreach ($line in Select-String -LiteralPath $player -SimpleMatch 'Saving screenshot to ') {
        $target = [Environment]::ExpandEnvironmentVariables($line.Line)
        if (!$target.Contains($run + [IO.Path]::DirectorySeparatorChar)) { throw 'Screenshot escaped test directory.' }
    }
    if (Select-String -LiteralPath $player -Pattern 'SetAchievement |StoreStats ' -Quiet) {
        throw 'Steam achievement isolation failed.'
    }
    foreach ($dll in $installed) {
        $name = Split-Path $dll -Leaf
        if (!(Select-String -LiteralPath $player -SimpleMatch "Loading MOD dll: $name" -Quiet)) { throw "$name not loaded" }
    }
    if ($t02 -and !(Select-String -LiteralPath "$run/result.log" -SimpleMatch -Pattern " $Case verified" -Quiet)) {
        throw "Missing $Case evidence."
    }
    if (($Case -in 'Fault','Thaw','Access','Reclaim','Detach','Rollback','Isolate','Rebind','Reswap','Refill','Unpack','Quarantine','Reverse','Locker','Rebuild','BinLoad','BinWake','PipeLoad','PipeCopy','PipePhysics','PipeMixed','PipePairLoad','PipeDay','NatureLoad','NatureCopy' -or ($retryInput -and $Case -notin 'Cargo','History')) -and @(Get-ChildItem -LiteralPath $run -Recurse -Filter '*.sav' -File).Count -ne 1) {
        throw "$Case session wrote a save."
    }
    if ($Case -in 'Manual','Auto','Retry','Freeze','Menu','Dual','Exchange','Offload' -or $saveNext) {
        $saved = if ($Case -ne 'Auto') { Get-Item -LiteralPath "$run/manual.sav" }
                 else { Get-ChildItem -LiteralPath "$run/auto_save" -Filter '*.sav' -File }
        $output = @($saved) + @(Get-Item -LiteralPath "$run/expected.json")
        if (!$saved -or $output.Count -ne 2 -or $output.Where({ $_.Length -eq 0 }).Count) { throw "Incomplete $Case save." }
        $output | Get-FileHash | Select-Object Hash,@{Name='File';Expression={Split-Path $_.Path -Leaf}} |
            ConvertTo-Json | Set-Content "$run/output.json"
    }
}
finally {
    if (Test-Path $marker) { Remove-Item -LiteralPath $marker }
    if (Test-GameRunning) {
        Write-Warning "After game exit remove $installed and restore mods.json and kplayerprefs.yaml from $run."
    }
    else {
        foreach ($dll in $installed) { Remove-Item -LiteralPath $dll }
        foreach ($file in $configs) {
            $backup = Join-Path $run (Split-Path $file -Leaf)
            Copy-Item -LiteralPath $backup -Destination $file -Force
        }
        Copy-Item -LiteralPath $player -Destination $run
        if (Test-Path -LiteralPath ($installed + $marker) | Where-Object { $_ }) { throw 'Probe cleanup failed.' }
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
