#Requires -Version 7.3

[CmdletBinding(DefaultParameterSetName = 'Single')]
param(
    [Parameter(Mandatory, ParameterSetName = 'Single')][string]$Mod,
    [Parameter(Mandatory, ParameterSetName = 'Batch')][switch]$All,
    [string]$GameDir,
    [Parameter(DontShow, ParameterSetName = 'Batch')][hashtable]$Batch,
    [switch]$Publish,
    [switch]$Create,
    [switch]$Public,
    [switch]$Private,
    [switch]$DescriptionOnly
)

$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/utf8.ps1"
. "$PSScriptRoot/steam-package.ps1"
. "$PSScriptRoot/steam-api.ps1"

if ($DescriptionOnly -and $Create) { throw '只更新描述时不能创建条目。' }
if ($Public -and $Private) { throw '不能同时指定 -Public 和 -Private。' }
if (($Public -or $Private) -and !$Create) { throw '-Public 和 -Private 只用于 -Create 首次上传。' }
$root = (Resolve-Path "$PSScriptRoot/..").Path
$mods = Join-Path $root 'src/Mods'
$stateFile = Join-Path $root 'docs/steam-hashes.json'
$previewRoot = Join-Path $root 'dist/steam'
$version = $Batch.Version ?? (& "$PSScriptRoot/release-version.ps1" -BuildTime ([DateTimeOffset]::UtcNow))
$utf8 = [Text.UTF8Encoding]::new($false, $true)
$suffix = [IO.File]::ReadAllText((Join-Path $root 'docs/steam-suffix.md'), $utf8)

function Save-SteamState {
    $json = ConvertTo-Json -InputObject $state -Depth 5
    $temp = "$stateFile.$([guid]::NewGuid()).tmp"
    [IO.File]::WriteAllText($temp, $json + [Environment]::NewLine, $utf8)
    [IO.File]::Move($temp, $stateFile, $true)
}

function Get-SteamPlan($Project, [string]$StaticId, [string]$Title, [string]$Description) {
    $name = $Project.Directory.Name
    $record = $state[$StaticId]
    $changes = @{}
    $values = @{}
    [IO.File]::WriteAllText((Join-Path $previewRoot "$name.bbcode"), $Description, $utf8)
    $hash = Get-SteamTextHash $Description
    if ($record.descriptionSha256 -ne $hash) {
        $changes.Description = $Description
        $values.descriptionSha256 = $hash
    }
    if (!$DescriptionOnly) {
        if ($utf8.GetByteCount($Title) -ge 129) { throw "$name 工坊标题过长。" }
        if ($record.title -cne $Title) {
            $changes.Title = $Title
            $values.title = $Title
        }
        # Compare with the last published version first. A clock tick must not change the DLL.
        $compareVersion = if ($Batch) { $version } else { $record.version ?? $version }
        $content = New-SteamContent $Project $GameDir "$staging/compare" $compareVersion $Batch.Output
        $contentHash = Get-SteamContentHash $content
        $comparison = $previousHashes[$name] ?? $contentHash
        if ($record.contentSha256 -ne $comparison) {
            if ($compareVersion -ne $version) {
                $content = New-SteamContent $Project $GameDir "$staging/release" $version
                $contentHash = Get-SteamContentHash $content
            }
            $changes.Content = $content
            $values.contentSha256 = $contentHash
            $values.version = $version
        }
        $preview = Get-Item -LiteralPath (Join-Path $content 'preview.png')
        if (!$preview.Length -or $preview.Length -ge 1MB) { throw "$name 封面必须小于 1 MiB 且不能为空。" }
        $previewHash = (Get-FileHash -LiteralPath $preview.FullName).Hash
        if ($record.previewSha256 -ne $previewHash) {
            $changes.Preview = $preview.FullName
            $values.previewSha256 = $previewHash
        }
    }
    return @{ Changes = $changes; Values = $values }
}

function Invoke-SteamPublication($Project, [string]$StaticId, [string]$Title, [string]$Description) {
    $name = $Project.Directory.Name
    $record = $state[$StaticId]
    $plan = Get-SteamPlan $Project $StaticId $Title $Description
    if (!$record -and (!$Create -or $DescriptionOnly)) {
        Write-Host "[$name] 未绑定工坊条目。首次发布请用 -Create -Publish。"
        if (!$All -and $Publish) { throw "$name 没有工坊 ID。" }
        return
    }
    if ($DescriptionOnly -and $record.pending) { throw "$name 尚未完成首次上传，请先运行完整发布。" }
    if (!$plan.Changes.Count) {
        Write-Host "[$name] 无变化，跳过。"
        return
    }
    $target = if ($record) { $record.itemId } else { '新建条目' }
    $makePublic = !$Private
    if (!$record -or $record.pending) {
        # A plain retry must preserve an explicitly private first upload.
        if (!$Public -and !$Private) { $makePublic = $record.pendingPublic ?? $true }
        $target += $(if ($makePublic) { '（公开）' } else { '（私密）' })
    }
    Write-Host "[$name] $target → $($plan.Changes.Keys -join ', ')"
    if (!$Publish) { return }

    if (!$script:connected) {
        Connect-SteamWorkshop $GameDir
        $script:connected = $true
    }
    if (!$record) {
        $created = New-SteamItem
        $id = $created.m_nPublishedFileId.m_PublishedFileId.ToString()
        Write-Host "[$name] Steam 已分配 ID $id"
        # Persist the ID before uploading so an interrupted first upload can resume.
        $record = [ordered]@{ itemId = $id; pending = $true; pendingPublic = $makePublic }
        $state[$StaticId] = $record
        Save-SteamState
        if ($created.m_bUserNeedsToAcceptWorkshopLegalAgreement) {
            throw "请在 https://steamcommunity.com/sharedfiles/filedetails/?id=$id 接受工坊协议后重试。"
        }
    }
    else {
        Assert-SteamItemOwner $record.itemId
        if ($record.pending -and $record.pendingPublic -ne $makePublic) {
            $record.pendingPublic = $makePublic
            Save-SteamState
        }
    }
    $result = Submit-SteamUpdate $record.itemId $plan.Changes ([bool]$record.pending) $makePublic
    foreach ($key in $plan.Values.Keys) { $record[$key] = $plan.Values[$key] }
    $record.Remove('pending')
    $record.Remove('pendingPublic')
    Save-SteamState
    if ($Batch -and $plan.Changes.Content) {
        Set-Content -LiteralPath (Join-Path $Batch.Cache "$name.steam.txt") -Value "$($Batch.Inputs[$name]) $version", $record.contentSha256
    }
    $url = "https://steamcommunity.com/sharedfiles/filedetails/?id=$($record.itemId)"
    Write-Host "[$name] 已提交 $url"
    if ($result.m_bUserNeedsToAcceptWorkshopLegalAgreement) {
        throw "已上传，请到 $url 接受 Steam 工坊协议。"
    }
}

