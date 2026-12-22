. "$PSScriptRoot/steam-package.ps1"

function Get-ReleaseInputs($Root, $GameDir, $Projects) {
    $sdk = dotnet --version
    if ($LASTEXITCODE) { throw '无法读取 .NET SDK 版本。' }
    $common = @($sdk, $GameDir, $Root)
    $common += Get-ChildItem "$GameDir/OxygenNotIncluded_Data/Managed/*.dll", "$Root/scripts/*.ps1" -File |
        Sort-Object FullName | ForEach-Object { "$($_.Name) $((Get-FileHash -LiteralPath $_.FullName).Hash)" }
    $files = @{}
    Get-ChildItem -LiteralPath "$Root/src" -File -Recurse -Force |
        Where-Object FullName -NotMatch '[/\\](bin|obj)[/\\]' | Sort-Object FullName | ForEach-Object {
            $path = [IO.Path]::GetRelativePath("$Root/src", $_.FullName).Replace('\', '/')
            $entry = "$path $((Get-FileHash -LiteralPath $_.FullName).Hash)"
            if ($path -match '^Mods/([^/]+)/') { $files[$Matches[1]] += @($entry) }
            else { $common += $entry }
        }
    $inputs = @{}
    foreach ($project in $Projects) {
        $name = $project.Directory.Name
        $entries = $common + $files[$name]
        # Include linked sources outside this mod (e.g. PiTweak's wire patches).
        [xml]$xml = [IO.File]::ReadAllText($project.FullName)
        foreach ($include in $xml.SelectNodes('//Compile[@Include]')) {
            foreach ($path in $include.Include.Split(';')) {
                if ($path.StartsWith('..')) {
                    $entries += (Get-FileHash -LiteralPath (Join-Path $project.Directory.FullName $path)).Hash
                }
            }
        }
        $inputs[$name] = Get-SteamTextHash ($entries -join "`n")
    }
    return $inputs
}

function Initialize-ReleaseCache($Batch, $Root, $GameDir, $Projects, $BuildTime) {
    $Batch.Cache = Join-Path $Root 'dist/publish-cache'
    $null = New-Item -ItemType Directory -Path $Batch.Cache -Force
    $Batch.Inputs = Get-ReleaseInputs $Root $GameDir $Projects
    $key = Get-SteamTextHash (($Batch.Inputs.Values | Sort-Object) -join "`n")
    $stamp = Join-Path $Batch.Cache 'batch.txt'
    if (!$Batch.Rebuild -and (Test-Path -LiteralPath $stamp)) {
        $savedKey, $time = Get-Content -LiteralPath $stamp
        $savedTime = [DateTimeOffset]::MinValue
        if ($savedKey -eq $key -and [DateTimeOffset]::TryParse($time, [ref]$savedTime)) {
            return $savedTime
        }
    }
    Set-Content -LiteralPath $stamp -Value $key, $BuildTime.ToString('o')
    return $BuildTime
}

function Copy-ReleaseBuild($Batch, $Project, $GameDir, $Version, $Destination, $LogFile) {
    $name = $Project.Directory.Name
    $output = Join-Path $Batch.Cache $name
    $stamp = Join-Path $Batch.Cache "$name.txt"
    $key = "$($Batch.Inputs[$name]) $Version"
    $hit = !$Batch.Rebuild -and (Test-Path -LiteralPath $stamp) -and (Test-Path -LiteralPath $output) -and
        ([string](Get-Content -LiteralPath $stamp -Raw)).Trim() -eq "$key $(Get-SteamContentHash $output)"
    if ($hit) {
        "[$name] 命中构建缓存 $Version" | Out-File -LiteralPath $LogFile -Encoding utf8BOM
    }
    else {
        if (Test-Path -LiteralPath $output) {
            Get-ChildItem -LiteralPath $output -File -Recurse -Force | Remove-Item -Force
        }
        & "$PSScriptRoot/build.ps1" -GameDir $GameDir -Mod $name -Rebuild -NoSourceRevision -OutputRoot $Batch.Cache -Version $Version -Detailed *>&1 |
            Out-File -LiteralPath $LogFile -Encoding utf8BOM -Width 4096
        if ($LASTEXITCODE) { throw "[$name] 构建失败。" }
        Set-Content -LiteralPath $stamp -Value "$key $(Get-SteamContentHash $output)"
    }
    Copy-Item -LiteralPath $output -Destination $Destination -Recurse -Force
    return $hit
}

# A Steam hash includes the DLL version. Only reconstruct the old version when
# there is no known hash for these inputs at that version.
function Get-PreviousSteamHashes($Batch, $Items, $State, $GameDir, $Staging) {
    $hashes = @{}
    $pending = @(foreach ($item in $Items) {
        $record = $State[$item.StaticId]
        if (!$record.version -or !$record.contentSha256 -or $record.version -eq $Batch.Version) { continue }
        $name = $item.Project.Directory.Name
        $stamp = Join-Path $Batch.Cache "$name.steam.txt"
        $key = "$($Batch.Inputs[$name]) $($record.version)"
        if (!$Batch.Rebuild -and (Test-Path -LiteralPath $stamp)) {
            $savedKey, $hash = Get-Content -LiteralPath $stamp
            if ($savedKey -eq $key -and $hash -match '^[0-9A-F]{64}$') {
                $hashes[$name] = $hash
                continue
            }
        }
        @{ Project = $item.Project; Version = $record.version; Stamp = $stamp; Key = $key }
    })
    Write-Host "需要按工坊旧版本比对构建 $($pending.Count) 个模组。"
    $helper = Join-Path $PSScriptRoot 'steam-package.ps1'
    $results = @($pending | ForEach-Object -Parallel {
        $ErrorActionPreference = 'Stop'
        . $using:helper
        $content = New-SteamContent $_.Project $using:GameDir "$using:Staging/previous" $_.Version
        $hash = Get-SteamContentHash $content
        Set-Content -LiteralPath $_.Stamp -Value $_.Key, $hash
        @{ Name = $_.Project.Directory.Name; Hash = $hash }
    } -ThrottleLimit $Batch.MaxParallel)
    if ($results.Count -ne $pending.Count) { throw '工坊内容比对失败，已停止发布。' }
    foreach ($result in $results) { $hashes[$result.Name] = $result.Hash }
    return $hashes
}
