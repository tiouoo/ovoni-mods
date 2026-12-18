#Requires -Version 7.0

function Get-ChangelogCommits {
    param([string]$Range = 'HEAD')

    # Let Git write UTF-8 directly, independent of the terminal's code page.
    $file = [IO.Path]::GetTempFileName()
    try {
        git -C "$PSScriptRoot/.." log --no-color --no-notes --no-show-signature --encoding=UTF-8 --format='%H%x00%B' -z "--output=$file" $Range --
        if ($LASTEXITCODE) { throw "无法读取提交记录 $Range" }
        $fields = [IO.File]::ReadAllText($file, [Text.UTF8Encoding]::new($false, $true)).Split([char]0)
        for ($i = 0; $i -lt $fields.Length - 1; $i += 2) {
            [pscustomobject]@{
                Hash = $fields[$i]
                Message = $fields[$i + 1].Trim() -replace '\r?\n', "`n"
            }
        }
    }
    finally {
        Remove-Item -LiteralPath $file
    }
}

function New-ReleaseNotes {
    param([string]$Commit, [string]$PreviousCommit, [string]$RepoUrl, [bool]$Dirty, [object[]]$Changes, [switch]$Archive)


    "基准提交 [$($Commit.Substring(0, 7))]($RepoUrl/commit/$Commit)"
    if ($Dirty) {
        ''
        '本次构建包含尚未提交的本地改动。'
    }
    ''
    if (!$Archive) {
        if (!$Changes.Count) {
            '本次发布没有新增提交。'
            return
        }
        if ($PreviousCommit) { "自上次发布以来新增 $($Changes.Count) 条提交" }
        else { "首次发布共包含 $($Changes.Count) 条提交" }
        ''
    }
    foreach ($change in $Changes) {
        $message = $change.Message -replace '\n(?=.)', "`n  "
        "- $message ([$($change.Hash.Substring(0, 7))]($RepoUrl/commit/$($change.Hash)))"
    }
}

function Update-Changelog {
    param([string]$Version, [string[]]$Notes)

    $path = Join-Path $PSScriptRoot '../changelog.md'
    $heading = "## 发布记录`n"
    $history = "# 更新日志`n`n$heading"
    if (Test-Path -LiteralPath $path) {
        $history = [IO.File]::ReadAllText($path, [Text.UTF8Encoding]::new($false, $true)) -replace '\r?\n', "`n"
    }
    $start = $history.IndexOf($heading)
    if ($start -lt 0) { throw 'changelog.md 缺少发布记录标题，已保留原文件。' }

    $entry = "### v$Version`n`n" + ($Notes -join "`n").TrimEnd() + "`n"
    if ($history.Contains($entry)) { return }
    $history = $history.Insert($start + $heading.Length, "`n$entry")
    $temp = "$path.$PID.tmp"
    try {
        [IO.File]::WriteAllText($temp, $history.Replace("`n", [Environment]::NewLine), [Text.UTF8Encoding]::new($true))
        [IO.File]::Move($temp, $path, $true)
    }
    finally {
        if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp }
    }
}
