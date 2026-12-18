# 构建与本地安装

## 构建

需要 PowerShell, .NET SDK 和本机的缺氧安装. 游戏目录指 `OxygenNotIncluded.exe` 所在目录, 编译引用取自其 `OxygenNotIncluded_Data/Managed/`, 目标框架为 `net48`

在仓库根目录运行

1. 用 `./scripts/build.ps1 -List` 列出模组
2. 设置游戏目录, 执行 `$env:ONI_GAME_DIR = 'D:/SteamLibrary/steamapps/common/OxygenNotIncluded'` (替换为本机路径)
3. 构建全部模组可运行 `./scripts/build.ps1`
4. 构建指定模组可运行 `./scripts/build.ps1 -Mod directional-transfer-arm`

`-List` 无需游戏目录. 构建使用 Release 配置, 可用 `-GameDir` 指定游戏目录, `-Mod` 接受目录名或不带扩展名的项目名

PowerShell 7 构建多个模组时默认并行, 并发上限取逻辑处理器数和 4 的较小值. 可用 `./scripts/build.ps1 -MaxParallel 2` 调整并发数 (1 到 64). 指定 `-MaxParallel 1`, 只构建一个模组或使用旧版 PowerShell 时串行执行

默认按模组显示构建结果, 保留警告和错误. 使用 `./scripts/build.ps1 -Detailed` 查看还原和编译日志. 脚本将当前控制台输出切换到 UTF-8, 发布构建日志使用带 BOM 的 UTF-8, 游戏清单和 GitHub Release 说明使用无 BOM 的 UTF-8

退出游戏后, 可在 PowerShell 7 中直接构建到本地模组目录, 无需发布 (已设置 `ONI_GAME_DIR`)

```powershell
./scripts/build.ps1 -MaxParallel 4 -OutputRoot (Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Klei/OxygenNotIncluded/mods/Local')
```

## 产物与安装

构建时, [拆分脚本](../scripts/split-manifest.ps1) 按独占一行的 `---` 将源码中的 `mod.yaml` 拆成 `mod.yaml` (标题、介绍和标识) 和 `mod_info.yaml` (版本和兼容性). 两份清单随模组 DLL 和 README 输出到 `dist/mods/<模组目录>/`. 构建会清理该模组旧的 `.pdb`, 发布 ZIP 也会排除所有 `.pdb`. 游戏, Unity, Harmony 和 Newtonsoft.Json 程序集由游戏提供

1. 退出游戏
2. 将整个模组目录复制到 Windows 文档目录下的 `Klei/OxygenNotIncluded/mods/Local/`
3. 启动游戏, 在主菜单的模组列表中启用模组

## 更新日志

本机和 Actions 正式发布成功后, 脚本通过 GitHub API 将版本号、基准提交和改动明细写入独立的 [changelog 分支](https://github.com/tiouoo/ovoni-mods/blob/changelog/changelog.md), 最新版本排在前面. 主分支不会产生归档提交. 提交数量和完整对比仅在 Release 和发布预览中显示. 普通提交和 `-PackageOnly` 不改写发布记录. 指定其他仓库时, 需先在其 `changelog` 分支准备包含 `## 发布记录` 标题的 `changelog.md`.

## GitHub Actions 手动发布

[发布工作流](../.github/workflows/publish.yml) 只接受手动触发 (`workflow_dispatch`), 仅从默认分支发布. 推送、标签、Pull Request 和定时任务都不会启动它.

1. 将工作流合入默认分支. 在仓库 **Settings → Secrets and variables → Actions** 中新增两个 Repository secrets, `STEAM_USERNAME` 填 Steam 登录名, `STEAM_PASSWORD` 填密码. 建议使用拥有《缺氧》的专用账号. 登录脚本不支持双引号或换行.
2. 确认已配置仓库 Secret `ONI_CACHE_KEY` 用于加密缓存. 新仓库首次配置可用 PowerShell 7 运行 `[Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32)) | gh secret set ONI_CACHE_KEY`. 不要覆盖现有密钥. 工作流使用 GitHub 自动提供的令牌, 需要 `contents: write` 发布 Release、移动标签和回写日志, 以及 `actions: write` 删除旧缓存.
3. 打开 **Actions → 发布 → Run workflow**, 选择默认分支并运行. 如果使用 Steam 手机验证器, 仅批准自己发起的请求.

**Steam 邮箱验证码** 为可选输入, 首次运行或命中缓存时可留空. 若登录失败并收到本次请求的 Steam 邮件, 再次点击 **Run workflow**, 填入最新的 5 位验证码后立即运行. 工作流不再读取验证码 Secret. 普通输入可能在运行信息中可见, 即使脚本已遮蔽日志, 也请仅填写一次性验证码, 切勿填写密码.

每次运行会分配新机器, Steam 可能拒绝过期或与新登录不匹配的验证码. 如果每次都要求重新验证, 可使用下方的本机发布脚本, 保留 Steam Guard 保护.

### 游戏程序集缓存

每次手动运行先在 Windows 上验证 Valve 数字签名并初始化 SteamCMD, 匿名查询《缺氧》正式版 (App ID `457140`) 的构建号. 查询失败时停止发布. 命中同版本缓存时直接解密构建, 跳过 Steam 账号登录和游戏下载.

首次运行、游戏更新或缓存被 GitHub 回收后, 工作流需要登录并下载游戏. 校验安装清单的构建号后, [缓存脚本](../scripts/steam-cache.ps1) 只打包 `OxygenNotIncluded_Data/Managed` 下的 DLL, 使用 AES-256-GCM 加密后保存. 不缓存 Steam 登录状态、密码或验证码. 确认新缓存存在后, 仅删除默认分支上同类的旧版本缓存.

GitHub 可能回收长期未使用的缓存. 如果更换密钥或缓存无法解密, 请在 **Actions → Caches** 删除对应的 `oni-managed-v1-457140-windows-` 缓存, 再手动运行.

脚本在上传前读取现有日志, 发布后校验原文件的 SHA 并提交更新. 如果发布已成功但分支保护或并发修改导致回写失败, 可从本次运行的 **Artifacts → changelog** 下载日志 (本机为 `dist/release/changelog.md`), 将缺失的版本合入 `changelog` 分支, 无需重新发布.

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

时间版本沿用 Tiller 的 `0.天.时.分` 规则, 基准为北京时间 `2026-12-12 00:00:00`. Release 名称例如 `v0.1.2.3`, 程序集和 ZIP 内的 `mod_info.yaml` 使用 `0.1.2.3`. ZIP 包含模组目录, DLL, 清单和 README. 发布说明根据远程上一个 `publish` 标签的实际提交计算提交数与 changelog, 首次包含完整历史. `-PackageOnly` 使用本地同名标签计算预览日志.

本机和 Actions 共用同一发布流程. 每次先创建草稿并上传全部 ZIP, 逐一核对 SHA-256, 再删除旧 Release、用 `publish` 标签公开新草稿并更新标签指向. GitHub 以本次公开时间记录 `published_at`, `-BuildTime` 只影响版本号. 发布页链接保持不变, Release 和附件 ID 随发布更新, 下载计数重新开始.

替换涉及多次 API 请求, 发布页可能短暂不可用. 若上传或校验失败, 旧 Release 保留. 若删除后发布失败, 可重新运行, 确认成功后再清理未发布的 `publish-draft-*` 草稿.

## 清理

- 清理全部模组的输出可运行 `./scripts/clean.ps1`
- 清理指定模组的输出可运行 `./scripts/clean.ps1 -Mod directional-transfer-arm`
