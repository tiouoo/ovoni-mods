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

function New-ChangelogArchive {
    param([string]$Repository, [string]$Version, [string[]]$Notes)

    # Use the blob SHA for optimistic concurrency and avoid touching the build branch.
    $api = "repos/$Repository/contents/changelog.md"
    $file = Invoke-Tool gh @('api', "${api}?ref=changelog") | ConvertFrom-Json
    if (!$file.sha -or !$file.content) {
        throw '无法读取 changelog 分支中的 changelog.md，已停止发布。'
    }
    $bytes = [Convert]::FromBase64String($file.content)
    $history = [Text.UTF8Encoding]::new($false, $true).GetString($bytes).TrimStart([char]0xFEFF) -replace '\r?\n', "`n"
    $heading = "## 发布记录`n"
    $start = $history.IndexOf($heading)
    if ($start -lt 0) { throw 'changelog.md 缺少发布记录标题，已保留原文件。' }

    $entry = "### v$Version`n`n" + ($Notes -join "`n").TrimEnd() + "`n"
    if ($history.Contains($entry)) { return }
    $history = $history.Insert($start + $heading.Length, "`n$entry")
    [pscustomobject]@{ Api = $api; Sha = $file.sha; Text = $history }
}

function Publish-ChangelogArchive {
    param($Archive, [string]$Version, [string]$OutputDirectory)

    $path = Join-Path $OutputDirectory 'changelog.md'
    [IO.File]::WriteAllText($path, $Archive.Text, [Text.UTF8Encoding]::new($true))
    $request = @{
        branch = 'changelog'
        sha = $Archive.Sha
        message = "docs(changelog): 归档 v$Version"
        content = [Convert]::ToBase64String([IO.File]::ReadAllBytes($path))
    }
    $temp = [IO.Path]::GetTempFileName()
    try {
        $request | ConvertTo-Json -Compress | Set-Content -LiteralPath $temp -Encoding utf8NoBOM
        Invoke-Tool gh @('api', '--method', 'PUT', $Archive.Api, '--input', $temp, '--silent') | Out-Null
    }
    finally {
        Remove-Item -LiteralPath $temp
    }
}
