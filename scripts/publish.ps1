#Requires -Version 7.0

[CmdletBinding()]
param(
    [string]$GameDir = $env:ONI_GAME_DIR,
    [string]$Repository,
    [ValidateRange(1, 64)]
    [int]$MaxParallel = [Math]::Min(4, [Environment]::ProcessorCount),
    [switch]$PackageOnly,
    [DateTimeOffset]$BuildTime = [DateTimeOffset]::UtcNow
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$releaseRoot = Join-Path $repositoryRoot 'dist/release'
$releaseTag = 'publish'

# Freeze one version for all builds, manifests and the GitHub release.
$epoch = [DateTimeOffset]::ParseExact('2026-12-12T00:00:00+08:00', 'yyyy-MM-ddTHH:mm:sszzz', [Globalization.CultureInfo]::InvariantCulture)
$elapsed = $BuildTime - $epoch
if ($elapsed.Ticks -lt 0) {
    throw 'BuildTime must be on or after 2026-12-12T00:00:00+08:00.'
}
if ($elapsed.Days -gt 65534) {
    throw 'The rolling version exceeds the .NET assembly version limit.'
}
$releaseVersion = '0.{0}.{1}.{2}' -f $elapsed.Days, $elapsed.Hours, $elapsed.Minutes

function Invoke-Tool {
    param([string]$Command, [string[]]$Arguments)

    $result = & $Command @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$Command failed with exit code $LASTEXITCODE. Arguments: $($Arguments -join ' ')"
    }
    return $result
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

if (-not $GameDir) {
    throw 'Set ONI_GAME_DIR or pass -GameDir with your Oxygen Not Included installation directory.'
}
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
            '--jq', '.[] | select(.tag_name == "publish") | .id'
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

    Write-Host "Build time $($BuildTime.ToOffset($epoch.Offset).ToString('o')), version $releaseVersion."
    Write-Host "Rebuilding $($projects.Count) mod(s), parallel limit $MaxParallel."
    $results = @($projects | ForEach-Object -Parallel {
        $ErrorActionPreference = 'Stop'
        $project = $_
        $name = $project.Directory.Name
        $logFile = Join-Path $using:logRoot "$name.log"
        try {
            & $using:buildScript -GameDir $using:GameDir -Mod $name -Rebuild -OutputRoot $using:outputRoot -Version $using:releaseVersion *> $logFile
            if ($LASTEXITCODE -ne 0) {
                throw "Build exited with code $LASTEXITCODE."
            }

            $modOutput = Join-Path $using:outputRoot $name
            [xml]$projectXml = Get-Content -LiteralPath $project.FullName -Raw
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
            $manifest = Get-Content -LiteralPath $manifestPath -Raw
            $versionField = [regex]::new('(?m)^version:[^\r\n]*')
            if ($versionField.Matches($manifest).Count -ne 1) {
                throw 'Expected exactly one version field in mod_info.yaml.'
            }
            $manifest = $versionField.Replace($manifest, ('version: "{0}"' -f $using:releaseVersion))
            [System.IO.File]::WriteAllText($manifestPath, $manifest, [System.Text.UTF8Encoding]::new($false))

            $zipPath = Join-Path $using:assetRoot "$name.zip"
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
            [pscustomobject]@{ Mod = $name; Success = $true; Error = ''; Log = $logFile }
        }
        catch {
            [pscustomobject]@{ Mod = $name; Success = $false; Error = $_.Exception.Message; Log = $logFile }
        }
    } -ThrottleLimit $MaxParallel)
    $results | Format-Table Mod, Success, Error, Log -AutoSize | Out-Host
    if (@($results | Where-Object { -not $_.Success }).Count -gt 0) {
        throw "Some mods failed. See build logs in '$logRoot'."
    }

    $range = $commit
    $notes = [System.Collections.Generic.List[string]]::new()
    $notes.Add('# Change log')
    $notes.Add('')
    $notes.Add("Commit [$($commit.Substring(0, 7))]($repoUrl/commit/$commit)")
    if ($dirty) {
        $notes.Add('')
        $notes.Add('Built from a working tree containing local changes beyond this commit.')
    }
    $notes.Add('')
    if ($previousCommit) {
        $range = "$previousCommit..$commit"
        $notes.Add("Commits since the previous release — $(Invoke-Tool git @('rev-list', '--count', $range))")
    }
    else {
        $notes.Add("Commits in the first release — $(Invoke-Tool git @('rev-list', '--count', $range))")
    }
    $notes.Add('')
    $changes = @(Invoke-Tool git @('log', '--no-merges', "--format=- %s ([%h]($repoUrl/commit/%H))", $range))
    if ($changes.Count -gt 0) {
        $notes.AddRange([string[]]$changes)
    }
    else {
        $notes.Add('No new commits in this release.')
    }
    if ($previousCommit) {
        $notes.Add('')
        $notes.Add("[Full comparison]($repoUrl/compare/$previousCommit...$commit)")
    }
    $notesFile = Join-Path $releaseRoot 'RELEASE_CHANGELOG.md'
    [System.IO.File]::WriteAllLines($notesFile, $notes, [System.Text.UTF8Encoding]::new($false))
    Write-Host "Packages and release notes are ready in '$releaseRoot'."
    if ($PackageOnly) {
        return
    }

    $assets = @(Get-ChildItem -LiteralPath $assetRoot -Filter '*.zip' -File)
    $releaseArguments = @('--repo', $Repository)
    if ($existingRelease) {
        $previousAssets = @(Invoke-Tool gh (@('release', 'view', $releaseTag, '--json', 'assets', '--jq', '.assets[].name') + $releaseArguments))
        Invoke-Tool gh (@('release', 'upload', $releaseTag, '--clobber') + $assets.FullName + $releaseArguments) | Out-Host
        foreach ($asset in $previousAssets) {
            if ($asset.EndsWith('.zip') -and $asset -notin $assets.Name) {
                Invoke-Tool gh (@('release', 'delete-asset', $releaseTag, $asset, '--yes') + $releaseArguments) | Out-Host
            }
        }
        Invoke-Tool gh (@('release', 'edit', $releaseTag, '--title', "v$releaseVersion", '--notes-file', $notesFile, '--latest') + $releaseArguments) | Out-Host
    }
    else {
        Invoke-Tool gh (@('release', 'create', $releaseTag, '--target', $targetBranch, '--title', "v$releaseVersion", '--notes-file', $notesFile, '--latest') + $assets.FullName + $releaseArguments) | Out-Host
    }

    # GitHub CLI uses its own login to move the tag, including on HTTPS checkouts.
    Invoke-Tool gh @('api', '--method', 'PATCH', "repos/$Repository/git/refs/tags/$releaseTag", '-f', "sha=$commit", '-F', 'force=true') | Out-Null
    Write-Host "Published $repoUrl/releases/tag/$releaseTag"
}
finally {
    if ($publishLock) {
        $publishLock.Dispose()
    }
    Pop-Location
}