$projects = @(Get-ChildItem -LiteralPath $mods -Directory | ForEach-Object {
    $files = @(Get-ChildItem -LiteralPath $_.FullName -Filter '*.csproj' -File)
    if ($files.Count -gt 1) { throw "$_ 只能有一个模组项目。" }
    $files
})
if (!$All) {
    $Mod = [IO.Path]::TrimEndingDirectorySeparator($Mod)
    $directory = if (Test-Path -LiteralPath $Mod -PathType Container) {
        [IO.Path]::TrimEndingDirectorySeparator((Get-Item -LiteralPath $Mod).FullName)
    }
}

$null = New-Item -ItemType Directory -Path $previewRoot -Force
$lock = $null
if (!$Batch.Lock) {
    $lock = [IO.File]::Open((Join-Path $root 'dist/publish.lock'), 'OpenOrCreate', 'ReadWrite', 'None')
}
$connected = $false
$staging = Join-Path $previewRoot ([guid]::NewGuid().ToString('N'))
try {
    $state = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText($stateFile, $utf8)) -AsHashtable
    if ($state -isnot [System.Collections.IDictionary]) { throw "无效的 $stateFile。" }
    $ids = @{}
    foreach ($entry in $state.Values) {
        if ($entry.itemId -isnot [string] -or $entry.itemId -notmatch '^[1-9][0-9]*$' -or $ids.ContainsKey($entry.itemId)) {
            throw "工坊 ID 缺失、重复或无效，请检查 $stateFile。"
        }
        $ids[$entry.itemId] = $true
    }
    $seen = @{}
    $items = foreach ($project in $projects) {
        $header = [IO.File]::ReadAllText((Join-Path $project.Directory.FullName 'mod.yaml'), $utf8)
        if ($header -cnotmatch '(?m)^staticID: "(Ovoni[a-zA-Z0-9]+)"\r?$' -or $seen[$Matches[1]]) {
            throw "$project 的 staticID 无效或重复。"
        }
        $staticId = $Matches[1]
        $seen[$staticId] = $true
        if (!$All -and $project.Directory.Name -ne $Mod -and $project.Directory.FullName -ne $directory) { continue }
        if ($header -cnotmatch '(?m)^title: "([^"\r\n]+)"\r?$') { throw "$project 缺少标题。" }
        # Validate the whole batch before building or submitting the first item.
        $title = $Matches[1]
        try {
            $readme = [IO.File]::ReadAllText((Join-Path $project.Directory.FullName 'README.md'), $utf8)
            $description = ConvertTo-SteamDescription $readme $suffix
        }
        catch { throw "[$($project.Directory.Name)] $($_.Exception.Message)" }
        @{ Project = $project; StaticId = $staticId; Title = $title; Description = $description }
    }
    if (!$items) { throw "未找到模组，请用 ./scripts/build.ps1 -List 查看目录名。" }
    if (!$DescriptionOnly -or $Publish) {
        $GameDir = & "$PSScriptRoot/game-dir.ps1" -GameDir $GameDir
    }
    if (!$Publish) { Write-Host "仅预览，不连接 Steam。描述输出到 $previewRoot" }
    $previousHashes = @{}
    if ($Batch) {
        . "$PSScriptRoot/release-cache.ps1"
        $previousHashes = Get-PreviousSteamHashes $Batch $items $state $GameDir $staging
        if ($Publish -and (Assert-PushedBranch) -ne $Batch.Commit) { throw '构建期间提交发生变化，请重新发布。' }
    }
    foreach ($item in $items) { Invoke-SteamPublication @item }
}
finally {
    if ($connected) { Disconnect-SteamWorkshop }
    if ($lock) { $lock.Dispose() }
    if ((Split-Path -Parent ([IO.Path]::GetFullPath($staging))) -eq $previewRoot -and (Test-Path -LiteralPath $staging)) {
        Remove-Item -LiteralPath $staging -Recurse -Force
    }
}
