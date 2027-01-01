# Batch builds and both release platforms share one project selection.
param([string]$Mod, [switch]$PreviewSingle, [switch]$Build)

$ErrorActionPreference = 'Stop'
$config = Join-Path $PSScriptRoot '../docs/publish-exclusions.json'
$json = Get-Content -LiteralPath $config -Raw -Encoding utf8
# Windows PowerShell already preserves top-level JSON arrays by default.
$options = @{}
if ($PSVersionTable.PSVersion.Major -ge 7) { $options.NoEnumerate = $true }
$excluded = ConvertFrom-Json -InputObject $json @options
if ($excluded -isnot [array]) { throw "$config 应为模组目录名数组。" }
foreach ($name in $excluded) {
    if ($name -isnot [string] -or $name -notmatch '^[a-z0-9][a-z0-9_-]*$') {
        throw "$config 中的模组目录名无效。"
    }
}

$mods = (Resolve-Path "$PSScriptRoot/../src/Mods").Path
if ($Mod -and $Mod -in $excluded -and !$PreviewSingle) {
    Write-Host "跳过发布 $Mod"
    return
}
foreach ($dir in Get-ChildItem -LiteralPath $mods -Directory) {
    if ($dir.Name -in $excluded -and $dir.Name -ne $Mod) {
        if (!$Mod -and !$Build) { Write-Host "跳过发布 $($dir.Name)" }
        continue
    }
    $files = @(Get-ChildItem -LiteralPath $dir.FullName -Filter '*.csproj' -File)
    if ($files.Count -gt 1) { throw "$dir 只能有一个模组项目。" }
    $files
}
