[CmdletBinding()]
param(
    [string]$GameDir,
    [string]$Mod,
    [string]$OutputRoot,
    [string]$Version,
    [switch]$Rebuild,
    [switch]$List,
    [switch]$Clean
)

$ErrorActionPreference = 'Stop'
$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$modsRoot = Join-Path $repositoryRoot 'src\Mods'
$defaultOutputRoot = Join-Path $repositoryRoot 'dist\mods'

$projects = @(
    Get-ChildItem -LiteralPath $modsRoot -Directory -ErrorAction Stop |
        ForEach-Object { Get-ChildItem -LiteralPath $_.FullName -Filter '*.csproj' -File }
)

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

if ($Clean) {
    foreach ($project in $projects) {
        $modOutput = Join-Path $defaultOutputRoot $project.Directory.Name
        if (Test-Path -LiteralPath $modOutput) {
            Remove-Item -LiteralPath $modOutput -Recurse -Force
        }
    }
    exit 0
}

$candidateGameDir = $GameDir
if (-not $candidateGameDir) {
    $candidateGameDir = $env:ONI_GAME_DIR
}
if (-not $candidateGameDir) {
    throw 'Set ONI_GAME_DIR or pass -GameDir before building a mod.'
}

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

foreach ($project in $projects) {
    $buildArguments = @(
        'build', $project.FullName, '--configuration', 'Release', '--nologo',
        "-p:ONIGameDir=$resolvedGameDir", '-p:SkipGameDirectoryCheck=false'
    )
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
    & dotnet @buildArguments
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }
}
