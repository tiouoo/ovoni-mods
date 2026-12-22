#Requires -Version 7.3
[CmdletBinding()]
param(
    [string]$GameDir,
    [ValidateRange(1, 64)]
    [int]$MaxParallel = [Math]::Min(4, [Environment]::ProcessorCount),
    [switch]$Publish,
    [switch]$Create,
    [switch]$Rebuild
)

$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/utf8.ps1"
$root = (Resolve-Path "$PSScriptRoot/..").Path

function Assert-PushedBranch {
    $branch = git -C $root branch --show-current
    if ($LASTEXITCODE -or !$branch) { throw '请先检出要发布的分支。' }
    $head = git -C $root rev-parse HEAD
    if ($LASTEXITCODE) { throw '无法读取当前提交。' }
    # Check the branch GitHub will actually use, even if origin/<branch> is stale.
    $remote = git -C $root ls-remote --heads origin "refs/heads/$branch"
    if ($LASTEXITCODE) { throw '无法核对 origin 的分支，请检查网络和 Git 权限后重试。' }
    if (!$remote -or ($remote -split '\s+')[0] -ne $head) {
        throw "本地 $branch 与 origin/$branch 不一致。请先同步分支并推送未推送的提交（git push origin HEAD），再重新发布。"
    }
    if ($Publish) {
        # A partial Steam upload writes its progress here. Preserve it on retry.
        $changes = git -C $root status --porcelain --untracked-files=normal -- . ':(exclude)docs/steam-hashes.json'
        if ($LASTEXITCODE -or $changes) { throw '工作区有未提交的改动，请先提交并推送，或不加 -Publish 预览。' }
    }
    return $head
}

$batch = @{
    Commit = Assert-PushedBranch
    Create = $Create
    Rebuild = $Rebuild
    MaxParallel = $MaxParallel
}
& "$PSScriptRoot/publish.ps1" -GameDir $GameDir -MaxParallel $MaxParallel -PackageOnly:(!$Publish) -Batch $batch
