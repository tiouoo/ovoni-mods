#Requires -Version 7.3
# Integration test with a real mod build and an offline replacement for the Steam boundary.
param([string]$GameDir)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../..").Path
. "$root/scripts/steam-package.ps1"
$sample = ConvertTo-SteamDescription "1. **中文**`r`n---`r`n- English" "反馈`n---`nFeedback"
if ($sample -cne "[olist]`n[*][b]中文[/b]`n[/olist]`n`n反馈`n`n[list]`n[*]English`n[/list]`n`nFeedback") {
    throw 'Expected each language to end with its own feedback section'
}
$body = "中文`n---`nEnglish"
$suffix = "反馈`n---`nFeedback"
$padding = 'x' * (7999 - [Text.Encoding]::UTF8.GetByteCount((ConvertTo-SteamDescription $body $suffix)))
$null = ConvertTo-SteamDescription ($body + $padding) $suffix
try { ConvertTo-SteamDescription ($body + $padding + 'x') $suffix; throw 'Expected an oversized description' }
catch { if ($_.Exception.Message -notlike '*8000*7999*') { throw } }
try { ConvertTo-SteamDescription ($body + [char]0) $suffix; throw 'Expected an invalid character' }
catch { if ($_.Exception.Message -notlike '*NUL*') { throw } }

