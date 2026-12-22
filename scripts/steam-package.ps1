function ConvertTo-SteamDescription([string]$Readme, [string]$Suffix) {
    # A Markdown horizontal rule separates Chinese and English in both files.
    $separator = '(?m)^---[ \t]*\r?$'
    $body = $Readme -split $separator
    $feedback = $Suffix -split $separator
    if ($body.Count -ne 2 -or $feedback.Count -ne 2 -or
        !$body[0].Trim() -or !$body[1].Trim() -or !$feedback[0].Trim() -or !$feedback[1].Trim()) {
        throw 'README 和工坊后缀都须用独占一行的 --- 分隔中文和英文，两段均不能为空。'
    }
    $markdown = $body[0].Trim(), $feedback[0].Trim(), $body[1].Trim(), $feedback[1].Trim() -join "`n`n"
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
    if ($description.Contains([char]0)) { throw '工坊描述含 NUL 字符，请检查 README 和后缀。' }
    $bytes = [Text.Encoding]::UTF8.GetByteCount($description)
    if ($bytes -ge 8000) {
        throw "工坊描述含后缀和 BBCode 共 $bytes 个 UTF-8 字节，最多 7999 字节，请至少缩短 $($bytes - 7999) 字节。"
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

function New-SteamContent($Project, [string]$GameDir, [string]$OutputRoot, [string]$Version, [string]$BuiltRoot) {
    $name = $Project.Directory.Name
    $content = Join-Path $OutputRoot $name
    if (Test-Path -LiteralPath $content) { throw "需要空的构建目录：$content" }
    if ($BuiltRoot) {
        $null = New-Item -ItemType Directory -Path $OutputRoot -Force
        Copy-Item -LiteralPath (Join-Path $BuiltRoot $name) -Destination $content -Recurse
    }
    else {
        & "$PSScriptRoot/build.ps1" -Mod $name -GameDir $GameDir -Rebuild -Version $Version -NoSourceRevision -OutputRoot $OutputRoot | Out-Host
        if ($LASTEXITCODE -ne 0) { throw "$name 构建失败。" }
    }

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
