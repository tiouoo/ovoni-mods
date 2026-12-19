function ConvertTo-SteamDescription([string]$Readme, [string]$Suffix) {
    if (!$Readme.Trim() -or !$Suffix.Trim()) { throw 'README 和工坊后缀均不能为空。' }
    $markdown = $Readme.Trim() + [Environment]::NewLine + [Environment]::NewLine + $Suffix.Trim()
    $list = ''
    $lines = foreach ($line in ($markdown -split '\r?\n')) {
        $next = if ($line -match '^\d+\.\s+') { 'olist' } elseif ($line -match '^[-*]\s+') { 'list' }
        if ($list -and $list -ne $next) { "[/$list]" }
        if ($next -and $list -ne $next) { "[$next]" }
        $list = $next
        $text = $line -replace '\*\*(.+?)\*\*', '[b]$1[/b]' -replace '\[([^\]]+)\]\((https?://[^\s)]+)\)', '[url=$2]$1[/url]'
        if ($list) {
            $text -replace '^(?:\d+\.|[-*])\s+', '[*]'
        }
        elseif ($text -match '^(#{1,6})\s+(.+)$') {
            $level = [Math]::Min(3, $Matches[1].Length)
            "[h$level]$($Matches[2])[/h$level]"
        }
        else { $text }
    }
    if ($list) { $lines += "[/$list]" }
    $description = $lines -join [char]10
    # Steamworks.NET 20.1.0 limits include the terminating NUL byte.
    if ([Text.Encoding]::UTF8.GetByteCount($description) -ge 8000 -or $description.Contains([char]0)) {
        throw '工坊描述必须少于 8000 个 UTF-8 字节且不含 NUL，请缩短 README 或后缀。'
    }
    return $description
}

function Get-SteamTextHash([string]$Text) {
    [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($Text)))
}

function Get-SteamContentHash([string]$Directory) {
    $paths = [string[]]@(Get-ChildItem -LiteralPath $Directory -File -Force -Recurse | ForEach-Object {
        [IO.Path]::GetRelativePath($Directory, $_.FullName).Replace('\', '/')
    })
    [Array]::Sort($paths, [StringComparer]::Ordinal)
    $entries = foreach ($path in $paths) {
        $hash = (Get-FileHash -LiteralPath (Join-Path $Directory $path) -Algorithm SHA256).Hash
        "$hash $path"
    }
    Get-SteamTextHash ($entries -join [char]10)
}

function New-SteamContent($Project, [string]$GameDir, [string]$OutputRoot, [string]$Version) {
    $name = $Project.Directory.Name
    $content = Join-Path $OutputRoot $name
    if (Test-Path -LiteralPath $content) { throw "需要空的构建目录：$content" }
    & "$PSScriptRoot/build.ps1" -Mod $name -GameDir $GameDir -Rebuild -Version $Version -NoSourceRevision -OutputRoot $OutputRoot | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "$name 构建失败。" }

    [xml]$xml = [IO.File]::ReadAllText($Project.FullName)
    $dll = "$($xml.Project.PropertyGroup.AssemblyName).dll"
    $assembly = [Reflection.AssemblyName]::GetAssemblyName((Join-Path $content $dll))
    if ($assembly.Version.ToString() -ne $Version) { throw "$dll 版本与 $Version 不一致。" }
    foreach ($file in 'icon.png', 'preview.png', 'mod.yaml', 'mod_info.yaml') {
        if (!(Test-Path -LiteralPath (Join-Path $content $file) -PathType Leaf)) { throw "$name 缺少 $file。" }
    }
    # The description lives on Steam. KMod.Mod.GetPreviewImage still needs preview.png in the mod.
    Remove-Item -LiteralPath (Join-Path $content 'README.md')
    $manifest = Join-Path $content 'mod_info.yaml'
    $info = [IO.File]::ReadAllText($manifest)
    $field = [regex]::new('(?m)^version:[^\r\n]*')
    if ($field.Matches($info).Count -ne 1) { throw "$manifest 需要唯一的 version 字段。" }
    [IO.File]::WriteAllText($manifest, $field.Replace($info, ('version: "{0}"' -f $Version)))
    return $content
}
