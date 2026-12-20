#requires -Version 7.3
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$')]
    [string]$Version
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$output = Join-Path $root 'dist/nuget'

foreach ($id in 'Ovoni.Common', 'Ovoni.UI', 'Ovoni.Options') {
    $source = Join-Path $root "src/$id"
    $stage = [IO.Directory]::CreateTempSubdirectory('ovoni-').FullName
    try {
        # NuGet 自动导入同名 .targets, 让分部类和模组一起编译。
        $build = New-Item -ItemType Directory -Path "$stage/buildTransitive/net48" -Force
        $items = "$source/$id.projitems"
        Copy-Item -LiteralPath $items -Destination "$build/$id.targets"
        $project = [xml](Get-Content -LiteralPath $items -Raw)
        $files = $project.SelectNodes('//*[local-name()="Compile" or local-name()="EmbeddedResource" or local-name()="None"]/@Include').Value
        if (!$files) { throw "$id 未声明共享源码" }
        foreach ($include in $files) {
            $file = $include.Replace('$(MSBuildThisFileDirectory)', '')
            Copy-Item -LiteralPath "$source/$file" -Destination $build
        }

        # 用空标记声明目标框架, 不分发游戏程序集。
        New-Item -ItemType File -Path "$stage/lib/net48/_._" -Force | Out-Null
        Copy-Item -LiteralPath "$root/.github/nuget/$id.nuspec", "$root/.github/nuget/README.md" -Destination $stage
        dotnet pack "$stage/$id.nuspec" --version $Version --output $output
        if ($LASTEXITCODE -ne 0) { throw "$id 打包失败" }

        $package = [IO.Compression.ZipFile]::OpenRead("$output/$id.$Version.nupkg")
        try {
            $manifest = [xml]::new()
            $manifest.Load($package.GetEntry("$id.nuspec").Open())
            $metadata = $manifest.package.metadata
            if ($metadata.id -ne $id -or $metadata.version -ne $Version) {
                throw "$id 包标识或版本错误"
            }
            if ($id -ne 'Ovoni.Common') {
                $expected = if ($id -eq 'Ovoni.Options') { 'Ovoni.UI' } else { 'Ovoni.Common' }
                $dependency = $metadata.dependencies.group.dependency
                if ($dependency.id -ne $expected -or $dependency.version -ne "[$Version]") {
                    throw "$id 必须精确依赖 $expected [$Version]"
                }
            }
        }
        finally {
            $package.Dispose()
        }
    }
    finally {
        Remove-Item -LiteralPath $stage -Recurse -Force
    }
}