foreach ($invalid in "中文", "中文`n---`n ", "中文`n---`nEnglish`n---`nExtra") {
    try { ConvertTo-SteamDescription $invalid "反馈`n---`nFeedback"; throw 'Expected invalid README' }
    catch { if ($_.Exception.Message -notlike '*---*') { throw } }
    try { ConvertTo-SteamDescription "中文`n---`nEnglish" $invalid; throw 'Expected invalid suffix' }
    catch { if ($_.Exception.Message -notlike '*---*') { throw } }
}
$GameDir = & "$root/scripts/game-dir.ps1" -GameDir $GameDir
$testRoot = [IO.Directory]::CreateTempSubdirectory('ovoni-steam-').FullName
try {
    $scripts = Join-Path $testRoot 'scripts'
    $source = Join-Path $testRoot 'src/Mods/better-wires'
    $docs = Join-Path $testRoot 'docs'
    $null = New-Item -ItemType Directory -Path $scripts, $source, $docs
    foreach ($file in 'publish-steam', 'update-steam-description', 'steam-package', 'release-version', 'utf8', 'build', 'game-dir', 'split-manifest',
        'publish-all', 'publish', 'changelog', 'release-cache', 'release-projects') {
        Copy-Item -LiteralPath "$root/scripts/$file.ps1" -Destination $scripts
    }
    Copy-Item "$root/src/Directory.Build.props", "$root/src/Directory.Build.targets" "$testRoot/src"
    Set-Content -LiteralPath "$testRoot/.env" -Value ('ONI_GAME_DIR="{0}"' -f $GameDir)
    foreach ($dir in 'Ovoni.Common', 'Ovoni.UI', 'Ovoni.Options') {
        Copy-Item "$root/src/$dir" "$testRoot/src" -Recurse
    }
    Get-ChildItem "$root/src/Mods/better-wires" -File | Copy-Item -Destination $source
    Copy-Item "$root/docs/steam-suffix.md" $docs
    Set-Content "$docs/publish-exclusions.json" '["unfinished"]'
    $unfinished = New-Item -ItemType Directory "$testRoot/src/Mods/unfinished"
    Set-Content "$unfinished/Unfinished.csproj" '<Project />'
    $batch = @(& "$scripts/build.ps1" -List)
    if ($batch.Count -ne 1 -or $batch[0] -ne 'better-wires') { throw 'Unexpected default build selection' }
    $state = "$docs/steam-hashes.json"
    Set-Content -LiteralPath $state -Value '{}'
    @'
function Connect-SteamWorkshop { Add-Content "$root/calls" 'connect' }
function Disconnect-SteamWorkshop {}
function Assert-SteamItemOwner($ItemId) {
    if ($ItemId -ne '123') { throw 'Unexpected ID' }
}
function New-SteamItem {
    Add-Content "$root/calls" 'create'
    return @{ m_nPublishedFileId = @{ m_PublishedFileId = 123 } }
}
function Submit-SteamUpdate($ItemId, $Changes, $FirstUpload, $Public) {
    if ($ItemId -ne '123') { throw 'Unexpected ID' }
    if ($Changes.Content) {
        if (Test-Path "$($Changes.Content)/README.md") { throw 'Unexpected README' }
        foreach ($file in 'OvoniBetterWires.dll', 'mod_info.yaml', 'mod.yaml', 'icon.png', 'preview.png', 'COPYRIGHT.md', 'UI-ICONS.md') {
            if (!(Test-Path "$($Changes.Content)/$file")) { throw "Missing $file" }
        }
    }
    $visibility = if (!$FirstUpload) { 'Keep' } elseif ($Public) { 'Public' } else { 'Private' }
    Add-Content "$root/calls" "$visibility $(($Changes.Keys | Sort-Object) -join ',')"
    if (Test-Path "$root/fail") { throw 'Simulated failure' }
    return @{ m_bUserNeedsToAcceptWorkshopLegalAgreement = $false }
}
'@ | Set-Content -LiteralPath "$scripts/steam-api.ps1"

    $publish = "$scripts/publish-steam.ps1"
    $describe = "$scripts/update-steam-description.ps1"
    $options = @{ Mod = 'better-wires'; Publish = $true }
    $calls = "$testRoot/calls"
    & $publish -Mod "$unfinished/" -Create -Publish
    & $describe -Mod unfinished -Publish
    if (Test-Path $calls) { throw 'Excluded project reached Steam' }
    & "$PSScriptRoot/combined.ps1" -Sandbox $testRoot
    Set-Content -LiteralPath $state -Value '{}'
    Remove-Item -LiteralPath $calls
    & $describe -Mod "$source/"
    $preview = Get-Content "$testRoot/dist/steam/better-wires.bbcode" -Raw
    $sections = $preview -split '(?m)(?=^\[h1\])' | Where-Object { $_ }
    if ($sections.Count -ne 2 -or (Test-Path $calls)) { throw 'Invalid preview' }
    foreach ($section in $sections) {
        if (([regex]::Matches($section, '\[url=https://github\.com/tiouoo/ovoni-mods/issues\]')).Count -ne 1 -or
            ([regex]::Matches($section, 'tiouo@qq\.com')).Count -ne 1) { throw 'Missing or duplicate feedback contact' }
    }

    $null = New-Item -ItemType File "$testRoot/fail"
    try { & $publish @options -Create; throw 'Expected a failed upload' }
    catch { if ($_.Exception.Message -ne 'Simulated failure') { throw } }
    $pending = (Get-Content $state -Raw | ConvertFrom-Json).OvoniBetterWires
    if (!$pending.pending -or $pending.itemId -ne '123' -or $pending.contentSha256) { throw 'Lost pending ID' }
    Remove-Item -LiteralPath "$testRoot/fail"
    & $publish @options
    $record = (Get-Content $state -Raw | ConvertFrom-Json).OvoniBetterWires
    if ($record.pending -or $record.contentSha256.Length -ne 64) { throw 'Missing content hash' }
    if ((Get-Content $calls -Raw).Trim() -ne (@(
        'connect', 'create', 'Public Content,Description,Preview,Title',
        'connect', 'Public Content,Description,Preview,Title'
    ) -join [Environment]::NewLine)) { throw 'Unexpected first upload or duplicate creation' }

    # Advance the clock. Identical content must still skip Steam entirely.
    Set-Content "$scripts/release-version.ps1" 'param([DateTimeOffset]$BuildTime) "0.123.4.5"'
    Remove-Item -LiteralPath $calls
    & $publish @options
    & $describe @options
    if (Test-Path $calls) { throw 'Unchanged mod contacted Steam' }
    Add-Content "$source/README.md" 'README change'
    $before = Get-Content $state -Raw
    $null = New-Item -ItemType File "$testRoot/fail"
    try { & $describe @options; throw 'Expected a failed description update' }
    catch { if ($_.Exception.Message -ne 'Simulated failure') { throw } }
    if ((Get-Content $state -Raw) -cne $before) { throw 'Failed update changed state' }
    Remove-Item -LiteralPath "$testRoot/fail", $calls
    & $describe @options
    Add-Content "$docs/steam-suffix.md" 'suffix change'
    & $publish @options
    $updated = (Get-Content $state -Raw | ConvertFrom-Json).OvoniBetterWires
    if ($updated.contentSha256 -ne $record.contentSha256 -or $updated.descriptionSha256 -eq $record.descriptionSha256) {
        throw 'Incorrect description-only state'
    }
    Add-Content "$source/COPYRIGHT.md" 'content change'
    & $publish @options
    $final = (Get-Content $state -Raw | ConvertFrom-Json).OvoniBetterWires
    if ($final.contentSha256 -eq $record.contentSha256 -or $final.version -ne '0.123.4.5' -or
        (Get-Content $calls -Raw).Trim() -ne (@(
            'connect', 'Keep Description', 'connect', 'Keep Description', 'connect', 'Keep Content'
        ) -join [Environment]::NewLine)) { throw 'Unexpected update fields' }

    Set-Content -LiteralPath $state -Value '{}'
    Remove-Item -LiteralPath $calls
    $null = New-Item -ItemType File "$testRoot/fail"
    try { & $publish @options -Create -Private; throw 'Expected a failed private upload' }
    catch { if ($_.Exception.Message -ne 'Simulated failure') { throw } }
    Remove-Item -LiteralPath "$testRoot/fail"
    & $publish @options
    if ((Get-Content $calls -Raw).Trim() -ne (@(
        'connect', 'create', 'Private Content,Description,Preview,Title',
        'connect', 'Private Content,Description,Preview,Title'
    ) -join [Environment]::NewLine)) { throw 'Private visibility not preserved' }
    # An invalid later entry must stop the batch before Steam sees an earlier change.
    $invalidMod = Join-Path $testRoot 'src/Mods/zz-invalid'
    $null = New-Item -ItemType Directory -Path $invalidMod
    Set-Content "$invalidMod/Invalid.csproj" '<Project />'
    Set-Content "$invalidMod/mod.yaml" "title: `"Invalid`"`nstaticID: `"OvoniInvalid`""
    Set-Content "$invalidMod/README.md" ($body + ('中' * 3000))
    Add-Content "$source/README.md" 'Pending change'
    Remove-Item -LiteralPath $calls
    $before = Get-Content $state -Raw
    try { & $publish -All -Create -Publish; throw 'Expected batch validation to fail' }
    catch { if ($_.Exception.Message -notmatch '^\[zz-invalid\].*UTF-8') { throw } }
    if ((Test-Path $calls) -or (Get-Content $state -Raw) -cne $before) { throw 'Invalid batch reached Steam' }
    Write-Host 'Steam publishing tests passed.'
}
finally {
    if ((Split-Path -Parent $testRoot) -eq [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetTempPath()) -and
        (Split-Path -Leaf $testRoot) -like 'ovoni-steam-*') {
        Remove-Item -LiteralPath $testRoot -Recurse -Force
    }
}
