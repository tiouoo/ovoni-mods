#Requires -Version 7.0

[CmdletBinding()]
param(
    [string]$GameDir,
    [string]$Repository,
    [ValidateRange(1, 64)]
    [int]$MaxParallel = [Math]::Min(4, [Environment]::ProcessorCount),
    [switch]$PackageOnly,
    [Parameter(DontShow)][hashtable]$Batch,
    [DateTimeOffset]$BuildTime = [DateTimeOffset]::UtcNow
)

$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/utf8.ps1"
$PSNativeCommandUseErrorActionPreference = $false
$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$releaseRoot = Join-Path $repositoryRoot 'dist/release'
$releaseTag = 'publish'
. "$PSScriptRoot/changelog.ps1"

# Freeze one version for all builds, manifests and the GitHub release.
$releaseVersion = & "$PSScriptRoot/release-version.ps1" -BuildTime $BuildTime

function Invoke-Tool {
    param([string]$Command, [string[]]$Arguments)

    $result = & $Command @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$Command failed with exit code $LASTEXITCODE. Arguments: $($Arguments -join ' ')"
    }
    return $result
}

function Publish-ModRelease {
    param([object[]]$Packages, [string]$NotesFile, [string]$PreviousId)

    # Editing an existing release preserves published_at. Stage all ZIPs before replacing it.
    $draftTag = "$releaseTag-draft-$([guid]::NewGuid().ToString('N'))"
    $releases = "repos/$Repository/releases"
    # GitHub normalizes special characters in filenames. Use path#label to keep download URLs stable.
    $uploadRoot = Join-Path $releaseRoot 'upload'
    New-Item -ItemType Directory -Path $uploadRoot -Force | Out-Null
    try {
        $uploads = foreach ($package in $Packages) {
            $path = Join-Path $uploadRoot "$($package.Mod).zip"
            Copy-Item -LiteralPath (Join-Path $assetRoot $package.ZipName) -Destination $path
            "$path#$($package.ZipName)"
        }
        Invoke-Tool gh (@('release', 'create', $draftTag, '--draft', '--target', $targetBranch,
            '--repo', $Repository, '--title', "v$releaseVersion", '--notes-file', $NotesFile) + $uploads) | Out-Host
    }
    finally {
        Get-ChildItem -LiteralPath $uploadRoot -Filter '*.zip' -File | Remove-Item
    }
    $draft = Invoke-Tool gh @('release', 'view', $draftTag, '--repo', $Repository,
        '--json', 'databaseId,isDraft,assets') | ConvertFrom-Json
    if (!$draft.isDraft -or !$draft.databaseId -or $draft.assets.Count -ne $Packages.Count) {
        throw "无法确认草稿 $draftTag 的附件列表，已停止发布。"
    }
    foreach ($package in $Packages) {
        $uploaded = $draft.assets | Where-Object name -CEQ "$($package.Mod).zip"
        $hash = (Get-FileHash -LiteralPath (Join-Path $assetRoot $package.ZipName)).Hash
        if ($uploaded.state -ne 'uploaded' -or $uploaded.label -cne $package.ZipName -or $uploaded.digest -ne "sha256:$hash") {
            throw "草稿 $draftTag 的 $($package.ZipName) 校验失败，已停止发布。"
        }
    }

    if ($PreviousId) {
        $current = Invoke-Tool gh @('api', "$releases/tags/$releaseTag",
            '--jq', '{id, immutable, extra: [.assets[].name | select(endswith(".zip") | not)]}') | ConvertFrom-Json
        if ($current.id -ne $PreviousId -or $current.immutable -or $current.extra.Count) {
            throw '现有 Release 已变化、禁止修改或包含非 ZIP 附件，已保留原发布和新草稿。'
        }
        # Delete only the release object. Keep the tag as the comparison base until publication succeeds.
        Invoke-Tool gh @('api', '--method', 'DELETE', "$releases/$PreviousId") | Out-Null
    }
    $publishedAt = Invoke-Tool gh @('api', '--method', 'PATCH', "$releases/$($draft.databaseId)",
        '-f', "tag_name=$releaseTag", '-F', 'draft=false', '-f', 'make_latest=true', '--jq', '.published_at')
    Invoke-Tool gh @('api', '--method', 'PATCH', "repos/$Repository/git/refs/tags/$releaseTag",
        '-f', "sha=$commit", '-F', 'force=true') | Out-Null
    Write-Host "Published $repoUrl/releases/tag/$releaseTag at $publishedAt"
}

