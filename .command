# 并行构建全部模组到本地游戏目录, 不发布
./scripts/build.ps1 -MaxParallel 8 -OutputRoot (Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Klei/OxygenNotIncluded/mods/Local')

# 以下命令仅供正式发布, 本地构建时不要执行
./scripts/publish.ps1 -MaxParallel 8

# Steam 发布命令, 仅供正式发布, 本地构建时不要执行
./scripts/publish-steam.ps1 -All -Publish -Create
