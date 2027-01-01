# Both release platforms select projects before reading any mod manifests.
param([string]$Mod, [switch]$PreviewSingle)

$ErrorActionPreference = 'Stop'
$config = Join-Path $PSScriptRoot '../docs/publish-exclusions.json'
$excluded = Get-Content -LiteralPath $config -Raw -Encoding utf8 | ConvertFrom-Json -NoEnumerate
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
        if (!$Mod) { Write-Host "跳过发布 $($dir.Name)" }
        continue
    }
    $files = @(Get-ChildItem -LiteralPath $dir.FullName -Filter '*.csproj' -File)
    if ($files.Count -gt 1) { throw "$dir 只能有一个模组项目。" }
    $files
}
