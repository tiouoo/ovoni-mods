[CmdletBinding()]
param(
    [string]$GameDir,
    [string]$Mod,
    [string]$OutputRoot,
    [switch]$InsToGame,
    [string]$Version,
    [switch]$NoSourceRevision,
    [switch]$Rebuild,
    [switch]$List,
    [switch]$Clean,
    [switch]$Detailed,
    [ValidateRange(1, 64)]
    [int]$MaxParallel = [Math]::Min(4, [Environment]::ProcessorCount)
)

$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/utf8.ps1"
$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$modsRoot = Join-Path $repositoryRoot 'src\Mods'
$defaultOutputRoot = Join-Path $repositoryRoot 'dist\mods'

# Explicit development builds and cleanup also need access to excluded projects.
if ($Mod -or $Clean) {
    $projects = @(
        Get-ChildItem -LiteralPath $modsRoot -Directory -ErrorAction Stop |
            ForEach-Object { Get-ChildItem -LiteralPath $_.FullName -Filter '*.csproj' -File }
    )
}
else {
    $projects = @(& "$PSScriptRoot/release-projects.ps1" -Build)
}

if ($List) {
    $projects | ForEach-Object { $_.Directory.Name }
    exit 0
}

if ($Mod) {
    $project = $projects | Where-Object { $_.Directory.Name -eq $Mod -or $_.BaseName -eq $Mod }
    if (-not $project) {
        throw "Unknown mod '$Mod'. Run .\scripts\build.ps1 -List to see available mods."
    }
    $projects = @($project)
}

if ($InsToGame) {
    if ($Clean -or $PSBoundParameters.ContainsKey('OutputRoot')) {
        throw '-InsToGame 不能与 -OutputRoot 或 -Clean 同时使用'
    }
    $documents = [Environment]::GetFolderPath('MyDocuments')
    if (!$documents) { throw '找不到当前用户的文档目录' }
    $OutputRoot = Join-Path $documents 'Klei/OxygenNotIncluded/mods/Local'
}

if ($Clean) {
    foreach ($project in $projects) {
        $modOutput = Join-Path $defaultOutputRoot $project.Directory.Name
        if (Test-Path -LiteralPath $modOutput) {
            Remove-Item -LiteralPath $modOutput -Recurse -Force
        }
    }
    exit 0
}

$candidateGameDir = & "$PSScriptRoot/game-dir.ps1" -GameDir $GameDir
$resolvedGameDir = (Resolve-Path -LiteralPath $candidateGameDir -ErrorAction Stop).Path
$managedDir = Join-Path $resolvedGameDir 'OxygenNotIncluded_Data\Managed'
foreach ($assembly in @('Assembly-CSharp.dll', '0Harmony.dll')) {
    $assemblyPath = Join-Path $managedDir $assembly
    if (-not (Test-Path -LiteralPath $assemblyPath -PathType Leaf)) {
        throw "Could not find $assemblyPath. Check -GameDir or ONI_GAME_DIR."
    }
}

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw 'The dotnet command is required to build a mod.'
}

$builds = foreach ($project in $projects) {
    $buildArguments = @(
        'msbuild', $project.FullName, '-restore', '-p:Configuration=Release', '-nologo',
        "-p:ONIGameDir=$resolvedGameDir", '-p:SkipGameDirectoryCheck=false'
    )
    if ($Detailed) {
        $buildArguments += @('-verbosity:minimal', '-clp:Summary')
    }
    else {
        $buildArguments += @('-verbosity:quiet', '-clp:NoSummary')
    }
    if ($Rebuild) {
        $buildArguments += '-t:Rebuild'
    }
    if ($OutputRoot) {
        $modOutput = [System.IO.Path]::GetFullPath((Join-Path $OutputRoot $project.Directory.Name))
        $buildArguments += "-p:ModOutputDir=$($modOutput.Replace('\', '/'))/"
    }
    if ($Version) {
        $buildArguments += "-p:Version=$Version"
    }
    if ($NoSourceRevision) {
        $buildArguments += '-p:IncludeSourceRevisionInInformationalVersion=false'
    }
    [pscustomobject]@{ Mod = $project.Directory.Name; Arguments = $buildArguments }
}

function Write-BuildLog($Lines) {
    if ($Detailed) {
        return $Lines
    }
    $Lines | Where-Object { $_ } | Select-Object -Unique
}

# publish.ps1 already runs one build per worker. Keep single builds synchronous.
if ($projects.Count -le 1 -or $MaxParallel -eq 1 -or $PSVersionTable.PSVersion.Major -lt 7) {
    foreach ($build in $builds) {
        $arguments = $build.Arguments
        $log = & dotnet @arguments 2>&1
        $code = $LASTEXITCODE
        Write-BuildLog $log
        if ($code -ne 0) {
            exit $code
        }
        Write-Output "[完成] $($build.Mod)"
    }
    return
}

Write-Output "正在构建 $($projects.Count) 个模组, 最多同时构建 $MaxParallel 个"
$failed = [System.Collections.Generic.List[string]]::new()
$builds | ForEach-Object -Parallel {
    $ErrorActionPreference = 'Stop'
    $build = $_
    try {
        $arguments = $build.Arguments
        $log = & dotnet @arguments 2>&1
        [pscustomobject]@{ Mod = $build.Mod; ExitCode = $LASTEXITCODE; Log = $log }
    }
    catch {
        [pscustomobject]@{ Mod = $build.Mod; ExitCode = 1; Log = $_.Exception.Message }
    }
} -ThrottleLimit $MaxParallel | ForEach-Object {
    if ($_.ExitCode -ne 0) {
        $failed.Add($_.Mod)
        Write-Output "[失败] $($_.Mod)"
    }
    else {
        Write-Output "[完成] $($_.Mod)"
    }
    Write-BuildLog $_.Log
}
if ($failed.Count -gt 0) {
    throw "构建失败: $($failed -join ', ')"
}
