# 打包与发布

本机可以一次发布到两个平台, 也可以单独运行 GitHub 或 Steam 脚本. GitHub Actions 只发布 GitHub ZIP. 如果只想在本地使用模组, 直接按[构建与本地安装](build.md)操作即可.

| 目标 | 入口 | 结果 |
| --- | --- | --- |
| 一次发布到两个平台 | [双平台发布](#双平台发布) | 共用构建产物, 先更新 Steam 再发布 GitHub ZIP |
| 检查 ZIP 和发布说明 | [本机预览](#本机预览) | 只写入本地产物, 不上传、不更新标签和归档 |
| 使用本机游戏程序集发布 | [本机发布](#本机发布) | 根据当前分支和 `HEAD` 更新 GitHub Release |
| 从默认分支发布 | [GitHub Actions](#github-actions) | 使用正式版游戏程序集运行发布脚本 |
| 创建或更新工坊模组 | [Steam 创意工坊](#steam-创意工坊) | 按模组比较发布内容，跳过未变化的条目 |
| 只改工坊描述 | [更新工坊描述](#更新工坊描述) | 读取模组 README 和公共后缀，无需编译 |
| 发布共享源码包 | [NuGet](#nuget) | 同一批次发布相同版本的 Ovoni.Common、Ovoni.UI 和 Ovoni.Options |

## 排除开发中的模组

[排除清单](../publish-exclusions.json) 按 `src/Mods/` 下的目录名填写 JSON 数组。[批量构建和安装](build.md#构建模组)、GitHub、Steam、双平台发布和批量描述预览会自动跳过清单内的模组，指定单个模组正式发布或更新描述时也会跳过。仍可单独预览、构建和本地安装。准备发布时从数组移除对应名称，全部开放时保留空数组 `[]`。

## 双平台发布

在 Windows 上用 PowerShell 7.3 以上版本运行 [publish-all.ps1](../../scripts/publish-all.ps1). 按[本机发布](#本机发布)准备 GitHub CLI 和归档分支, 按[Steam 创意工坊](#steam-创意工坊)准备游戏目录和作者账号.

```powershell
# 可选预览, 只查询远程分支并在本机生成 ZIP、更新日志和工坊描述
./scripts/publish-all.ps1 -MaxParallel 16

# 正式更新已绑定的工坊条目, 然后替换 GitHub 的 publish Release
./scripts/publish-all.ps1 -MaxParallel 16 -Publish
```

- 脚本直接查询 origin 的同名分支. 未推送、落后、分叉、远程没有该分支或查询失败时都会停止. 先同步并推送分支再运行, 脚本不会自动推送. 正式发布还会拒绝未提交的改动, 允许保留中断后生成的 `docs/steam-hashes.json`.
- 默认跳过未绑定的工坊条目, GitHub 仍包含所有参与发布的模组. 仅在确认要为所有参与发布的未绑定模组新建公开条目时追加 `-Create`. 成功后检查并提交工坊记录.
- `-MaxParallel` 为 1 到 64, 默认取逻辑处理器数和 4 的较小值. 并行构建和打包, 上传按平台依次执行. 两个平台共用同一份不含提交号的发布 DLL, Steam 从副本中移除 README.
- `dist/publish-cache/` 保存最近一批构建和工坊比对结果. 源码、随包文件、脚本、游戏 DLL 或 SDK 变化时重新确定整批版本. 输入不变时沿用缓存版本, 校验各模组产物的 SHA-256, 只重编缺失或损坏的产物. ZIP 和发布说明每次重新生成. 可加 `-Rebuild` 强制重建, 或用 `-GameDir` 指定游戏目录.
- 首次运行或比对缓存失效时, 已有工坊条目可能还要按上次版本并行编译一次, 避免版本号变化触发无效上传. Steam 失败会阻止后续 GitHub 发布. GitHub 失败不会回滚 Steam, 可保留发布记录重试. 若仅归档失败, 按[故障恢复](#故障恢复)处理.

## Steam 创意工坊

保留各模组的 `staticID`、源码 `ModId` 和程序集名。游戏从两种安装来源的 `mod.yaml` 读取同一标识。Steam 单独分配数字条目 ID（`PublishedFileId`），保存在 [steam-hashes.json](../steam-hashes.json)。不要把 README、版权说明或冲突检测中提到的其他作者的 ID 填进来。

使用 Windows x64、PowerShell 7.3 以上和 .NET SDK。按[构建说明](build.md#准备环境)在仓库根目录的 `.env` 中配置游戏目录，单次运行可用 `-GameDir` 覆盖。脚本调用游戏自带的 [Steamworks ISteamUGC](https://partner.steamgames.com/doc/api/ISteamUGC)，实际提交时请登录拥有《缺氧》的 Steam 客户端，确认当前账号就是要使用的作者账号。无需传入密码或安装 SteamCMD。

### 首次上传

在仓库根目录运行 [publish-steam.ps1](../../scripts/publish-steam.ps1)。`-Mod` 接受目录名或该目录的路径。**省略 `-Publish` 只做本机预览**，不会连接 Steam 或写入发布记录。

```powershell
./scripts/publish-steam.ps1 -Mod better-wires -Create
Get-Content -Raw ./dist/steam/better-wires.bbcode

# 确认工坊里还没有自己的同名条目后，创建并公开发布
./scripts/publish-steam.ps1 -Mod better-wires -Create -Publish
```

`-Create` 默认公开新条目。需要私密测试时加 `-Private`。首次上传中断后，重试会沿用之前选择的可见性。旧命令中的 `-Public` 仍可使用。更新已发布的条目会保留原有可见性。

打开输出的工坊链接，按 Steam 提示接受工坊协议，检查描述和封面。脚本不管理工坊分类标签或额外截图。

### 后续发布

```powershell
# 检查将要更新的字段
./scripts/publish-steam.ps1 -All

# 更新已绑定的模组，跳过尚未绑定的模组
./scripts/publish-steam.ps1 -All -Publish

# 仅发布一个模组
./scripts/publish-steam.ps1 -Mod better-wires -Publish
```

批量命令加 `-Create` 会为所有未绑定的项目新建条目。先核对记录，避免在旧分支或另一台电脑上重复创建。更新已有条目前，脚本会检查条目是否属于当前账号和《缺氧》（App ID `457140`）。

完整发布会读取 `mod.yaml` 的标题、`preview.png` 封面，以及下述描述。上传目录直接包含 DLL、两份游戏清单、图标、许可和资源。游戏会读取目录内的 `preview.png`，所以更换封面也会更新下载内容。工坊版的 README 仅用作页面描述，GitHub ZIP 仍随包附带原始 README。

### 更新工坊描述

[update-steam-description.ps1](../../scripts/update-steam-description.ps1) 与完整发布共用描述生成逻辑. 模组 `README.md` 和公共反馈文案 [steam-suffix.md](../steam-suffix.md) 均为中文在前, 英文在后, 中间用独占一行的 `---` 分隔一次. 缺少分隔线, 重复分隔或任一段为空时脚本会报错

**每份工坊描述绝对不能超过 7999 个 UTF-8 字节。** 脚本在中英文正文末尾分别加入对应语言的反馈文案，再将标题、粗体、链接和单层列表转为 BBCode。两种语言共用这一上限。直接统计 README 的字符数或文件大小无法判断是否合规。

每次修改模组 README 后都要运行单模组预览，修改公共后缀或转换逻辑后运行全量预览。任一描述超限都会阻止整批发布。按报错提示精简正文并重新预览，脚本不会自动截断。只有预览成功后，才能用新生成的 `.bbcode` 文件核对实际字节数。

```powershell
# 本地预览并查看最终字节数
./scripts/update-steam-description.ps1 -Mod pi-tweak
(Get-Item ./dist/steam/pi-tweak.bbcode).Length
./scripts/update-steam-description.ps1 -All
```

以下命令会提交到 Steam，仅在正式更新时使用。

```powershell
# 正式更新单个条目
./scripts/update-steam-description.ps1 -Mod better-wires -Publish

# 修改公共后缀后，批量更新已绑定条目的描述
./scripts/update-steam-description.ps1 -All -Publish
```

只更新描述时不会构建或上传游戏文件，也不会修改封面、标题和可见性。脚本使用 Steam 的默认语言栏位。Steam 仍可能记录页面更新。

### 发布记录与恢复

- 每个 `staticID` 分别记录条目 ID、版本、标题以及内容、描述和封面的 SHA-256。完整发布先用上次的版本重新构建，排除 Git 提交号，按相对路径排序后比较文件名和文件内容。只有内容变化才采用本次[发布版本](#版本与提交范围)。编译器或依赖变化也可能改变 DLL。
- Steam 返回新 ID 后立即保存，`pending` 表示首次上传尚未完成。提交成功才写入对应的哈希。批量发布中断时，前面已成功的条目已经保存。解决错误后重新运行完整发布即可。创建请求超时或本地写入失败时，请先到自己的工坊查找已创建的条目。
- 发布后检查并提交 `docs/steam-hashes.json`，换机器或分支前先同步。若已有自己的条目但丢失记录，优先从 Git 恢复。也可在 JSON 根对象里补上例如 `"OvoniBetterWires": { "itemId": "你的数字条目ID" }`，预览并确认对应关系后再发布。不要删除 ID 来强制更新。
- 哈希只反映上次脚本提交的内容，不会检测网页手改。需要用 README 覆盖网页描述时，只移除对应记录的 `descriptionSha256`，再运行描述更新命令。
- 运行 [离线发布测试](../../tests/SteamPublishing/run.ps1) 可验证失败重试、去重和更新范围。测试会在临时目录构建电线增容，用模拟接口代替 Steam。

## NuGet

打开 **Actions → 发布 NuGet → Run workflow**, 选择默认分支并运行. [工作流](../../.github/workflows/publish-nuget.yml) 仅支持手动触发, 独立于模组 ZIP 发布. `NuGet/login` 的 `user` 填写创建策略的个人账号 `Yeppioo`. 包所有者为 `tiouo`. 策略对应 `tiouoo/ovoni-mods`、`publish-nuget.yml` 和 `production` 环境. GitHub 通过 OIDC 换取临时密钥

- 版本取自该工作流的运行序号, 按 Tiller 的规则从 `1.0.0` 开始, `1.0.9` 后进位到 `1.1.0`. 新运行会占用序号, 失败或跳过可能留下空号
- 三个包全部打包成功后依次上传 `Ovoni.Common`、`Ovoni.UI` 和 `Ovoni.Options`, 后两者各自精确依赖前一个包的同一版本. 若只成功上传部分包, 在原运行中选择 **Re-run failed jobs**, 沿用原版本并跳过已上传的包
- 包内的 `.targets` 来自共享项目的 `.projitems`. 消费方接入方式见[包说明](../../.github/nuget/README.md)

本机预览使用 PowerShell 7.3 及以上版本和 .NET 10 SDK. 在仓库根目录运行[打包脚本](../../scripts/pack-nuget.ps1), 检查 `dist/nuget/` 下三个 `.nupkg` 的源码和依赖. 该命令无需安装游戏, 不会上传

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

若需沿用预览时的版本号, 将上面的命令替换为 `./scripts/publish.ps1 -BuildTime $buildTime`。本机发布与构建共用根目录的 `.env`，可用 `-GameDir` 临时覆盖[游戏目录](build.md#准备环境)。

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
