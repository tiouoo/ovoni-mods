# 并行构建全部模组到本地游戏目录, 不发布
./scripts/build.ps1 -MaxParallel 4 -GameDir 'D:/SteamLibrary/steamapps/common/OxygenNotIncluded' -OutputRoot (Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Klei/OxygenNotIncluded/mods/Local')

# 以下命令仅供正式发布, 本地构建时不要执行
./scripts/publish.ps1 -GameDir 'D:/SteamLibrary/steamapps/common/OxygenNotIncluded'