foreach ($command in @('git', 'dotnet')) {
    if (-not (Get-Command $command -ErrorAction SilentlyContinue)) {
        throw "Install '$command' before running this script."
    }
}
if (-not $PackageOnly) {
    if (-not (Get-Command gh -ErrorAction SilentlyContinue)) {
        throw 'Install GitHub CLI (winget install --id GitHub.cli), then run gh auth login.'
    }
    Invoke-Tool gh @('auth', 'status', '--hostname', 'github.com') | Out-Host
}

$GameDir = & "$PSScriptRoot/game-dir.ps1" -GameDir $GameDir
$GameDir = (Resolve-Path -LiteralPath $GameDir).Path
foreach ($assembly in @('Assembly-CSharp.dll', 'Assembly-CSharp-firstpass.dll', 'UnityEngine.CoreModule.dll', 'netstandard.dll', '0Harmony.dll')) {
    if (-not (Test-Path -LiteralPath (Join-Path $GameDir "OxygenNotIncluded_Data/Managed/$assembly") -PathType Leaf)) {
        throw "Missing game assembly '$assembly' under '$GameDir'."
    }
}

Push-Location $repositoryRoot
$publishLock = $null
try {
    New-Item -ItemType Directory -Path (Join-Path $repositoryRoot 'dist') -Force | Out-Null
    # Keep simultaneous publishers from overwriting the same build output.
    $publishLock = [System.IO.File]::Open(
        (Join-Path $repositoryRoot 'dist/publish.lock'),
        [System.IO.FileMode]::OpenOrCreate,
        [System.IO.FileAccess]::ReadWrite,
        [System.IO.FileShare]::None
    )

    $commit = Invoke-Tool git @('rev-parse', 'HEAD')
    $targetBranch = Invoke-Tool git @('branch', '--show-current')
    if (-not $targetBranch) {
        throw 'Check out a named branch before publishing so GitHub can create the release from that branch.'
    }
    if (-not $Repository) {
        $remoteUrl = Invoke-Tool git @('remote', 'get-url', 'origin')
        if ($remoteUrl -notmatch '^https://github\.com/(?<repo>[^/]+/[^/]+?)(?:\.git)?/?$|^git@github\.com:(?<repo>[^/]+/[^/]+?)(?:\.git)?$') {
            throw 'Pass -Repository owner/repo for a GitHub repository.'
        }
        $Repository = $Matches.repo
    }
    if ($Repository -notmatch '^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$') {
        throw 'Repository must have the form owner/repo.'
    }
    if (!$PackageOnly) {
        # Resolve renamed repositories before sending write requests.
        $Repository = Invoke-Tool gh @('api', "repos/$Repository", '--jq', '.full_name')
    }
    $repoUrl = "https://github.com/$Repository"
    $dirty = @(Invoke-Tool git @('status', '--porcelain', '--untracked-files=normal')).Count -gt 0
    if ($dirty) {
        Write-Warning 'The working tree contains local changes. The release notes will record this alongside the HEAD commit.'
    }

    $previousCommit = $null
    $existingRelease = $null
    if ($PackageOnly) {
        $tag = Invoke-Tool git @('tag', '--list', $releaseTag)
        if ($tag) {
            $previousCommit = Invoke-Tool git @('rev-parse', "refs/tags/$releaseTag^{commit}")
        }
    }
    else {
        $existingRelease = Invoke-Tool gh @(
            'api', "repos/$Repository/releases?per_page=100", '--paginate',
            '--jq', '.[] | select(.tag_name == "publish" and .draft == false) | .id'
        )
        if ((Invoke-Tool git @('rev-parse', '--is-shallow-repository')) -eq 'true') {
            Invoke-Tool git @('fetch', '--unshallow', 'origin') | Out-Host
        }
        $remoteTag = Invoke-Tool git @('ls-remote', "$repoUrl.git", "refs/tags/$releaseTag")
        if ($remoteTag) {
            Invoke-Tool git @('fetch', '--no-tags', "$repoUrl.git", "+refs/tags/${releaseTag}:refs/oni-publish/previous") | Out-Host
            $previousCommit = Invoke-Tool git @('rev-parse', 'refs/oni-publish/previous^{commit}')
        }
    }

    if ($PackageOnly -and (Invoke-Tool git @('rev-parse', '--is-shallow-repository')) -eq 'true') {
        Write-Warning 'This is a shallow checkout. The preview changelog only includes locally available history.'
    }

    $projects = @(
        Get-ChildItem -LiteralPath (Join-Path $repositoryRoot 'src/Mods') -Directory |
            ForEach-Object {
                $modProjects = @(Get-ChildItem -LiteralPath $_.FullName -Filter '*.csproj' -File)
                if ($modProjects.Count -gt 1) {
                    throw "Expected one project in '$($_.FullName)'."
                }
                $modProjects
            }
    )
    if ($projects.Count -eq 0) {
        throw 'No mod projects were found under src/Mods.'
    }

    # Clear files under this fixed dist directory while allowing open directory views.
    if (Test-Path -LiteralPath $releaseRoot) {
        Get-ChildItem -LiteralPath $releaseRoot -Recurse -File -Force |
            Remove-Item -Force
    }
    $outputRoot = Join-Path $releaseRoot 'mods'
    $assetRoot = Join-Path $releaseRoot 'assets'
    $logRoot = Join-Path $releaseRoot 'logs'
    New-Item -ItemType Directory -Path $outputRoot, $assetRoot, $logRoot -Force | Out-Null
    $buildScript = Join-Path $PSScriptRoot 'build.ps1'
    $cacheScript = Join-Path $PSScriptRoot 'release-cache.ps1'
    if ($Batch) {
        . $cacheScript
        $BuildTime = Initialize-ReleaseCache $Batch $repositoryRoot $GameDir $projects $BuildTime
        $releaseVersion = & "$PSScriptRoot/release-version.ps1" -BuildTime $BuildTime
        $Batch.Version = $releaseVersion
        $Batch.Output = $outputRoot
        $Batch.Lock = $publishLock
    }

    Write-Host "Build time $($BuildTime.ToOffset([TimeSpan]::FromHours(8)).ToString('o')), version $releaseVersion."
    Write-Host "Packaging $($projects.Count) mod(s), parallel limit $MaxParallel."
    $results = @($projects | ForEach-Object -Parallel {
        $ErrorActionPreference = 'Stop'
        $project = $_
        $name = $project.Directory.Name
        $logFile = Join-Path $using:logRoot "$name.log"
        try {
            $cached = $false
            if ($using:Batch) {
                . $using:cacheScript
                $cached = Copy-ReleaseBuild $using:Batch $project $using:GameDir $using:releaseVersion $using:outputRoot $logFile
            }
            else {
                & $using:buildScript -GameDir $using:GameDir -Mod $name -Rebuild -OutputRoot $using:outputRoot -Version $using:releaseVersion -Detailed *>&1 |
                    Out-File -LiteralPath $logFile -Encoding utf8BOM -Width 4096
                if ($LASTEXITCODE -ne 0) {
                    throw "Build exited with code $LASTEXITCODE."
                }
            }

            $modOutput = Join-Path $using:outputRoot $name
            [xml]$projectXml = [IO.File]::ReadAllText($project.FullName, [Text.UTF8Encoding]::new($false, $true))
            $assemblyName = [string]$projectXml.Project.PropertyGroup.AssemblyName
            foreach ($file in @("$assemblyName.dll", 'mod.yaml', 'mod_info.yaml', 'README.md')) {
                if (-not (Test-Path -LiteralPath (Join-Path $modOutput $file) -PathType Leaf)) {
                    throw "Missing package file '$file'."
                }
            }
            $assemblyPath = Join-Path $modOutput "$assemblyName.dll"
            $assemblyVersion = [Reflection.AssemblyName]::GetAssemblyName($assemblyPath).Version.ToString()
            if ($assemblyVersion -ne $using:releaseVersion) {
                throw "Expected $assemblyName.dll version $using:releaseVersion, got $assemblyVersion."
            }
            $manifestPath = Join-Path $modOutput 'mod_info.yaml'
            $manifest = [IO.File]::ReadAllText($manifestPath, [Text.UTF8Encoding]::new($false, $true))
            $versionField = [regex]::new('(?m)^version:[^\r\n]*')
            if ($versionField.Matches($manifest).Count -ne 1) {
                throw 'Expected exactly one version field in mod_info.yaml.'
            }
            $manifest = $versionField.Replace($manifest, ('version: "{0}"' -f $using:releaseVersion))
            [System.IO.File]::WriteAllText($manifestPath, $manifest, [System.Text.UTF8Encoding]::new($false))

            $header = Get-Content -LiteralPath (Join-Path $modOutput 'mod.yaml') -Raw -Encoding utf8
            if ($header -cnotmatch '(?m)^title: "Ovoni (?<title>[^"\r\n]+) \([^)\r\n]+\)"\r?$') {
                throw 'Expected title: "Ovoni 中文名 (英文名)" in mod.yaml.'
            }
            $zipName = "($($Matches.title))$name.zip"
            if ($zipName.IndexOfAny([IO.Path]::GetInvalidFileNameChars()) -ge 0) {
                throw "Invalid ZIP filename '$zipName' from mod.yaml."
            }
            $zipPath = Join-Path $using:assetRoot $zipName
            $archive = [System.IO.Compression.ZipFile]::Open($zipPath, [System.IO.Compression.ZipArchiveMode]::Create)
            try {
                Get-ChildItem -LiteralPath $modOutput -Recurse -File |
                    Where-Object Extension -NE '.pdb' |
                    ForEach-Object {
                        $relativePath = [System.IO.Path]::GetRelativePath($modOutput, $_.FullName).Replace('\', '/')
                        [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
                            $archive, $_.FullName, "$name/$relativePath", [System.IO.Compression.CompressionLevel]::Optimal
                        ) | Out-Null
                    }
            }
            finally {
                $archive.Dispose()
            }
            [pscustomobject]@{ Mod = $name; ZipName = $zipName; Success = $true; Cached = $cached; Error = ''; Log = $logFile }
        }
        catch {
            [pscustomobject]@{ Mod = $name; Success = $false; Error = $_.Exception.Message; Log = $logFile }
        }
    } -ThrottleLimit $MaxParallel)
    $results | Format-Table Mod, Success, Error, Log -AutoSize | Out-Host
    if ($Batch) { Write-Host "构建缓存命中 $(@($results | Where-Object Cached).Count)/$($projects.Count)" }
    if (@($results | Where-Object { -not $_.Success }).Count -gt 0) {
        throw "Some mods failed. See build logs in '$logRoot'."
    }

    $range = if ($previousCommit) { "$previousCommit..$commit" } else { $commit }
    $noteParams = @{
        Commit = $commit
        PreviousCommit = $previousCommit
        RepoUrl = $repoUrl
        Dirty = $dirty
        Changes = @(Get-ChangelogCommits $range)
    }
    $body = @(New-ReleaseNotes @noteParams)
    $notes = @('# 更新日志', '') + $body
    if ($previousCommit) {
        $notes += @('', "[完整对比]($repoUrl/compare/$previousCommit...$commit)")
    }
    $notesFile = Join-Path $releaseRoot 'RELEASE_CHANGELOG.md'
    [System.IO.File]::WriteAllLines($notesFile, $notes, [System.Text.UTF8Encoding]::new($false))
    Write-Host "Packages and release notes are ready in '$releaseRoot'."
    if (!$PackageOnly) {
        $archive = New-ChangelogArchive -Repository $Repository -Version $releaseVersion -Notes @(New-ReleaseNotes @noteParams -Archive)
    }
    if ($Batch) {
        & "$PSScriptRoot/publish-steam.ps1" -All -GameDir $GameDir -Batch $Batch -Create:$Batch.Create -Publish:(!$PackageOnly)
        if (!$PackageOnly -and (Assert-PushedBranch) -ne $commit) { throw 'Steam 发布期间提交发生变化，已停止 GitHub 发布。' }
    }
    if ($PackageOnly) { return }
    Publish-ModRelease -Packages $results -NotesFile $notesFile -PreviousId $existingRelease
    if ($archive) {
        Publish-ChangelogArchive -Archive $archive -Version $releaseVersion -OutputDirectory $releaseRoot
    }
}
finally {
    if ($publishLock) {
        $publishLock.Dispose()
    }
    Pop-Location
}
