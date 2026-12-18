# 构建与本地安装

## 构建

需要 PowerShell, .NET SDK 和本机的缺氧安装. 游戏目录指 `OxygenNotIncluded.exe` 所在目录, 编译引用取自其 `OxygenNotIncluded_Data/Managed/`, 目标框架为 `net48`

在仓库根目录运行

1. 用 `./scripts/build.ps1 -List` 列出模组
2. 设置游戏目录, 执行 `$env:ONI_GAME_DIR = 'D:/SteamLibrary/steamapps/common/OxygenNotIncluded'` (替换为本机路径)
3. 构建全部模组可运行 `./scripts/build.ps1`
4. 构建指定模组可运行 `./scripts/build.ps1 -Mod directional-transfer-arm`

`-List` 无需游戏目录. 构建使用 Release 配置, 可用 `-GameDir` 指定游戏目录, `-Mod` 接受目录名或不带扩展名的项目名

## 产物与安装

产物在 `dist/mods/<模组目录>/`, 包含模组 DLL, 两个 YAML 清单和 README. 游戏, Unity 和 Harmony 程序集由游戏提供

1. 退出游戏
2. 将整个模组目录复制到 Windows 文档目录下的 `Klei/OxygenNotIncluded/mods/Local/`
3. 启动游戏, 在主菜单的模组列表中启用模组

## 更新日志

正式发布成功后, 脚本将版本号、基准提交和改动明细写入[根目录更新日志](../changelog.md), 最新版本排在前面. 提交数量和完整对比仅在 Release 和发布预览中显示. 普通提交和 `-PackageOnly` 不改写根目录日志. 更新后的日志可随下次改动一起提交和推送.

## 本机一键发布

[发布脚本](../scripts/publish.ps1) 使用本机游戏程序集, 每次重新编译全部模组并分别打包为 ZIP, 再上传到 GitHub 的 `publish` Release. Release 名称为 `v版本号`, 发布说明标题为 `更新日志`. 需要 PowerShell 7, .NET SDK, Git 和 GitHub CLI. 可用 `winget install --id GitHub.cli` 安装 GitHub CLI, 然后执行 `gh auth login` 和 `gh auth setup-git`, 登录具有目标仓库 contents 写入权限的账户.

在仓库根目录使用 PowerShell 7 运行

```powershell
# 首次可只构建和打包, 检查 dist/release/ 下的产物和发布说明
./scripts/publish.ps1 -GameDir 'D:/SteamLibrary/steamapps/common/OxygenNotIncluded' -PackageOnly

# 构建、打包并发布, 也可预先设置 ONI_GAME_DIR 后省略 -GameDir
./scripts/publish.ps1 -GameDir 'D:/SteamLibrary/steamapps/common/OxygenNotIncluded'

# 指定最多同时构建及打包的模组数
./scripts/publish.ps1 -MaxParallel 4

# 试打包与正式发布共用一个版本号 (已设置 ONI_GAME_DIR)
$buildTime = [DateTimeOffset]::UtcNow
./scripts/publish.ps1 -PackageOnly -BuildTime $buildTime
./scripts/publish.ps1 -BuildTime $buildTime
```

脚本默认从 `origin` 推导 GitHub 仓库, 可用 `-Repository owner/repo` 指定目标. 发布前将当前分支推送到目标仓库, 确保 Release 标签能关联该提交. 首次创建 Release 时, GitHub CLI 的 `--target` 使用当前分支名, 之后再将 `publish` 标签移动到本地 `HEAD`. 有本地未提交改动时, 发布说明会标记这一情况.

并行度默认取逻辑处理器数与 4 的较小值, 每个模组完成构建后即在其并行任务内打包. 使用 MSBuild Rebuild 全量重编译, 每次清理 `dist/release/`, 全部模组成功后才开始上传. 构建日志在 `dist/release/logs/`, ZIP 在 `dist/release/assets/`, changelog 在 `dist/release/RELEASE_CHANGELOG.md`.

脚本默认在启动时取一次时间, 同一批模组即使串行构建或跨分钟完成, 也共用一个版本号. 打包前会核对每个 DLL 的程序集版本, 不一致时停止发布. 分多次运行时, 可用 `-BuildTime` 传入同一时间, 也可复用日志中带时区的时间值.

时间版本沿用 Tiller 的 `0.天.时.分` 规则, 基准为北京时间 `2026-12-12 00:00:00`. Release 名称例如 `v0.1.2.3`, 程序集和 ZIP 内的 `mod_info.yaml` 使用 `0.1.2.3`. ZIP 包含模组目录, DLL, 清单和 README. 发布说明根据远程上一个 `publish` 标签的实际提交计算提交数与 changelog, 首次包含完整历史. 每次覆盖同名 ZIP, 清除已删除模组的旧 ZIP, 更新 Release 说明并移动 `publish` 标签到当前 HEAD. `-PackageOnly` 使用本地同名标签计算预览日志.

上传通过 GitHub CLI 登录完成, 网络中断后可重新运行脚本重试. 发布更新涉及多个 GitHub API 请求, 中途失败可能已替换部分附件, 需重新运行完成更新.

## 清理

- 清理全部模组的输出可运行 `./scripts/clean.ps1`
- 清理指定模组的输出可运行 `./scripts/clean.ps1 -Mod directional-transfer-arm`
