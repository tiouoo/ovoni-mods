# 打包与发布

本机和 GitHub Actions 共用 [publish.ps1](../../scripts/publish.ps1). 如果只想在本地使用模组, 直接按[构建与本地安装](build.md)操作即可

| 目标 | 入口 | 结果 |
| --- | --- | --- |
| 检查 ZIP 和发布说明 | [本机预览](#本机预览) | 只写入本地产物, 不上传、不更新标签和归档 |
| 使用本机游戏程序集发布 | [本机发布](#本机发布) | 根据当前分支和 `HEAD` 更新 GitHub Release |
| 从默认分支发布 | [GitHub Actions](#github-actions) | 使用正式版游戏程序集运行发布脚本 |
| 发布共享源码包 | [NuGet](#nuget) | 同一批次发布相同版本的 Ovoni.Common 和 Ovoni.Options |

## NuGet

打开 **Actions → 发布 NuGet → Run workflow**, 选择默认分支并运行. [工作流](../../.github/workflows/publish-nuget.yml) 仅支持手动触发, 独立于模组 ZIP 发布. `NuGet/login` 的 `user` 填写创建策略的个人账号 `Yeppioo`. 包所有者为 `tiouo`. 策略对应 `tiouoo/ovoni-mods`、`publish-nuget.yml` 和 `production` 环境. GitHub 通过 OIDC 换取临时密钥

- 版本取自该工作流的运行序号, 按 Tiller 的规则从 `1.0.0` 开始, `1.0.9` 后进位到 `1.1.0`. 新运行会占用序号, 失败或跳过可能留下空号
- 两个包全部打包成功后先上传 `Ovoni.Common`, 再上传精确依赖其同版本的 `Ovoni.Options`. 若只成功上传一个包, 在原运行中选择 **Re-run failed jobs**, 沿用原版本并跳过已上传的包
- 包内的 `.targets` 来自共享项目的 `.projitems`. 消费方接入方式见[包说明](../../.github/nuget/README.md)

本机预览使用 PowerShell 7.3 及以上版本和 .NET 10 SDK. 在仓库根目录运行[打包脚本](../../scripts/pack-nuget.ps1), 检查 `dist/nuget/` 下两个 `.nupkg` 的源码和依赖. 该命令无需安装游戏, 不会上传

```powershell
./scripts/pack-nuget.ps1 -Version 1.0.0
```

## 本机预览

准备 PowerShell 7、.NET SDK、Git 和[游戏目录](build.md#准备环境). 在仓库根目录、已检出的具名分支上运行

```powershell
$buildTime = [DateTimeOffset]::UtcNow
./scripts/publish.ps1 -PackageOnly -BuildTime $buildTime
```

脚本从 `origin` 推导 GitHub 仓库, 也可传入 `-Repository owner/repo`. 每次运行都会清理 `dist/release/` 下的文件, 然后用 MSBuild Rebuild 重新编译所有模组, 每个模组构建完成后单独打包. `-MaxParallel` 的取值范围是 1 到 64, 默认取逻辑处理器数和 4 的较小值

| `dist/release/` 下的路径 | 检查内容 |
| --- | --- |
| `mods/<模组目录>/` | 模组程序集、游戏清单、玩家说明和随包文件 |
| `assets/(中文名)<模组目录>.zip` | ZIP 内保留模组目录, 排除 `.pdb` |
| `logs/` | 各项目的构建和打包日志, 使用带 BOM 的 UTF-8 |
| `RELEASE_CHANGELOG.md` | 本次发布说明, 使用无 BOM 的 UTF-8 |

中文名取自 `mod.yaml` 的 `title`. 例如本地生成 `(电线增容)better-wires.zip`, 解压后仍是 `better-wires/`. GitHub 会改写附件名中的特殊字符, 因此发布页用完整中文文件名作为显示标签, 下载链接和实际下载文件名沿用 `better-wires.zip`.

### 版本与提交范围

- 脚本启动时确定整批版本号. 以北京时间 `2026-12-12 00:00:00` 为基准, 按 Tiller 的 `0.天.时.分` 规则计算经过的时间. 例如 Release 名称为 `v0.1.2.3` 时, 程序集和包内 `mod_info.yaml` 使用 `0.1.2.3`. 打包前会核对程序集版本
- 同一次预览和正式发布可复用 `-BuildTime`, 跨会话可传入日志中带时区的时间值. 该参数只影响版本号, GitHub 按实际公开时间记录 `published_at`
- 预览根据本地 `publish` 标签计算改动, 浅克隆只能看到本地历史. 正式发布使用远程 `publish` 标签的实际提交, 首次发布包含完整历史. 工作区有未提交的改动时, 发布说明会标记这一情况

## 正式发布前

确认目标仓库的 `changelog` 分支存在 `changelog.md`, 其中包含独占一行的 `## 发布记录` 标题. [归档脚本](../../scripts/changelog.ps1) 在上传前读取该文件, 在发布后用原文件的 SHA 校验并回写

**正式发布会替换现有的 `publish` Release.** 发布页地址保持不变, Release 和附件 ID 会更新, 下载计数重新开始. 替换期间页面可能短暂不可用

## 本机发布

1. 安装 GitHub CLI, 可运行 `winget install --id GitHub.cli`. 执行 `gh auth login` 和 `gh auth setup-git`, 使用有目标仓库内容写入权限的账号
2. 确认当前分支和本地 `HEAD` 已推送到目标仓库. 发布脚本不会自动推送分支. 创建草稿使用当前分支名, 发布后将 `publish` 标签指向本地 `HEAD`
3. 核对[发布前提](#正式发布前)和[预览产物](#本机预览), 再执行正式发布命令

```powershell
./scripts/publish.ps1
```

若需沿用预览时的版本号, 将上面的命令替换为 `./scripts/publish.ps1 -BuildTime $buildTime`. 可用 `-GameDir` 替代 `ONI_GAME_DIR`

## GitHub Actions

[发布工作流](../../.github/workflows/publish.yml) 仅允许手动触发 `workflow_dispatch`, 发布任务只在默认分支执行. 推送、标签、Pull Request 和定时任务都不会触发发布

### 首次配置

在 **Settings → Secrets and variables → Actions** 中配置以下仓库密钥

| Secret | 用途 |
| --- | --- |
| `STEAM_USERNAME` | 拥有《缺氧》的 Steam 登录名, 建议使用专用账号 |
| `STEAM_PASSWORD` | Steam 密码. 登录脚本不支持包含双引号或换行的凭据 |
| `ONI_CACHE_KEY` | 加密游戏程序集缓存的密钥, 已配置时不要覆盖 |

仅在新仓库首次生成缓存密钥时, 可在已登录 GitHub CLI 的 PowerShell 7 中运行

```powershell
[Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32)) | gh secret set ONI_CACHE_KEY
```

工作流使用 GitHub 自动提供的令牌. `contents: write` 用于发布、移动标签和回写更新日志, `actions: write` 用于清理旧缓存

### 触发与登录

打开 **Actions → 发布 → Run workflow**, 选择默认分支并运行. 使用 Steam 手机验证器时, 仅批准自己发起的请求

首次运行或命中缓存时可留空 Steam 邮箱验证码. 若登录失败并收到本次登录的邮件, 再次运行并填写最新的 5 位验证码. 普通输入可能可见, 仅填写一次性验证码, 不要填写密码. 每次运行分配新机器, 若 Steam 持续要求重新验证, 可改用[本机发布](#本机发布)并保留 Steam Guard

### 程序集缓存

工作流验证 Valve 数字签名、初始化 SteamCMD, 再匿名查询《缺氧》正式版的构建号 (App ID `457140`). 查询失败会停止发布

- 命中同版本缓存时, 工作流解密程序集, 跳过账号登录和游戏下载
- 缓存缺失时, 工作流登录 Steam、下载游戏并核对安装清单的构建号. [缓存脚本](../../scripts/steam-cache.ps1) 只打包 `OxygenNotIncluded_Data/Managed/` 下的 DLL, 使用 AES-256-GCM 加密, 不保存登录状态、密码或验证码
- 确认新缓存存在后, 工作流只删除默认分支上同类的旧版本缓存. GitHub 也可能回收长期未使用的缓存

## 确认发布结果

所有模组打包成功后, 脚本创建草稿, 上传全部 ZIP 并逐一核对 SHA-256, 然后删除旧 Release、公开新版本并更新标签. 检查[发布页](https://github.com/tiouoo/ovoni-mods/releases/tag/publish)的版本、附件和目标提交

发布成功后, 脚本将版本号、基准提交和改动明细写入独立的 [changelog 分支](https://github.com/tiouoo/ovoni-mods/blob/changelog/changelog.md), 新版本排在前面. 归档不改动主分支, 普通提交和预览不写入归档

## 故障恢复

| 情况 | 处理方式 |
| --- | --- |
| 缓存密钥已更换或缓存无法解密 | 在 **Actions → Caches** 删除对应的 `oni-managed-v1-457140-windows-` 缓存, 再手动运行 |
| 上传或校验失败 | 旧 Release 保留. 检查任务日志和附件后重试 |
| 删除旧 Release 后公开失败 | 重新运行发布, 确认成功后再清理未发布的 `publish-draft-*` 草稿 |
| 发布已成功但归档回写失败 | 检查分支保护和并发修改. 从 **Artifacts → changelog** 或本机 `dist/release/changelog.md` 取回日志, 将缺失版本合入 `changelog` 分支, 无需重新发布 |
