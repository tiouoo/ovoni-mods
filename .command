# 并行安装到本地游戏目录, 自动跳过 docs/publish-exclusions.json 中的模组
./scripts/build.ps1 -MaxParallel 16 -InsToGame

# 以下命令仅供正式发布, 本地构建时不要执行
./scripts/publish.ps1 -MaxParallel 16

# Steam 发布命令, 仅供正式发布, 本地构建时不要执行
./scripts/publish-steam.ps1 -All -Publish -Create

# 预览 GitHub 和 Steam, 缓存构建结果
./scripts/publish-all.ps1 -MaxParallel 16

# 正式发布到 Steam 和 GitHub, 本地构建时不要执行
# 确认所有未绑定模组都需要在工坊公开新建时, 追加 -Create
./scripts/publish-all.ps1 -MaxParallel 16 -Publish -Create
