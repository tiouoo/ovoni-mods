# 项目进度台账

[项目首页](README.md) · [游戏数据与接口速查](runtime-reference.md) · [实施路线](roadmap.md) · [验收用例](verification.md) · [持续工作说明](handoff.md)

## 当前交接点

| 字段 | 最新状态 |
| --- | --- |
| 当前步骤 | M2.2c3d 提交前验证通过 |
| 最近通过 | M2.2c3d 通过，A10/B9 交换回 A9/B10，22 段 9 组网络、4 箱 6 件 351 kg、双星活动存读与 16 个跨星编号冲突已验。 |
| 工作现场 | M2.2c3d 验证通过 |
| 环境与输入 | release 766861-SCRPA，水生行星包 DLC5 已安装，原专用档未启用。`%TEMP%/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav`，仅对其新副本操作。加载目录 Local/camera-zoom。 |
| 下一步 | M2.2c3e 使用 PipeMove 的 A10/B9 冻结档，沿用 BinClock 和 BinWake 的保护与实测记录，验证 4096 秒与第七周期前后管龄、活动管网、病菌余数、单星推进、保存及再次重读。 |
| 通过条件 | [T07](verification.md#世界生命周期) 旧编号、网格复用与跨址恢复，计时、对象、网络和存读档一致。 |
| 已知风险 | 限定无源汇完整普通气液管。管龄跨周期、其他建筑与自然对象、平台、非末位和容量待验。专用单档和单组模组。早期跨周期编号变化未确定实例。 |
| 待处理现场 | 游戏已退出，临时 DLL 与标记已清除，配置、输入和副本哈希核验通过。 |

## 步骤状态

状态使用“待开始 / 进行中 / 待验证 / 通过 / 阻塞 / 需回归”。细分任务沿用父编号，如 `M1.1a`。每次更新将已完成、进行中和剩余步骤明确分开。

| 阶段 | 步骤状态 | 验收证据 |
| --- | --- | --- |
| M1 单星登陆 | M1.1～M1.4 通过 | T01～T05 已通过，目录版回归已覆盖同帧、手动档、Save 故障与重试，后续全量回归 |
| M2 封存恢复 | M2.1 通过，M2.2c3d 通过，M2.3 待开始 | T06 通过，T07 进行中，T08 未运行 |
| M3 星图扩展 | M3.1～M3.3 待开始 | T09～T11 未运行 |
| M4 星球内容 | M4.1～M4.3 待开始 | T12～T14 未运行 |
| M5 长期运行 | M5.1～M5.3 待开始 | C01～C03、T15、P01 未运行 |
| R1 并发研究 | R1.1～R1.3 待开始 | C04～C05 未运行 |

| 实测指标 | 最大通过值 | 构建、条件与证据 |
| --- | --- | --- |
| 已发现星球 | 未测 | — |
| 累计登陆并可恢复的不同星球 | 1 | 专用档 T03 载人登陆、手动保存并退出重读，挖空格、建筑与库存通过，尚未封存。 |
| 同时模拟的行星 / 火箭舱 / 其他世界 / 合计 | 2 / 0 / 0 / 2 | 1910f01 T02，母星与新星覆盖 150 正步且格值推进，注册 10 颗，未测整周期或并发上限。 |

## 接续规则

1. **文档优先**。先读仓库 [AGENTS.md](../../AGENTS.md)、本文件、[项目首页](README.md)和[游戏数据与接口速查](runtime-reference.md)，再读对应步骤、用例、设计和仓库规范。优先复用相同版本和条件下的记录。只有发现缺项、冲突、版本变化、实机复测要求或需要确认动态现场时才按需查询。新结论写回速查及对应设计。用 `git status --short --untracked-files=all` 与 `git log -1 --oneline` 核对实际进度，补记遗漏，保护已有工作。
2. **限定本轮任务**。按用户指定范围或“下一步”选定一个可独立验收的任务，登记起始提交、步骤编号、预期产物和用例，标为“进行中”。耗时任务先拆小。启动长期测试前登记输入、命令、输出目录、批次和恢复方式。
3. **每完成一个小步立即写回**。包括接口调查、代码接通、构建、单项测试、批次结束、修复和复测。先更新上方当前交接点、步骤状态和受影响的实测值，再在下方追加记录。每次只继续当前任务内的工作。
4. **失败、阻塞或改向时立即写回**。注明最小复现、失败位置、已试办法及结果、可安全重试点、解除条件和仍可开展的工作。构建通过但缺游戏验证时标“待验证”。已通过项受变更影响时标“需回归”，保留历史证据。规则变化同步更新对应设计与用例。
5. **分步自动提交**。每形成可独立验证和回退的改动就执行[提交前验证](../../CONTRIBUTING.md#提交前验证)，在开始下一项风险操作前保留可用基线。用 `git add -- <本步文件>` 或按块暂存，核对 `git diff --cached` 与 `git diff --cached --check`，仅提交本任务的代码、测试和文档。沿用现有 Git 身份，禁止将 AI 助手加入贡献者名单、作者或共同作者，禁止添加 AI 署名或 Co-authored-by 尾注。用 `git log -1 --oneline` 核实提交。出现回归时按哈希定位，必要时用 `git revert <本次提交>` 撤销自己的独立改动，保留用户工作和失败证据。
6. **完成或暂停**。把“下一步”改成一条能直接执行的操作，包含文件、入口、输入和判定标准。写明未提交改动、运行中的任务和需要清理的现场。核对链接与命令，自动提交本任务剩余改动，复查工作区。在当前对话报告提交哈希、台账位置、证据、未验证项及下一步。若提交失败，保留现场并记录原因。
7. **在当前对话持续工作**。提交成功后直接按台账开始下一项，持续推进到路线完成或用户叫停。上下文压缩或工作中断后按[恢复说明](handoff.md#恢复工作)接续。仅当大量无关历史已明显妨碍工作时，按[交接说明](handoff.md#上下文过重时交接)在同一项目、同一工作区自动开启新对话，填写并发送提示词，由新对话直接继续。遇到失败先定位、修复、复测并回归受影响用例。确有外部阻塞时记录证据，继续可独立验收的工作。没有可执行项时报告阻塞和恢复条件。

记录使用仓库相对路径和必要的日志摘要。临时日志可能被清理，关键测量值、异常和复现命令必须在文档中可读。测试存档、游戏 DLL、个人账号和本机私有配置留在本地。

## 历次记录

### 2026-12-31 · 方案与接口初查

- **产物**　`docs/endless-galaxy/`。核对本机 `KleiVersion.ChangeList`、星图、世界分配、保存入口和两种 DLC 混合模板。详见[容量边界](capacity.md#已静态核对的边界)和[运行时入口](persistence.md#已静态核对的入口)。
- **证据**　用 `ilspycmd -t ClusterManager`、`ilspycmd -t Grid` 等检查游戏程序集，用 `rg` 检查模板。编号范围为 0～254，255 为无效值。未在分配器发现 225 限制。已静态核对，实际活跃容量未测。
- **决策**　先验证一颗新星球可登陆、重读，再验证 A → B → A 复用。累计容量与同时模拟容量分别验收。下一步为 M1.1。

### 2026-12-31 · 文档交接检查通过

- **工作区**　8 份新文档位于 `docs/endless-galaxy/`，尚未提交。当前阶段的产物为需求、方案、路线、验收用例、进度与交接提示词。
- **验证**　`git diff --check` 退出码 0，`./scripts/build.ps1 -List` 列出 14 个已有模组。另用 PowerShell 遍历新文档，54 个相对链接（含 12 个锚点）、21 个路线图用例编号、编码、换行和行尾空白检查通过。
- **后续**　尚无本模组代码和测试项目，未运行模组构建、游戏内验证或工坊描述预览。下一项为 M1.1，只读探测测试档布局。

### 2026-12-31 20:03 · M1.1a 进行中，复核 T01 运行条件与分配接口

`git status --short --untracked-files=all` 起始为空，`git log -3 --oneline` 和 `git show -1 --stat` 确认 8 份文档已提交到 46b10c0，修正上次工作区描述。根 README 无本模组，未见本项目代码和探针残留。Steam 在运行，.env 已指定游戏目录，`Get-Command ilspycmd` 未在 PATH 找到命令。

下一步　定位本机反编译工具，复核游戏 DLL、已启用的本地加载目录与可用副本，再按 tests/CameraZoom/run.ps1 建独立探针。

### 2026-12-31 20:05 · M1.1a 通过，M1.1b 进行中，编写 T01 独立探针

从 `%TEMP%/ovoni-geyser-*/tools/` 找到 ilspycmd 9.1，`ilspycmd -t <类型> Assembly-CSharp.dll` 复核 release 766861。ClusterManager.GetNextWorldId 扫描 0～254，耗尽返回 255。容器 id 为 int，Grid.WorldIdx 为 byte[]，255 无效。CreateRocketInteriorWorld 共用编号和网格，TUNING.ROCKETRY 默认 32×32。BestFit.GetGridOffset 只读，计入待拆舱、留两格间距，可能返回超高尺寸。CountRocketInteriors 忽略待拆舱。Grid.GetFreeGridSpace 成功时写真空并刷新房间。Game 中另见 WorldContainers[num] 按格子编号索引，复用需检查稀疏编号。

`Get-FileHash` 与存档头确认旧自动化测试副本 SHA-256 `0AA1FF30E9F82B82CB03F933E84EDA5548CAE30C4634033F2288D0BE6C3C86D0`，第 6 周期、2 人、ForestStartCluster，包含 EXPANSION1_ID、DLC2/3/4_ID。mods.json 已启用本地 camera-zoom，选它承载独立 DLL。

下一步　在 tests/EndlessGalaxy/ 编写 T01 入口与 run.ps1，以原生只读 BestFit 测量放置前后舱位，逐格校验，构建 net48。

### 2026-12-31 20:06 · M1.1b 进行中，T01 断言已接入，待构建

新增 tests/EndlessGalaxy/GalaxyProbe.csproj、GalaxyProbe.cs 与 LayoutProbe.cs。以一次性标记加载 input.sav，OnSpawnComplete 后校验容器、归属与无主格。仅在待拆列表副本上追加假想矩形，分别测舱位与编号预算，逐格比较同帧探测前后 7 项属性。尚未编译或运行。

下一步　补 run.ps1 的备份和清理，执行 `dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release`。

### 2026-12-31 20:06 · M1.1b 进行中，T01 脚本已接入，开始构建

tests/EndlessGalaxy/run.ps1 检查已启用的本地相机目录与进程，按批次复制存档和配置，通过 Steam 启动。退出后保留 Player.log、result.log 并校验备份和副本。

下一步　`dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release --nologo`，验证脚本语法与本地条目。

### 2026-12-31 20:06 · M1.1b 构建阻塞，修正项目引用

首轮 Release 构建 MSB3245，4 个引用未解析、22 个编译错误。脚本语法和本地平台 0、id camera-zoom 已核对，尚未启动游戏。

下一步　对照 tests/CameraZoom/ZoomProbe.csproj 核查 HintPath 与 ManagedDir，修正后重跑相同命令。

### 2026-12-31 20:07 · M1.1b 已修正 HintPath，待复测

`dotnet msbuild tests/EndlessGalaxy/GalaxyProbe.csproj -getProperty:ManagedDir` 解析正常。修复项目引用在目录和文件名之间缺少的分隔符。

下一步　复跑 `dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release --nologo`。

### 2026-12-31 20:07 · M1.1b 构建通过，M1.1c 进行中，T01 第 1 批

Release 构建 0 错误、0 警告。`./tests/EndlessGalaxy/run.ps1 -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"`，用上述 SHA-256 副本，沿用本机模组组合。输出 %TEMP%/ovoni-endless-galaxy-<GUID>/。等待游戏退出，若脚本中断，清理 Local/camera-zoom/GalaxyProbe.dll 与同名 .run，从本批目录恢复 mods/mods.json 与文档根 kplayerprefs.yaml，校验哈希。

下一步　运行 T01，核对 result.log、Player.log、进程退出、配置及副本哈希。

### 2026-12-31 20:08 · M1.1c 第 1 批启动阻塞，等待脚本清理

`%TEMP%/ovoni-endless-galaxy-6ac366f5-76e9-47a7-8d8b-0bf8aae44ac7/` 已复制输入和两份配置。Steam logs/console_log.txt 20:07:32 WaitingPrevProcess，20:07:37 AppError_16。Player.log 仍为 19:14:53，上次日志不能作本次证据。无游戏进程，result.log 未生成，当前脚本 58402 在等 5 分钟超时。

下一步　核对 Steam 追踪的进程，待脚本清理后验证两份配置和存档哈希。按新增要求完成本任务即提交并交接。

### 2026-12-31 20:09 · M1.1c 已解除 Steam 占用，原批次重新启动

Steam gameprocess_log.txt 指向 PID 29504，Get-Process -Module 确认 VS Code PowerShell 编辑器服务加载游戏 steam_api64.dll。按用户指示核对无子进程后 `Stop-Process -InputObject $holder -Force`，20:09:46 Remove 457140 from running list，Running=0。脚本仍在等待且标记完整，共用同批副本和备份。

下一步　原脚本 58402 超时前通过 Steam `-applaunch 457140` 重试，核对退出、日志和清理。

### 2026-12-31 20:10 · M1.1c T01 副本测试进行中，探针已加载

20:10:08 Steam Action 11 启动成功。Player.log 记录 U60-766861-SCRP release、CustomRocketInterior.dll、BetterRocketryMerged.dll、GalaxyProbe.dll、OvoniCameraZoom.dll。加载探针前有 GameUtil.ActionToBinding 空引用警告，旧日志同样出现。result.log 已写 T01 loaded。

下一步　等同批脚本退出，再核对 PASS、日志异常和哈希。

### 2026-12-31 20:11 · M1.1c 第 1 批 result.log 为 PASS，复核日志与现场

`%TEMP%/ovoni-endless-galaxy-6ac366f5-76e9-47a7-8d8b-0bf8aae44ac7/result.log` 末行 PASS，脚本退出 0，报告配置、存档 SHA-256 一致，探针已移除。种子 703825761，736×304，当前世界 0。9 颗原版星，火箭舱、其他、待拆均 0，只有 0 已发现并访问。255 无效，下个编号 9，剩 246 个。64×128 在 (602,0) 可放置，模拟占位后剩 245 个编号。实际舱尺寸 28×22，几何余量 95 → 85。223744 格归属与各容器相符，布局和 7 项格子数据同帧前后一致。

下一步　检查本批 Player.log 末行及补丁异常、进程和临时文件，确认 T01 验收。

### 2026-12-31 20:11 · M1.1 通过，整理 T01 证据与提交

本批 Player.log 有 56 条 Loading MOD dll，含 GalaxyProbe、OvoniCameraZoom 和上述两个火箭模组。仅见探针加载前已有的快捷键空引用警告，无探针或补丁错误，94 帧后退出码 0。`Get-FileHash` 复核输入与副本、mods.json、kplayerprefs.yaml 各自相同。进程、临时 DLL 和标记已清，Steam Running=0。`git diff --check` 通过，`./scripts/build.ps1 -List` 列出 14 项。

按 id 顺序保留布局（左下 x,y 与宽×高）供复核。0 ForestMoonlet (0,0) 160×274；1 SwampyLandingSite (244,0) 128×153；2 OilRichWarpTarget (374,0) 128×153；3 TundraMoonlet (162,176) 64×128；4 MarshyMoonlet (228,176) 64×96；5 MooMoonlet (504,0) 96×80；6 WaterMoonlet (162,0) 80×174；7 NiobiumMoonlet (294,155) 64×96；8 RegolithMoonlet (360,155) 160×96。

下一步　补测试项目运行说明，提交 T01 探针和台账，再按用户要求更新自动提交与新对话交接规则。

### 2026-12-31 20:12 · M1.1 完成，建立回滚点，交接文档进行中

[测试说明](../../tests/EndlessGalaxy/README.md) 已补齐运行条件、命令、断言与恢复入口。首个本地提交包含独立测试和本次实测台账。按追加要求，单独整理可复用的接口与现场信息，更新 Codex 分任务交接、自动提交和署名规则。

下一步　提交 M1.1，编写 docs/endless-galaxy/runtime-reference.md，更新项目入口、路线、接续规则和提示词，核对链接后另行提交。

### 2026-12-31 20:13 · M1.1 已提交，交接文档进行中

本地提交 `2f87748`。`git diff --cached --check` 与 PowerShell 检查 57 个相对链接、15 个锚点及 BOM/CRLF 通过。基线 `46b10c0` 可用于对照。

下一步　将 release 766861 已核信息、T01 实测条件及 Steam 启动故障补入运行时速查，所有入口指向文档优先流程。

### 2026-12-31 20:14 · M1.1 速查已整理，交接规则进行中

新增[游戏数据与接口速查](runtime-reference.md)。`Get-FileHash` 补齐两个 Managed 程序集指纹，按本批 `Loading MOD dll` 核对火箭相关模组和探针。记录版本、已查类型和入口、缓存、条件、布局、余量、恢复与占用诊断。

下一步　将文档优先、任务边界、自动提交、回滚、署名和 Codex 新对话写入各接手入口。

### 2026-12-31 20:15 · M1.1 通过，交接规则已写入，待提交前检查

已更新根 AGENTS.md、项目首页、roadmap.md、progress.md 和 handoff.md。先查文档，按独立任务建立 Git 回滚点，沿用现有身份，完成后自动提交并开启一个 Codex 交接对话。新对话等用户开始下一项。

下一步　核对文档相对链接、命令、编码、工作区和提交范围，执行 `git diff --check` 与 `./scripts/build.ps1 -List`。

### 2026-12-31 20:15 · M1.1 与交接文档完成，M1.2a 待开始

`git diff --check` 通过；`./scripts/build.ps1 -List` 仍列出 14 项。PowerShell 遍历根 AGENTS.md、项目文档与探针 README，95 个相对链接、27 个锚点及 BOM/CRLF 通过。脚本入口已经实跑。仅新增独立测试与研发文档，尚无正式项目或随包 README，模组构建和工坊预览不适用。已核对交接提示词，按要求在本节点停下。

下一步　M1.2a 在新对话接到开始指示后，先读[游戏数据与接口速查](runtime-reference.md)和[存档设计](persistence.md)，仅补查 `ProcGenGame.Cluster.Generate`、`SimMessages` 的局部写入依赖。在 persistence.md 写出种子 703825761、64×128 的 T02 隔离试验流程，列明全局重置风险、写入时机、原世界对照及无空间退出条件。

### 2026-12-31 20:18 · M1.2a 进行中，更新接续规则

工作区干净，起始提交 f9ddbf7。按用户要求改为自动接手，失败复测并检查回归。下一步核对 release 766861 的开局与局部模拟写入路径，在 persistence.md 制定 T02 隔离流程。

### 2026-12-31 20:22 · M1.2a 接口已核，T02 待验证

自动接续规则提交 97044cd。Get-FileHash 确认两个游戏程序集及专用输入与 T01 相同。ilspycmd -t 和 rg 核对生成、模拟消息、注册和回读路径，详见[局部写入接口](runtime-reference.md#t02-局部写入接口)。开局路径重置网格、清空背景墙，沉降会重新初始化并关闭模拟。另查到零时长帧、活动区域筛选及顶部挖除条件。下一步制定隔离流程，校验测试矩形和拒绝分支。

### 2026-12-31 20:24 · M1.2a 完成，M1.2b 待开始

[隔离流程](persistence.md#t02-隔离验证)已覆盖局部生成、拒绝及重试、写入时机、零写入对照和物理判据。PowerShell 读取基线 9 个矩形并按两格间距排除相交位置，复算首选 (602,0)，8192 个唯一格、376 格边界与 648 格外围。另用 JavaScript 按 BestFit 顺序搜索，加入全图模拟占位前、占位后、移除后结果分别为 (602,0)、(0,306)、(602,0)，所需高度 304、434、304。仅为离线几何核对，未运行游戏或 T02。专用档哈希与 T01 相同。

下一步　M1.2b 建正式项目，先验收局部生成和数据校验。完成后由新对话直接接续分配、写入及对照测试。

### 2026-12-31 20:26 · M1.2b 进行中，建立正式项目和局部地形验证

起始提交 1273cdf，工作区干净。按 T02 生成与预检要求，在 src/Mods/endless-galaxy 建立正式项目，在 tests/EndlessGalaxy 对照 703825761 的 64×128 数据、换种变化、封闭样本和异常拒绝。先核对清单、图标、构建和分发，再完成局部数据及测试。

### 2026-12-31 20:29 · M1.2b 正式项目构建通过，局部生成待接入

复核两程序集指纹与 T01 相同，`ilspycmd -t KMod.Mod` 核对 EXPANSION1_ID。`gh api repos/tiouoo/oni-mods --jq .full_name` 确认仓库 tiouoo/ovoni-mods。工坊记录无 OvoniEndlessGalaxy，保留纯文本名称和预定下载链接。`node assets/render.cjs endless-galaxy` 导出 128 RGBA、512 RGB，深浅底及 56/64 缩图检查通过。`./scripts/update-steam-description.ps1 -Mod endless-galaxy` 本地预览 1111 字节。`./scripts/build.ps1 -Mod endless-galaxy -Detailed` Release 零警告零错误，仅 DLL、两份无 BOM 清单、说明和两张图。修正临时链接检查表达式的转义后 113 个相对链接、30 个锚点通过。`git diff --check` 通过，`./scripts/build.ps1 -List` 列出 15 项。

### 2026-12-31 20:31 · M1.2b 元素约束已核对，局部生成进行中

已提交正式项目 348f1a9。用 rg 核对四份元素 YAML，用 ilspycmd 核对 Element、ElementLoader 与已有 SimMessages 缓存。记录[七种元素](runtime-reference.md#t02-元素约束)的容量、相变温度及索引对应关系。下一步用稠密行序数组隐式保证每格只有一个地址，测试时传入独立元素表，实际写入前复用同一校验入口读取游戏表。

### 2026-12-31 20:32 · M1.2b 局部生成与预检已构建，离线验证进行中

`LocalTerrain.Generate` 按固定整数序列逐列生成表面和矿层，`Validate` 用哈希表、索引表、相态、质量和温度检查每格，复核边界与封闭样本。`./scripts/build.ps1 -Mod endless-galaxy -Detailed` 通过，零警告、零错误。下一步独立构建离线测试，核对固定样本、摘要、边界种子、错误输入和探针编译。

### 2026-12-31 20:33 · M1.2b 离线首轮通过，复核回归覆盖

`dotnet run --project tests/EndlessGalaxy/TerrainChecks -c Release -- (& ./scripts/game-dir.ps1)` 末行 PASS，135 种子、40 项拒绝和恢复后重试通过。703825761 逐格重现，SHA-256 `09F042C61527DCACC505C9347F5B32617AEAD68257A90CE40FD418053601A74A`，703825762 改变 999 格元素。`dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release --nologo` 和 `./scripts/build.ps1 -Mod endless-galaxy -Rebuild -Detailed` 通过，零警告、零错误。下一步固定跨进程对照摘要并复核异常路径与分发内容。

### 2026-12-31 20:35 · M1.2b 局部数据离线通过，M1.2c 待开始

固定首轮摘要，补索引边界、容量和相变点修改。新进程按[离线检查](../../tests/EndlessGalaxy/README.md#t02-局部地形离线检查)重跑，SHA-256 与上轮一致，135 个种子、43 项拒绝、重试均通过。基线 376 格边界、5405 格花岗岩、214 格铁矿、2193 格真空、各 1 格气液、2 格铜，质量与坐标见[局部地形基准](persistence.md#局部地形基准)。正式项目全量重建与探针 Release 构建均 0 警告、0 错误。PowerShell 检查分发 6 文件、清单无 BOM 且可还原、图标与说明哈希相符。`ilspycmd -l c` 核对正式 DLL、探针与离线测试隔离。`git diff --check`、构建列表 15 项、文档链接检查通过。

`Get-FileHash` 确认专用输入与 T01 一致。未安装、启动游戏或写档，T02 运行时结果待 M1.2c～d。下一步接入局部预检和写入，禁止在已分配后盲目释放邻格。

### 2026-12-31 20:37 · M1.2c 进行中，核对动态容器与写入条件

起始 9603675，git status --short --untracked-files=all 为空。按 T02 隔离流程验证 703825761、64×128，新副本仅内存写入。零写入对照与物理采样留给 M1.2d。

### 2026-12-31 20:40 · M1.2c 动态接口已核对，接入预检与写入

Get-FileHash 核对两个程序集和专用输入均与 T01 相同。用 ilspycmd 及缓存复查 WorldContainer、WorldInventory、AsteroidConfig、AsteroidGridEntity、ClusterGrid、Klei.Data、ProcGen.WorldGenSettings / MutatedWorldData、SaveManager 和 SimMessages。原生 Asteroid 在 OnSpawn 注册实体，探针须选未揭示空坐标并核对原有实体。WorldGenSettings 拷贝模板，另设尺寸、位置、空生成子世界和季节，避免启动全图生成。Game.IsOnMainThread、IsLoading、IsQuitting、CanSave 与保存阻止计数可复核。

### 2026-12-31 20:43 · M1.2c 正式写入入口构建通过，游戏内待验证

AsteroidPlacement 检查编号连续性、间距、待拆区域、归属、对象层及存档对象。AsteroidWrite 在主线程核对现场，以保存阻止标记覆盖分配、初始化、归属、导航、分层替换和检查，调用方 using 释放。已补[动态容器](runtime-reference.md#t02-动态容器)。./scripts/build.ps1 -Mod endless-galaxy -Detailed 零警告零错误，分发 6 文件。TerrainChecks 重跑 135 个种子、43 项拒绝与重试 PASS，摘要一致。

### 2026-12-31 20:46 · M1.2c 正式入口已提交，当前对话接续探针验证

正式入口提交 6759b1e。按用户最新指示更新 AGENTS.md、首页、路线、接续规则和恢复说明。默认在当前对话连续推进，每项验证并本地提交。仅当无关历史过多、明显妨碍工作时自动开启新对话并发送提示词。

### 2026-12-31 20:47 · M1.2c 按用户要求转入新对话持续工作，探针待接入

用户要求本次立即另开对话接续，后续默认在新对话持续推进。正式入口 6759b1e 已构建，探针仍为原 T01。未启动游戏，无临时 DLL 或标记。git diff --check、构建列表 15 项、项目文档链接检查通过。

### 2026-12-31 20:49 · M1.2c 接入独立写入探针

接续 4389142，git status --short --untracked-files=all 为空。Steam 在运行，游戏已退出，mods 目录未见 GalaxyProbe、EndlessGalaxy.dll 或 .run 残留。Get-FileHash 复核专用输入和两份程序集与 T01 相同。按 T02 预检、同帧提交及清理判据实现独立探针。

### 2026-12-31 20:53 · M1.2c 探针已接入，待游戏验证

默认 Layout 与 -p:T02=true 两次 dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release --nologo 均零警告零错误。先前 ProjectReference 解析到 bin 而正式 DLL 位于 dist，改为脚本先构建正式项目并从 dist 引用。游戏同名 Action 改为显式 System.Action。脚本语法检查通过。

### 2026-12-31 20:54 · M1.2c b694360 首批 Commit 进行中

本批 %TEMP%/ovoni-endless-galaxy-1f67ddc7-93dd-4825-a029-f8cff26e1f7f/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 20:55 · M1.2c 首批同帧星图注册失败，定位生成时机

批次 ovoni-endless-galaxy-1f67ddc7-93dd-4825-a029-f8cff26e1f7f，b694360，-Case Commit。T01 通过，12 项拒绝后 223744 格、5127 个保存对象、397 个星图格、原布局一致，保存可用。分配 (602,0)、id 9、注册 1 次、5999 条 ModifyCell 参数和归属均符合，重复提交被拒绝，保存阻止计数 0→1→0。ColonySnapshot.Verify 要求同帧目标实体 1 个，实际为 0，末行非 PASS。Player.log 加载 57 DLL，含正式、探针和原火箭组合，早期 ActionToBinding 警告同 T01，退出码 0。另核对按组件计数 22 与存档概要 2 的差异。

### 2026-12-31 20:56 · M1.2c 显式生成星图实体，待复测

ilspycmd -t KMonoBehaviour 和 -t AxialI 复核 firstpass。激活后调用带去重的实体 Spawn，在发现前检查星图注册；记录 r、q 和存活复制人、存档组件数量。正式项目与 T02 探针构建均零警告零错误，分发 6 文件。按相同输入新副本执行第二批 Commit，输出 %TEMP%/ovoni-endless-galaxy-<GUID>/，按测试 README 恢复。

### 2026-12-31 20:57 · M1.2c 第二批 Commit 进行中

本批 %TEMP%/ovoni-endless-galaxy-b8d331e8-4584-4ad6-b0a0-6ecb08f0901d/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 20:58 · M1.2c 第二批星图注册正确，迷雾对照失败

批次 ovoni-endless-galaxy-b8d331e8-4584-4ad6-b0a0-6ecb08f0901d，第二批 Commit 同一输入、组合和计数，(-11,0) 实体注册成功，ColonySnapshot.Verify 报 Fog changed。存活数 2 与头部相同，MinionIdentity 组件 22。Player.log 57 条加载，原警告同前，退出码 0。ilspycmd -t ClusterFogOfWarManager 核对 DiscoveredWorldsChanged 会揭示星球及一圈，并为每个新揭示格增加两圈窥视。修正预期，逐格计算并核对所有进度与实体。TerrainChecks 135 个种子、43 项拒绝与重试 PASS。

### 2026-12-31 20:59 · M1.2c 迷雾进度对照已构建，待第三批复测

-p:T02=true 探针构建零警告零错误。第三批仍按 ./tests/EndlessGalaxy/run.ps1 -Case Commit -Save <上方专用输入>，临时目录和恢复方式同前。

### 2026-12-31 20:59 · M1.2c 第三批 Commit 进行中

本批 %TEMP%/ovoni-endless-galaxy-1d137601-6a11-4811-9760-433acd6e1327/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 21:00 · M1.2c 第三批游戏 PASS，脚本读证失败

批次 ovoni-endless-galaxy-1d137601-6a11-4811-9760-433acd6e1327，末行 PASS。目标外 215552 格、5127 对象、397 星图格全通过，新增揭示 4、窥视 12，5999 次写格。退出后脚本 Select-String 将 T02 Commit verified 当作路径，整体退出 1，改为具名参数后须重跑完整批次。

### 2026-12-31 21:00 · M1.2c 第四批 Commit 待回归

改用 Select-String -LiteralPath 和 -Pattern 后第三批证据匹配 True，语法、git diff --check 通过。按 ./tests/EndlessGalaxy/run.ps1 -Case Commit -Save <上方专用输入> 重跑，输出和恢复流程同前。

### 2026-12-31 21:01 · M1.2c 第四批 Commit 进行中

本批 %TEMP%/ovoni-endless-galaxy-734288a2-6782-451e-aee0-93f18aa6bca9/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 21:02 · M1.2c 同帧提交通过，M1.2d 待开始

批次 %TEMP%/ovoni-endless-galaxy-734288a2-6782-451e-aee0-93f18aa6bca9/。./tests/EndlessGalaxy/run.ps1 -Case Commit -Save <上方专用输入> 第四批 T01、同帧检查和脚本均通过，末行 PASS，游戏及脚本退出 0。Player.log 57 条加载，相比 T01 仅多 EndlessGalaxy.dll，早期 ActionToBinding 警告同前。配置、存档、临时文件清理通过。12 项写前拒绝零分配、注册或写格，重复请求被拒。保存阻止计数 0→1→0，分配与注册各 1，5999 条 ModifyCell 及目标外 215552 格、5127 对象、397 星图格检查通过。构建列表 15 项，git diff --check 和文档链接检查通过。未修改随包说明。T02 物理响应与零写入对照待测。

### 2026-12-31 21:02 · M1.2d 接入模拟步取样及原世界对照

起点 cf9764d，工作区干净。按 T02 在 tests/EndlessGalaxy 接入相同步号的两组采样，验证实际活动区域、物理响应、边界与对象。

### 2026-12-31 21:03 · M1.2d1 接入零写入采样

复核 Game.SimEveryTick、UnsafeSim200ms、SimMessages.NewGameFrame、ilspycmd -t FallingWater。dt 每次最多 0.2 秒，正时长每 12 个子步调用一次。FallingWater.GetInfo 按格返回元素索引和下落质量。分为 d1 基准和采样、d2 写入及物理检查、d3 对照回归。以 OnSpawnComplete 后第 50 个正步为起点，取相对 0、5、50、150 步。

### 2026-12-31 21:04 · M1.2d1 Control 已构建，待游戏验证

首次编译与游戏类 Checkpoint 重名，改为 ColonyCheckpoint，T02 探针零警告零错误，run.ps1 语法通过。第一批 ./tests/EndlessGalaxy/run.ps1 -Case Control -Save <上方专用输入>，%TEMP%/ovoni-endless-galaxy-<GUID>/，按测试 README 恢复。预期 200 正步、每步母星活动区域、4 组对象与格子快照。

### 2026-12-31 21:05 · M1.2d1 首批 Control 进行中

本批 %TEMP%/ovoni-endless-galaxy-cffe8da7-bc98-4611-bd39-1bc806597e27/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 21:08 · M1.2d1 首批 Control 无正步，暂停恢复修复待复测

ovoni-endless-galaxy-cffe8da7-bc98-4611-bd39-1bc806597e27 首批超时，0 正步、7113 零时长帧。Player.log 57 DLL 与 Commit 一致，早期 ActionToBinding 警告，游戏退出 0，脚本退出 1，清理及哈希通过。ilspycmd 核对 pauseCount，记录并限次恢复嵌套暂停。默认与 T02 编译均零警告零错误，第二批仍用 ./tests/EndlessGalaxy/run.ps1 -Case Control -Save <上方专用输入> 及相同恢复流程。

### 2026-12-31 21:08 · M1.2d1 第二批 Control 进行中

本批 %TEMP%/ovoni-endless-galaxy-baca3ac0-6d61-45db-a087-193b11661f83/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 21:09 · M1.2d1 零写入采样通过，写入采样待接入

%TEMP%/ovoni-endless-galaxy-baca3ac0-6d61-45db-a087-193b11661f83/ 第二批 Control，pauseCount 2→1→0。T01 和采样 PASS，脚本与游戏退出 0，清理、配置和输入哈希通过。Player.log 57 DLL 同 Commit，早期 ActionToBinding 与翻译提示同 T01。正步 200，零时长 46。Python struct 核对 4×223744 格、每组 83296 无主格、4046 个 BuildingComplete 和 2 名存活复制人，持久编号唯一。对象 5135、5135、5135、5134，首尾新增 FishMeat，减少 Pacu 与 SlimeMold。跨进程对照须按相同步分别核对。

### 2026-12-31 21:10 · M1.2d2 接入写入组物理检查

起点 2b6d143，工作区干净。按相对步 0、5、50、150 采样，第 0 步先保存原状态，同帧提交后监视目标活动区域与首次响应，复核边界、气液、铜和矿层。

### 2026-12-31 21:12 · M1.2d2 物理探针已构建，待首批 Physics

T02 探针零警告零错误。./tests/EndlessGalaxy/run.ps1 -Case Physics -Save <上方专用输入>，%TEMP%/ovoni-endless-galaxy-<GUID>/，按测试 README 恢复。使用 (-11,0)，150 个目标活动正步，逐格核对固体、样本、边界和温度。首批沿用原生局部分配，未重发偏移表。

### 2026-12-31 21:12 · M1.2d2 首批 Physics 进行中

本批 %TEMP%/ovoni-endless-galaxy-915d96d2-d37c-4cc2-add3-484d6780fa9b/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 21:13 · M1.2d2 首批 Physics 氧气和水减少，待偏移表对照

ovoni-endless-galaxy-915d96d2-d37c-4cc2-add3-484d6780fa9b，第 1 步仍真空，第 2 步角格生效，铜 290/310 K。第 5 步 8192 格归属、376 边界与 214 铁矿正确，铜 298.75/301.25 K，氧气 1.2794906 kg、水 420 kg、在途 0，少于 1.5 和 500，氧气断言失败。Player.log 57 DLL 同前，无新增异常，游戏退出 0、脚本 1，清理与哈希通过。先按隔离流程只改一项，重发完整偏移表。

### 2026-12-31 21:13 · M1.2d2 偏移表对照已构建

仅在独立探针 WriteProbe.Commit 返回后按 SaveLoader 的列表顺序重发 10 项完整偏移表。零警告零错误，第二批 ./tests/EndlessGalaxy/run.ps1 -Case Physics -Save <上方专用输入>，输出和清理流程同首批。

### 2026-12-31 21:14 · M1.2d2 第二批 Physics 偏移表对照进行中

本批 %TEMP%/ovoni-endless-galaxy-1e803bb1-acbc-404e-a700-545aa24a9208/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 21:15 · M1.2d2 重发偏移表仍流失，改测局部分区

ovoni-endless-galaxy-1e803bb1-acbc-404e-a700-545aa24a9208 第二批 Physics 确认 Offset table count=10。第 5 步氧气 1.2794906 kg、水 420 kg、在途 0，与首批总量完全一致，仍失败。游戏退出 0，脚本 1，57 DLL 与告警同前，清理与哈希通过。查看 SubworldZoneRenderData、ProcGen.SubWorld、WorldContainer。未分区格默认 Space，原生舱会逐格同步模拟与托管分区。移除偏移实验，第三批沿用首批，仅改目标分区。

### 2026-12-31 21:15 · M1.2d2 局部分区对照待运行

第三批 ./tests/EndlessGalaxy/run.ps1 -Case Physics -Save <上方专用输入>，输出和恢复方式同前。仅探针对目标 y=0～125 的 8064 格设 Sandstone，y=126～127 留空，构建零警告零错误。

### 2026-12-31 21:15 · M1.2d2 第三批 Physics 局部分区进行中

本批 %TEMP%/ovoni-endless-galaxy-69b59694-09a2-4bda-99da-477049220c24/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 21:16 · M1.2d2 局部分区实验通过，待正式修复

ovoni-endless-galaxy-69b59694-09a2-4bda-99da-477049220c24 第三批 Physics，样本原分区 Space，仅改目标 8064 格为 Sandstone 后，1/10/30 秒氧气 1.5/1.4999999/1.4999998 kg，水全程 500 kg，10/30 秒均在底格，铜 299.6875/300.3125 K。150 正步覆盖，末行 PASS，游戏及脚本退出 0，57 DLL 同前，哈希与清理通过。当前修正仅在探针中，待移至正式项目再验。

### 2026-12-31 21:17 · M1.2d2 正式分区修复已构建，待复测

正式 AsteroidWrite 增加分区预检、8064 个原生分区消息、托管表和整格多边形。探针移除临时分区操作，新增独立消息及全图多边形、分区取证。正式与探针构建零警告零错误，分发 6 文件。第四批 ./tests/EndlessGalaxy/run.ps1 -Case Physics -Save <上方专用输入>，输出、恢复同前。

### 2026-12-31 21:18 · M1.2d2 第四批 Physics 正式分区进行中

本批 %TEMP%/ovoni-endless-galaxy-e6647eb8-b9ba-4e51-a5e3-f30cb32abd79/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 21:19 · M1.2d2 正式物理采样通过，M1.2d3 待对照

第四批 %TEMP%/ovoni-endless-galaxy-e6647eb8-b9ba-4e51-a5e3-f30cb32abd79/，T01、拒绝和同帧提交、Physics PASS，57 DLL 同前，早期告警同前。游戏及脚本退出 0，恢复清理与哈希核验通过。第 50 正步起点 5134 对象，8064 格分区与多边形、5999 个写格消息正确。第 2 步格值生效，150 正步覆盖完整。1/10/30 秒氧气 1.5/1.5/1.5000002 kg，水均 500 kg，10/30 秒底格 500 kg，末次氧气首尾 0.25013766/0.2498959 kg，铜 299.6875/300.3125 K。8192 格、376 边界、214 铁矿逐项通过，保存阻止最后归零。TerrainChecks 135 个种子、43 项拒绝、重试 PASS。尚待同一构建对照。

### 2026-12-31 21:19 · M1.2d3 同构建原世界对照与回归

起点 7955e88，工作区干净。./tests/EndlessGalaxy/run.ps1 -Case Control -Save <上方专用输入>，逐批复核后再用 -Case Physics、Commit、Layout 回归。输出 %TEMP%/ovoni-endless-galaxy-<GUID>/，按测试 README 恢复。对照组之间有自然差异时复跑，保留首个不符点。

### 2026-12-31 21:20 · M1.2d3 7955e88 Control A 进行中

本批 %TEMP%/ovoni-endless-galaxy-e37cbcbe-5bc2-4de4-b5d3-05a1bfe52f5e/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 21:20 · M1.2d3 Control A 通过，发现分配外围变化

ovoni-endless-galaxy-e37cbcbe-5bc2-4de4-b5d3-05a1bfe52f5e，脚本和游戏退出 0，PASS，57 DLL 同前，清理与哈希通过。200 正步、46 零步，5136→5135 对象。与早期 Control 对照有开局掉落种子数量、后续新物品编号、气液等自然差异。离线对比两份 Physics 快照与各自起点，目标外围 x=601、666 和 y=128 共 322 个无主格从真空变成 9999 kg、0 K 的 Unobtanium。Control 变化为零。需单独验证原生分配边界，暂不判定通过。

### 2026-12-31 21:21 · M1.2d3 原生分配隔离探针待运行

探针编译零警告零错误，./tests/EndlessGalaxy/run.ps1 -Case Allocation -Save <上方专用输入>。第 50 正步先通过预检再持有保存阻止，仅 Grid.GetFreeGridSpace，5 正步后记录二进制并退出，临时目录和恢复方式同前。

### 2026-12-31 21:21 · M1.2d3 Allocation 隔离进行中

本批 %TEMP%/ovoni-endless-galaxy-abcc5db6-e462-4af5-91b1-dee6f44840cc/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 21:22 · M1.2d3 已确认原生分配建立外沿，补预检

ovoni-endless-galaxy-abcc5db6-e462-4af5-91b1-dee6f44840cc Allocation 末行 PASS，游戏与脚本退出 0，57 DLL、早期告警同前，清理和哈希通过。Python 逐格比对 0、5 步，全图无主格中仅 322 个内圈格从 (255,211,0,0,255,0,0) 变为 (255,119,9999,0,255,0,0)。未注册世界或发送替换消息也出现，符合释放接口的范围。按原生外沿保护一格缓冲并在正式路径核对，外围其余 326 格应原样保留。

### 2026-12-31 21:23 · M1.2d3 外沿预检及取证已构建

分配预检向四周扩一格并裁剪，要求真空、零质量、无世界或对象。探针对外围 648 格逐项核对七个值。正式与探针编译零警告零错误。依次用新副本执行 ./tests/EndlessGalaxy/run.ps1 -Case Allocation、Control 两批、Physics、Commit、Layout 各自传 -Save <上方专用输入>，临时目录、退出和恢复同前。

### 2026-12-31 21:23 · M1.2d3 Allocation native 进行中

本批 %TEMP%/ovoni-endless-galaxy-29ef3ca1-9ed3-47d4-80b1-f95957108b9d/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 21:24 · M1.2d3 外圈原值断言失败，复核旧屏障

ovoni-endless-galaxy-29ef3ca1-9ed3-47d4-80b1-f95957108b9d Allocation 在第 50 步分配前 (600,0) 发现原有 9999 kg、293 K 中子物质。早期误把未变化的 326 格当作全真空。重新读取两批二进制，确认其中 80 格原有屏障、246 格真空。游戏退出 0、脚本 1，57 DLL 同前，哈希和清理通过。修正测试逐格期望，保护旧屏障。

### 2026-12-31 21:24 · M1.2d3 Allocation native2 进行中

本批 %TEMP%/ovoni-endless-galaxy-0ac137ea-96d5-422c-970b-07552fdfe9a8/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 21:25 · M1.2d3 原生外沿验证通过，待跨进程对照

ovoni-endless-galaxy-0ac137ea-96d5-422c-970b-07552fdfe9a8 Allocation 复测 PASS，脚本与游戏退出 0，57 DLL 同前，哈希与清理通过。预检通过，计数 0→1→0，648 个外围格精确匹配。新增 322 个外沿格，保留旧 80 格和其余 246 个真空格，全部其他无主格一致。

### 2026-12-31 21:25 · M1.2d3 同构建对照开始

起点 1910f01，工作区干净。按 ./tests/EndlessGalaxy/run.ps1 -Case Control、Control、Physics、Commit、Layout 各传 -Save <上方专用输入>，每批复核后再启动下一批。临时目录、恢复方式同前。

### 2026-12-31 21:26 · M1.2d3 Control baseA 进行中

本批 %TEMP%/ovoni-endless-galaxy-6169b629-d6ef-4abf-ada1-36fee57b62ed/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 21:27 · M1.2d3 Control A 通过

1910f01，%TEMP%/ovoni-endless-galaxy-6169b629-d6ef-4abf-ada1-36fee57b62ed/。末行 PASS，游戏及脚本退出 0，配置、存档哈希和清理通过，原有 ActionToBinding 及翻译提示同前。57 DLL 同 Commit，正步 200、零步 46，外围 648 格一致。5134→5133。

### 2026-12-31 21:27 · M1.2d3 Control baseB 进行中

本批 %TEMP%/ovoni-endless-galaxy-b24eff41-7f8b-4082-8f55-b9e804f6b46c/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 21:28 · M1.2d3 Control B 通过

1910f01，%TEMP%/ovoni-endless-galaxy-b24eff41-7f8b-4082-8f55-b9e804f6b46c/。末行 PASS，游戏及脚本退出 0，配置、存档哈希和清理通过，原有 ActionToBinding 及翻译提示同前。57 DLL 同前，正步 200、零步 46，外围 648 格一致。5135→5134。

### 2026-12-31 21:28 · M1.2d3 Physics test 进行中

本批 %TEMP%/ovoni-endless-galaxy-0a50cc2b-ff46-48be-a675-01a9be4c937a/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 21:29 · M1.2d3 Physics 通过

1910f01，%TEMP%/ovoni-endless-galaxy-0a50cc2b-ff46-48be-a675-01a9be4c937a/。末行 PASS，游戏及脚本退出 0，配置、存档哈希和清理通过，原有 ActionToBinding 及翻译提示同前。57 DLL 同前，200 正步，覆盖 150。1、10、30 秒氧气 1.5000001、1.5、1.5000001 kg，10/30 秒水 500 kg 已落底，铜 299.6875/300.3125 K。首次 compare.py 结构与对象通过，动态差异待核。

### 2026-12-31 21:29 · M1.2d3 Commit commit2 进行中

本批 %TEMP%/ovoni-endless-galaxy-3f92485c-7751-44ff-8173-f55cfd056d41/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 21:30 · M1.2d3 Commit 回归 通过

1910f01，%TEMP%/ovoni-endless-galaxy-3f92485c-7751-44ff-8173-f55cfd056d41/。末行 PASS，游戏及脚本退出 0，配置、存档哈希和清理通过，原有 ActionToBinding 及翻译提示同前。57 DLL，原 5127 个对象、397 格星图、分区 8064 格、写格 5999 个、保存阻止和拒绝均通过。

### 2026-12-31 21:30 · M1.2d3 Layout layout 进行中

本批 %TEMP%/ovoni-endless-galaxy-6ae80bcc-c717-418b-88d8-23723446b979/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 21:31 · M1.2d3 Layout 回归 通过

1910f01，%TEMP%/ovoni-endless-galaxy-6ae80bcc-c717-418b-88d8-23723446b979/。末行 PASS，游戏及脚本退出 0，配置、存档哈希和清理通过，原有 ActionToBinding 及翻译提示同前。加载 56 DLL，只有 EndlessGalaxy.dll 与前三批不同。T01 全图 223744 格一致，舱位 95→85。

### 2026-12-31 21:32 · M1.2d3 结构核对通过，动态格差异追加对照

compare.py 核对前三批构建、输入和原布局一致。每次检查 215552 个外部格、140448 个原世界格，原中子边界与固定建筑、存活复制人、对象变化一致。A 与 Physics 的原对象在起点相同。第 50 相对步世界 1 总格质量差 −1.783334 kg，另有三处两对照相同而实测为真空。追加同构建对照，保留差异。命令 ./tests/EndlessGalaxy/run.ps1 -Case Control -Save <上方专用输入>，输出与恢复同前。

### 2026-12-31 21:32 · M1.2d3 Control baseC 进行中

本批 %TEMP%/ovoni-endless-galaxy-c24f8d56-09b4-429a-9c5e-0005dbb90e41/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 21:33 · M1.2d3 Control C 通过

1910f01，%TEMP%/ovoni-endless-galaxy-c24f8d56-09b4-429a-9c5e-0005dbb90e41/。末行 PASS，游戏及脚本退出 0，配置、存档哈希和清理通过，原有 ActionToBinding 及翻译提示同前。57 DLL，正步 200，零步 46，5134→5133 对象。compare.py 复核 A/C/Physics 结构通过。

### 2026-12-31 21:34 · M1.2d3 通过，M1.2 / T02 完成

1910f01 上用 python -X utf8 tests/EndlessGalaxy/compare.py 分别核对 A/B/Physics 和 A/C/Physics。详见[汇总](runtime-reference.md#t02-物理与原世界对照结果)。原边界、编号、对象与外围符合，动态变化对照已复跑。差异较大的 37868 在 Physics 写入前已有 Puft，ilspycmd 核对 PuftConfig。额外用内存样本验证重复目录、跨世界迁移和丢失建筑会被拒绝。git diff --check、构建列表、链接和两组对照复核。未修改随包说明，未运行工坊预览。T03～T05 尚待验证。

### 2026-12-31 21:35 · M1.3a 核对正常航行、登陆和返航入口

起点 a3b2d59，工作区干净。按 T03 查询当前构建接口，确认专用档测试准备、可达地表、航线和火箭流程的可观测断言。

### 2026-12-31 21:38 · M1.3a 航行与登陆接口核对完成

a3b2d59 起步。查游戏缓存、PiTweak 夹具与 ilspycmd，整理[航行接口](runtime-reference.md#t03-航行与登陆接口)和[往返验证](persistence.md#t03-单星往返验证)。T02 封顶阻挡净空检查，原档无火箭。先增加地表入口，再以预建平台验证真实载人火箭往返。仅静态核对，尚未运行 T03。

### 2026-12-31 21:39 · M1.3b 接入可登陆地表

起点 420baeb，工作区干净。先在正式项目生成无顶地表、中央平地和太空带，TerrainChecks 验证地形和拒绝。再在独立探针核对邻近目标、净空、地表刷新和切换。

### 2026-12-31 21:40 · M1.3b 两种地形离线首轮通过

openSky 地表 x=16～47、y=84，y=99 起太空，314 格边界，原型封闭样本为默认。./scripts/build.ps1 -Mod endless-galaxy -Detailed 零警告零错误。TerrainChecks 两种各 135 种子、47 项拒绝和重试 PASS，开放样本 SHA-256 F52AAED44F47EF9ACE7C3013580ACEAF5185CD130CAEA0D873B4719581463088。后续固定摘要，复测并接入游戏切换。

### 2026-12-31 21:42 · M1.3b Surface 探针及世界列表接入已构建

复核 WorldSelector、CameraController、UserNavigation、GameHashes。RegisterWorldContainer 只追加列表，动态建舱通过 WorldAdded 增加行，正式入口在提交末触发同事件。固定两种地形摘要后离线 135×2 种子、47 拒绝及重试 PASS。正式和 T02/T03 探针构建零警告零错误。首批 ./tests/EndlessGalaxy/run.ps1 -Case Surface -Save <上方专用输入>，%TEMP%/ovoni-endless-galaxy-<GUID>/，同测试 README，退出后复核临时文件与备份。

### 2026-12-31 21:43 · M1.3b Surface surface1 进行中

本批 %TEMP%/ovoni-endless-galaxy-c4bc6f6a-1a5c-441e-95d7-452423b2e60a/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 21:43 · M1.3b Surface 首批通过，待封闭样本回归

%TEMP%/ovoni-endless-galaxy-c4bc6f6a-1a5c-441e-95d7-452423b2e60a/，T01 与 Surface PASS，游戏及脚本退出 0，57 DLL 与早期告警同前，恢复与哈希核验通过。母星 (0,0)，二圈 12 个空格，选 (0,-2)。地表 32 格全揭示，314 个边界，净空至 127。星图 SelectHex 选中新实体；WorldSelector 切 9、0，相机 (634,106)、(71,45)。继续 ./tests/EndlessGalaxy/run.ps1 -Case Physics -Save <上方专用输入>，临时目录和恢复同前。

### 2026-12-31 21:44 · M1.3b Physics physics3 进行中

本批 %TEMP%/ovoni-endless-galaxy-f500314c-4125-4ce5-be93-f3f02eba74a5/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 21:44 · M1.3b 地表与切换通过，M1.3c 待开始

%TEMP%/ovoni-endless-galaxy-f500314c-4125-4ce5-be93-f3f02eba74a5/，回归 Physics PASS，57 DLL、早期告警同前，游戏和脚本退出 0，恢复清理和哈希通过。30 秒氧气 1.4999998 kg，水 500 kg，铜 299.6875/300.3125 K，376 格边界、648 格外围和同帧原世界通过。独立 Layout 编译零警告零错误。构建列表 15 项，分发 6 文件，114 个相对链接、55 个锚点通过。尚未组装或航行。

### 2026-12-31 21:45 · M1.3c1 准备两端平台与真实舱室

起点 a72ee2d。复用 Surface 与 PiTweak 的测试准备方法，按 T03 建造原生火箭和舱室，先验证归属、门、平台可达性与星图选点，再接入驾驶员。

### 2026-12-31 21:46 · M1.3c1 Rocket 夹具已构建

零警告零错误。首批 ./tests/EndlessGalaxy/run.ps1 -Case Rocket -Save <上方专用输入>，输出 %TEMP%/ovoni-endless-galaxy-<GUID>/，按测试 README 恢复。原生建舱模板、配对、航线和燃料均待实测。

### 2026-12-31 21:46 · M1.3c1 Rocket rocket1 进行中

本批 %TEMP%/ovoni-endless-galaxy-318e6eb7-89c8-4020-905a-8d70a0918939/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 21:47 · M1.3c1 舱室和航线通过，待驾驶员登舱

首批 %TEMP%/ovoni-endless-galaxy-318e6eb7-89c8-4020-905a-8d70a0918939/ Rocket PASS，57 DLL 与早期提示同前，游戏与脚本退出 0，恢复清理、输入和配置哈希通过。新舱 10、(668,0)、28×22，配对、控制站和切换通过。100 kg 航程 6，选中两格目标 CanLandImmediately，准备条件为真。详见[建舱实测](runtime-reference.md#t03-建舱实测)。

### 2026-12-31 21:48 · M1.3c2 准备驾驶员并验证真实登舱

起点 ba479d5。复用双平台和小舱，专用副本准备驾驶技能、太空服和平台通路，经游戏分配、登舱路径核对控制站及发射条件。

### 2026-12-31 21:52 · M1.3c2 Board 待验证

接通 Board。GetCrewBoardedFraction 返回 firstpass 的 Tuple，以 Deconstruct 修正 Item1/Item2 造成的 CS1061。dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release --nologo -p:T02=true 零警告零错误。./tests/EndlessGalaxy/run.ps1 -Case Board -Save <上方专用输入>，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/，超时按测试 README 恢复。

### 2026-12-31 21:52 · M1.3c2 Board board1 进行中

本批 %TEMP%/ovoni-endless-galaxy-74e68a51-698f-4128-a3cf-d1f93e2deec4/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 21:53 · M1.3c2 Board 待复测

%TEMP%/ovoni-endless-galaxy-74e68a51-698f-4128-a3cf-d1f93e2deec4/。外门和内门均可达，驾驶员世界已变，MigrateMinion 计数为 0。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。核对实际过门时序与事件接口后再跑 Board。

### 2026-12-31 21:55 · M1.3c2 过门取证修正

核对 release 766861 的 Assembly-CSharp 调用点，正常过门走 NavTeleportTransitionLayer.BeginTransition。增加过门任务、源格与目标格检查，抵达后要求世界和人员列表同时确认，记录到访标志。构建零警告零错误，沿用 Board 命令复测。

### 2026-12-31 21:55 · M1.3c2 Board board2 进行中

本批 %TEMP%/ovoni-endless-galaxy-220dd239-8292-43d5-9320-2e454d1891e5/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 21:56 · M1.3c2 Board 待复测

%TEMP%/ovoni-endless-galaxy-220dd239-8292-43d5-9320-2e454d1891e5/。第二批在 (11,237) 超时，内外可达，剩氧 74.58 kg，Player.log 出现两次 OnDeath。Rocket 与两批 Board 均有 SetAchievement SOFT_LAUNCH 和 StoreStats True、建舱端口及布局警告。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。隔离后续成就写入，核对两名复制人的生存条件，追查建舱警告。

### 2026-12-31 21:58 · M1.3c2 测试隔离与补给

核对 SteamAchievementService.Unlock 是当前版成就写入入口。一次性探针启动时设置前置拦截，脚本复查日志。Board 解暂停前记录两个复制人的热量、精力和呼吸，单次补满热量和精力，新增死亡原因记录与存活断言。探针构建通过，沿用 Board 复测。

### 2026-12-31 21:58 · M1.3c2 Board board3 进行中

本批 %TEMP%/ovoni-endless-galaxy-ae705d1d-2404-4a2d-ba89-b2f2d5fbf7cd/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 21:59 · M1.3c2 过门通过，补给待复核

%TEMP%/ovoni-endless-galaxy-ae705d1d-2404-4a2d-ba89-b2f2d5fbf7cd/ Board PASS。RocketEnterExit (12,237)→(670,2)，舱内 1/1，氧气 74.440094 kg，控制台与发射就绪为真，到访标志仍为假。拦截 SOFT_LAUNCH，Player.log 无成就写入。游戏和脚本退出 0，57 DLL，清理和哈希通过。输入人员热量 3424364.8 / 3114442.2，呼吸 37.27 / 0，早期死亡原因待对照。端口提示位于 CustomRocketInterior 修改的舱内 (682,20)、(681,1)，布局警告在建舱前已有。

### 2026-12-31 21:59 · M1.3c2 无补给生存对照

临时 Board 在 T01 后阻止保存，原布局解暂停，每 5 模拟秒记录呼吸、所在格、HP 和热量，最多 80 秒，主动抛 Survival control only，预期脚本非零。沿用 Board 命令和恢复流程。

### 2026-12-31 21:59 · M1.3c2 Board survive 进行中

本批 %TEMP%/ovoni-endless-galaxy-60289594-9245-4a2a-ad5d-b0b1a876b804/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 22:00 · M1.3c2 真空起点已核实

对照 %TEMP%/ovoni-endless-galaxy-60289594-9245-4a2a-ad5d-b0b1a876b804/ 无星球和火箭写入。两人从 (99,180)、(100,180) 开始均处真空，呼吸 37.27 和 0，75 秒均为 0，HP 100，热量充足。SuffocationMonitor 失能后另倒计时 120 秒。对照按预期中止，游戏退出 0，配置、输入和清理通过。

### 2026-12-31 22:01 · M1.3c2 双人供氧待验证

移除临时对照与热量、精力准备。Board 解暂停前穿两套 75 kg 氧气太空服，取呼吸较多者驾驶。登舱后每 10 模拟秒检查两名复制人的呼吸与存活，共 180 秒。探针零警告零错误，沿用 Board 命令。

### 2026-12-31 22:01 · M1.3c2 Board board4 进行中

本批 %TEMP%/ovoni-endless-galaxy-0bb1da1b-6395-46ce-a73c-50c8bc94374e/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 22:03 · M1.3c2 驾驶员登舱通过

%TEMP%/ovoni-endless-galaxy-0bb1da1b-6395-46ce-a73c-50c8bc94374e/ Board PASS。两套太空服，真实过门与 180 秒存活通过，见[登舱结果](runtime-reference.md#t03-驾驶员与登舱)。拦截 SOFT_LAUNCH，57 DLL、早期提示及舱内端口警告同前，游戏和脚本退出 0，哈希清理通过。默认和带 T02 的构建零警告零错误。尚未发射。

### 2026-12-31 22:04 · M1.3d1 载人去程与着陆

起点 f5a7bc1，Board 通过，检查 15 项构建、119 链接、58 锚点、diff 和暂存区通过。接入发射请求、控制台驾驶取证、航线推进和目标平台落地。

### 2026-12-31 22:05 · M1.3d1 Flight 待实测

接入控制台驾驶、四个状态变化、逐格路径、两格燃料、舱亲缘和实际落点校验。 构建零警告零错误。./tests/EndlessGalaxy/run.ps1 -Case Flight -Save <上方专用输入>，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/，恢复见 tests/EndlessGalaxy/README.md。

### 2026-12-31 22:06 · M1.3d1 Flight flight1 进行中

本批 %TEMP%/ovoni-endless-galaxy-ec18e3e3-413c-4691-abf9-69872acd4e8c/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 22:07 · M1.3d1 Flight 待复测

%TEMP%/ovoni-endless-galaxy-ec18e3e3-413c-4691-abf9-69872acd4e8c/。驾驶员触发完整状态序列，两格抵达，落点 (634,87)，舱父世界 9。耗油断言失败，FuelRemaining 为向上取整的 100→84→67，理论消耗 33.333332 kg。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。按储罐 GetAmountAvailable 校验每格实际耗油，保留取整结果对照。

### 2026-12-31 22:07 · M1.3d1 Flight 待实测

逐格校验实测质量和取整显示，落地两秒后再核对总量，误差上限 0.01 kg。 构建零警告零错误。./tests/EndlessGalaxy/run.ps1 -Case Flight -Save <上方专用输入>，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/，恢复见 tests/EndlessGalaxy/README.md。

### 2026-12-31 22:07 · M1.3d1 Flight flight2 进行中

本批 %TEMP%/ovoni-endless-galaxy-f75276e4-7a6a-413b-8750-529c91d15038/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 22:08 · M1.3d1 驾驶工作和两格去程着陆通过

%TEMP%/ovoni-endless-galaxy-f75276e4-7a6a-413b-8750-529c91d15038/。Flight PASS。原生驾驶工作、四次状态切换、逐格耗油、引擎落点、母星空平台、舱室与全图归属通过。见[飞行结果](runtime-reference.md#t03-载人飞行)。 57 DLL，早期提示同前，游戏和脚本退出 0，清理与哈希核验通过。

### 2026-12-31 22:09 · M1.3d2 出舱、再登舱与返航

起点 22e6206，Flight 验证及 15 项构建列表、122 链接、60 锚点、diff 与暂存区检查通过。接入原生移动、出舱取证与原航线返程。

### 2026-12-31 22:10 · M1.3d2 Return 待实测

接入 Release 与 MoveToLocationMonitor，验证新星 (641,85)、原生再次选点、重新登舱、返航和母星平台 (10,235) 出舱。 构建零警告零错误。./tests/EndlessGalaxy/run.ps1 -Case Return -Save <上方专用输入>，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/，恢复见 tests/EndlessGalaxy/README.md。

### 2026-12-31 22:10 · M1.3d2 Return return1 进行中

本批 %TEMP%/ovoni-endless-galaxy-667c24ca-8465-48fb-a609-10076ec5df4b/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 22:11 · M1.3d2 实际出舱、再登舱和返航通过

%TEMP%/ovoni-endless-galaxy-667c24ca-8465-48fb-a609-10076ec5df4b/。Return PASS。四次过门，两次原生发射，地表和母星均可达。见[往返结果](runtime-reference.md#t03-出舱与返航)。发现实际登陆后世界 9 的 IsDupeVisited 仍为假，需补访问记录。 57 DLL，早期提示同前，游戏和脚本退出 0，清理与哈希核验通过。

### 2026-12-31 22:12 · M1.3d3 记录首次实际人员到访

起点 138c592，Return 通过，15 项构建列表、125 链接、63 锚点与暂存区检查通过。修复新星过门后原生访问标记缺失，验证停靠前后、出舱、返航后的状态与时间。

### 2026-12-31 22:13 · M1.3d3 Return 待实测

给生成的星球挂 AsteroidVisit，正模拟步检查实际人员所在世界。Return 监听 NewWorldVisited 次数、身份与时间，停靠时仍需未访问。修正组件字段和引用比较警告，正式构建与探针均通过，分发 6 文件。 构建零警告零错误。./tests/EndlessGalaxy/run.ps1 -Case Return -Save <上方专用输入>，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/，恢复见 tests/EndlessGalaxy/README.md。

### 2026-12-31 22:13 · M1.3d3 Return visit1 进行中

本批 %TEMP%/ovoni-endless-galaxy-bd270790-7787-4609-a948-4e5a41d65fa4/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 22:14 · M1.3d3 Return 通过，T02 待回归

%TEMP%/ovoni-endless-galaxy-bd270790-7787-4609-a948-4e5a41d65fa4/ Return PASS。停靠时未访问，出舱时世界 9 NewWorldVisited 仅一次，pilotPresent=True，时间 7.6545167 周期，返航后相同。舱室未记访问。57 DLL、拦截 SOFT_LAUNCH、游戏和脚本退出 0，配置和输入哈希通过。TerrainChecks 两模板各 135 种子、47 项拒绝与重试 PASS。回归 ./tests/EndlessGalaxy/run.ps1 -Case Physics -Save <上方专用输入>，按之前流程核对无人世界、物理与外围。

### 2026-12-31 22:15 · M1.3d3 Physics visitPhysics 进行中

本批 %TEMP%/ovoni-endless-galaxy-8da67d4c-d546-4c7f-8d42-3df4d62abac7/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 22:16 · M1.3d3 地表访问记录与无人回归通过

%TEMP%/ovoni-endless-galaxy-8da67d4c-d546-4c7f-8d42-3df4d62abac7/ Physics PASS，57 DLL、早期提示同前。原世界布局、存活人员、648 格外围、无人未访问、150 正步通过。氧气 1.5 kg、水 500 kg、铜 299.6875/300.3125 K。游戏与脚本退出 0，哈希清理通过。本次回归检查人员与到访，跨进程全格对照沿用 T02。

### 2026-12-31 22:16 · M1.3e1 地表实际开采

起点 d098f7e，正式项目、探针、6 个分发文件、15 项构建列表、126 链接、63 锚点和暂存区核对通过。沿用 Return，核对原生挖掘、工作者及产物。

### 2026-12-31 22:17 · M1.3e1 Mine 待实测

沿用 Return，出舱后在 (643,84) 通过 DigTool.PlaceDig 下单，要求同一驾驶员开工与完成、1840 kg 花岗岩消失并产出 920 kg 碎料，误差小于 0.01 kg，随后返航。 构建零警告零错误。./tests/EndlessGalaxy/run.ps1 -Case Mine -Save <上方专用输入>，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/，恢复见 tests/EndlessGalaxy/README.md。

### 2026-12-31 22:17 · M1.3e1 Mine mine1 进行中

本批 %TEMP%/ovoni-endless-galaxy-8b5a9004-b5f3-41b1-877f-d4eaf645d028/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 22:18 · M1.3e1 Mine 待复测

%TEMP%/ovoni-endless-galaxy-8b5a9004-b5f3-41b1-877f-d4eaf645d028/。目标挖空并出现 920 kg 花岗岩。驾驶员 WorkStarted→WorkStopped，未产生 WorkCompleted，断言失败。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。跟踪 WorldDamage.OnDigComplete 原生格子回调并核对该格元素与来源质量，仍要求同一工人及产物。

### 2026-12-31 22:19 · M1.3e1 Mine 待实测

记录格子的 WorldDamage.OnDigComplete 回调与元素质量，要求恰一次，保留 WorkStarted 身份、目标格和碎料核对。 构建零警告零错误。./tests/EndlessGalaxy/run.ps1 -Case Mine -Save <上方专用输入>，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/，恢复见 tests/EndlessGalaxy/README.md。

### 2026-12-31 22:19 · M1.3e1 Mine mine2 进行中

本批 %TEMP%/ovoni-endless-galaxy-5876c427-4721-4d37-b8f4-2d3d167e4ebb/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 22:20 · M1.3e1 挖掘与产物通过

%TEMP%/ovoni-endless-galaxy-5876c427-4721-4d37-b8f4-2d3d167e4ebb/。Mine PASS，原生 Dig 与唯一一次格子完成回调，1840 kg 花岗岩→920 kg 碎料，驾驶员返回母星，见[地表任务](runtime-reference.md#t03-地表任务)。 57 DLL，早期提示同前，游戏和脚本退出 0，清理与哈希核验通过。

### 2026-12-31 22:21 · M1.3e2 用开采物资实际施工

起点 e1d0075，15 项构建、129 链接、65 锚点与暂存区核对通过。目标在 (640,85) 以花岗岩下单储物箱，验证取料送料、实际建造和总量，再返航。

### 2026-12-31 22:22 · M1.3e2 Build 待实测

接入 BuildingDef.TryPlace，确认无预填、实物送达、驾驶员施工及成品与散料合计 920 kg，容差 0.01 kg。修正 CS7036，GetAmount 第二参 false 只计当前世界。 构建零警告零错误。./tests/EndlessGalaxy/run.ps1 -Case Build -Save <上方专用输入>，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/，恢复见 tests/EndlessGalaxy/README.md。

### 2026-12-31 22:22 · M1.3e2 Build build1 进行中

本批 %TEMP%/ovoni-endless-galaxy-ca085cbd-d524-46af-8862-6b528264a8eb/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 22:23 · M1.3e2 送料和实际建造通过

%TEMP%/ovoni-endless-galaxy-ca085cbd-d524-46af-8862-6b528264a8eb/。Build PASS。驾驶员施工，(640,85) 空箱 400 kg，散料 520 kg，往返和访问通过。见[地表任务](runtime-reference.md#t03-地表任务)。 57 DLL，早期提示同前，游戏和脚本退出 0，清理与哈希核验通过。

### 2026-12-31 22:23 · M1.3e3 储物取放与 T03 组合回归

起点 9c89c42，15 项构建列表、131 链接、67 锚点与暂存区检查通过。复用 Build 设置容器、跟踪驾驶员取货与入箱，撤离后核对总量、设置和原世界。

### 2026-12-31 22:25 · M1.3e3 Store 待实测

通过箱容量 150 kg 和花岗岩过滤触发原生搬运，核对驾驶员背包→箱，余料 370 kg、成品 400 kg 和挖空格，返航后复查。另查原始人员、布局、星图、建筑身份与位置及边界质量。 构建零警告零错误。./tests/EndlessGalaxy/run.ps1 -Case Store -Save <上方专用输入>，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/，恢复见 tests/EndlessGalaxy/README.md。

### 2026-12-31 22:25 · M1.3e3 Store store1 进行中

本批 %TEMP%/ovoni-endless-galaxy-e7d4b817-7148-4aea-be21-23ad45c47de4/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 22:26 · M1.3e3 首批 Store 通过

%TEMP%/ovoni-endless-galaxy-e7d4b817-7148-4aea-be21-23ad45c47de4/ Store PASS。StorageFetch 同一人背包 150 kg，箱 150 kg，剩余散料 370 kg，返航后复查一致；原 9 世界、4046 建筑、8165 边界格、2 名存活人员通过。57 DLL，早期提示同前，游戏脚本退出 0，清理哈希通过。

### 2026-12-31 22:27 · M1.3e3 Store 待实测

增加取料和入箱时均在执行 StorageFetch 的检查，返航后核对各星图坐标行星实体唯一。 构建零警告零错误。./tests/EndlessGalaxy/run.ps1 -Case Store -Save <上方专用输入>，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/，恢复见 tests/EndlessGalaxy/README.md。

### 2026-12-31 22:27 · M1.3e3 Store store2 进行中

本批 %TEMP%/ovoni-endless-galaxy-6b72225c-9f76-4252-b383-11a4c077b186/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 22:28 · M1.3e3 组合回归通过，T03 PASS

%TEMP%/ovoni-endless-galaxy-6b72225c-9f76-4252-b383-11a4c077b186/ Store PASS。见[地表任务](runtime-reference.md#t03-地表任务)。取放时均为驾驶员执行 StorageFetch，150 kg 入箱，驾驶员返航剩氧 52.69 kg。原世界与首批相同，星图唯一。57 DLL、早期提示及已知端口警告同前，游戏与脚本退出 0，配置、输入和清理核验通过。离线与正式代码沿用 d098f7e，默认和写入探针构建均零警告零错误。

### 2026-12-31 22:28 · M1.4a 跨进程保存与重读方案

起点 f02a638，T03 已通过，构建列表 15 项、134 链接、69 锚点、diff 与暂存区核验通过。梳理原生入口、专用输出、重读时刻和回归判据。

### 2026-12-31 22:31 · M1.4a 保存路径与检查判据已核对

复用 release 766861 缓存，ilspycmd -t 和 Mono.Cecil 调用点核对见[保存接口](runtime-reference.md#t04-保存与重读接口)及[隔离流程](persistence.md#t04-隔离保存与重读)。注意轮换查活动目录，自动档重读会改指针，另有退休摘要与截图路径。尚未保存。

### 2026-12-31 22:31 · M1.4b1 识别生成星球并恢复到访检测

起点 3b0f7d7。文档相对链接 138、锚点 72、构建列表 15 与暂存区检查通过。给生成的星球写入持久标记，在原生实体 OnSpawn 后按标记接入 AsteroidVisit。验证原星无标记、重复判定和 Store，独立进程读档另测。

### 2026-12-31 22:32 · M1.4b1 Commit 待实测

KPrefabID 持久标签接入，AsteroidGridEntity.OnSpawn 恢复，动态组件跳过保存。Commit 额外校验唯一标记与重复生成拒绝。 构建零警告零错误。./tests/EndlessGalaxy/run.ps1 -Case Commit -Save <上方专用输入>，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/，恢复见 tests/EndlessGalaxy/README.md。

### 2026-12-31 22:32 · M1.4b1 Commit marker1 进行中

本批 %TEMP%/ovoni-endless-galaxy-c29cc405-e819-41e1-a66f-b3dbd106079a/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 22:34 · M1.4b1 Commit 通过

%TEMP%/ovoni-endless-galaxy-c29cc405-e819-41e1-a66f-b3dbd106079a/ Commit PASS。标记和组件仅在世界 9 各一，同帧目标外 215552 格与原 5127 对象通过，第二个独立请求被拒绝。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 22:34 · M1.4b1 Physics marker2 进行中

本批 %TEMP%/ovoni-endless-galaxy-3990acf5-4e89-46c0-be15-cb68094c048c/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 22:35 · M1.4b1 Physics 通过

%TEMP%/ovoni-endless-galaxy-3990acf5-4e89-46c0-be15-cb68094c048c/ Physics PASS。无人新星保持未访问，150 正步，氧气 1.4999998 kg、水 500 kg、铜 299.6875 / 300.3125 K。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 22:35 · M1.4b1 Store marker3 进行中

本批 %TEMP%/ovoni-endless-galaxy-12b35612-cf29-4975-bcd9-76fbad694fb7/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 22:36 · M1.4b1 单星标记运行时回归通过

%TEMP%/ovoni-endless-galaxy-12b35612-cf29-4975-bcd9-76fbad694fb7/ Store PASS，唯一标记和到访组件只在世界 9，星图、挖建取放和返航通过，57 DLL，游戏脚本退出 0，配置、临时文件与存档哈希通过。扩大日志检查后发现模拟可触发周期截图，即使未存档也会更新 RetiredColonies/测试/00000/树液星_cycle_0006.png。实查该文件创建 12 月 25 日，本批 22:35:51 写入。下一步先隔离全部测试的自动截图和摘要。

### 2026-12-31 22:37 · M1.4b2 隔离存档及周期截图路径

起点 34ba399，构建零警告零错误、15 项列表、分发 6 文件、138 链接和 72 锚点及暂存区检查通过。检查同名截图备份，将周期截图、退休摘要、活动路径和保存入口限制在专用批次目录，先回归 Physics 和 Store。

### 2026-12-31 22:38 · M1.4b2 周期截图路径已定位

Timelapser 从 300 秒处判断周期截图，BuildScreenshotPath 和 RetireColonyUtility.SaveColonySummaryData 均以 Util.RootFolder 为基准。28 条过往截图日志指向同一测试殖民地。Klei、临时目录和仓库内仅找到当前文件，SHA-256 144BE1C47496BE7AE50B76C30996FCD3D8F97252EF2319593F6EBEBCB7D61838，无已确认旧版可恢复。测试 DLL 仅对两个方法替换目录，保留原生路径生成和写入流程。

### 2026-12-31 22:38 · M1.4b2 Physics 待实测

探针通过 Transpiler 仅替换摘要和截图方法内的 Util.RootFolder，载入前强制检查。活动路径锁定本批，未请求的保存一律拦截并判失败。脚本复查截图路径。 构建零警告零错误。./tests/EndlessGalaxy/run.ps1 -Case Physics -Save <上方专用输入>，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/，恢复见 tests/EndlessGalaxy/README.md。

### 2026-12-31 22:38 · M1.4b2 Physics paths1 进行中

本批 %TEMP%/ovoni-endless-galaxy-07d959ff-2c6c-4281-9d0f-97b7d792629a/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 22:39 · M1.4b2 Physics 通过

%TEMP%/ovoni-endless-galaxy-07d959ff-2c6c-4281-9d0f-97b7d792629a/ Physics PASS。截图实际落本批 RetiredColonies 子目录（324719 字节）。文档目录原截图哈希与本步开始一致，正步 200。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 22:39 · M1.4b2 Store paths2 进行中

本批 %TEMP%/ovoni-endless-galaxy-6412cc08-b6c9-4309-bf0d-74cd183c7af0/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 22:41 · M1.4b2 测试路径隔离通过

%TEMP%/ovoni-endless-galaxy-6412cc08-b6c9-4309-bf0d-74cd183c7af0/ Store PASS，周期截图与 17236 字节的摘要均在本批 RetiredColonies，57 DLL，游戏与脚本退出 0，配置、原输入、清理和文档目录截图哈希通过。补查 ColonyAchievementTracker 也会调用 SaveColonySummaryData。文档目录测试殖民地摘要曾于 22:35:52 更新，目前 SHA-256 D386AC83A96AAA9311A5DE086974D1D65655C2B8FFCB52C59C5D2F1F3D3E6A2E。Klei、临时与仓库目录内未找到该摘要或周期截图可确认的旧版。

### 2026-12-31 22:41 · M1.4b3 手动保存与同刻检查数据

起点 cb6d8cd，路径隔离和构建列表 15 项、140 链接、72 锚点、暂存区通过。Manual 复用 Store，在撤离且释放写入阻止后暂停，采样并向批次目录写 manual.sav，读头并记录哈希。

### 2026-12-31 22:43 · M1.4b3 Manual 待实测

接通 Manual，Store 后暂停，验证当前指针和保存许可，捕获 expected.json，仅放行一次批次目录 manual.sav，核对返回值、指针、头和时刻。 构建零警告零错误。./tests/EndlessGalaxy/run.ps1 -Case Manual -Save <上方专用输入>，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/，恢复见 tests/EndlessGalaxy/README.md。

### 2026-12-31 22:43 · M1.4b3 Manual manual1 进行中

本批 %TEMP%/ovoni-endless-galaxy-ef0d7e8a-3982-4372-a49e-5364ed2d6391/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 22:44 · M1.4b3 手动保存写入通过

%TEMP%/ovoni-endless-galaxy-ef0d7e8a-3982-4372-a49e-5364ed2d6391/ Manual PASS。参见[手动写入](runtime-reference.md#t04-保存与重读接口)。游戏与脚本退出 0，57 DLL，预览图、周期图、摘要和新档只在批次目录，文档目录原摘要及截图哈希同前，原输入、配置、清理通过。默认和写入探针构建零警告零错误。

### 2026-12-31 22:45 · M1.4b4 手动档独立进程重读

起点 2ca7767，前步 15 项构建、144 链接、75 锚点与暂存区检查通过。核对写入侧 output.json，再复制 manual.sav 和 expected.json，首个正模拟步前比较。

### 2026-12-31 22:47 · M1.4b4 Reload 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Reload -Save "$env:TEMP/ovoni-endless-galaxy-ef0d7e8a-3982-4372-a49e-5364ed2d6391/manual.sav"，新目录与恢复流程同前。

### 2026-12-31 22:47 · M1.4b4 Reload reload1 进行中

本批 %TEMP%/ovoni-endless-galaxy-05ae6f2a-3dd7-48c9-9558-1bf1dfedec7a/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 22:48 · M1.4b4 首次独立重读数据通过，驾驶资格待修正

%TEMP%/ovoni-endless-galaxy-05ae6f2a-3dd7-48c9-9558-1bf1dfedec7a/ Reload PASS，世界、建筑、物品、边界及样本同刻匹配，释放后 520 kg，切回母星后两格航线与两门可达。57 DLL，游戏及脚本退出 0，配置、清理和哈希通过。发现 GetDupePilot 为空。MinionResume.AdditionalGrantedSkillPerkIDs 未序列化，测试准备改用 GrantSkill，补读档后真实登舱，另建新档复测。

### 2026-12-31 22:49 · M1.4b4 Manual 待实测

准备改用 GrantSkill(RocketPiloting1 / Mining1)，保存和重读共用 Store 的库存与挖空格校验。独立重读增加技能、太空服和真实再登舱。 构建零警告零错误。./tests/EndlessGalaxy/run.ps1 -Case Manual -Save <上方专用输入>，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/，恢复见 tests/EndlessGalaxy/README.md。

### 2026-12-31 22:49 · M1.4b4 Manual manual2 进行中

本批 %TEMP%/ovoni-endless-galaxy-617df051-ff37-4297-92e7-9410933d8561/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 22:50 · M1.4b4 Manual 通过

%TEMP%/ovoni-endless-galaxy-617df051-ff37-4297-92e7-9410933d8561/ Manual PASS。授予可保存技能后新档 1303713 字节，时刻 4109.081573486328，箱内 150 kg。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 22:50 · M1.4b4 Reload 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Reload -Save "$env:TEMP/ovoni-endless-galaxy-617df051-ff37-4297-92e7-9410933d8561/manual.sav"，新目录与恢复流程同前。

### 2026-12-31 22:50 · M1.4b4 Reload reload2 进行中

本批 %TEMP%/ovoni-endless-galaxy-91364c25-7a28-4430-8e65-b0408aaa4e00/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 22:52 · M1.4b4 手动档独立重读通过

%TEMP%/ovoni-endless-galaxy-91364c25-7a28-4430-8e65-b0408aaa4e00/ Reload PASS，见[同刻重读](runtime-reference.md#t04-保存与重读接口)。对照和实测文件哈希完全一致，切换、过滤释放、原生选点、驾驶资格、真实过门与发射就绪通过。57 DLL、已知提示同前，游戏及脚本退出 0，清理和哈希通过。

### 2026-12-31 22:52 · M1.4c1 原生周期自动保存

起点 85404c8，前步 15 项构建列表、147 链接、77 锚点与暂存区检查通过。固定输入走完整 Store 后等下一周期，在原生 Save 入口捕获同刻数据，验证自动文件名、目录、指针、头及同目录文件。

### 2026-12-31 22:53 · M1.4c1 Auto 待实测

修正 CS0103，使用 Klei.GenericGameSettings。测试副本自动保存间隔设为 1，监听下一周期 DoAutoSave，仅允许 auto_save 下预期文件，在写入入口留存快照。 构建零警告零错误。./tests/EndlessGalaxy/run.ps1 -Case Auto -Save <上方专用输入>，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/，恢复见 tests/EndlessGalaxy/README.md。

### 2026-12-31 22:54 · M1.4c1 Auto auto1 进行中

本批 %TEMP%/ovoni-endless-galaxy-8e537487-b61c-4df2-80ed-a720bcd9b0c0/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 22:55 · M1.4c1 Auto 通过

%TEMP%/ovoni-endless-galaxy-8e537487-b61c-4df2-80ed-a720bcd9b0c0/ Auto PASS。t=4200.026 自动请求，4216.993 写入，内部周期 7，auto_save/input Cycle 8.sav，1304842 字节。原文档摘要和截图哈希复查通过。相比另一次手动档少 14 个 StaterpillarGenerator，均在世界 1，需核对生命周期。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 22:57 · M1.4c1 周期写入与建筑差异核验通过

手动及自动批与 Physics 基线按持久编号、类型和格号比对，各 4046 座全在。两批建筑差异仅世界 1 的临时 StaterpillarGenerator，已核对睡眠起止和生成清理逻辑，见[自动写入](runtime-reference.md#t04-保存与重读接口)。

### 2026-12-31 22:57 · M1.4c2 原生自动档独立重读

起点 07bbe6a，前步 15 项构建、149 链接、79 锚点、暂存区通过。复用 Reload 并从写入批 case、输出哈希及文件头核对类型。

### 2026-12-31 22:57 · M1.4c2 Reload 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Reload -Save "$env:TEMP/ovoni-endless-galaxy-8e537487-b61c-4df2-80ed-a720bcd9b0c0/auto_save/input Cycle 8.sav"，新目录与恢复流程同前。

### 2026-12-31 22:57 · M1.4c2 Reload reloadAuto1 进行中

本批 %TEMP%/ovoni-endless-galaxy-527352fb-0008-4d43-87e2-ca0bac8d3525/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 22:58 · M1.4c2 自动档 Reload 待复测

%TEMP%/ovoni-endless-galaxy-527352fb-0008-4d43-87e2-ca0bac8d3525/。自动档时刻 4216.9928150177、4139 建筑、物品、封闭腔和原边界一致。首个差异局部 (19,89) 二氧化碳 0.2492666→0.2331885 kg、301.86792→302.01343 K。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。比较全部差异并核对 Sim.Save 与托管回读时序，维持原容差。

### 2026-12-31 23:00 · M1.4c2 自动档逐格差异定位

首批重读全部差异统计，11 格元素变化均在 y=99 的 CO₂ 与真空之间。质量差 647 格（645 格 CO₂、2 格氧气），最大 0.02966 kg，温度差 651 格，CO₂ 总量 89.543806→89.338328 kg。Game.UnsafeSim200ms 先发 NewGameFrame 再由 StepTheSim 经 PrepareGameData 刷新托管指针。检查原生保存后同一时刻的下一次零步回读。

### 2026-12-31 23:01 · M1.4c2 Auto 待实测

Sim.Save 经 SIM_BeginSave 和 SIM_EndSave 从原生层写入。保留运行中入口 at-save.json，保存返回后暂停，限定第一个 UnsafeSim200ms 回读 dt=0 且时间完全相同，对照对象和边界，独立记录 expected.json 供跨进程逐格验证。 构建零警告零错误。./tests/EndlessGalaxy/run.ps1 -Case Auto -Save <上方专用输入>，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/，恢复见 tests/EndlessGalaxy/README.md。

### 2026-12-31 23:01 · M1.4c2 Auto auto2 进行中

本批 %TEMP%/ovoni-endless-galaxy-ba3bfdf2-7a2d-43f6-bdcb-26cb30db343d/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:02 · M1.4c2 Auto 通过

%TEMP%/ovoni-endless-galaxy-ba3bfdf2-7a2d-43f6-bdcb-26cb30db343d/ Auto PASS。实际保存 4216.592821121216 秒，文件 E9903A8A…F0C04A，保存返回后第一帧 dt=0、时钟完全相同、对象全匹配。两视图仍有 8 格元素、645 格质量、640 格温度变化，CO₂ 88.251994→88.048875 kg，呈现首批同类差异。摘要和周期图原路径哈希稳定。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 23:02 · M1.4c2 Reload 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Reload -Save "$env:TEMP/ovoni-endless-galaxy-ba3bfdf2-7a2d-43f6-bdcb-26cb30db343d/auto_save/input Cycle 8.sav"，新目录与恢复流程同前。

### 2026-12-31 23:03 · M1.4c2 Reload reloadAuto2 进行中

本批 %TEMP%/ovoni-endless-galaxy-b1d98e02-f9dc-499f-8c00-5545ba452f6a/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:04 · M1.4c2 Reload 通过

%TEMP%/ovoni-endless-galaxy-b1d98e02-f9dc-499f-8c00-5545ba452f6a/ Reload PASS。自动档时刻 4216.592821121216，头标记正确，expected 与 actual 同为 3F151CD9…805A2E，11 世界、4139 建筑、2 人、2 物品、8165 原边界、8192 星球格（含全部温度与质量）零差异。切换、释放库存至 520 kg、航线、驾驶员进舱和发射就绪通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 23:04 · M1.4c2 Reload 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Reload -Save "$env:TEMP/ovoni-endless-galaxy-617df051-ff37-4297-92e7-9410933d8561/manual.sav"，新目录与恢复流程同前。

### 2026-12-31 23:04 · M1.4c2 Reload reloadManual3 进行中

本批 %TEMP%/ovoni-endless-galaxy-10672dc9-edc8-46b7-ae35-83b9a59f42a3/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:05 · M1.4c2 T04 通过

手动档回归 %TEMP%/ovoni-endless-galaxy-10672dc9-edc8-46b7-ae35-83b9a59f42a3/ PASS。4109.081573486328 秒、4153 建筑，同刻快照哈希 5E6CA634…A660DA 再次一致，释放库存和登舱通过。两种档的重读均已验证，57 DLL、已知提示同前，游戏和脚本退出 0，原路径摘要及截图哈希稳定，清理恢复通过。验证对象限当前地形、样本、挖格、箱及散料、火箭、人员和原边界。管网、喷泉、植物和封存计时待 M2。

### 2026-12-31 23:05 · M1.4d1 T05 故障边界调查

起点 3a66754。T04 两种探针构建零警告零错误，15 项构建列表、152 链接、82 锚点、两类 diff --check 通过。核对正式写入、存储保护与恢复入口，制定五阶段故障对照。

### 2026-12-31 23:06 · M1.4d1 T05 方案通过

核对保存前置副作用、原生失败返回与保存阻止计数，按五个注入点登记隔离、恢复、唯一性和独立读回条件。原生写格后用完整输入重试，禁止释放活网格。

### 2026-12-31 23:07 · M1.4d2 保护未完成的正式写入

起点 865bfe5，前步 15 项列表、153 链接、83 锚点、diff 检查通过。已确认 SaveLoader.Instance 随生命周期创建与销毁。正式入口在分配前登记保存保护，成功确认后解除，失败会话保留隔离。

### 2026-12-31 23:07 · M1.4d2 Commit 待实测

正式和探针均构建通过，正式目录 6 件。AsteroidWrite.Complete 成功确认，按 SaveLoader 实例保护直接保存。复核全部拒绝、重复请求与正常释放。 构建零警告零错误。./tests/EndlessGalaxy/run.ps1 -Case Commit -Save <上方专用输入>，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/，恢复见 tests/EndlessGalaxy/README.md。

### 2026-12-31 23:07 · M1.4d2 Commit guardCommit 进行中

本批 %TEMP%/ovoni-endless-galaxy-6b97885c-34b6-48aa-ae83-4b839335d15c/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:08 · M1.4d2 Commit 通过

%TEMP%/ovoni-endless-galaxy-6b97885c-34b6-48aa-ae83-4b839335d15c/ Commit PASS。正式正常路径与 T01 通过，215552 格、5127 对象与397 星图格符合，分配 1、注册 1、分区 8064、写格 5999，保存阻止 1→0，重复请求均拒绝。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 23:09 · M1.4d2 Allocate 待实测

故障探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Fault -Stage Allocate -Save <上方专用输入>，独立批次与恢复同前。核验故障位置、保存阻止、拒绝直接写盘及同局重试。

### 2026-12-31 23:09 · M1.4d2 Fault Allocate 进行中

本批 %TEMP%/ovoni-endless-galaxy-070a1ee4-e66b-41f1-b6b6-0f87cd9af7b4/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:10 · M1.4d2 Fault Allocate 通过

%TEMP%/ovoni-endless-galaxy-070a1ee4-e66b-41f1-b6b6-0f87cd9af7b4/ Fault Allocate PASS。分配成功返回 offset=(602,0) 后抛错，9 世界，注册、分区、写格均 0，保存阻止 1→0，同局重试拒绝，直接手动保存 IOException，直接自动保存返回 input 路径，未产生文件。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 23:10 · M1.4d2 保存保护与 Allocate 通过

正式和两种探针零警告零错误。正式保护按 SaveLoader 实例生效，事后原生标记释放，Player.log 确认 Incomplete asteroid 警告，档案摘要与周期图哈希稳定。已验证 T01、T02 同帧提交和分配后失败拦截。T02 物理、T03 与 T04 待回归，其他故障点待实测。

### 2026-12-31 23:11 · M1.4d3 接入故障后重试与独立读回

起点 d77fda3，提交前 15 项构建列表、155 链接、84 锚点、产物、diff 和正式、探针构建通过。对上述 Allocate 批次再复制并复用 T02 Commit。保存前与重读后均暂停，比较全部地形归属、质量、元素、物品和建筑持久标识。

### 2026-12-31 23:11 · M1.4d3 Retry 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Retry -Save "$env:TEMP/ovoni-endless-galaxy-070a1ee4-e66b-41f1-b6b6-0f87cd9af7b4/input.sav"，新目录与恢复流程同前。

### 2026-12-31 23:11 · M1.4d3 Retry allocateRetry1 进行中

本批 %TEMP%/ovoni-endless-galaxy-950f81a9-2531-4106-a40c-7974ff0069b4/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:12 · M1.4d3 Retry 通过

%TEMP%/ovoni-endless-galaxy-950f81a9-2531-4106-a40c-7974ff0069b4/ Retry PASS。Allocate 隔离批后从完整副本重试，世界 9、8192 格、4046 建筑、17 kg 花岗岩和 23 kg 铜各一件，持久编号 7112977、7112978。恢复保存并写出压缩手动档 1266941 字节。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 23:12 · M1.4d3 Reopen 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Reopen -Save "$env:TEMP/ovoni-endless-galaxy-950f81a9-2531-4106-a40c-7974ff0069b4/manual.sav"，新目录与恢复流程同前。

### 2026-12-31 23:12 · M1.4d3 Reopen allocateReopen1 进行中

本批 %TEMP%/ovoni-endless-galaxy-9be2cb11-e6f4-44eb-9ce1-d6674a092de1/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:13 · M1.4d3 Reopen 通过

%TEMP%/ovoni-endless-galaxy-9be2cb11-e6f4-44eb-9ce1-d6674a092de1/ Reopen PASS。Allocate 重试档 SHA-256 6DA4FFD3…D171C9，重读对象和时刻哈希 362A4DDA…03ABEA 完全一致。10 世界、8192 格、4046 建筑、2 人、2 物品通过。原路径摘要与周期图稳定。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 23:14 · M1.4d3 Reopen 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Reopen -Save "$env:TEMP/ovoni-endless-galaxy-950f81a9-2531-4106-a40c-7974ff0069b4/manual.sav"，新目录与恢复流程同前。

### 2026-12-31 23:14 · M1.4d3 Reopen allocateReopen2 进行中

本批 %TEMP%/ovoni-endless-galaxy-54b656be-b890-4700-8f72-c7421c67ed83/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:15 · M1.4d3 Reopen 通过

%TEMP%/ovoni-endless-galaxy-54b656be-b890-4700-8f72-c7421c67ed83/ Reopen PASS。复用 T04 的建筑、人员和物品标识读取后，已有 Retry 档再次比对完全一致。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 23:15 · M1.4d3 Allocate 完整恢复通过

两种探针构建、15 项构建列表、156 链接、84 锚点与暂存差异检查通过。五阶段中首个阶段完成隔离、重试和再次读档。

### 2026-12-31 23:15 · M1.4d4 剩余四阶段故障矩阵

起点 db234e8。依次 Bind、Cells、Objects、Save，逐批验证拒绝时机与恢复、标识稳定性，每次从前批指定输入创建副本。

### 2026-12-31 23:15 · M1.4d4 Bind 待实测

故障探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Fault -Stage Bind -Save <上方专用输入>，独立批次与恢复同前。核验故障位置、保存阻止、拒绝直接写盘及同局重试。

### 2026-12-31 23:15 · M1.4d4 Fault Bind 进行中

本批 %TEMP%/ovoni-endless-galaxy-12bfca5d-927b-496d-a936-928be8094e75/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:16 · M1.4d4 Bind Fault 通过

%TEMP%/ovoni-endless-galaxy-12bfca5d-927b-496d-a936-928be8094e75/ Bind Fault PASS。10 世界、1 次分配和注册、8064 分区、0 次写格、0 件夹具散料后触发异常。原生阻止 1→0，重试和两类保存拒绝，只留输入。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 23:16 · M1.4d4 Retry 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Retry -Save "$env:TEMP/ovoni-endless-galaxy-12bfca5d-927b-496d-a936-928be8094e75/input.sav"，新目录与恢复流程同前。

### 2026-12-31 23:16 · M1.4d4 Retry BindRetry 进行中

本批 %TEMP%/ovoni-endless-galaxy-736b22de-8782-4f18-b9aa-2504ca4fa6f9/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:17 · M1.4d4 Bind Retry 通过

%TEMP%/ovoni-endless-galaxy-736b22de-8782-4f18-b9aa-2504ca4fa6f9/ Bind Retry PASS。10 世界、4046 建筑、8192 格，花岗岩 17 kg 和铜 23 kg 各一件。manual.sav 指纹 FF16D1DF3A66CA5DE24A437634831722BE823BC6E199113EDF5708F39C3F7AEA。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 23:17 · M1.4d4 Reopen 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Reopen -Save "$env:TEMP/ovoni-endless-galaxy-736b22de-8782-4f18-b9aa-2504ca4fa6f9/manual.sav"，新目录与恢复流程同前。

### 2026-12-31 23:17 · M1.4d4 Reopen BindReopen 进行中

本批 %TEMP%/ovoni-endless-galaxy-2516d795-067a-4520-b19e-1633d2cd6150/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:18 · M1.4d4 Bind Reopen 通过

%TEMP%/ovoni-endless-galaxy-2516d795-067a-4520-b19e-1633d2cd6150/ Bind Reopen PASS。10 世界、4046 建筑、8192 格，花岗岩 17 kg 和铜 23 kg 各一件。读写时刻、布局与对象指纹完全一致 362A4DDA772AEAC75D4619CA2C7C0955E7C4A3F2823CEAF5E453BE1BF603ABEA。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 23:18 · M1.4d4 Cells 待实测

故障探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Fault -Stage Cells -Save <上方专用输入>，独立批次与恢复同前。核验故障位置、保存阻止、拒绝直接写盘及同局重试。

### 2026-12-31 23:18 · M1.4d4 Fault Cells 进行中

本批 %TEMP%/ovoni-endless-galaxy-f1c6bd47-7b90-4594-979d-17c5155bf213/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:19 · M1.4d4 Cells Fault 通过

%TEMP%/ovoni-endless-galaxy-f1c6bd47-7b90-4594-979d-17c5155bf213/ Cells Fault PASS。10 世界、1 次分配和注册、8064 分区、3000 次写格、0 件夹具散料后触发异常。原生阻止 1→0，重试和两类保存拒绝，只留输入。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 23:19 · M1.4d4 Retry 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Retry -Save "$env:TEMP/ovoni-endless-galaxy-f1c6bd47-7b90-4594-979d-17c5155bf213/input.sav"，新目录与恢复流程同前。

### 2026-12-31 23:19 · M1.4d4 Retry CellsRetry 进行中

本批 %TEMP%/ovoni-endless-galaxy-04b29283-7bad-43fc-9568-c54238e62862/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:20 · M1.4d4 Cells Retry 通过

%TEMP%/ovoni-endless-galaxy-04b29283-7bad-43fc-9568-c54238e62862/ Cells Retry PASS。10 世界、4046 建筑、8192 格，花岗岩 17 kg 和铜 23 kg 各一件。manual.sav 指纹 20F2802AC9D88FEFB592F6169751A67E41960F95A6952789F4F72CC03AB58435。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 23:20 · M1.4d4 Reopen 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Reopen -Save "$env:TEMP/ovoni-endless-galaxy-04b29283-7bad-43fc-9568-c54238e62862/manual.sav"，新目录与恢复流程同前。

### 2026-12-31 23:20 · M1.4d4 Reopen CellsReopen 进行中

本批 %TEMP%/ovoni-endless-galaxy-51db9ca4-3051-4622-8557-42668500b36a/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:21 · M1.4d4 Cells Reopen 通过

%TEMP%/ovoni-endless-galaxy-51db9ca4-3051-4622-8557-42668500b36a/ Cells Reopen PASS。10 世界、4046 建筑、8192 格，花岗岩 17 kg 和铜 23 kg 各一件。读写时刻、布局与对象指纹完全一致 362A4DDA772AEAC75D4619CA2C7C0955E7C4A3F2823CEAF5E453BE1BF603ABEA。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 23:21 · M1.4d4 Objects 待实测

故障探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Fault -Stage Objects -Save <上方专用输入>，独立批次与恢复同前。核验故障位置、保存阻止、拒绝直接写盘及同局重试。

### 2026-12-31 23:21 · M1.4d4 Fault Objects 进行中

本批 %TEMP%/ovoni-endless-galaxy-216e04cf-7cd8-4e65-a7a0-693cf0e9447b/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:22 · M1.4d4 Objects Fault 通过

%TEMP%/ovoni-endless-galaxy-216e04cf-7cd8-4e65-a7a0-693cf0e9447b/ Objects Fault PASS。10 世界、1 次分配和注册、8064 分区、5999 次写格、1 件夹具散料后触发异常。原生阻止 1→0，重试和两类保存拒绝，只留输入。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 23:22 · M1.4d4 Retry 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Retry -Save "$env:TEMP/ovoni-endless-galaxy-216e04cf-7cd8-4e65-a7a0-693cf0e9447b/input.sav"，新目录与恢复流程同前。

### 2026-12-31 23:22 · M1.4d4 Retry ObjectsRetry 进行中

本批 %TEMP%/ovoni-endless-galaxy-9894c4b1-d1cb-4b79-8238-19667be19a11/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:22 · M1.4d4 Objects Retry 通过

%TEMP%/ovoni-endless-galaxy-9894c4b1-d1cb-4b79-8238-19667be19a11/ Objects Retry PASS。10 世界、4046 建筑、8192 格，花岗岩 17 kg 和铜 23 kg 各一件。manual.sav 指纹 AFED9846EC2684CD73C4600B53CE30CB3BD25149B38897506F9FE56DF32AFB9D。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 23:22 · M1.4d4 Reopen 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Reopen -Save "$env:TEMP/ovoni-endless-galaxy-9894c4b1-d1cb-4b79-8238-19667be19a11/manual.sav"，新目录与恢复流程同前。

### 2026-12-31 23:23 · M1.4d4 Reopen ObjectsReopen 进行中

本批 %TEMP%/ovoni-endless-galaxy-c848fbd6-b286-46ef-88e3-776c9d359a07/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:23 · M1.4d4 Objects Reopen 通过

%TEMP%/ovoni-endless-galaxy-c848fbd6-b286-46ef-88e3-776c9d359a07/ Objects Reopen PASS。10 世界、4046 建筑、8192 格，花岗岩 17 kg 和铜 23 kg 各一件。读写时刻、布局与对象指纹完全一致 362A4DDA772AEAC75D4619CA2C7C0955E7C4A3F2823CEAF5E453BE1BF603ABEA。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 23:23 · M1.4d4 Save 待实测

故障探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Fault -Stage Save -Save <上方专用输入>，独立批次与恢复同前。核验故障位置、保存阻止、拒绝直接写盘及同局重试。

### 2026-12-31 23:23 · M1.4d4 Fault Save 进行中

本批 %TEMP%/ovoni-endless-galaxy-5d3d6031-15a3-4a70-a8ed-c0e314fda1a5/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:24 · M1.4d4 Save Fault 通过

%TEMP%/ovoni-endless-galaxy-5d3d6031-15a3-4a70-a8ed-c0e314fda1a5/ Save Fault PASS。10 世界、1 次分配和注册、8064 分区、5999 次写格、2 件夹具散料后触发异常。原生阻止 1→0，重试和两类保存拒绝，只留输入。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 23:24 · M1.4d4 Retry 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Retry -Save "$env:TEMP/ovoni-endless-galaxy-5d3d6031-15a3-4a70-a8ed-c0e314fda1a5/input.sav"，新目录与恢复流程同前。

### 2026-12-31 23:24 · M1.4d4 Retry SaveRetry 进行中

本批 %TEMP%/ovoni-endless-galaxy-6203633c-6821-4b0a-a12e-d60439ea53cc/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:25 · M1.4d4 Save Retry 通过

%TEMP%/ovoni-endless-galaxy-6203633c-6821-4b0a-a12e-d60439ea53cc/ Save Retry PASS。10 世界、4046 建筑、8192 格，花岗岩 17 kg 和铜 23 kg 各一件。manual.sav 指纹 CC0552C9A1223356F9D7371FDCEDFAF0A4BA69A0EAC601DD3D774CB99A40A8E6。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 23:25 · M1.4d4 Reopen 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Reopen -Save "$env:TEMP/ovoni-endless-galaxy-6203633c-6821-4b0a-a12e-d60439ea53cc/manual.sav"，新目录与恢复流程同前。

### 2026-12-31 23:25 · M1.4d4 Reopen SaveReopen 进行中

本批 %TEMP%/ovoni-endless-galaxy-cb3a235d-8319-44d1-b8ca-3fc61847420d/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:27 · M1.4d4 Save 重读等待 Steam 启动

批次 cb3a235d，23:25:35 起 Steam 日志 ActionID 81 停在 CheckShaderDepotManifest，Running=0、两个进程均不存在、标记完整，前次已在 23:25:29 移出运行列表。原脚本仍在等待，监测任务结果，不并发启动。

### 2026-12-31 23:31 · M1.4d4 Save 重读启动超时

%TEMP%/ovoni-endless-galaxy-cb3a235d-8319-44d1-b8ca-3fc61847420d/。Steam ActionID 81 到 5 分钟期限仍停在 CheckShaderDepotManifest，Player.log 为前次 23:25:26，未创建本批 result.log。脚本退出 1，配置和存档哈希通过，已复核无进程、Running=0、临时 DLL 与标记均已清理。以同一份已通过的 Retry 产物重开新批。

### 2026-12-31 23:31 · M1.4d4 Reopen 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Reopen -Save "$env:TEMP/ovoni-endless-galaxy-6203633c-6821-4b0a-a12e-d60439ea53cc/manual.sav"，新目录与恢复流程同前。

### 2026-12-31 23:31 · M1.4d4 Reopen SaveReopen 进行中

本批 %TEMP%/ovoni-endless-galaxy-82c8ad64-38dd-4f77-9c8e-dd93d214777f/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:32 · M1.4d4 Steam 启动队列恢复

第二批 82c8ad64 的命令 23:31:07 已到达 Steam，仍无新游戏进程。ActionID 81 超过六分钟只有 CheckShaderDepotManifest。查 Steam Apps 无运行中和更新中的应用，最近游戏退出正常，云同步 23:25:30 完成。以 Steam 自身 -shutdown 和正常启动恢复客户端，脚本仍等待，核对标记和期限后接续。

### 2026-12-31 23:33 · M1.4d4 Steam 登录恢复

客户端正常退出，23:32:54 重启后自动登录成功。一次性标记仍属 82c8ad64 且在脚本期限内，游戏和 Running 复核为空，已向新客户端再次发出 -applaunch 457140。

### 2026-12-31 23:36 · M1.4d4 Save 重读再次启动超时

%TEMP%/ovoni-endless-galaxy-82c8ad64-38dd-4f77-9c8e-dd93d214777f/ 仍无 result.log，脚本超时 1，清理、配置和哈希通过。Player.log 是 23:25 的旧 SaveRetry 批次。新客户端 ActionID 1 在 23:33:13 同样停在 CheckShaderDepotManifest。登录已成功，日志伴有连接超时提示，先复核客户端状态，再试 Steam 临时连接参数。

### 2026-12-31 23:37 · M1.4d4 重试 Steam 启动

复核无活动游戏和更新，正常重启 Steam，临时参数 -silent -tcp，23:36:46 自动登录完成。再次走标准脚本并检查启动和读取。

### 2026-12-31 23:37 · M1.4d4 Reopen 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Reopen -Save "$env:TEMP/ovoni-endless-galaxy-6203633c-6821-4b0a-a12e-d60439ea53cc/manual.sav"，新目录与恢复流程同前。

### 2026-12-31 23:37 · M1.4d4 Reopen SaveReopen 进行中

本批 %TEMP%/ovoni-endless-galaxy-9e03408b-7d7d-47d5-935a-962d6750b1ab/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:37 · M1.4d4 Save Reopen 通过

%TEMP%/ovoni-endless-galaxy-9e03408b-7d7d-47d5-935a-962d6750b1ab/ Save Reopen PASS。10 世界、4046 建筑、8192 格，花岗岩 17 kg 和铜 23 kg 各一件。读写时刻、布局与对象指纹完全一致 362A4DDA772AEAC75D4619CA2C7C0955E7C4A3F2823CEAF5E453BE1BF603ABEA。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 23:38 · M1.4d4 T05 通过

23:37:12 Steam 正常启动，Save 读回通过。五个阶段的故障、重试、读回证据均列于 runtime-reference.md。原生阻止归零，失败局禁止保存和继续生成，完整副本可重试、可保存。恢复都只含唯一世界 9 和两件指定物品。

### 2026-12-31 23:39 · M1.4e1 T02 回归

起点 a2bfbec，前步 15 项列表、158 链接、85 锚点和差异检查通过。用同一构建和固定专用输入，按 50+150 步验证保护改动后的物理推进与外围、原世界。

### 2026-12-31 23:39 · M1.4e1 Control 待实测

a2bfbec T02 regControlA，对齐正步回归。 构建零警告零错误。./tests/EndlessGalaxy/run.ps1 -Case Control -Save <上方专用输入>，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/，恢复见 tests/EndlessGalaxy/README.md。

### 2026-12-31 23:39 · M1.4e1 Control regControlA 进行中

本批 %TEMP%/ovoni-endless-galaxy-944c53de-fe69-4f02-99e3-3d87cc28c9eb/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:39 · M1.4e1 Control 通过

%TEMP%/ovoni-endless-galaxy-944c53de-fe69-4f02-99e3-3d87cc28c9eb/ Control PASS。T02 Control verified frames=246 positive=200 zero=46。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 23:40 · M1.4e1 Control 待实测

a2bfbec T02 regControlB，对齐正步回归。 构建零警告零错误。./tests/EndlessGalaxy/run.ps1 -Case Control -Save <上方专用输入>，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/，恢复见 tests/EndlessGalaxy/README.md。

### 2026-12-31 23:40 · M1.4e1 Control regControlB 进行中

本批 %TEMP%/ovoni-endless-galaxy-e2d9ffad-dc6a-4c44-ae48-f22f1ac7f078/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:41 · M1.4e1 Control 通过

%TEMP%/ovoni-endless-galaxy-e2d9ffad-dc6a-4c44-ae48-f22f1ac7f078/ Control PASS。T02 Control verified frames=246 positive=200 zero=46。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 23:41 · M1.4e1 Physics 待实测

a2bfbec T02 regPhysics，对齐正步回归。 构建零警告零错误。./tests/EndlessGalaxy/run.ps1 -Case Physics -Save <上方专用输入>，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/，恢复见 tests/EndlessGalaxy/README.md。

### 2026-12-31 23:41 · M1.4e1 Physics regPhysics 进行中

本批 %TEMP%/ovoni-endless-galaxy-af09f163-12a4-4435-ac3d-5bdcecd82280/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:43 · M1.4e1 Physics Steam 清单检查停滞

批次 ovoni-endless-galaxy-af09f163-12a4-4435-ac3d-5bdcecd82280，核对 Running=0、无游戏、上批云同步已完成、标记完好。恢复 Steam 客户端和原脚本的启动请求。

### 2026-12-31 23:43 · M1.4e1 Physics 通过

%TEMP%/ovoni-endless-galaxy-af09f163-12a4-4435-ac3d-5bdcecd82280/ Physics PASS。T02 Physics verified frames=246 positive=200 zero=46。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 23:45 · M1.4e1 T02 对照起点未匹配

Physics 由 Steam 重启恢复后 150 步覆盖通过，氧 1.5 kg、水 500 kg、铜 299.6875/300.3125 K。python -X utf8 tests/EndlessGalaxy/compare.py <A> <B> <Physics> 在第 0 步拒绝。提交前对象数 5134、5135、5136，差别限世界 2 BasicPlantFood 和 BasicSingleHarvestPlantSeed 数量及编号。三批之后均消失 Pacu 6976082、SlimeMold 7037651，新增 FishMeat。保留初始对象完全匹配条件，加跑 Control。

### 2026-12-31 23:45 · M1.4e1 Control 待实测

a2bfbec T02 regControlC，对齐正步回归。 构建零警告零错误。./tests/EndlessGalaxy/run.ps1 -Case Control -Save <上方专用输入>，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/，恢复见 tests/EndlessGalaxy/README.md。

### 2026-12-31 23:45 · M1.4e1 Control regControlC 进行中

本批 %TEMP%/ovoni-endless-galaxy-68428d3b-504d-469e-b4f3-9a732c8992a2/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:45 · M1.4e1 Control 通过

%TEMP%/ovoni-endless-galaxy-68428d3b-504d-469e-b4f3-9a732c8992a2/ Control PASS。T02 Control verified frames=246 positive=200 zero=46。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 23:46 · M1.4e1 增补写入对照

Control C 起点 5134，首批 Physics 仍缺 5136 起点相同的对照。补一批相同 Physics，用先前三组没有写入的对照逐一核对。

### 2026-12-31 23:46 · M1.4e1 Physics 待实测

a2bfbec T02 regPhysicsB，对齐正步回归。 构建零警告零错误。./tests/EndlessGalaxy/run.ps1 -Case Physics -Save <上方专用输入>，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/，恢复见 tests/EndlessGalaxy/README.md。

### 2026-12-31 23:46 · M1.4e1 Physics regPhysicsB 进行中

本批 %TEMP%/ovoni-endless-galaxy-1690d3b6-5ae1-4686-b241-74df7715e1ea/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:46 · M1.4e1 Physics 通过

%TEMP%/ovoni-endless-galaxy-1690d3b6-5ae1-4686-b241-74df7715e1ea/ Physics PASS。T02 Physics verified frames=246 positive=200 zero=46。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 23:47 · M1.4e1 T02 回归通过

python -X utf8 tests/EndlessGalaxy/compare.py 分别以 A/C/Physics B、A/B/Physics B 通过。结构、原对象、外围和 4 次原世界采样通过，动态差异和原盐泥泉位置对照见速查。Physics B 30 秒氧气 1.5 kg，水底部 500 kg，铜 299.6875/300.3125 K。Steam 清单停滞在 -tcp 下亦复现，复核现场后正常重启客户端恢复。

### 2026-12-31 23:48 · M1.4e2 Manual 待实测

沿用刚通过的 T02 构建。T03 完整载人流程与 T04 手动档回归。 构建零警告零错误。./tests/EndlessGalaxy/run.ps1 -Case Manual -Save <上方专用输入>，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/，恢复见 tests/EndlessGalaxy/README.md。

### 2026-12-31 23:48 · M1.4e2 Manual regManual 进行中

本批 %TEMP%/ovoni-endless-galaxy-7e8d2e8c-2cc9-431f-bbdd-9d577cf287e6/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:49 · M1.4e2 Manual 通过

%TEMP%/ovoni-endless-galaxy-7e8d2e8c-2cc9-431f-bbdd-9d577cf287e6/ Manual PASS。起点 2ae4012。T03 Store 通过，手动档 4094.6517639160156 秒、4139 建筑、1303041 字节，箱内 150 kg，散料 370 kg，氧气 1.5000002 kg，水 500 kg。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 23:49 · M1.4e2 Reload 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Reload -Save "$env:TEMP/ovoni-endless-galaxy-7e8d2e8c-2cc9-431f-bbdd-9d577cf287e6/manual.sav"，新目录与恢复流程同前。

### 2026-12-31 23:49 · M1.4e2 Reload regReadManual 进行中

本批 %TEMP%/ovoni-endless-galaxy-5d4d25a5-aae6-4a99-8a92-c57d931cf212/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:50 · M1.4e2 Reload 通过

%TEMP%/ovoni-endless-galaxy-5d4d25a5-aae6-4a99-8a92-c57d931cf212/ Reload PASS。手动档同刻 11 世界、4139 建筑、2 人、2 物品、8165 原边界、8192 格与操作回归通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 23:50 · M1.4e2 Auto 待实测

同提交重复 T03 Store，跨周期自动保存与零步同步回归。 构建零警告零错误。./tests/EndlessGalaxy/run.ps1 -Case Auto -Save <上方专用输入>，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/，恢复见 tests/EndlessGalaxy/README.md。

### 2026-12-31 23:50 · M1.4e2 Auto regAuto 进行中

本批 %TEMP%/ovoni-endless-galaxy-9cafe18e-8e0f-49c2-ac19-aac270c8f699/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:52 · M1.4e2 Auto 运行中，离线地形回归通过

dotnet run --project tests/EndlessGalaxy/TerrainChecks -c Release -- (& ./scripts/game-dir.ps1)，两套地形各 135 个种子，47 个拒绝和重试通过。手动保存重读对照哈希同为 16806C62…B125AB。

### 2026-12-31 23:53 · M1.4e2 Auto 通过

%TEMP%/ovoni-endless-galaxy-9cafe18e-8e0f-49c2-ac19-aac270c8f699/ Auto PASS。再次完成 T03 Store 与撤离，内部周期 7，时刻 4216.559488296509，4139 建筑，两件花岗岩，封闭样本完好，档案 1305075 字节。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2026-12-31 23:53 · M1.4e2 Reload 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Reload -Save "$env:TEMP/ovoni-endless-galaxy-9cafe18e-8e0f-49c2-ac19-aac270c8f699/auto_save/input Cycle 8.sav"，新目录与恢复流程同前。

### 2026-12-31 23:53 · M1.4e2 Reload regReadAuto 进行中

本批 %TEMP%/ovoni-endless-galaxy-26a364e5-55a3-4e49-ad46-8c2f52034662/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2026-12-31 23:55 · M1.4e2 Reload Steam 清单检查停滞

批次 ovoni-endless-galaxy-26a364e5-55a3-4e49-ad46-8c2f52034662，核对 Running=0、无游戏、上批云同步已完成、标记完好。恢复 Steam 客户端和原脚本的启动请求。

### 2026-12-31 23:56 · M1.4e2 Reload 临时 -tcp Steam 清单检查停滞

批次 ovoni-endless-galaxy-26a364e5-55a3-4e49-ad46-8c2f52034662，核对 Running=0、无游戏、上批云同步已完成、标记完好。恢复 Steam 客户端和原脚本的启动请求。

### 2026-12-31 23:57 · M1.4e2 自动档读回待新批

Steam 再次停在 CheckShaderDepotManifest，复核无活动任务后正常重启，登录较慢，完成时脚本剩余不足 90 秒，保护检查阻止补发请求。原脚本到期核对现场后改用新目录。

### 2026-12-31 23:58 · M1.4e2 自动档重读启动超时

26a364e5 脚本启动超时，未进入游戏，旧 Player.log 来自写入批。脚本退出 1，标记、DLL、配置和哈希恢复通过。新客户端已登录。

### 2026-12-31 23:58 · M1.4e2 Reload 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Reload -Save "$env:TEMP/ovoni-endless-galaxy-9cafe18e-8e0f-49c2-ac19-aac270c8f699/auto_save/input Cycle 8.sav"，新目录与恢复流程同前。

### 2026-12-31 23:58 · M1.4e2 Reload regReadAuto 进行中

本批 %TEMP%/ovoni-endless-galaxy-4fd0506e-73b8-4223-8e24-b2f293010bae/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2027-01-01 00:00 · M1.4e2 Reload 通过

%TEMP%/ovoni-endless-galaxy-4fd0506e-73b8-4223-8e24-b2f293010bae/ Reload PASS。自动档重读 247FF131…F49D55 完全一致，各对象、星图与 8192 格全通过，实际释放库存、切换、选航、登舱和就绪。资料哈希稳定。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 00:00 · M1 单星登陆、存档和失败恢复通过

M1.1～M1.4 在 release 766861 专用输入上 T01～T05 PASS。T03、T04 新保护后手动和自动均从 Store 完整回归，证据见速查。正式内部原型仅接受一颗，外部触发和平台准备由探针执行。M2 待适配永久记录、引用、管网、库存与设置、植物、喷泉、计时、旧档迁移和未知模组组件。T05 恢复方式为隔离失败实例并从完整存档重试。M3 再测无平台首次开拓。

### 2027-01-01 00:00 · M2.1a 身份、绑定与引用调查

起点 653e1fa，前步验证正式和探针构建、产物、15 项列表、159 链接、85 锚点和差异通过。按 T06 确认永久目录存储、加载顺序、封存拒绝与可验证的最低范围。

### 2027-01-01 00:02 · M2.1a 目录接口与验证范围通过

确认 SaveGame 组件加载、旧标记、colonyGuid、AxialI 构造顺序 r/q、原生注册及清理、引用集合与稀疏编号风险，写回速查与存档设计。

### 2027-01-01 00:02 · M2.1b1 星球目录和 M1 迁移

起点 12e9702，15 项列表、162 链接、86 锚点和差异检查通过。版本字段、存档身份与坐标、既有形态、访问状态和映射检查。

### 2027-01-01 00:04 · M2.1b1 目录接入待实测

正式与探针构建零警告零错误。SaveGame.OnPrefabInit 添加目录，加载后验证旧标记、模板、星图、归属、分区、人员访问状态，建立双向索引。以旧封闭 Retry 档、旧开放自动档、全新 Retry 和独立重读验证迁移标记和持久化。

### 2027-01-01 00:04 · M2.1b1 Reopen 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Reopen -Save "$env:TEMP/ovoni-endless-galaxy-950f81a9-2531-4106-a40c-7974ff0069b4/manual.sav"，新目录与恢复流程同前。

### 2027-01-01 00:04 · M2.1b1 Reopen oldClosed6 进行中

本批 %TEMP%/ovoni-endless-galaxy-af983b55-8af3-4f54-a5f9-7a48ebc858a8/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2027-01-01 00:05 · M2.1b1 Reopen 通过

%TEMP%/ovoni-endless-galaxy-af983b55-8af3-4f54-a5f9-7a48ebc858a8/ Reopen PASS。旧 M1 封闭档迁移为唯一记录 r=−11 q=0，未访问、时间 −1、开放=false，星图和 8192 格、物品与原快照一致，模板为 expansion1::worlds/TundraMoonlet。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 00:05 · M2.1b1 Reload 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Reload -Save "$env:TEMP/ovoni-endless-galaxy-9cafe18e-8e0f-49c2-ac19-aac270c8f699/auto_save/input Cycle 8.sav"，新目录与恢复流程同前。

### 2027-01-01 00:06 · M2.1b1 Reload oldOpen6 进行中

本批 %TEMP%/ovoni-endless-galaxy-05b15c2d-5ac5-4b0b-9438-e7b20f4979fe/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2027-01-01 00:07 · M2.1b1 Reload 通过

%TEMP%/ovoni-endless-galaxy-05b15c2d-5ac5-4b0b-9438-e7b20f4979fe/ Reload PASS。旧 M1 自动档成功迁移唯一记录 r=0 q=−2，开放=true，已到访，原始时间 7.6435194 周期，11 世界中排除原星和舱，快照及操作通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 00:07 · M2.1b1 Retry 待实测

从上方专用输入验证目录初始为空，写星时一条永久记录，保存至独立副本。 构建零警告零错误。./tests/EndlessGalaxy/run.ps1 -Case Retry -Save <上方专用输入>，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/，恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 00:07 · M2.1b1 Retry newClosed6 进行中

本批 %TEMP%/ovoni-endless-galaxy-2c736232-2030-44a1-b4d9-fe40f31eba90/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2027-01-01 00:07 · M2.1b1 Retry 通过

%TEMP%/ovoni-endless-galaxy-2c736232-2030-44a1-b4d9-fe40f31eba90/ Retry PASS。专用档空目录，T01 和 T02 同帧检查通过。新建记录 r=−11 q=0，migrated=false。独立手动档 1267382 字节。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 00:07 · M2.1b1 Reopen 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Reopen -Save "$env:TEMP/ovoni-endless-galaxy-2c736232-2030-44a1-b4d9-fe40f31eba90/manual.sav"，新目录与恢复流程同前。

### 2027-01-01 00:08 · M2.1b1 Reopen newClosedRead6 进行中

本批 %TEMP%/ovoni-endless-galaxy-9dd8268c-7424-45f8-84a6-e7c3526cecf9/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2027-01-01 00:09 · M2.1b1 Reopen 通过

%TEMP%/ovoni-endless-galaxy-9dd8268c-7424-45f8-84a6-e7c3526cecf9/ Reopen PASS。新格式手动档 C68766DA…81DF8D，重读 migrated=False，坐标、身份、模板、访问标记、格子和物品全匹配。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 00:09 · M2.1b1 目录与两种 M1 档迁移通过

目录使用 SaveGame.OnPrefabInit 与 OnSpawnComplete，沿用游戏访问时间。两种 M1 档和一个新建封闭档通过，未验证新格式首次到访与异常目录。

### 2027-01-01 00:10 · M2.1b2 新目录跨进程与异常绑定

起点 60f1e8f，前步两种探针和正式构建零警告零错误，15 项列表、163 链接、86 锚点及差异检查通过。由写入批日志判定读回预期迁移状态。先走 Manual 与 Reload，再对独立目录加载过程注入错误。

### 2027-01-01 00:10 · M2.1b2 Manual 待实测

新格式 T03 Store 与 T04 手动保存，核对正式到访更新与读回迁移判据。 构建零警告零错误。./tests/EndlessGalaxy/run.ps1 -Case Manual -Save <上方专用输入>，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/，恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 00:11 · M2.1b2 Manual newOpen6 进行中

本批 %TEMP%/ovoni-endless-galaxy-adb05941-af33-4dee-8dc8-28f617d5f501/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2027-01-01 00:12 · M2.1b2 Manual 通过

%TEMP%/ovoni-endless-galaxy-adb05941-af33-4dee-8dc8-28f617d5f501/ Manual PASS。新建开放星完整 T03 往返后，记录 migrated=False、visited=True、time=7.64052。4093.7186584472656 秒手动保存，4139 建筑、两个物品。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 00:12 · M2.1b2 Reload 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Reload -Save "$env:TEMP/ovoni-endless-galaxy-adb05941-af33-4dee-8dc8-28f617d5f501/manual.sav"，新目录与恢复流程同前。

### 2027-01-01 00:12 · M2.1b2 Reload newOpenRead6 进行中

本批 %TEMP%/ovoni-endless-galaxy-139a2521-b738-4bce-bee7-f2a14150200d/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2027-01-01 00:15 · M2.1b2 首次到访读回通过，查一格温度差异

%TEMP%/ovoni-endless-galaxy-139a2521-b738-4bce-bee7-f2a14150200d/ Reload PASS。11 世界、4139 建筑、两名复制人和两件物品通过，r=0 q=−2、migrated=False 已自动断言，首次到访 7.64052，库存释放和再次登舱通过。57 DLL，游戏和脚本退出 0，清理与哈希通过。扩展比对发现唯一温差为局部 (33,101) CO₂，0→293 K，同时刻元素与质量相同。复核质量和原生层对空格处理。

### 2027-01-01 00:16 · M2.1b2 确认温差格质量为零

局部 (33,101) 位于太空，存读均为 CO₂ 0 kg，0→293 K。全星所有正质量格、全部封闭样本、元素及质量零差异。Sim.Cell.SetValues 的约束允许零质量零温，Sim.LoadWorld 将整块交给原生层，气体 YAML 默认 300 K，无法断定原生赋值点。加严所有有质量格的温差检查；额外记录空质量太空格。保持原封闭样本判据并复读同一文件。

### 2027-01-01 00:16 · M2.1b2 Reload 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Reload -Save "$env:TEMP/ovoni-endless-galaxy-adb05941-af33-4dee-8dc8-28f617d5f501/manual.sav"，新目录与恢复流程同前。

### 2027-01-01 00:16 · M2.1b2 Reload newOpenRead6b 进行中

本批 %TEMP%/ovoni-endless-galaxy-7b7b915c-0825-4369-82d5-ca8da184d661/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2027-01-01 00:17 · M2.1b2 Reload 通过

%TEMP%/ovoni-endless-galaxy-7b7b915c-0825-4369-82d5-ca8da184d661/ Reload PASS。新判据读回通过，migrated=False、time=7.64052，原封闭样本与所有正质量格温度通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 00:17 · M2.1b2 Reload 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Reload -Save "$env:TEMP/ovoni-endless-galaxy-9cafe18e-8e0f-49c2-ac19-aac270c8f699/auto_save/input Cycle 8.sav"，新目录与恢复流程同前。

### 2027-01-01 00:17 · M2.1b2 Reload oldOpenRead6b 进行中

本批 %TEMP%/ovoni-endless-galaxy-d1d96938-066c-4afc-9bc7-57a407cee5bd/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2027-01-01 00:18 · M2.1b2 Reload 通过

%TEMP%/ovoni-endless-galaxy-d1d96938-066c-4afc-9bc7-57a407cee5bd/ Reload PASS。旧自动档 migrated=True、时间 7.6435194，新温差和原有操作均通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 00:18 · M2.1b2 Reopen 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Reopen -Save "$env:TEMP/ovoni-endless-galaxy-2c736232-2030-44a1-b4d9-fe40f31eba90/manual.sav"，新目录与恢复流程同前。

### 2027-01-01 00:19 · M2.1b2 Reopen newClosedRead6b 进行中

本批 %TEMP%/ovoni-endless-galaxy-1598b966-1e31-4c4a-bc95-1721536d6e6c/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2027-01-01 00:20 · M2.1b2 Reopen 通过

%TEMP%/ovoni-endless-galaxy-1598b966-1e31-4c4a-bc95-1721536d6e6c/ Reopen PASS。封闭新目录 migrated=False，重读断言、两堆资源和全部格子通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 00:20 · M2.1b2 首次到访和读回判据通过

两种地形新档读回均无二次迁移。开放旧档确实触发迁移。新手动档复读两次同一零质量太空格温差，保留原始记录。按正常路径与异常注入分开提交。

### 2027-01-01 00:21 · M2.1b3 目录异常拒绝与存档保护

起点 0a32ca7，两种探针、15 项列表、166 链接、89 锚点及差异检查通过。复用 M2.1b1 新封闭档。仅在内存注入不兼容版本、不同殖民地、种子错误、重复、缺失、坐标错位、分区及访问冲突，拒绝继续生成与写盘，验证原状态可正常重建。

### 2027-01-01 00:23 · M2.1b3 Catalog 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Catalog -Save "$env:TEMP/ovoni-endless-galaxy-2c736232-2030-44a1-b4d9-fe40f31eba90/manual.sav"，新目录与恢复流程同前。

### 2027-01-01 00:23 · M2.1b3 Catalog bad6 进行中

本批 %TEMP%/ovoni-endless-galaxy-2cb98920-6e91-4a49-9e68-1c2b4f09c3c5/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2027-01-01 00:24 · M2.1b3 Catalog 通过

%TEMP%/ovoni-endless-galaxy-2cb98920-6e91-4a49-9e68-1c2b4f09c3c5/ Catalog PASS。10 种目录异常均阻止写星和手动、自动保存，复核 223744 格、5130 对象和 397 个星图格原值。还原字段后双向映射恢复。Player.log 已出现各故障对应的预期 InvalidDataException 警告。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 00:24 · M2.1b3 Save 待实测

故障探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Fault -Stage Save -Save <上方专用输入>，独立批次与恢复同前。核验故障位置、保存阻止、拒绝直接写盘及同局重试。

### 2027-01-01 00:24 · M2.1b3 Fault Save 进行中

本批 %TEMP%/ovoni-endless-galaxy-c36f2333-7887-4809-bd28-408c7bbc51a8/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2027-01-01 00:25 · M2.1b3 Fault Save 通过

%TEMP%/ovoni-endless-galaxy-c36f2333-7887-4809-bd28-408c7bbc51a8/ Fault Save PASS。新目录已登记、5999 次写格与 2 堆资源放置后中断，阻止计数 1→0，同局重试及两类直接保存拒绝。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 00:25 · M2.1b3 Retry 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Retry -Save "$env:TEMP/ovoni-endless-galaxy-c36f2333-7887-4809-bd28-408c7bbc51a8/input.sav"，新目录与恢复流程同前。

### 2027-01-01 00:25 · M2.1b3 Retry saveRetry6 进行中

本批 %TEMP%/ovoni-endless-galaxy-c5b0f728-0b70-45e0-8fd5-aa4bee895a79/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2027-01-01 00:26 · M2.1b3 Retry 通过

%TEMP%/ovoni-endless-galaxy-c5b0f728-0b70-45e0-8fd5-aa4bee895a79/ Retry PASS。恢复后目录一条，8192 格、4046 建筑和两个物品通过，手动保存 1267383 字节。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 00:26 · M2.1b3 Reopen 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Reopen -Save "$env:TEMP/ovoni-endless-galaxy-c5b0f728-0b70-45e0-8fd5-aa4bee895a79/manual.sav"，新目录与恢复流程同前。

### 2027-01-01 00:26 · M2.1b3 Reopen saveReopen6 进行中

本批 %TEMP%/ovoni-endless-galaxy-58d0f4c0-ea9f-4051-82e4-03f0e7503d65/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2027-01-01 00:27 · M2.1b3 Reopen 通过

%TEMP%/ovoni-endless-galaxy-58d0f4c0-ea9f-4051-82e4-03f0e7503d65/ Reopen PASS。迁移预期 false、10 世界、8192 格、4046 建筑和 2 件散料通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 00:27 · M2.1b3 目录异常保护通过

10 个错误分支和保存前故障恢复通过。完整档重试三批通过。后续正式封存前还需核对适配状态、跨世界引用和动态变化。

### 2027-01-01 00:27 · M2.1c1 基础封存拒绝

起点 e734f75，前步正式与两种探针零警告零错误，15 项列表、168 链接、89 锚点、产物与暂存差异通过。针对原版、当前、有人、停靠和在途目标逐一验证只读准入与状态。

### 2027-01-01 00:29 · M2.1c1 火箭引用调查

RocketClusterDestinationSelector 既保留当前星图目标，也把已选平台按世界编号存进 m_launchPad，起飞前 m_prevLaunchPad 记录原平台。返航后要检查历史关联，不能只看当前航线。Components.GetWorldItems 默认按直接世界编号筛选。现场批次将覆盖原星、母星、当前、舱、选航、真正在途、停靠、地面有人、返航残余平台关联。

### 2027-01-01 00:29 · M2.1c1 Eligibility 待实测

正式与探针零警告零错误。沿用 Store，10 个时点检查 WorldReferences 前后所有格、存档对象、星图和保存阻止。 构建零警告零错误。./tests/EndlessGalaxy/run.ps1 -Case Eligibility -Save <上方专用输入>，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/，恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 00:30 · M2.1c1 Eligibility elig6 进行中

本批 %TEMP%/ovoni-endless-galaxy-fb2bed7f-dd01-4f27-819e-f64b5c3a7020/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2027-01-01 00:31 · M2.1c1 Eligibility 通过

%TEMP%/ovoni-endless-galaxy-fb2bed7f-dd01-4f27-819e-f64b5c3a7020/ Eligibility PASS。10 处前后快照和 T03 Store 通过。在途、已停靠、地表有人均命中对应条目。返航后仍有 Clustercraft#7113007 → LaunchPad#7112996 引用，必须阻止封存。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 00:31 · M2.1c1 世界与火箭引用通过

十个检查时点均复核 223744 格状态，驾驶员在舱和占用地表的引用区分通过。当前仅完成部分准入检查，没有实际封存或释放。

### 2027-01-01 00:32 · M2.1c2 跨星投递和传送调查

起点 e8466ad，前步 15 项列表、170 链接、90 锚点，正式、两种探针、产物和暂存检查通过。按原生实际字段核对目标世界关联。

### 2027-01-01 00:35 · M2.1c2a 投递和传送接口已核对

RailGunPayload 与 TravellingCargoLander 将目标编号保存在状态机 destinationWorld，另有 ClusterDestinationSelector 坐标。NavTeleporter 实际写入标准导航网格的 teleportTransitions；WarpPortal 查询可能触发 WorldGenSpawner.SpawnTag，禁止用作预检。分步先验收跨星投递和传送关系，再查任务。

### 2027-01-01 00:35 · M2.1c2a Transport 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Transport -Save "$env:TEMP/ovoni-endless-galaxy-c5b0f728-0b70-45e0-8fd5-aa4bee895a79/manual.sav"，新目录与恢复流程同前。

### 2027-01-01 00:36 · M2.1c2a Transport transport1 进行中

本批 %TEMP%/ovoni-endless-galaxy-cbb125c2-acf0-41a9-867b-178521aae4e0/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2027-01-01 00:37 · M2.1c2a Transport 通过

%TEMP%/ovoni-endless-galaxy-cbb125c2-acf0-41a9-867b-178521aae4e0/ Transport PASS。母星 176652 和新星 81593 双向临时导航关系各自命中，移除后恢复。RailGunPayload#7113309 起飞和单独保留目标编号时均阻止，移除后恢复。7 次原格、对象和星图对照通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 00:37 · M2.1c2a 投递与导航链接通过

接入投递物、传送、发射目标和设备检测。直接验证标准导航表和轨道投递物。Warp 设备、货运着陆器和其他选择器待独立覆盖。

### 2027-01-01 00:38 · M2.1c2b 任务引用检查

起点 c54e95a。上步 15 项列表、173 链接、91 锚点、正式与探针构建、产物与差异通过。优先核对玩家常用移动命令、搬运和世界级任务集合。

### 2027-01-01 00:40 · M2.1c2b 移动和搬运任务调查

WorldContainer.CancelChores 会向各对象发事件并取消按父世界分组的任务，仅用于原生清理。GlobalChoreProvider 的 choreWorldMap 与 fetchMap 独立。目标位于母星的任务仍可通过 fetchTarget、fetcher 和分批配送引用新星。个人命令需读 MoveToLocationMonitor.moving 与 targetCell，取消后目标格字段仍可残留。

### 2027-01-01 00:40 · M2.1c2b Tasks 待实测

探针构建通过。./tests/EndlessGalaxy/run.ps1 -Case Tasks -Save "$env:TEMP/ovoni-endless-galaxy-c5b0f728-0b70-45e0-8fd5-aa4bee895a79/manual.sav"，新目录与恢复流程同前。

### 2027-01-01 00:40 · M2.1c2b Tasks tasks1 进行中

本批 %TEMP%/ovoni-endless-galaxy-2cc71c9b-77d3-4f15-af5c-6a7054e5b52c/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2027-01-01 00:41 · M2.1c2b Tasks 通过

%TEMP%/ovoni-endless-galaxy-2cc71c9b-77d3-4f15-af5c-6a7054e5b52c/ Tasks PASS。Minion#7108544 指向新星格 81593 时拒绝，取消后仅剩 targetCell 字段，限制解除。StorageFetch#3443 登记于母星时无阻塞，指定世界 9 物品后命中，取消后解除。前后原状态一致。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 00:42 · M2.1c2b 个人移动和跨星搬运引用通过

母星任务指向新星时可阻止封存，取消后恢复。T06 后续要检查未知组件和对象、接入手动封存。

### 2027-01-01 00:42 · M2.1c3a 星球对象和组件盘点

起点 11d848c，前步正式与两种探针零警告零错误，15 项列表、175 链接、92 锚点、产物与暂存检查通过。对比刚创建的空星和带两件散料的 Retry 档，记录世界根组件、存档根、网格对象和状态机。

### 2027-01-01 00:45 · M2.1c3a Survey 待实测

从 T01 新副本创建封闭星，分别在空星和两堆散料状态检查根对象、组件、状态机和格子。 构建零警告零错误。./tests/EndlessGalaxy/run.ps1 -Case Survey -Save <上方专用输入>，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/，恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 00:45 · M2.1c3a Survey survey1 进行中

本批 %TEMP%/ovoni-endless-galaxy-7222c927-c8ad-42bd-a2cd-31a30f8f64ff/，沿用上方专用输入和配置，独立副本，脚本自动退出与清理。超时按 tests/EndlessGalaxy/README.md 恢复。

### 2027-01-01 00:48 · M2.1c3a Survey 取证完成，脚本待复测

%TEMP%/ovoni-endless-galaxy-7222c927-c8ad-42bd-a2cd-31a30f8f64ff/ 探针 PASS，空星 1 根、散料星 3 根。星体根在 cell=-1，另有 Ovoni.Mods.NotificationControl.AlertRules 和两个状态机。游戏退出 0，57 DLL。工具会话中断，脚本进程已消失且未执行 finally。按本批 build.txt 核对哈希后将两份测试 DLL 移回批次目录，标记已消费，恢复两份配置、保存 Player.log 并核验哈希，摘要与周期图同前。

### 2027-01-01 00:48 · M2.1c3a Survey 待实测

补测自动清理和脚本退出。 ./tests/EndlessGalaxy/run.ps1 -Case Survey -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 00:48 · M2.1c3a Survey 进行中

%TEMP%/ovoni-endless-galaxy-85410618-ba3d-4470-9e22-62af72169c54/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 00:49 · M2.1c3a Survey 通过

%TEMP%/ovoni-endless-galaxy-85410618-ba3d-4470-9e22-62af72169c54/ PASS。创建后空星根 1、物品 0，散料星根 3、物品 2。两次盘点前后 223744 格、397 星图格、5128 和 5130 个对象一致，保存阻止归零。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 00:49 · M2.1c3a Reopen 待实测

Reopen 加入同一盘点，写探针零警告零错误，使用带目录 Retry。 ./tests/EndlessGalaxy/run.ps1 -Case Reopen -Save "$env:TEMP/ovoni-endless-galaxy-c5b0f728-0b70-45e0-8fd5-aa4bee895a79/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 00:49 · M2.1c3a Reopen 进行中

%TEMP%/ovoni-endless-galaxy-094dacea-289d-4b6c-8dbc-44c6a8e851d7/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 00:50 · M2.1c3a Reopen 通过

%TEMP%/ovoni-endless-galaxy-094dacea-289d-4b6c-8dbc-44c6a8e851d7/ PASS。Retry 7037FA62…59CB9，星体根 7112976，花岗岩 7112977、铜 7112978。全图、5130 个存档对象、397 星图格和 T05 恢复断言通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 00:51 · M2.1c3a 封闭星创建与重读盘点通过

Compare-Object 对照两边 15 行 Survey，未见差异。组件、状态机与 AlertRules 可保存字段见速查。

### 2027-01-01 00:52 · M2.1c3b 封存对象准入开始

起点 bc01238。前步两种探针零警告零错误，15 个模组、178 链接、93 锚点和差异检查通过。按 T06 实测限定根组件和状态机，同时排查活动及未登记对象。

### 2027-01-01 00:53 · M2.1c3b 确定检查范围

release 766861 现有缓存和 ilspycmd 核对。GetLists 只含 SaveManager.Register 后的根，Grid.ObjectLayers 为按层字典，ContainsPoint 使用半开矩形。GameplaySeasonManager.Instance 有活动季节表，AlertStateManager.Instance 可读 IsOn。另查本仓 AlertRules.muted。

### 2027-01-01 00:54 · M2.1c3b 对象检查接入

ArchiveObjects.cs 和 ArchiveBlock 已接入，./scripts/build.ps1 -Mod endless-galaxy -Detailed 零警告零错误。场景按世界范围补查含脚本的非界面节点，根组件和状态机按精确类型计数。

### 2027-01-01 00:54 · M2.1c3b Survey 待实测

写探针构建零警告零错误。逐项构造未知组件、状态机、非空规则及散料引用并验证拒绝和恢复。 ./tests/EndlessGalaxy/run.ps1 -Case Survey -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 00:54 · M2.1c3b Survey 进行中

%TEMP%/ovoni-endless-galaxy-db373a12-2385-431d-b82a-0d3ef08c49c0/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 00:55 · M2.1c3b Survey 通过

%TEMP%/ovoni-endless-galaxy-db373a12-2385-431d-b82a-0d3ef08c49c0/ PASS。10 个时点。空星和恢复后无阻塞，根、停用子节点、未登记独立物体、额外状态机、非空 AlertRules、季节、同帧与登记后两堆散料均命中，前后完整性通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 00:56 · M2.1c3b Survey 待实测

格子层对象使用实际占用格报告。增测黄警报、缺根注册、单层引用及同帧未注册前提。正式和写探针构建均零警告零错误。 ./tests/EndlessGalaxy/run.ps1 -Case Survey -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 00:56 · M2.1c3b Survey 进行中

%TEMP%/ovoni-endless-galaxy-e7e4a623-f5bb-4d5a-91e0-8e4c992553e7/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 00:57 · M2.1c3b Survey 通过

%TEMP%/ovoni-endless-galaxy-e7e4a623-f5bb-4d5a-91e0-8e4c992553e7/ PASS。13 个时点通过。未注册独立节点与仅占用第 3 层的对象均报告格 81593。缺根、额外状态机、黄警报、非空静音设置和季节都拒绝，清除后恢复。散料登记前后各命中两件。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 00:57 · M2.1c3b Reopen 待实测

复核带目录 Retry 的两件散料，仍须通过恢复、全图和存档对象校验。 ./tests/EndlessGalaxy/run.ps1 -Case Reopen -Save "$env:TEMP/ovoni-endless-galaxy-c5b0f728-0b70-45e0-8fd5-aa4bee895a79/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 00:57 · M2.1c3b Reopen 进行中

%TEMP%/ovoni-endless-galaxy-e0c6b443-2335-49fe-8867-73305f6af6ce/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 00:58 · M2.1c3b Reopen 通过

%TEMP%/ovoni-endless-galaxy-e0c6b443-2335-49fe-8867-73305f6af6ce/ PASS。重读再次逐件命中 Granite#7112977 格 81592、Copper#7112978 格 81594。T05 属性与编号校验、两次 223744 格和 5130 对象前后一致。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 00:58 · M2.1c3b 对象准入通过

根组件、状态机、同帧与读档散料的独立引用检查通过。尚需一次入口组合检查和实际封存。

### 2027-01-01 00:59 · M2.1c4 综合预检开始

起点 f0a93f4，前步正式和两种探针构建零警告零错误，产物 6 项，15 模组、183 链接、96 锚点和差异检查通过。

### 2027-01-01 01:00 · M2.1c4 确定综合检查入口

WorldContainer.SetDupeVisited 仅首次写时间，AsteroidGridEntity.Name 来自 m_name，GetWorld 按编号搜索。读档时的目录核验可拆为无副作用的逐项读取，由读档和预检复用。

### 2027-01-01 01:01 · M2.1c4 正式检查已组合

PlanetCatalog.ReadBindings 在载入及预检共用。ValidateBindings 只读比较索引数量与映射实例，补查实体名。ArchiveEligibility.Check 先验证目标和目录再一次收集四类阻塞。正式构建零警告零错误。

### 2027-01-01 01:02 · M2.1c4 Survey 待实测

正式和写探针零警告零错误，使用综合预检执行 13 个时点。 ./tests/EndlessGalaxy/run.ps1 -Case Survey -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 01:02 · M2.1c4 Survey 进行中

%TEMP%/ovoni-endless-galaxy-8faee09f-214e-4a74-998a-eafcb01001e7/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 01:04 · M2.1c4 Survey 通过

%TEMP%/ovoni-endless-galaxy-8faee09f-214e-4a74-998a-eafcb01001e7/ PASS。综合预检复现 13 个时点，空星和还原后的对象无阻塞。Steam 清单检查约 63 秒后自行启动。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 01:04 · M2.1c4 Catalog 待实测

双向索引、目录异常及读档拒绝组合检查。 ./tests/EndlessGalaxy/run.ps1 -Case Catalog -Save "$env:TEMP/ovoni-endless-galaxy-c5b0f728-0b70-45e0-8fd5-aa4bee895a79/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 01:04 · M2.1c4 Catalog 进行中

%TEMP%/ovoni-endless-galaxy-bb1b9e96-0ee1-4e0c-b404-3b1c75955844/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 01:05 · M2.1c4 Catalog 通过

%TEMP%/ovoni-endless-galaxy-bb1b9e96-0ee1-4e0c-b404-3b1c75955844/ PASS。11 组持久数据异常均在重建前后拒绝，重建后拦截写星和两类保存，Player.log 含预期目录错误。失效与移除的坐标索引、空目标拒绝，重建后仅两件散料阻塞。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 01:05 · M2.1c4 Eligibility 待实测

Store 全程以综合入口验证 10 个时点，要求飞行、登舱、返航和原图完整。 ./tests/EndlessGalaxy/run.ps1 -Case Eligibility -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 01:05 · M2.1c4 Eligibility 进行中

%TEMP%/ovoni-endless-galaxy-0ce60072-bdf5-4ca1-bcd2-403210c9099e/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 01:07 · M2.1c4 Eligibility 通过

%TEMP%/ovoni-endless-galaxy-0ce60072-bdf5-4ca1-bcd2-403210c9099e/ PASS。T03 Store、10 项目标原因通过，停靠和有人时同时发现两向门连接 2142 ↔ 66138。日志另见查看空星时将相机等画面节点当物体，载人平台还有附属动画，需修正误报再测。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 01:07 · M2.1c4 处理当前视角误报

Eligibility 日志显示相机及选择器节点跟随视角移动到 78650。检查当前世界时仍核验所有已登记物体、格子、根组件和状态机。只在非当前世界补查未登记场景节点，避开视图辅助对象。

### 2027-01-01 01:08 · M2.1c4 Eligibility 待实测

修正视角误报，正式及写探针均零警告零错误。新增空星视角、双向导航及两座地表设施精确断言。 ./tests/EndlessGalaxy/run.ps1 -Case Eligibility -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 01:08 · M2.1c4 Eligibility 进行中

%TEMP%/ovoni-endless-galaxy-6c57d01d-db18-4cef-86c5-da5f9e5e0082/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 01:10 · M2.1c4 Eligibility 通过

%TEMP%/ovoni-endless-galaxy-6c57d01d-db18-4cef-86c5-da5f9e5e0082/ PASS。修复后空星视角仅 Current。停靠和人员落地均见门连接 2142 ↔ 66138，返航后检测到残留平台关联、平台、仓库、两件花岗岩和格 62467 失效层引用。T03 Store 检查 9 原世界、4046 建筑、8165 边界格、2 人通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 01:10 · M2.1c4 Survey 待实测

验证场景补查调整后未登记物体、格子引用和全部 13 个时点。 ./tests/EndlessGalaxy/run.ps1 -Case Survey -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 01:10 · M2.1c4 Survey 进行中

%TEMP%/ovoni-endless-galaxy-dd3d5e68-bb00-4b15-b443-75058bf6490a/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 01:12 · M2.1c4 Survey Steam 清单延迟

%TEMP%/ovoni-endless-galaxy-dd3d5e68-bb00-4b15-b443-75058bf6490a/ 启动停在 CheckShaderDepotManifest 已超两分钟。上批 AutoCloud complete、Upload complete，核验上批退出、无游戏或更新、标记和脚本仍在，再按速查正常重启 Steam。

### 2027-01-01 01:13 · M2.1c4 Survey 恢复启动

脚本仍在等待，未发现游戏与活动更新，核对上批云上传完成和一次标记后，以 Steam -shutdown 正常退出，-silent -tcp 临时重启。登录完成后 -applaunch 457140 本批。

### 2027-01-01 01:14 · M2.1c4 Survey 通过

%TEMP%/ovoni-endless-galaxy-dd3d5e68-bb00-4b15-b443-75058bf6490a/ PASS。恢复后同批通过 13 项。非当前世界中停用节点、仅格子引用和刚生成的散料均命中，空星两次无误报。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 01:14 · M2.1c4 Transport 待实测

加载已保存两件散料，要求导航和投递目标变更前后按预期增减。 ./tests/EndlessGalaxy/run.ps1 -Case Transport -Save "$env:TEMP/ovoni-endless-galaxy-c5b0f728-0b70-45e0-8fd5-aa4bee895a79/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 01:14 · M2.1c4 Transport 进行中

%TEMP%/ovoni-endless-galaxy-0f835472-d1e5-4616-b019-85a9ef12bb47/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 01:15 · M2.1c4 Transport 通过

%TEMP%/ovoni-endless-galaxy-0f835472-d1e5-4616-b019-85a9ef12bb47/ PASS。7 次检查中两件散料始终存在。按预期增加单向 TeleportLink、Payload，改选后仍识别世界编号，移除后解除。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 01:15 · M2.1c4 Tasks 待实测

同一入口验证移动和取物任务、取消及恢复后状态。 ./tests/EndlessGalaxy/run.ps1 -Case Tasks -Save "$env:TEMP/ovoni-endless-galaxy-c5b0f728-0b70-45e0-8fd5-aa4bee895a79/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 01:15 · M2.1c4 Tasks 进行中

%TEMP%/ovoni-endless-galaxy-7ce9d799-bcd2-4749-85d5-e6df8aa0cb9c/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 01:16 · M2.1c4 Tasks 通过

%TEMP%/ovoni-endless-galaxy-7ce9d799-bcd2-4749-85d5-e6df8aa0cb9c/ PASS。6 个时点和最终基线回查，移动及跨星取物任务存在时命中各一项，取消后仅两件散料阻塞。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 01:16 · M2.1c4 综合预检通过

同一只读入口已覆盖 11 项目录异常、索引、空目标、载人往返 10 个时点、对象 13 个时点、投递与任务。当前版未单独构造冷冻人员、Warp 设备和货运着陆器。封存动作尚未接入，T06 进行中。

### 2027-01-01 01:17 · M2.1d1 核对冻结与释放接口

起点 24267f2，前步正式和两种探针零警告零错误，15 模组、184 链接、96 锚点，产物与暂存检查通过。明确地表快照、停机、保留星图及保存恢复的运行时接口和实机判据。

### 2027-01-01 01:18 · M2.1d1 选定按活动区域冻结的试验

Game.UnsafeSim200ms 逐个收集已发现的世界矩形，SimMessages.NewGameFrame 发送区域，StepTheSim 再刷新 Grid。Grid.FreeGridSpace 写左右及上邻格，火箭拆除还返还物资。首轮试验只通过独立探针暂时排除指定矩形，保留母星区域和星体实体。

### 2027-01-01 01:23 · M2.1d1 Region 待实测

已核对现场与输入哈希。独立 Region 测试已编译，零警告零错误。50 正步预热，排除目标后 150 步按 17 项比较，恢复后再推进 50 步。 ./tests/EndlessGalaxy/run.ps1 -Case Region -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 01:24 · M2.1d1 Region 进行中

%TEMP%/ovoni-endless-galaxy-73d7a994-9cb1-49c0-b448-bb2abb3cb87b/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 01:26 · M2.1d1 Region 待复测

%TEMP%/ovoni-endless-galaxy-73d7a994-9cb1-49c0-b448-bb2abb3cb87b/。50 步预热后铜温已为 299.6875/300.3125 K，排除区域 5、50、150 步时 8192 格 17 项全部相同。恢复后氧气源 0.30057302 → 0.25382358 kg，铜温未再变触发 Heat exchange stalled。与 T02 连续运行 10、30 秒的铜温相同，样本已稳定。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。在预热完、暂停时给相邻两铜格重新施加 280/320 K 温差，确认同步后再测冻结与恢复，保留气体与热传导双重断言。

### 2027-01-01 01:27 · M2.1d1 Region 待实测

写探针构建零警告零错误。预热后重设两块铜温差。要求冻结期间包含温差的 8192 格全部一致，恢复后两块铜格温度收敛且氧气源质量下降。 ./tests/EndlessGalaxy/run.ps1 -Case Region -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 01:27 · M2.1d1 Region 进行中

%TEMP%/ovoni-endless-galaxy-1df5fa3d-76f8-46da-b377-de9affb1f8d4/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 01:28 · M2.1d1 Region 通过

%TEMP%/ovoni-endless-galaxy-1df5fa3d-76f8-46da-b377-de9affb1f8d4/ PASS。预热 50 正步、排除区域 150 正步、恢复 50 正步。冻结期间游戏时钟推进 30.026 秒，8192 格的 7 项物理值和 10 项环境值在 5、50、150 步完全一致，铜温保持 280/320 K。恢复后铜温 299.6875/300.3125 K，氧气源 0.28250748 → 0.25117347 kg。容器当前日照随母星时钟变化。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 01:28 · M2.1d1 单区域冻结试验通过

已记录两批 Region、17 项逐格判据和日照差异。保留容器可在不触碰邻格的情况下暂停自然格子，T06 下一步接入可持久化快照。

### 2027-01-01 01:29 · M2.1d2a 地表快照开始

起点 5665cf5。前步两种探针零警告零错误，15 模组、187 链接、98 锚点和暂存差异检查通过。先独立验证快照编解码、对比与异常拒绝，再接入冻结和独立存档重读。

### 2027-01-01 01:30 · M2.1d2a 确定快照格式与验证

SaveLoader 默认整档 Zlib 压缩。按永久坐标、殖民地、模板、记录和 DLC 绑定二进制地表数据，版本及 SHA-256 校验，逐格存 SimHashes 和病菌资源名。当前保留原生容器，区域日照与宇宙辐射的瞬时强度随时钟推进，只记录冻结时读数。背墙、移动水粒子、季节等未适配数据应拦截。

### 2027-01-01 01:31 · M2.1d2a 快照构建通过

新增 PlanetSnapshot 与 ArchivedCell。保存格子、分区、光照读数、固定特质和世界元数据，哈希覆盖头和格子数据。./scripts/build.ps1 -Mod endless-galaxy -Detailed 零警告零错误。

### 2027-01-01 01:32 · M2.1d2a Region 待实测

写探针构建零警告零错误，捕获、解码和独立逐格检查，6 种异常、重复捕获和恢复后变化检测。 ./tests/EndlessGalaxy/run.ps1 -Case Region -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 01:32 · M2.1d2a Region 进行中

%TEMP%/ovoni-endless-galaxy-76f0d410-84c6-436e-9be9-10f2958c6f1c/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 01:34 · M2.1d2a Region 通过

%TEMP%/ovoni-endless-galaxy-76f0d410-84c6-436e-9be9-10f2958c6f1c/ PASS。319814 字节，创建、解码、回读约 11 ms。3 次同帧捕获一致，拒绝缺失、截断、损坏、版本 99、错误殖民地和颠倒轴坐标。冻结三个采样点和原图均一致，恢复后首个变化在 (48,23)。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 01:34 · M2.1d2a 地表快照编解码通过

局部格子和环境快照在独立 Region 的 150 冻结步完成比对，尚待实际挂到存档及跨进程验证。

### 2027-01-01 01:35 · M2.1d2b1 正式冻结与解冻开始

起点 43c5fce，正式和两种探针、产物、15 模组、192 链接、100 锚点及暂存差异通过。本步实现原地冻结，保留容器和编号，验证重检、同局运行与恢复。下一步跨进程重读。

### 2027-01-01 01:37 · M2.1d2b1 确定锁与恢复时点

Game.Update 在暂停时仍经 UnsafeSim200ms(0f) 回读，Game.OnSpawn 先暂停。SpeedControlScreen.Pause/Unpause 成对维护计数。ClusterManager.CanSave 检查已生成且保存阻止计数为零，SaveLoader.Save 直接调用另需保护。

### 2027-01-01 01:37 · M2.1d2b1 正式入口构建通过

PlanetCatalog 增加归档状态及快照，版本 2 兼容版本 1。ArchiveRequest 取得保存阻止和暂停，至少三次零步回读后重新校验，校验通过再改变区域和记录，finally 释放。正式构建零警告零错误。

### 2027-01-01 01:38 · M2.1d2b1 Freeze 待实测

写探针构建零警告零错误。同帧重设温差，锁内等回读后冻结，验证取消、重入、锁后新增组件、模拟覆盖、快照保存和恢复。 ./tests/EndlessGalaxy/run.ps1 -Case Freeze -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 01:38 · M2.1d2b1 Freeze 进行中

%TEMP%/ovoni-endless-galaxy-d7752a8e-3ec8-4423-9841-5245f754e52b/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 01:40 · M2.1d2b1 Freeze 通过

%TEMP%/ovoni-endless-galaxy-d7752a8e-3ec8-4423-9841-5245f754e52b/ PASS。重入、取消、保存与锁后新增组件都被拒绝，温差同步后冻结。保留母星推进 150 正步，8192 格匹配，压缩手动档 1279947 字节，SHA256 A05FA5529E1D565F0B93A727044529C56404322D90E42804F8AF1EF80F75E01D。同局解冻后热传导和氧气扩散恢复。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 01:40 · M2.1d2b1 Thaw 待实测

验证独立进程载入后冻结快照、世界、原有建筑人员、时间等与 expected.json 一致，继续冻结 150 步，再恢复 50 步。 ./tests/EndlessGalaxy/run.ps1 -Case Thaw -Save "$env:TEMP/ovoni-endless-galaxy-d7752a8e-3ec8-4423-9841-5245f754e52b/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 01:40 · M2.1d2b1 Thaw 进行中

%TEMP%/ovoni-endless-galaxy-7a878fa8-1329-4312-96d0-f611d4936456/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 01:41 · M2.1d2b1 Thaw 待复测

%TEMP%/ovoni-endless-galaxy-7a878fa8-1329-4312-96d0-f611d4936456/。Freeze 手动档在 OnSpawnComplete 重建目录时，快照首个差异为局部 (0,125) 顶部封闭层。完整性保护已触发，尚未解冻。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。复用同一手动档的新副本，记录发生差异的每个字段和范围，区分加载初始化与实际模拟。

### 2027-01-01 01:42 · M2.1d2b1 Thaw 待实测

同一输入复查，新增首差、等待 45 帧后全星差异和各行样本。正式与写探针均零警告零错误。 ./tests/EndlessGalaxy/run.ps1 -Case Thaw -Save "$env:TEMP/ovoni-endless-galaxy-d7752a8e-3ec8-4423-9841-5245f754e52b/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 01:42 · M2.1d2b1 Thaw 进行中

%TEMP%/ovoni-endless-galaxy-c2863871-c6e5-4682-b404-af65d0fed463/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 01:43 · M2.1d2b1 Thaw 待复测

%TEMP%/ovoni-endless-galaxy-c2863871-c6e5-4682-b404-af65d0fed463/。OnSpawnComplete 最初 (0,125) exposure 255 → 0。暂停 45 帧后该格一致，只剩 y=126、127 的 128 个太空格 radiation 250 → 0，元素、质量、温度、暴露和其他项均一致。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。在独立探针跟踪前若干次零时长回读，验证日照自动恢复与辐射差异。核对恢复辐射的原生接口，继续逐项精确比较。

### 2027-01-01 01:44 · M2.1d2b1 Radiation 待实测

临时探针构建通过。仅在确认 128 个太空格辐射 250 → 0 后，用 SimMessages.ModifyRadiationOnCell 原生接口补差并在 6 帧和冻结 50 正步后精确核验。 ./tests/EndlessGalaxy/run.ps1 -Case Radiation -Save "$env:TEMP/ovoni-endless-galaxy-d7752a8e-3ec8-4423-9841-5245f754e52b/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 01:45 · M2.1d2b1 Radiation 进行中

%TEMP%/ovoni-endless-galaxy-5c7239c3-60b6-42ae-b12a-66d0538fd1c8/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 01:46 · M2.1d2b1 Radiation 通过

%TEMP%/ovoni-endless-galaxy-5c7239c3-60b6-42ae-b12a-66d0538fd1c8/ PASS。预期加载差异为 (0,125) 初始暴露。临时探针确认 128 格原生辐射补差在首帧仍 0、第二帧恢复 250，连续到第六帧稳定。全部 8192 格快照、223744 格原值和 5134 对象匹配，重建后 50 冻结步稳定。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 01:47 · M2.1d2b1 Thaw 待实测

正式及写探针均零警告零错误。移除临时 Radiation。载入冻结记录后等三次零步再按已验证快照补差，三次零步后精确复核。记录每次辐射消息的格号、数量和保存许可。 ./tests/EndlessGalaxy/run.ps1 -Case Thaw -Save "$env:TEMP/ovoni-endless-galaxy-d7752a8e-3ec8-4423-9841-5245f754e52b/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 01:47 · M2.1d2b1 Thaw 进行中

%TEMP%/ovoni-endless-galaxy-c28380e0-16bf-4994-a967-b4b49be74dff/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 01:48 · M2.1d2b1 Thaw 通过

%TEMP%/ovoni-endless-galaxy-c28380e0-16bf-4994-a967-b4b49be74dff/ PASS。首个失败档独立读回通过。锁内恰好 128 次 ModifyRadiationOnCell，目标仅 (602..665,126..127)，0 → 250。快照 319814 字节、时钟、世界、4046 建筑、2 人全等，续冻 150 步再恢复 50 步，铜温和氧气恢复，阻止归零。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 01:48 · M2.1d2b1 Catalog 待实测

将版本 1 封闭档交给版本 2 目录，核对旧记录、异常状态与两类保存保护。 ./tests/EndlessGalaxy/run.ps1 -Case Catalog -Save "$env:TEMP/ovoni-endless-galaxy-c5b0f728-0b70-45e0-8fd5-aa4bee895a79/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 01:48 · M2.1d2b1 Catalog 进行中

%TEMP%/ovoni-endless-galaxy-6d0f0678-d69f-486c-a60b-d8839c07f692/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 01:50 · M2.1d2b1 Catalog 通过

%TEMP%/ovoni-endless-galaxy-6d0f0678-d69f-486c-a60b-d8839c07f692/ PASS。旧版本 1 目录读取成功，11 组预期目录异常和错指、缺失索引拦截，触发预期日志。回滚后只有两件散料阻塞。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 01:50 · M2.1d2b1 Reopen 待实测

读取 M1 无目录封闭档，核对迁移、散料和 T05 原断言。 ./tests/EndlessGalaxy/run.ps1 -Case Reopen -Save "$env:TEMP/ovoni-endless-galaxy-950f81a9-2531-4106-a40c-7974ff0069b4/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 01:50 · M2.1d2b1 Reopen 进行中

%TEMP%/ovoni-endless-galaxy-be16c455-d10f-4104-80ea-99627a386400/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 01:51 · M2.1d2b1 Reopen 通过

%TEMP%/ovoni-endless-galaxy-be16c455-d10f-4104-80ea-99627a386400/ PASS。M1 旧封闭档 migrated=True，坐标、两件散料、8192 格、T05 及 T06 对象一致。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 01:51 · M2.1d2b1 Reload 待实测

回归已访问的开放星、原生舱室、库存和重读操作。 ./tests/EndlessGalaxy/run.ps1 -Case Reload -Save "$env:TEMP/ovoni-endless-galaxy-adb05941-af33-4dee-8dc8-28f617d5f501/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 01:51 · M2.1d2b1 Reload 进行中

%TEMP%/ovoni-endless-galaxy-7dec3e01-9b4d-4f9b-bce0-df02c9a3dbe6/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 01:54 · M2.1d2b1 Reload 通过

%TEMP%/ovoni-endless-galaxy-7dec3e01-9b4d-4f9b-bce0-df02c9a3dbe6/ PASS。旧版本 1 开放档 migrated=False，11 世界、4139 建筑、2 人、2 件物品、8165 边界、8192 格和库存操作、正常登舱通过。(33,101) 太空 0 kg CO₂ 温差与此前一致。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 01:54 · M2.1d2b1 Freeze 待实测

共用 AsteroidWrite 保护状态、避免重复加载，探针改查 Restoring。正式和写探针零警告零错误。加测正常运行时封存和自动恢复原速度。 ./tests/EndlessGalaxy/run.ps1 -Case Freeze -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 01:55 · M2.1d2b1 Freeze 进行中

%TEMP%/ovoni-endless-galaxy-1d3d2d55-73f6-45f9-9a6f-93398616f991/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 01:57 · M2.1d2b1 Freeze 通过

%TEMP%/ovoni-endless-galaxy-1d3d2d55-73f6-45f9-9a6f-93398616f991/ PASS。正式修复后重新冻结与保存通过，时刻 3896.9000549316406 → 3926.8260803222656，319814 字节快照，1279372 字节手动档，SHA256 032C7C952AF8A1E16CAA9C2D9CAF85E58ECFCE8098BA8327CDBCA3DBC285F4AA。解冻正常推进 50 步后，在运行状态再次封存并续冻 10 步，暂停计数和保存阻止归零。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 01:58 · M2.1d2b1 Thaw 待实测

从最新 Freeze 独立读回。必须恢复 128 个顶部辐射值、精确匹配快照、原星和时钟，累计续冻 150 正步再恢复 50 正步。 ./tests/EndlessGalaxy/run.ps1 -Case Thaw -Save "$env:TEMP/ovoni-endless-galaxy-1d3d2d55-73f6-45f9-9a6f-93398616f991/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 01:58 · M2.1d2b1 Thaw 进行中

%TEMP%/ovoni-endless-galaxy-69d0c623-ac7d-47ae-ac3a-f40aeb5f080a/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 01:59 · M2.1d2b1 Thaw 通过

%TEMP%/ovoni-endless-galaxy-69d0c623-ac7d-47ae-ac3a-f40aeb5f080a/ PASS。读回第二轮冻结档，通过原生消息补回顶部 128 个辐射值并精确复核 8192 格。时刻、世界、4046 座原有建筑、2 人、星球标识和快照 JSON 的 SHA256 均为 B992984EFC108F7B15161313516CDE4FC8DB0FC9A23B736DC10128C880E8E29E。续冻 150 正步，解冻 50 步后氧气 1.5000001 kg、水 500 kg、铜 299.6875/300.3125 K。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 02:00 · M2.1d2b1 Fault Save 待实测

回归 T05 创建完成前中断后两类保存、禁止重试。 ./tests/EndlessGalaxy/run.ps1 -Case Fault -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav" -Stage Save，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 02:00 · M2.1d2b1 Fault Save 进行中

%TEMP%/ovoni-endless-galaxy-c7abd5d2-6216-4d46-a876-6882e7eaa131/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 02:01 · M2.1d2b1 Fault Save 通过

%TEMP%/ovoni-endless-galaxy-c7abd5d2-6216-4d46-a876-6882e7eaa131/ PASS。T05 Save 故障回归，5999 条写入、8064 个分区和两堆物品已完成时注入，隔离局拒绝重试、手动与自动保存，未轮换。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 02:01 · M2.1d2b1 Retry 待实测

由完整输入重试并保存未封存的版本 2 目录。 ./tests/EndlessGalaxy/run.ps1 -Case Retry -Save "$env:TEMP/ovoni-endless-galaxy-c7abd5d2-6216-4d46-a876-6882e7eaa131/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 02:02 · M2.1d2b1 Retry 进行中

%TEMP%/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 02:03 · M2.1d2b1 Retry 通过

%TEMP%/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/ PASS。T05 同位重试通过，世界 9，8192 格、17 kg 花岗岩与 23 kg 铜各一件，10 世界和 4046 建筑，版本 2 手动档 1266937 字节。dotnet run --project tests/EndlessGalaxy/TerrainChecks -c Release -- (& ./scripts/game-dir.ps1) 两套 135 种子、47 项拒绝与有效重试通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 02:03 · M2.1d2b1 Reopen 待实测

读回本轮 Retry 的保留常驻档，检查版本 2 绑定、地表、对象和可保存状态。 ./tests/EndlessGalaxy/run.ps1 -Case Reopen -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 02:03 · M2.1d2b1 Reopen 进行中

%TEMP%/ovoni-endless-galaxy-0f2c63f6-7785-4711-9fd9-d89083897dc4/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 02:04 · M2.1d2b1 Reopen 通过

%TEMP%/ovoni-endless-galaxy-0f2c63f6-7785-4711-9fd9-d89083897dc4/ PASS。T05 Reopen 批输入 8307AC600AC5BB182E5C95A9C5429F3AB9F3CD5272FA736EA9DFB471E7383EDE，版本 2 未封存档直读，格子、散料、目录及 T06 对象检查通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 02:04 · M2.1d2b1 原地冻结、保存与重读通过

仓库与实测结论见[原地冻结](runtime-reference.md#t06-活动区域冻结)。仅从独立探针调用正式请求，保留容器与网格，未接玩家入口。T05 Save 中断、重试、非封存重读和 M1、版本 1 档回归通过。

### 2027-01-01 02:06 · M2.1d2b2 拒绝路径、锁与异常保护开始

起点 90ad66d。git diff --check、暂存核对、./scripts/build.ps1 -List 15 项、-Mod endless-galaxy -Detailed、产物 6 文件、两探针零警告零错误、文档链接 197 和锚点 103 通过。本步用 T06 正式请求复核预检拒绝前后状态和中断，检查异常档及封存后变化的保护。

### 2027-01-01 02:08 · M2.1d2b2 速度与保存标记调查

release 766861 的 SpeedControlScreen.Unpause 将 pauseCount 减一并夹到零，最后一次解除才恢复速度。ClusterManager.CanSave 只看是否已生成与计数为零，RemoveSaveBlocker 只减计数。Game 每次暂停更新会调用 UnsafeSim200ms(0)。现有请求由调用协程推进，调用者被销毁和解除后立即重暂停需防止漏清理。

### 2027-01-01 02:10 · M2.1d2b2 目录接管请求构建通过

ArchiveRequest.Start 由目录在 LateUpdate 复核并收尾，取消或最后一次外部解除暂停先释放本次阻止。读回和保存预检新增封存后的引用，常驻模组星保存也核对绑定。./scripts/build.ps1 -Mod endless-galaxy -Detailed 零警告零错误。

### 2027-01-01 02:11 · M2.1d2b2 Freeze 待实测

dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release -p:T02=true 和 git diff --check 通过，使用正式 Start。检查锁取消、另一个保存阻止、外部解除后重暂停、重复封存和运行中封存。 ./tests/EndlessGalaxy/run.ps1 -Case Freeze -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 02:12 · M2.1d2b2 Freeze 进行中

%TEMP%/ovoni-endless-galaxy-2a707d93-f358-4b31-84f6-a969c657434f/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 02:14 · M2.1d2b2 Freeze 通过

%TEMP%/ovoni-endless-galaxy-2a707d93-f358-4b31-84f6-a969c657434f/ PASS。外部解除后同帧再暂停保持 1，第二个保存阻止仅保留外部 1，重复取消和迟到未知组件通过。冻结 150 步档 1279647 字节，解冻 50 步后运行中重新封存，10 步后仍冻结。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 02:14 · M2.1d2b2 Thaw 待实测

从本轮正常冻结档新副本启动。验证迟到未知组件、丢失、校验错误和版本超前，尝试手动与自动保存，修复后正常解冻。 ./tests/EndlessGalaxy/run.ps1 -Case Thaw -Save "$env:TEMP/ovoni-endless-galaxy-2a707d93-f358-4b31-84f6-a969c657434f/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 02:14 · M2.1d2b2 Thaw 进行中

%TEMP%/ovoni-endless-galaxy-268d125d-fcc7-4dc4-8d85-a216d7316cdb/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 02:16 · M2.1d2b2 Thaw 通过

%TEMP%/ovoni-endless-galaxy-268d125d-fcc7-4dc4-8d85-a216d7316cdb/ PASS。JSON SHA256 两批均为 83DE43BCF4B201C7668E3DCEC495E160710C40F659BCB734DC8EBB68ED02CA06。缺失、校验错误、版本 99 以及封存后新增未知组件共四组，均拒绝解冻并拒绝两类直接保存，未轮换。还原后续冻 150 正步再恢复 50 步。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 02:16 · M2.1d2b2 Catalog 待实测

版本 2 目录 13 组异常，重建前后分别尝试正式封存与两类直接保存。 ./tests/EndlessGalaxy/run.ps1 -Case Catalog -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 02:16 · M2.1d2b2 Catalog 进行中

%TEMP%/ovoni-endless-galaxy-33ac89f0-c3ad-4a83-82c8-0d725301c46f/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 02:18 · M2.1d2b2 Catalog 通过

%TEMP%/ovoni-endless-galaxy-33ac89f0-c3ad-4a83-82c8-0d725301c46f/ PASS。13 组异常包括封存标记不配套，重建前后手动和自动保存各拒绝 26 次，15 次完整性检查，原档与现场通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 02:18 · M2.1d2b2 Eligibility 待实测

正式 Start 覆盖 T03 的母星、其他原星、刚创建、查看、舱室、选定、在途、停靠、地表有人和返航十个时点。 ./tests/EndlessGalaxy/run.ps1 -Case Eligibility -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 02:18 · M2.1d2b2 Eligibility 进行中

%TEMP%/ovoni-endless-galaxy-4a821c3a-db15-4914-b30b-1fbe44548355/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 02:20 · M2.1d2b2 Eligibility 通过

%TEMP%/ovoni-endless-galaxy-4a821c3a-db15-4914-b30b-1fbe44548355/ PASS。T03 Store 完整往返，10 次正式请求核对通过。舱 10、航行中 Clustercraft#7113007、地表 Minion#7108544、停靠门双向、返航后关联平台均拒绝。写入期间空星为 Busy。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 02:20 · M2.1d2b2 Survey 待实测

正式 Start 检查未知组件、活动警报、季节、挂起对象及完整性。 ./tests/EndlessGalaxy/run.ps1 -Case Survey -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 02:20 · M2.1d2b2 Survey 进行中

%TEMP%/ovoni-endless-galaxy-b5613fd7-d9ae-44a1-9dcf-4c3e4b61eace/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 02:21 · M2.1d2b2 Survey 通过

%TEMP%/ovoni-endless-galaxy-b5613fd7-d9ae-44a1-9dcf-4c3e4b61eace/ PASS。正式请求检查 13 个时点，根、停用子节点、未登记、只在格层、缺登记、额外状态机、警报、静音记录、季节和散料均报告，原对象、现场和标记一致。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 02:21 · M2.1d2b2 Tasks 待实测

正式请求在移动和跨世界搬运目标存在及解除后检查。 ./tests/EndlessGalaxy/run.ps1 -Case Tasks -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 02:21 · M2.1d2b2 Tasks 进行中

%TEMP%/ovoni-endless-galaxy-47e31369-bbca-4ded-95e1-17ba7d126d76/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 02:22 · M2.1d2b2 Tasks 通过

%TEMP%/ovoni-endless-galaxy-47e31369-bbca-4ded-95e1-17ba7d126d76/ PASS。6 个时点，Minion#7108544 移动到 81593、母星 StorageFetch#3443 指向异星分别命中，取消后仅余两份散料，完整性通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 02:22 · M2.1d2b2 Transport 待实测

直接请求验证跨世界双向链接、实体投递和编号引用。 ./tests/EndlessGalaxy/run.ps1 -Case Transport -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 02:22 · M2.1d2b2 Transport 进行中

%TEMP%/ovoni-endless-galaxy-becb0ac5-6dda-4c62-aa8a-3171de31bf86/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 02:25 · M2.1d2b2 Transport Steam 清单延迟

%TEMP%/ovoni-endless-galaxy-becb0ac5-6dda-4c62-aa8a-3171de31bf86/ 启动停在 CheckShaderDepotManifest 已超两分钟。上批 AutoCloud complete、Upload complete，核验上批退出、无游戏或更新、标记和脚本仍在，再按速查正常重启 Steam。

### 2027-01-01 02:26 · M2.1d2b2 Transport 重发启动

上批云状态通过，正常重启 Steam 后收到 Logged On，原会话核验标记与进程后重发 -applaunch 457140，沿用 %TEMP%/ovoni-endless-galaxy-becb0ac5-6dda-4c62-aa8a-3171de31bf86/。

### 2027-01-01 02:27 · M2.1d2b2 Transport 通过

%TEMP%/ovoni-endless-galaxy-becb0ac5-6dda-4c62-aa8a-3171de31bf86/ PASS。正常重启后原批按时退出。7 个时点，正式请求识别 176652 ↔ 81593 以及 RailGunPayload#7113309 的目标和只留编号，移除后仅剩两堆原物。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 02:27 · M2.1d2b2 Auto 待实测

因目录新增保存前完整性预检，回归 T04 真实下一周期自动保存，含开放星与舱。 ./tests/EndlessGalaxy/run.ps1 -Case Auto -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 02:27 · M2.1d2b2 Auto 进行中

%TEMP%/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 02:30 · M2.1d2b2 Auto Steam 清单延迟

%TEMP%/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/ 启动停在 CheckShaderDepotManifest 已超两分钟。上批 AutoCloud complete、Upload complete，核验上批退出、无游戏或更新、标记和脚本仍在，再按速查正常重启 Steam。

### 2027-01-01 02:32 · M2.1d2b2 Auto 已进入游戏

重启后已登录，02:31:12 启动，%TEMP%/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/ 原脚本计时到 02:32:24。退出后若原脚本超时先按恢复步骤核验。

### 2027-01-01 02:34 · M2.1d2b2 Auto 通过

%TEMP%/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/ PASS。原批自动保存成功并在脚本到期前退出。t=4216.9928150177，首个同步 dt=0，4139 建筑和 2 件物品，终点档 1306153 字节，SHA256 85F98005CA07DFDBEED98F0B9875CD3E86E5C1B5ECC7967DFC544E63B591ABE1。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 02:34 · M2.1d2b2 Reload 待实测

T04 正式保存预检版自动档重读并复核人员、库存、边界、放出物品和再登舱。 ./tests/EndlessGalaxy/run.ps1 -Case Reload -Save "$env:TEMP/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/auto_save/input Cycle 8.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 02:34 · M2.1d2b2 Reload 进行中

%TEMP%/ovoni-endless-galaxy-3f66323f-5b24-4257-9e50-8fef03d513da/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 02:36 · M2.1d2b2 Reload 通过

%TEMP%/ovoni-endless-galaxy-3f66323f-5b24-4257-9e50-8fef03d513da/ PASS。原生自动存档重读成功，时刻完全一致，11 世界、4139 建筑、2 人、2 物品、8165 边界和 8192 星球格一致，放出后 520 kg，航线和再登舱通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 02:36 · M2.1d2b2 封存请求与中断保护通过

正式请求已在 36 个时点与预检逐项比较，冻结、异常修复、正常与中断保存、真实自动档重读通过，详见[实测](runtime-reference.md#t06-活动区域冻结)。

### 2027-01-01 02:37 · M2.1d2b3 特殊人员与投递引用开始

起点 b3eedf6，已核对提交及干净工作区。上步构建 15 项、正式和两种探针零警告零错误，链接 202、锚点 105 和产物 6 件通过。本步复用本轮 Retry 新副本和正式请求，增加 T06 舱内人员、逃生舱、传送器、待投递。

### 2027-01-01 02:40 · M2.1d2b3 逃生舱与冷冻舱接口核对

WorldContainer.SpacePodAllDupes 会逐人 MinionStorage.SerializeMinion，再执行 TravellingCargoLander.StartSM 与 Travel。存入人员位于零坐标，须检查持有者。CryoTank 的关闭状态 HasDefrostedFriend 为真，DropContents 时才新建复制人，先验证关闭状态。RailGunConfig 通过 ClusterDestinationSelector 保存目标。WarpReceiver 不查询配对端。

### 2027-01-01 02:42 · M2.1d2b3 Passengers 待实测

CryoTank 关闭时按 StoredResident 报告。正式与写探针构建零警告零错误、差异检查通过。通过 RailGun 改选、WarpReceiver、CryoTank、额外测试复制人和载人 EscapePod 测正式拒绝。 ./tests/EndlessGalaxy/run.ps1 -Case Passengers -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 02:42 · M2.1d2b3 Passengers 进行中

%TEMP%/ovoni-endless-galaxy-d0098ac8-b6e2-4bb4-8580-2658d6b96df8/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 02:43 · M2.1d2b3 Passengers 通过

%TEMP%/ovoni-endless-galaxy-d0098ac8-b6e2-4bb4-8580-2658d6b96df8/ PASS。8 次完整性对照，母星 RailGun#7113309 改选与清空、WarpReceiver#7113310、关闭 CryoTank#7113312、EscapePod#7113319 的人员与在途和改选后保留的编号均命中。新增乘员 7113314 保留，原二人一致，只留 input.sav。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 02:43 · M2.1d2b3 Thaw 待实测

复核新增休眠舱检查后，原冷冻档无误报，损坏拒绝和恢复推进仍通过。 ./tests/EndlessGalaxy/run.ps1 -Case Thaw -Save "$env:TEMP/ovoni-endless-galaxy-2a707d93-f358-4b31-84f6-a969c657434f/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 02:43 · M2.1d2b3 Thaw 进行中

%TEMP%/ovoni-endless-galaxy-335c0565-08da-4474-94d6-d85f6627b9f2/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 02:45 · M2.1d2b3 Thaw 通过

%TEMP%/ovoni-endless-galaxy-335c0565-08da-4474-94d6-d85f6627b9f2/ PASS。原封存档解冻回归，通过四组保护、150 步冻结与 50 步恢复，铜 299.6875/300.3125 K。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 02:45 · M2.1d2b3 特殊引用验证通过

[Passengers](runtime-reference.md#t06-活动区域冻结) 补测休眠舱、乘员、定向投递、接收端和载人逃生舱。对实际封存请求逐项核对，初版封存地表读回通过。

### 2027-01-01 02:46 · M2.1d3a 星图入口与访问路径核对开始

起点 794d248，git diff --check、-List 15 项、链接 205 锚点 107、正式与探针两种配置均零警告零错误。目标复用原生控件在星图手动封存和解冻，先确认访问、投递和切换路径，测试保持全自动。

### 2027-01-01 02:53 · M2.1d3a 原生界面与航线调用已查

release 766861。星图 SelectHex → ClusterMapSelectTool.Select → RootMenu.OnSelectObject → UserMenuScreen.Refresh，再到 RefreshUserMenu。星图查看按钮先 LookAtSurface 再 SetActiveWorld，双击和世界行、数字热键走 ActiveWorldStarWipe，SetTargetPos 提前改变缩放。Timelapser 另以世界队列和 TimelapseModeOverrideActiveWorld 绕过切换。航线预览与选择共用 5 参数 GetPath，RocketClusterDestinationSelector.SetUpReturnTrip 直接写入上个目标，逃生舱和残骸用 ClosestVisibleAsteroidToLocation。

### 2027-01-01 02:54 · M2.1d3a 访问保护初版构建通过

ArchiveAccess 在视角切换和表面揭示前拦截，周期截图剔除封存星，星图保留实体并用原生状态文字与提示。选航同时检查路径和提交目标，逃生另选常驻星。补查循环航线的上个目标。正式 -Detailed 零警告零错误，差异检查通过。

### 2027-01-01 02:56 · M2.1d3a Access 探针构建待修复

正式再次构建通过。Access 增加实际世界行、相机、周期队列、星图侧栏和投递路径验证。写探针报新增 4 份界面引用 MSB3245，ScreenCapture 未解析，尚未启动游戏。

### 2027-01-01 02:57 · M2.1d3a Access 待实测

修正新增 HintPath 文件分隔符后探针零警告零错误。独立读取冻结档，测试星图选中、导航、相机和视角原子性、队列、最近安全着陆点和路径。 ./tests/EndlessGalaxy/run.ps1 -Case Access -Save "$env:TEMP/ovoni-endless-galaxy-2a707d93-f358-4b31-84f6-a969c657434f/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 02:57 · M2.1d3a Access 进行中

%TEMP%/ovoni-endless-galaxy-d1f66ee1-9e04-4793-b0e3-c97bdddbb48b/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 02:59 · M2.1d3a Access 待复测

%TEMP%/ovoni-endless-galaxy-d1f66ee1-9e04-4793-b0e3-c97bdddbb48b/。Access 的查看、强制相机、表面、周期队列、侧栏与按钮、选航和解冻通过。恢复后在 CheckRoutes 报 Incorrect emergency landing site，之前以星球自身坐标作为起点，需查 SpiralOut 是否含原点。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。确认原生最近星查找顺序，用相邻起点做恢复前后对照。

### 2027-01-01 03:01 · M2.1d3a Access 待实测

SpiralOut 第零圈不枚举原点，改用仅有目标可见的邻格；首图有单键“模组情况”遮挡，按仓库既有探针核对标题和按钮后在副本内关闭并维持暂停。文字采用 UI.OVONIENDLESSGALAXY 前缀。正式和探针构建通过。 ./tests/EndlessGalaxy/run.ps1 -Case Access -Save "$env:TEMP/ovoni-endless-galaxy-2a707d93-f358-4b31-84f6-a969c657434f/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 03:01 · M2.1d3a Access 进行中

%TEMP%/ovoni-endless-galaxy-fde25f92-e345-47ee-9ed7-d155460afe32/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 03:02 · M2.1d3a Access 通过

%TEMP%/ovoni-endless-galaxy-fde25f92-e345-47ee-9ed7-d155460afe32/ PASS。混合和全封存截图队列、列表和强制相机、星图选中、侧栏查看、双击和母星恢复、真实投递器路径拒绝均通过。相邻起点 (−10,−1) 的紧急最近星从 0 切回 9，解冻后路径长度 11、可查看并回母星。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 03:07 · M2.1d3a 补充返航引用

实机图 locked.png 已核对，右侧监管按钮禁用，原生世界列表的状态还需随读档和切换立即刷新。查验 OnLaunch 与 SetUpReturnTrip 发现重复飞行会直接复用起飞位置，已在 Eligibility 真实载人往返后增加 Repeat 开启、拒绝并复原的第 11 个时点。

### 2027-01-01 03:07 · M2.1d3a Eligibility 待实测

回归实际载人往返、选航、双向门和重复返程引用。 ./tests/EndlessGalaxy/run.ps1 -Case Eligibility -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 03:07 · M2.1d3a Eligibility 进行中

%TEMP%/ovoni-endless-galaxy-174c8061-d476-4deb-9476-5b699c8932d8/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 03:09 · M2.1d3a Eligibility 通过

%TEMP%/ovoni-endless-galaxy-174c8061-d476-4deb-9476-5b699c8932d8/ PASS。载人往返、挖矿建箱和 11 个拒绝时点通过。返航后 Clustercraft#7113008 留有上一目的地 (0,−2)，启用重复航行时正确报告 ReturnRoute 和 LinkedPad。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 03:10 · M2.1d3a 快捷键与跟随构建待修复

已接星图快捷键、跟随拒绝、世界行状态和真实火箭选航探针。构建因世界列表 LocText 缺 Unity.TextMeshPro 引用报 CS0012 与 CS0311。

### 2027-01-01 03:10 · M2.1d3a 构建修复

保持原生控件开关，按游戏目录显式引用 UnityEngine.UI、UIModule 和 TextMeshPro，正式 -Detailed、测试 -p:T02=true 均 0 警告 0 错误。投递器和火箭共用星图点选断言，复用 T03 的建舱流程。

### 2027-01-01 03:11 · M2.1d3a Access 待实测

新副本实测快捷键、相机跟随、重复刷新后列表、建舱选航与解冻。 ./tests/EndlessGalaxy/run.ps1 -Case Access -Save "$env:TEMP/ovoni-endless-galaxy-2a707d93-f358-4b31-84f6-a969c657434f/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 03:11 · M2.1d3a Access 进行中

%TEMP%/ovoni-endless-galaxy-82b68a00-f9b6-4c75-9622-05316df2a85c/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 03:12 · M2.1d3a Access 待复测

%TEMP%/ovoni-endless-galaxy-82b68a00-f9b6-4c75-9622-05316df2a85c/。新封存档访问、跟随和两种选航保护通过，解冻后真实火箭 GetPath 因目标无平台触发原版拒绝，探针误要求与投递器相同。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。查原版平台判定，先断言原版拒绝，再在解冻副本加平台实测复通。

### 2027-01-01 03:12 · M2.1d3a 平台条件修正

ClusterGrid.GetPath 对 requireLaunchPadOnAsteroidDestination 在寻路前核对 Components.LaunchPads。探针改为先核对 TOOLTIP_INVALID_DESTINATION_NO_LAUNCH_PAD，再加目标平台并检查可寻路和 SetDestinationPad。写探针构建通过。

### 2027-01-01 03:12 · M2.1d3a Access 待实测

先核对解冻后的无平台拒绝，再查平台建成后的真实火箭航线、投递和世界切换。 ./tests/EndlessGalaxy/run.ps1 -Case Access -Save "$env:TEMP/ovoni-endless-galaxy-2a707d93-f358-4b31-84f6-a969c657434f/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 03:13 · M2.1d3a Access 进行中

%TEMP%/ovoni-endless-galaxy-f2118530-da4c-4190-8823-81829a16b96c/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 03:14 · M2.1d3a Access 通过

%TEMP%/ovoni-endless-galaxy-f2118530-da4c-4190-8823-81829a16b96c/ PASS。封存星的 SwitchActiveWorld2、跟随与切换、侧栏、双击及截图均已阻止，列表即时标注。投递和火箭均拒绝。恢复后核对原版缺平台提示，放置目标平台后两种寻路均为 11 格，火箭接受平台，世界行可回母星。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 03:15 · M2.1d3a Freeze 待实测

回归锁持有、切换取消、冻结 150 步、保存、恢复及运行时再次冻结。 ./tests/EndlessGalaxy/run.ps1 -Case Freeze -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 03:15 · M2.1d3a Freeze 进行中

%TEMP%/ovoni-endless-galaxy-562de122-cfa8-412d-b87c-fbe0ad06ea8a/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 03:16 · M2.1d3a Freeze 通过

%TEMP%/ovoni-endless-galaxy-562de122-cfa8-412d-b87c-fbe0ad06ea8a/ PASS。同帧写后封存，冻结 150 步，8192 格与 319814 字节快照相符，manual.sav 为 1279513 字节。解冻 50 步、取消与运行中重新冻结均通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 03:16 · M2.1d3a Thaw 待实测

独立重读本步 Freeze，核对缺失、损坏、版本与未知组件拒绝、解冻恢复。 ./tests/EndlessGalaxy/run.ps1 -Case Thaw -Save "$env:TEMP/ovoni-endless-galaxy-562de122-cfa8-412d-b87c-fbe0ad06ea8a/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 03:17 · M2.1d3a Thaw 进行中

%TEMP%/ovoni-endless-galaxy-fd48b5ee-bc3e-491e-b449-d4d3fb654b51/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 03:18 · M2.1d3a Thaw 通过

%TEMP%/ovoni-endless-galaxy-fd48b5ee-bc3e-491e-b449-d4d3fb654b51/ PASS。重读 128 格辐射和原始 JSON 完整核对，快照缺失、损坏、版本和额外组件拒绝。冻结 150 步、恢复 50 步热交换均通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 03:19 · M2.1d3a Reload 待实测

真实 Cycle 8 自动档，回归已访星、世界切换、原库存取用与再登舱。 ./tests/EndlessGalaxy/run.ps1 -Case Reload -Save "$env:TEMP/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/auto_save/input Cycle 8.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 03:19 · M2.1d3a Reload 进行中

%TEMP%/ovoni-endless-galaxy-ecf8a95b-7105-4068-95f9-cb7397c19f1d/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 03:20 · M2.1d3a Reload 通过

%TEMP%/ovoni-endless-galaxy-ecf8a95b-7105-4068-95f9-cb7397c19f1d/ PASS。11 世界、4139 建筑、2 人、2 物品、8165 边界、8192 格一致，520 kg 出库、重新选航与登舱通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 03:21 · M2.1d3a 说明和读回已核对

已补玩家双语说明、测试入口、速查和持久化规则。./scripts/update-steam-description.ps1 -Mod endless-galaxy 仅本地生成含公共后缀的 1441 字节 BBCode，未绑定工坊。Freeze 与 Thaw 两份对照 JSON 均为 1DD5EAA3CE555832589AB60DD22F57703E25F271FA6BF9058BB50E76B02B9A7B。整理列表刷新标志。

### 2027-01-01 03:21 · M2.1d3a Eligibility 待实测

验证 Access 和原 T03 共用建舱之后 11 个拒绝时点、真实载人往返、挖矿、储存。 ./tests/EndlessGalaxy/run.ps1 -Case Eligibility -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 03:21 · M2.1d3a Eligibility 进行中

%TEMP%/ovoni-endless-galaxy-bc29addd-070b-469c-b6ec-0396057520e4/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 03:22 · M2.1d3a Eligibility 通过

%TEMP%/ovoni-endless-galaxy-bc29addd-070b-469c-b6ec-0396057520e4/ PASS。共用建舱流程后原 Store 全程和 Eligibility 11 点再次通过，返航重复路线及保留平台分别命中。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 03:22 · M2.1d3a 访问保护通过

封存星保留星图选择，紧凑列表状态、数字键、视角、跟随、双击、揭示与定时截图、投递器和火箭选航、紧急落点、封存及恢复、自动档重读和载人往返见上。当前玩家手动封存入口待接，原生菜单中通知控制按钮可改变世界根静音记录，应先验证封存中更改不会阻止保存和恢复。

### 2027-01-01 03:23 · M2.1d3a 提交前复核通过

git diff --check、git diff --cached --check、./scripts/build.ps1 -List、-Mod endless-galaxy -Detailed、GalaxyProbe 两种构建、六件产物、210 链接及 110 锚点通过。本地工坊预览 1441 字节。

### 2027-01-01 03:23 · M2.1d3b1 通知设置验证开始

起点 fcb9110。星图封存状态仍可选中实体与使用通知菜单，非空静音数据目前会阻止保存和解冻。先在专用副本调用真实设置，验证旧版拒绝和可恢复，再查持久化及适配边界。

### 2027-01-01 03:24 · M2.1d3b1 复现探针接通

复用现有 NotificationProbe 对真实 AlertRules.MuteAll、Restore 和静音表的检查方法。Freeze 在保存前改变设置，Thaw 校验原值与恢复后清除，空值兼容既有 JSON。写探针构建通过。

### 2027-01-01 03:25 · M2.1d3b1 Freeze 待实测

在已冻结的原地星球上调用通知控制的真实 MuteAll，检查保存和解冻。 ./tests/EndlessGalaxy/run.ps1 -Case Freeze -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 03:25 · M2.1d3b1 Freeze 进行中

%TEMP%/ovoni-endless-galaxy-3f9dad28-707d-42c8-bd94-64ef5415e63e/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 03:26 · M2.1d3b1 Freeze 待复测

%TEMP%/ovoni-endless-galaxy-3f9dad28-707d-42c8-bd94-64ef5415e63e/。已复现真实 MuteAll 后 SaveError 和 ArchiveRequest(false) 同时报 UnknownComponent Asteroid#7112976/Asteroid Ovoni.Mods.NotificationControl.AlertRules。拒绝发生在保存前，输入未改。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。按已盘点的实际程序集、类型、单一字符串字典和记录完整性接受原地设置，先复测保存重读。

### 2027-01-01 03:26 · M2.1d3b1 原地设置支持待实测

仅接受已知程序集和类型声明的唯一实例字段 muted，要求非空键和非 null 标签。原生根负责持久化，后续释放实体时必须另行验证。Survey 的异常改为缺失键名。正式和写探针构建均零警告零错误。

### 2027-01-01 03:26 · M2.1d3b1 Freeze 待实测

原地冻结后静音、保存、解冻、解除静音、再次冻结。 ./tests/EndlessGalaxy/run.ps1 -Case Freeze -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 03:27 · M2.1d3b1 Freeze 进行中

%TEMP%/ovoni-endless-galaxy-a2170716-9a78-46b2-bd56-ab591ed647db/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 03:28 · M2.1d3b1 Freeze 通过

%TEMP%/ovoni-endless-galaxy-a2170716-9a78-46b2-bd56-ab591ed647db/ PASS。真实 MuteAll 后可写 1279785 字节手动档，解冻保留“全部当前和后续通知”，Restore 清除后可再次冻结；快照 319814 字节。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 03:29 · M2.1d3b1 Thaw 待实测

独立重读有静音设置的封存档，核对原标签、数据与恢复。 ./tests/EndlessGalaxy/run.ps1 -Case Thaw -Save "$env:TEMP/ovoni-endless-galaxy-a2170716-9a78-46b2-bd56-ab591ed647db/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 03:29 · M2.1d3b1 Thaw 进行中

%TEMP%/ovoni-endless-galaxy-db564e97-7fb3-4063-b348-50f15e7c466a/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 03:30 · M2.1d3b1 Thaw 通过

%TEMP%/ovoni-endless-galaxy-db564e97-7fb3-4063-b348-50f15e7c466a/ PASS。独立进程读回静音标签、原快照与世界状态，快照损坏和未知组件仍拒绝。解冻保留标签，解除静音通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 03:30 · M2.1d3b1 Thaw 待实测

回归先前 Freeze 产生的无附加字段存档。 ./tests/EndlessGalaxy/run.ps1 -Case Thaw -Save "$env:TEMP/ovoni-endless-galaxy-562de122-cfa8-412d-b87c-fbe0ad06ea8a/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 03:30 · M2.1d3b1 Thaw 进行中

%TEMP%/ovoni-endless-galaxy-e17ff0fc-942e-4e19-aa94-22b5ecc26546/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 03:31 · M2.1d3b1 Thaw 通过

%TEMP%/ovoni-endless-galaxy-e17ff0fc-942e-4e19-aa94-22b5ecc26546/ PASS。旧版无静音字段的对照 JSON 完全匹配，重读和解除封存通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 03:31 · M2.1d3b1 Survey 待实测

回归根组件清单与异常设置、额外脚本、活动状态、散料准入。 ./tests/EndlessGalaxy/run.ps1 -Case Survey -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 03:31 · M2.1d3b1 Survey 进行中

%TEMP%/ovoni-endless-galaxy-6e2fa954-4c95-4557-9d25-112f049c4433/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 03:34 · M2.1d3b1 Survey Steam 清单延迟

%TEMP%/ovoni-endless-galaxy-6e2fa954-4c95-4557-9d25-112f049c4433/ 启动停在 CheckShaderDepotManifest 已超两分钟。上批 AutoCloud complete、Upload complete，核验上批退出、无游戏或更新、标记和脚本仍在，再按速查正常重启 Steam。

### 2027-01-01 03:35 · M2.1d3b1 Survey 继续

03:34:33 正常重启 Steam 带临时 -silent -tcp，03:35:15 登录成功，对原标记重新发起一次游戏启动。

### 2027-01-01 03:36 · M2.1d3b1 Survey 通过

%TEMP%/ovoni-endless-galaxy-6e2fa954-4c95-4557-9d25-112f049c4433/ PASS。原脚本在 5 分钟内正常结束，13 个状态中缺失键名命中 UnknownComponent，恢复后仅写入忙，两件散料同帧和登记后均独立报告。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 03:36 · M2.1d3b1 通知设置兼容通过

修复在星图上静音后全档保存、恢复同时被拒绝的问题。真实读写 JSON 均为 A5F3E5FBC936B2C7FF75E2C110F633FB4B3CDB7932FFAF3FAFE151BC1EA1DAE2，旧版空表和未知组件回归通过。当前使用原生星体根，释放与跨编号时要再次查验。已更新说明、本地预览及测试文档。

### 2027-01-01 03:37 · M2.1d3b1 提交前复核通过

git diff --check、暂存检查、模组列表及正式 -Detailed、GalaxyProbe 两种构建和六件产物正常。211 链接与 110 锚点通过。./scripts/update-steam-description.ps1 -Mod endless-galaxy 本地预览 1598 字节，未绑定工坊。

### 2027-01-01 03:37 · M2.1d3b2 星图入口开始

起点 cfc681b。在生成星的原生选项里接入手动封存和恢复。保留确认前后身份校验与拒绝详情。以真实用户菜单和对话框回调验证行为及界面。

### 2027-01-01 03:39 · M2.1d3b2 菜单与模态入口核对

核对原生 ClusterMapSelectTool.Select 先赋 m_selected 再通知 RootMenu，UserMenu.AddButton 会包装刷新，RootMenu.Refresh 同时重设侧栏。ConfirmDialogScreen 在确认和取消回调前先关窗并还原本层暂停，Esc 走取消。拟用原生菜单与弹窗，按对象分页列拒绝详情，校验当前会话、选中实体、目录记录及预期状态。

### 2027-01-01 03:40 · M2.1d3b2 正式入口构建通过

ArchiveMenu.cs 由已标记星体的 AsteroidVisit 订阅原生菜单。确认回调重查当前目标与记录，校验期间禁用，目录独立完成。拒绝按每页 4 项展示具体原因和引用，使用原生模态与英中 LocString。./scripts/build.ps1 -Mod endless-galaxy -Detailed 0 警告 0 错误。

### 2027-01-01 03:43 · M2.1d3b2 Menu 探针构建待修

已接 Menu 的直接点击、Esc、选中失效、4+1 分页、锁中重复提交、暂停、手动保存、运行恢复与实机截图。写探针报 CS0154，ToolTip.toolTip 只有 setter。

### 2027-01-01 03:43 · M2.1d3b2 Menu 构建修复

提示改用仓库已验证的 GetMultiString(0)。重复封存期间时钟较输入快照晚约 30 秒，分别核对新时间和前后快照的逐格数据。写探针零警告零错误，脚本解析通过。

### 2027-01-01 03:43 · M2.1d3b2 Menu 待实测

中文游戏实际星图、原生模态、取消、拒绝、重复提交、运行与暂停、保存和截图。 ./tests/EndlessGalaxy/run.ps1 -Case Menu -Save "$env:TEMP/ovoni-endless-galaxy-a2170716-9a78-46b2-bd56-ab591ed647db/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 03:44 · M2.1d3b2 Menu 进行中

%TEMP%/ovoni-endless-galaxy-300aad40-7997-42b4-8438-1e5ced28e2d1/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 03:45 · M2.1d3b2 Menu 待复测

%TEMP%/ovoni-endless-galaxy-300aad40-7997-42b4-8438-1e5ced28e2d1/。原生按钮已显示，菜单顺序为恢复星球、禁用管理、禁用当前通知、一键禁用。星图边界远星 r=−11,q=0 用 SetTargetFocusPosition 自动平移 10 秒后 movingToTargetNISPosition 仍为真，未到按钮断言。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。检查视口与原生平移的结束条件，改用实际选中并验证可视区域。

### 2027-01-01 03:45 · M2.1d3b2 边界定位修正

星图内容宽 4 × maxR = 44，最左星中心 x = −11√3。原生 SetTargetFocusPosition 等待中心误差小于 10，1920 宽视口无法将其居中。探针改用原生 KScrollRect 最左端并检查格子投影位于视口内。构建通过，扩图阶段复核边界居中。

### 2027-01-01 03:45 · M2.1d3b2 Menu 待实测

以原生左端滚动替代自动居中，核对封存星在视口内及菜单操作。 ./tests/EndlessGalaxy/run.ps1 -Case Menu -Save "$env:TEMP/ovoni-endless-galaxy-a2170716-9a78-46b2-bd56-ab591ed647db/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 03:46 · M2.1d3b2 Menu 进行中

%TEMP%/ovoni-endless-galaxy-17eaec76-1bff-446a-bd77-f2793bc26408/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 03:47 · M2.1d3b2 Menu 通过

%TEMP%/ovoni-endless-galaxy-17eaec76-1bff-446a-bd77-f2793bc26408/ PASS。1920×1080 核对 5 张截图，封存星位于左边界。恢复和封存各一项，使用图标 action_switch_toggle，中英文需求约 48，文本宽 110。取消、Esc、重复动作、切换至母星、未知组件 4+1 分页、当前视角与正常运行、暂停 1→1 和 0→0 通过。手动保存经重读待复核。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 03:47 · M2.1d3b2 Thaw 待实测

从 Menu 经真实按钮封存的 1278257 字节手动档独立启动，复核辐射、设置、数据与可解冻。 ./tests/EndlessGalaxy/run.ps1 -Case Thaw -Save "$env:TEMP/ovoni-endless-galaxy-17eaec76-1bff-446a-bd77-f2793bc26408/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 03:48 · M2.1d3b2 Thaw 进行中

%TEMP%/ovoni-endless-galaxy-e19ccb05-ed6d-4571-9f48-a2b1a84c2325/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 03:50 · M2.1d3b2 Thaw 通过

%TEMP%/ovoni-endless-galaxy-e19ccb05-ed6d-4571-9f48-a2b1a84c2325/ PASS。从 Menu 指定的 0B293F97…6394 手动档重读。世界、时刻、星图、静音设置和快照匹配，损坏拒绝、恢复及正步传播通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 03:50 · M2.1d3b2 提示校正

根据中文截图压缩确认内容，避免“登陆”断行。保留子世界编号，区分异常登记、快照校验失败和失效目录；其他星球忙碌时提示重试。正式构建通过。

### 2027-01-01 03:51 · M2.1d3b2 异常恢复与关闭菜单断言接通

探针在内存翻转一位，经恢复按钮和目录请求验证损坏提示、保留原字节和暂停。另在确认后立即关闭菜单，核对独立完成与母星视角。测中文实际显示与英文样本文本。写探针构建通过。

### 2027-01-01 03:51 · M2.1d3b2 Menu 待实测

菜单复测含损坏拒绝、确认后关星图、原生暂停计数与中英文样本文字布局。 ./tests/EndlessGalaxy/run.ps1 -Case Menu -Save "$env:TEMP/ovoni-endless-galaxy-a2170716-9a78-46b2-bd56-ab591ed647db/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 03:51 · M2.1d3b2 Menu 进行中

%TEMP%/ovoni-endless-galaxy-126d4a8a-537d-460f-8a58-46027d925fad/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 03:53 · M2.1d3b2 Menu 通过

%TEMP%/ovoni-endless-galaxy-126d4a8a-537d-460f-8a58-46027d925fad/ PASS。6 张实机图已生成。确认和快照错误提示完整，校验失败后快照字节保留。确认后立即关闭星图可独立完成，母星仍在。中文正文高 82.91，英文长文本预计 124.36，继续检查实际自动增高。./scripts/update-steam-description.ps1 -Mod endless-galaxy 本地预览 2194 字节。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 03:53 · M2.1d3b2 弹窗布局断言接通

探针在核对玩家语言和原图后，仅向本次对话框正文临时赋英文样本，等待 5 帧，核对实际高度、偏好高度及溢出，再复原。写探针构建通过。

### 2027-01-01 03:54 · M2.1d3b2 Menu 待实测

中文菜单和英文正文样本真实布局，动作、拒绝和保存全流程。 ./tests/EndlessGalaxy/run.ps1 -Case Menu -Save "$env:TEMP/ovoni-endless-galaxy-a2170716-9a78-46b2-bd56-ab591ed647db/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 03:54 · M2.1d3b2 Menu 进行中

%TEMP%/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 03:56 · M2.1d3b2 Menu 通过

%TEMP%/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/ PASS。确认正文切换英文样本后原生对话框自动布局通过，损坏快照、4+1 原因、确认后关窗和暂停计数再次通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 03:56 · M2.1d3b2 Thaw 待实测

原生按钮最终手动档，验证 JSON 与静音设置、故障拒绝及解冻后 50 正步。 ./tests/EndlessGalaxy/run.ps1 -Case Thaw -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 03:56 · M2.1d3b2 Thaw 进行中

%TEMP%/ovoni-endless-galaxy-4cbfd4cd-3b40-4d28-a26a-7967a12761d2/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 03:57 · M2.1d3b2 Thaw 通过

%TEMP%/ovoni-endless-galaxy-4cbfd4cd-3b40-4d28-a26a-7967a12761d2/ PASS。手动档独立读回，原生设置和 8192 格匹配，损坏与未知组件拒绝、恢复后物理传播通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 03:57 · M2.1d3b2 Access 待实测

在带正式星图入口的菜单存档回归视角、投递、平台和建舱选航。 ./tests/EndlessGalaxy/run.ps1 -Case Access -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 03:57 · M2.1d3b2 Access 进行中

%TEMP%/ovoni-endless-galaxy-9ae03002-7091-47a2-937a-d05c9080ca03/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 03:58 · M2.1d3b2 Access 通过

%TEMP%/ovoni-endless-galaxy-9ae03002-7091-47a2-937a-d05c9080ca03/ PASS。封存可选中并显示恢复，快捷键、相机、侧栏、投递和火箭两类航线、恢复后平台、视角和母星返回通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 03:58 · M2.1d3b2 Catalog 待实测

带散料的专用目录档回归 13 类异常、重建和保存保护。 ./tests/EndlessGalaxy/run.ps1 -Case Catalog -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 03:59 · M2.1d3b2 Catalog 进行中

%TEMP%/ovoni-endless-galaxy-89758d2a-2ab7-4602-ac38-d0eafe3a3e9c/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 04:01 · M2.1d3b2 Catalog 通过

%TEMP%/ovoni-endless-galaxy-89758d2a-2ab7-4602-ac38-d0eafe3a3e9c/ PASS。13 个目录异常拒绝，手动和自动分别阻止 26 次。日志通用异常过滤器提示额外 InvalidDataException，逐项核对均为注入时的 Planet catalog unavailable，另有已知加载提示。Menu 与另两次读回 JSON 均为 E833599C5DDA75E09C13299B4272883EE7DA5F2200382D40F7143AD370537807。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 04:01 · M2.1d3b2 Eligibility 待实测

最终入口回归载人首访、火箭舱、地表作业和返航 11 个拒绝点。 ./tests/EndlessGalaxy/run.ps1 -Case Eligibility -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 04:01 · M2.1d3b2 Eligibility 进行中

%TEMP%/ovoni-endless-galaxy-ee1fb594-90b4-4e66-b9cf-b1b8d66f6428/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 04:02 · M2.1d3b2 Eligibility 通过

%TEMP%/ovoni-endless-galaxy-ee1fb594-90b4-4e66-b9cf-b1b8d66f6428/ PASS。真实往返、地表工作、首访与返回、重复路径和舱室 11 个时点全部通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 04:03 · M2.1 T06 通过

M2.1a～d3b2 验收。正式目录存取、双向绑定、迁移及故障已由旧版与异常目录档覆盖。世界与火箭 11 点、投递与传送 7 点、乘员与设备 8 点、任务 6 点、对象 13 点覆盖不能封存的目标与引用。合格空星经原生星图确认可封存、保持 150 正步并保存。另一进程重读，校验 8192 格、快照与原星后恢复。见 tests/EndlessGalaxy/README.md 和速查的 T06 段。当前保留原生容器、编号与区域，只接收已适配的空星。实际释放与有建筑的跨址恢复由 T07 验收。

### 2027-01-01 04:03 · M2.1 T06 提交前验证通过

git diff --check、暂存 diff 和 --check、./scripts/build.ps1 -List、-Mod endless-galaxy -Detailed、写入和只读 GalaxyProbe、六件产物、214 处链接和 111 个锚点通过。./scripts/update-steam-description.ps1 -Mod endless-galaxy 仅本地预览 2194 字节，工坊尚未绑定。

### 2027-01-01 04:04 · M2.2a 释放与迁移边界调查开始

起点 f2eb482。T07 首先在专用封存样本上查明 9 号与 (602,0) 的解绑条件、原版反向索引和相邻格影响。核对旧编号复用与同星跨偏移恢复的最小可验证路线。

### 2027-01-01 04:06 · M2.2a 编号和原生生命周期核对

UnregisterWorldContainer 先广播 WorldRemoved 再移除列表项。原版拆舱另在下一帧返还资源、销毁库存与容器、调用 FreeGridSpace。后者发送 SimDataFreeCells，另改写左右各一列与上方一行 Grid.Element。StepTheSim 对新固体用 WorldIdx 直接索引列表，首试只移除末项。星图原生 Asteroid 层绘制、地点说明都要求 WorldContainer，保留图标须有独立设计。

### 2027-01-01 04:08 · M2.2a1 物理重用隔离试验

从 Menu 批 ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav，世界 9 偏移 (602,0) 封闭 64×128 及 322 格无主原生外沿。先保留容器、星图与编号，只试 SimDataFreeCells、原址重新初始化和原快照物质回填。要求 215230 个外围格的七项、归属和固体缓存一致，暂停与保存阻止覆盖中间态，终态另核 8192 格、持久对象和星图。全程不得产生新存档。

### 2027-01-01 04:09 · M2.2a1 物理重用已接通

新增 Reclaim 分支，复用独立封存档验证。每次消息后等 5 个零步，核对材料、归属、固体、托管缓存、辐射和日照，逐步保持保存阻止。GalaxyProbe -p:T02=true 构建通过。

### 2027-01-01 04:09 · M2.2a1 Reclaim 待实测

仅作用于当前批次内存中的已封存星，5 个零步后核对外围、物质与原生缓存。 ./tests/EndlessGalaxy/run.ps1 -Case Reclaim -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 04:10 · M2.2a1 Reclaim 进行中

%TEMP%/ovoni-endless-galaxy-f6d80cd8-b296-41fc-bce3-5e25e6ec837a/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 04:12 · M2.2a1 Reclaim 待复测

%TEMP%/ovoni-endless-galaxy-f6d80cd8-b296-41fc-bce3-5e25e6ec837a/。首次在 T06 Menu 封存档暂停独立释放和重配后，外围 215230 格未变。原生排空 8514 格时 6326 格仍保留旧托管元素、6319 固体，重配后旧元素仍有 6004 格。按快照回填后 322 格与原值不一致，辐射格由 128 降至 0，GridCheck.Check(restored) 失败。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。记录外沿七项差值和快照明细，核对缓存与辐射修复后再试新副本。

### 2027-01-01 04:13 · M2.2a1 Reclaim 待实测

目标范围按原生回读同步元素与固体缓存并刷新房间，验证重新分配后辐射为零再补回。输出外沿与快照差值。 ./tests/EndlessGalaxy/run.ps1 -Case Reclaim -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 04:13 · M2.2a1 Reclaim 进行中

%TEMP%/ovoni-endless-galaxy-e8988b95-c5f3-4faf-b81b-1258aad55b4b/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 04:14 · M2.2a1 Reclaim 待复测

%TEMP%/ovoni-endless-galaxy-e8988b95-c5f3-4faf-b81b-1258aad55b4b/。缓存修复后清空 8514 格 solid=stale=0，重配回读 322 个边界缓存待更新。同步后 8192 格快照完全一致，128 格辐射已恢复。原先读档的 322 个无主外沿格温度 293 K，原生重配恢复 0 K，七项严格比对失败。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。验证有界外沿的原值，按回收前温度回填 322 格，继续严格全格比对和解冻后正步验证。

### 2027-01-01 04:14 · M2.2a1 Reclaim 待实测

边沿温度 293→0 K 须核对原新归属、绝热物材质等，回填原温度后严格比较全部格子、层、注册与雾。再冻结 50 正步和解冻 50 正步观察扩散与物质。 ./tests/EndlessGalaxy/run.ps1 -Case Reclaim -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 04:15 · M2.2a1 Reclaim 进行中

%TEMP%/ovoni-endless-galaxy-702e7239-fae6-4f8a-9d9a-317fa7b2796c/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 04:16 · M2.2a1 Reclaim 通过

%TEMP%/ovoni-endless-galaxy-702e7239-fae6-4f8a-9d9a-317fa7b2796c/ PASS。三次暂停回读覆盖排空、重配和按快照回填。同步限定区域缓存、回填读档外沿 293 K 和快照辐射后，8192 格完整比对、223744 格七项及托管元素、固体缓存、5135 个对象和 397 图格一致。再冻结 50 正步快照不变，解冻 50 正步氧气 1.4999999 kg、水 500 kg，铜从 280/320 K 到 299.6875/300.3125 K。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 04:18 · M2.2a1 Reclaim 待实测

复用 T06 故障与物理检查，独立复测格子回收和旧址回填。 ./tests/EndlessGalaxy/run.ps1 -Case Reclaim -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 04:18 · M2.2a1 Reclaim 进行中

%TEMP%/ovoni-endless-galaxy-e48e8f1f-2a13-46a7-b63e-ded2ea40ce6a/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 04:18 · M2.2a1 Reclaim 通过

%TEMP%/ovoni-endless-galaxy-e48e8f1f-2a13-46a7-b63e-ded2ea40ce6a/ PASS。各阶段外部 215230 格一致，重建 322 边沿，恢复后全部 223744 格、星图及对象无差异，50+50 步冻结与解冻、静音和保存保护通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 04:18 · M2.2a1 Thaw 待实测

复用解冻断言后独立回归 T06 原地恢复。 ./tests/EndlessGalaxy/run.ps1 -Case Thaw -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 04:19 · M2.2a1 Thaw 进行中

%TEMP%/ovoni-endless-galaxy-7b9e2e85-794a-4856-8a3e-777039128f9b/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 04:19 · M2.2a1 Thaw 通过

%TEMP%/ovoni-endless-galaxy-7b9e2e85-794a-4856-8a3e-777039128f9b/ PASS。旧档、损坏拒绝、静音、冻结 150 正步和解冻 50 正步通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 04:19 · M2.2a1 验证通过

已登记 Reclaim 实测接口与正式释放约束。确认独立探针既有格子回收与全量原址回填，T06 解冻回归通过，正式封存行为尚在原地冻结阶段。

### 2027-01-01 04:20 · M2.2a1 提交前验证通过

git diff --check、git diff --cached --check、./scripts/build.ps1 -List、./scripts/build.ps1 -Mod endless-galaxy -Detailed、dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release（默认及 -p:T02=true）均通过，零警告零错误，正式包六件。文档链接 218、锚点 114 通过。仅测试及设计与台账改动，未改包内说明。M2.2a2 独立验证末项解绑、区域与编号归还、导航和索引刷新、星图身份与静音保留、重新挂接。

### 2027-01-01 04:21 · M2.2a2 末项解绑与归还试验开始

起点 658fe28，T07 仅测试 DLL，复用 Reclaim 的物理释放，独立检验移除末项 9、保留永久身份、旧址复用条件与重新绑定。保护保存并逐步验收原世界和解除后的物理推进。

### 2027-01-01 04:25 · M2.2a2 确认解绑顺序与缓存

按原生常量查 WorldRemoved 与 WorldAdded。注销时 ChoreProvider、GlobalChoreProvider 仍按旧编号查父世界，须先调用原生注销再改编号。TrackerTool 删除追踪，诊断面板清显示设置和诊断对象但遗留 diagnosticCriteriaDisabled。UserNavigation 的世界镜头、全局定位点和 MaterialSelectorSerializer 的 255 槽位另处理，OnCleanUp 按 ID 清材料，负值越界。AlertVignette 无对应世界时显示透明。WorldInventory 有全局物品订阅，按实时 world.id 过滤，需单独验证。SaveLoader 在 saveManager.Load 后 InitializeWorldGrid，紧接 DefineWorldOffsets。

### 2027-01-01 04:27 · M2.2a2 Detach 待实测

独立探针构建零警告零错误，按原生规则将 Space 转为 255。暂时移除末项、释放归属和分区，分离镜头、材料及诊断设置，确认原生下一个编号 9、原址再分配及星图选择安全，重新注册后核对完整快照和解冻。 ./tests/EndlessGalaxy/run.ps1 -Case Detach -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 04:27 · M2.2a2 Detach 进行中

%TEMP%/ovoni-endless-galaxy-9faf4e4f-d487-496c-af38-0b0aa5f0e848/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 04:28 · M2.2a2 Detach 通过

%TEMP%/ovoni-endless-galaxy-9faf4e4f-d487-496c-af38-0b0aa5f0e848/ PASS。首次 Detach 末项解绑 9，890 个追踪对象变为零，原生 GetNextWorldId=9，剩余 246，Find 和 Grid.GetFreeGridSpace 均取 (602,0)。星体 id=-1 可选中，保留全部静音且查看禁用。恢复 890 个新追踪对象和 17+17 诊断设置、材料、镜头、世界行。全格和对象一致，冻结与解冻各 50 正步，氧气 1.5000001 kg、水 500 kg。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 04:31 · M2.2a2 导航与显示断言待修复

补核视觉缓存、地表刷新、星图警报和全体 NavTable。dotnet build 探针在读取 Substance.renderedByWorld 时报 CS1061，字段可见性待查。游戏未启动。

### 2027-01-01 04:31 · M2.2a2 Detach 待实测

Substance.renderedByWorld 为 internal，改用 FieldRef，构建通过。检查警报编号、可见遮罩、导航清除与原图恢复。 ./tests/EndlessGalaxy/run.ps1 -Case Detach -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 04:31 · M2.2a2 Detach 进行中

%TEMP%/ovoni-endless-galaxy-43884fae-937c-44be-aec7-d6904b168ed3/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 04:32 · M2.2a2 Detach 通过

%TEMP%/ovoni-endless-galaxy-43884fae-937c-44be-aec7-d6904b168ed3/ PASS。19 个 NavTable 释放后 18047 个掩码变化，全部在无主格，原址注册后 19 张表全格零差异。全图 VisMasks、星图警报 -1→9、890 个追踪、试验设置和全部快照、原世界均通过，水 500 kg，氧气 1.5 kg。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 04:32 · M2.2a2 Reclaim 待实测

按原版回填太空分区字节 255，补充显示与导航刷新后回归纯物理回收。 ./tests/EndlessGalaxy/run.ps1 -Case Reclaim -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 04:32 · M2.2a2 Reclaim 进行中

%TEMP%/ovoni-endless-galaxy-d9cff577-4e34-4972-91ff-1cec7a65eb21/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 04:33 · M2.2a2 Reclaim 通过

%TEMP%/ovoni-endless-galaxy-d9cff577-4e34-4972-91ff-1cec7a65eb21/ PASS。恢复 8192 格和 322 外沿缓存零差异，全部对象和星图完整。50+50 正步气液与热传导通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 04:33 · M2.2a2 原生末项解绑验证通过

已登记原生末项移除通知顺序、库存与导航、世界 ID 设置和回挂条件。探针覆盖暂停中旧址原编号归还和重挂，仍需正式目录读回与换星。

### 2027-01-01 04:34 · M2.2a2 提交前验证通过

git diff --check、git diff --cached --check、./scripts/build.ps1 -List、./scripts/build.ps1 -Mod endless-galaxy -Detailed、dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release（默认及 -p:T02=true）均通过，零警告零错误，正式包六件。文档核对 221 链接、116 锚点。测试项目新增 Detach，本轮未修改随包说明。M2.2b1 解除单星写入限制，以两颗不同坐标与种子的星验证分配、独立索引、冻结与存读档，为跨址恢复准备正式入口。

### 2027-01-01 04:34 · M2.2b1 双星写入与重读开始

起点 8f178db，T07 准备工作。M2.2b1 解除单星写入限制，以两颗不同坐标与种子的星验证分配、独立索引、冻结与存读档，为跨址恢复准备正式入口。输入使用同一专用母档或已通过的封存档新副本，兼容目录版本 1、2 和已有无目录档。

### 2027-01-01 04:35 · M2.2b1 确定目录和写入契约

现有目录用 clusterSeed 作为每颗星的地形种子，注册第二颗会重写殖民地标识且直接拒绝。按玩法约定将目录升级到 3，保留旧规则 0 和已有快照字节身份。新入口按存档的种子、有符号 q/r、规则 1 和用途 terrain 生成独立地形种子，同坐标重复请求、登记不全或损坏须在分配前拒绝。

### 2027-01-01 04:37 · M2.2b1 多星目录和生成入口已接通

目录版本 3 延用旧档绑定与快照，旧规则 0 保留原样，新规则 1 组合小端存档种子、q、r、版本和 BinaryWriter 字符串 terrain。独立计算 (r=0,q=−2) 地形种子 −1619280120。新增 AsteroidWrite.Generate，按坐标拒绝重复创建并在后续注册时保留目录 GUID。./scripts/build.ps1 -Mod endless-galaxy -Detailed 零警告零错误。

### 2027-01-01 04:37 · M2.2b1 Commit 待实测

正式入口改动后回归单星同帧操作、保存保护、旧调用及重复坐标拒绝。 ./tests/EndlessGalaxy/run.ps1 -Case Commit -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 04:37 · M2.2b1 Commit 进行中

%TEMP%/ovoni-endless-galaxy-d1b9593c-46a3-4aed-8b39-009c7c4c11fb/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 04:38 · M2.2b1 Commit 通过

%TEMP%/ovoni-endless-galaxy-d1b9593c-46a3-4aed-8b39-009c7c4c11fb/ PASS。单星同帧已通过，8064 分区、5999 写格，重复坐标直接拒绝。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 04:41 · M2.2b1 Dual 待实测

双星探针零警告零错误。以封存 A 和空坐标 (0,-2) 核对拒绝无写入、B 分配与 5394 条地形消息、225 铁矿、50 步只模拟 B 和两星同冻 50 步，输出双星档并对照保存前后。 ./tests/EndlessGalaxy/run.ps1 -Case Dual -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 04:42 · M2.2b1 Dual 进行中

%TEMP%/ovoni-endless-galaxy-35fb1181-1e41-436b-bd3f-2280bd6d216a/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 04:43 · M2.2b1 Dual 通过

%TEMP%/ovoni-endless-galaxy-35fb1181-1e41-436b-bd3f-2280bd6d216a/ PASS。旧档 A 9 封存状态保留，B 10 位于 (668,0)，−1619280120，8064 分区 5394 写格 225 铁矿。拒绝重复、空名和缺快照，原有 5135 对象完整，原星与雾符合预期。B 单独 50 正步、同冻 50 正步，快照 319814/319810 字节。manual.sav SHA256 20CFC4D7486073F240DAEEA8EAAB643F73DE607955AC92B74174FFBA224ABBAD，expected.json 3D0356349B41804A4DADBB180C7A472BB00ED6529005FEA2170759EE31E4FB80。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 04:43 · M2.2b1 Rebind 待实测

逐格校验两颗星的快照和读档对照，注入跨星替换试验，分别解冻 50 步验证另一颗冻结时不动。 ./tests/EndlessGalaxy/run.ps1 -Case Rebind -Save "$env:TEMP/ovoni-endless-galaxy-35fb1181-1e41-436b-bd3f-2280bd6d216a/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 04:44 · M2.2b1 Rebind 进行中

%TEMP%/ovoni-endless-galaxy-28fcc523-d3ef-4b4f-96fc-6c929db0b88f/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 04:45 · M2.2b1 Rebind 通过

%TEMP%/ovoni-endless-galaxy-28fcc523-d3ef-4b4f-96fc-6c929db0b88f/ PASS。辐射正好 256 格，两份快照、对象和星图对照重读 SHA256 3D0356349B41804A4DADBB180C7A472BB00ED6529005FEA2170759EE31E4FB80。把 B 快照挂到 A，手动、自动保存和解冻均拒绝，复原后一致。分别解冻 A 和 B 各 50 步，另一星完全冻结，氧气各 1.5 kg、水各 500 kg，铁矿分别 214、225。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 04:46 · M2.2b1 复核旧档与玩家说明

仅在新建时额外排除没有目录的残留标记，保留首次普通存档的空目录快速路径。清单与中英文玩家说明改为多星封存原型。工坊记录尚无该标识，保留根 README 纯文本与下载链接。./scripts/update-steam-description.ps1 -Mod endless-galaxy 本地预览 2313 字节。正式详细构建、git diff --check、TerrainChecks 两种地形各 135 个种子、47 个拒绝和有效重试通过。

### 2027-01-01 04:46 · M2.2b1 Catalog 待实测

目录版本 2 散料重试档，补损坏地形种子和规则 99，核对 15 类异常和保存阻止。 ./tests/EndlessGalaxy/run.ps1 -Case Catalog -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 04:46 · M2.2b1 Catalog 进行中

%TEMP%/ovoni-endless-galaxy-dfd18ecc-3a41-494a-95d1-a1aa975b65c9/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 04:47 · M2.2b1 Catalog 通过

%TEMP%/ovoni-endless-galaxy-dfd18ecc-3a41-494a-95d1-a1aa975b65c9/ PASS。探针记录 15 次目录拒绝，包括种子变更和规则 99。审阅 Player.log 仅有已登记早期提示与这些注入对应的 InvalidDataException，重复提示由游戏合并，所有不同拒绝原因与探针匹配。保护、恢复与原世界核对通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 04:47 · M2.2b1 Commit 待实测

参数化同帧和写入追踪后复跑 T02。 ./tests/EndlessGalaxy/run.ps1 -Case Commit -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 04:47 · M2.2b1 Commit 进行中

%TEMP%/ovoni-endless-galaxy-7aa0e576-2f43-4bcb-b4a7-2b6165346e53/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 04:48 · M2.2b1 Commit 通过

%TEMP%/ovoni-endless-galaxy-7aa0e576-2f43-4bcb-b4a7-2b6165346e53/ PASS。重复坐标、单次分配、8064 分区和 5999 写格通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 04:48 · M2.2b1 Physics 待实测

T02 原档地形、氧水和热传导 5、50、150 步回归。 ./tests/EndlessGalaxy/run.ps1 -Case Physics -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 04:48 · M2.2b1 Physics 进行中

%TEMP%/ovoni-endless-galaxy-f7b2037e-5d98-4244-8a21-b8bb14550a82/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 04:51 · M2.2b1 Physics Steam 清单延迟

%TEMP%/ovoni-endless-galaxy-f7b2037e-5d98-4244-8a21-b8bb14550a82/ 启动停在 CheckShaderDepotManifest 已超两分钟。上批 AutoCloud complete、Upload complete，核验上批退出、无游戏或更新、标记和脚本仍在，再按速查正常重启 Steam。

### 2027-01-01 04:53 · M2.2b1 Physics 通过

%TEMP%/ovoni-endless-galaxy-f7b2037e-5d98-4244-8a21-b8bb14550a82/ PASS。正常重启 Steam 临时 -silent -tcp，原批次重发启动后完成。200 正步、46 零步，新增世界覆盖 150 正步，5/50/150 步格值通过，末步氧气 1.4999998 kg、水 500 kg。截图在批次。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 04:53 · M2.2b1 Control 待实测

参数化物理探针同一构建下零写入对照 A。 ./tests/EndlessGalaxy/run.ps1 -Case Control -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 04:53 · M2.2b1 Control 进行中

%TEMP%/ovoni-endless-galaxy-b18feb1b-a587-421e-8a4d-71710b2c1902/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 04:54 · M2.2b1 Control 通过

%TEMP%/ovoni-endless-galaxy-b18feb1b-a587-421e-8a4d-71710b2c1902/ PASS。零写入 200 正步，对齐 0、5、50、150 步检查点与初始对象。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 04:54 · M2.2b1 Control 待实测

参数化物理探针同一构建下零写入对照 B。 ./tests/EndlessGalaxy/run.ps1 -Case Control -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 04:54 · M2.2b1 Control 进行中

%TEMP%/ovoni-endless-galaxy-3639341a-1985-4082-a480-f2f99a51cb4e/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 04:57 · M2.2b1 Control Steam 清单延迟

%TEMP%/ovoni-endless-galaxy-3639341a-1985-4082-a480-f2f99a51cb4e/ 启动停在 CheckShaderDepotManifest 已超两分钟。上批 AutoCloud complete、Upload complete，核验上批退出、无游戏或更新、标记和脚本仍在，再按速查正常重启 Steam。

### 2027-01-01 04:58 · M2.2b1 Control 通过

%TEMP%/ovoni-endless-galaxy-3639341a-1985-4082-a480-f2f99a51cb4e/ PASS。第二组在云同步完成和无其他游戏与更新后正常重启 Steam，复用脚本，零写入 200 正步。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 04:59 · M2.2b1 T02 对照起点未匹配

python -X utf8 tests/EndlessGalaxy/compare.py 按 Control A、B、Physics 顺序，输入和 DLL 一致，起点对象身份不同而退出 1。写入前已分别为 5134、5137、5135 个，差值全部为 2 号世界 BasicPlantFood、BasicSingleHarvestPlantSeed 的数量和出现顺序。保留断言。

### 2027-01-01 04:59 · M2.2b1 Control 待实测

追加零写入对照 C，补起点匹配。 ./tests/EndlessGalaxy/run.ps1 -Case Control -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 04:59 · M2.2b1 Control 进行中

%TEMP%/ovoni-endless-galaxy-df82a489-7953-42fd-a02d-b4429b4bd3a8/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 05:00 · M2.2b1 Control 通过

%TEMP%/ovoni-endless-galaxy-df82a489-7953-42fd-a02d-b4429b4bd3a8/ PASS。第三组对照 200 正步，起点与 A 完全一致均为 5134 个对象，世界 2 有 7 食物。首次 Physics 另有一粒种子，写入前已存在。调用 compare_cells、compare_objects 定位各时点变化，A/B 与 A/Physics 末步 1643/1650 个动态差异，母星质量差 0.000009/−0.000440 kg，均有同一 Pacu 转鱼肉和同一 SlimeMold 消失。仍需起点匹配的完整 compare.py。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 05:00 · M2.2b1 Physics 待实测

同一构建追加第二次 Physics，原有地形与数据核对不变，以 A/C 的原有对象匹配重试。 ./tests/EndlessGalaxy/run.ps1 -Case Physics -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 05:00 · M2.2b1 Physics 进行中

%TEMP%/ovoni-endless-galaxy-b2a4cbbe-e591-441b-89bf-d58a49863c73/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 05:01 · M2.2b1 Physics 通过

%TEMP%/ovoni-endless-galaxy-b2a4cbbe-e591-441b-89bf-d58a49863c73/ PASS。200 正步，目标覆盖 150 正步。起点 5135 个对象，世界 2 的食物/种子顺序 fsffffff（f 食物、s 种子）。起点未与既有三组对照匹配。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 05:01 · M2.2b1 Control 待实测

两个 Physics 起点对象签名完全一致，追加零写入 D 以获得同样的起点。 ./tests/EndlessGalaxy/run.ps1 -Case Control -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 05:01 · M2.2b1 Control 进行中

%TEMP%/ovoni-endless-galaxy-0607ed0f-b65d-4642-9e67-2d0b523ea3da/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 05:02 · M2.2b1 Control 通过

%TEMP%/ovoni-endless-galaxy-0607ed0f-b65d-4642-9e67-2d0b523ea3da/ PASS。零写入起点 5135 个，世界 2 食物和种子 fsffffff。与 Physics 批身份一致。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 05:04 · M2.2b1 T02 原世界对照通过

python -X utf8 tests/EndlessGalaxy/compare.py 按 D/A/Physics 与 D/B/Physics2 均退出 0。两物理批与 D 起始 5135 个对象完全一致。0/5/50/150 步对照 D 和 Physics 变化 1270/1296/1443/1665 格，D/A 1273/1294/1433/1648。每次目标外 215552 格结构、140448 原世界、物件与边沿通过。末步母星差 −0.000910 和 +4.736608 kg，第二批在 48659 有 4.737011 kg、263.15 K，正好在 6975557 原盐泥泉上方，与速查 a2bfbec 纯对照 C 复现的数值和原生 Brine 参数吻合。其余动态差异类型也见纯对照，固定建筑、2 名居民、鱼和黏菌变化一致。

### 2027-01-01 05:04 · M2.2b1 Reopen 待实测

无目录 M1 散料档迁移。 ./tests/EndlessGalaxy/run.ps1 -Case Reopen -Save "$env:TEMP/ovoni-endless-galaxy-950f81a9-2531-4106-a40c-7974ff0069b4/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 05:04 · M2.2b1 Reopen 进行中

%TEMP%/ovoni-endless-galaxy-6b8adcbe-ecdb-4595-b353-3e775330ba23/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 05:05 · M2.2b1 Reopen 通过

%TEMP%/ovoni-endless-galaxy-6b8adcbe-ecdb-4595-b353-3e775330ba23/ PASS。旧标记补录与 8192 格、散料和持久标识通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 05:05 · M2.2b1 Reload 待实测

有首访、人员和舱室的目录版本 1 手动档读回。 ./tests/EndlessGalaxy/run.ps1 -Case Reload -Save "$env:TEMP/ovoni-endless-galaxy-adb05941-af33-4dee-8dc8-28f617d5f501/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 05:05 · M2.2b1 Reload 进行中

%TEMP%/ovoni-endless-galaxy-1ebd1a93-eefe-47dd-ae38-c90c391051eb/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 05:06 · M2.2b1 Reload 通过

%TEMP%/ovoni-endless-galaxy-1ebd1a93-eefe-47dd-ae38-c90c391051eb/ PASS。T04 手动读回、首访和库存、交互通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 05:06 · M2.2b1 Thaw 待实测

目录版本 2 封存档单星读回。 ./tests/EndlessGalaxy/run.ps1 -Case Thaw -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 05:06 · M2.2b1 Thaw 进行中

%TEMP%/ovoni-endless-galaxy-cd31ffa4-96f9-4127-a0ee-37f9610c2c1c/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 05:07 · M2.2b1 Thaw 通过

%TEMP%/ovoni-endless-galaxy-cd31ffa4-96f9-4127-a0ee-37f9610c2c1c/ PASS。静音、损坏拒绝与原地冻结、解冻后传播通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 05:07 · M2.2b1 Dual 待实测

多星最终构建读入旧规则 0 封存档，添加规则 1 的第二颗星，生成跨进程对照。 ./tests/EndlessGalaxy/run.ps1 -Case Dual -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 05:08 · M2.2b1 Dual 进行中

%TEMP%/ovoni-endless-galaxy-53de589b-8ef5-47d9-9b56-58b600505977/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 05:09 · M2.2b1 Dual 通过

%TEMP%/ovoni-endless-galaxy-53de589b-8ef5-47d9-9b56-58b600505977/ PASS。5394 写格、225 铁矿、双星原地封存和保存完整性通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 05:09 · M2.2b1 Rebind 待实测

读取刚保存的双星档，复核 256 格辐射、交叉快照拒绝和独立解冻。 ./tests/EndlessGalaxy/run.ps1 -Case Rebind -Save "$env:TEMP/ovoni-endless-galaxy-53de589b-8ef5-47d9-9b56-58b600505977/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 05:09 · M2.2b1 Rebind 进行中

%TEMP%/ovoni-endless-galaxy-8cabeb87-02e3-4856-93bb-c85ff9ca248a/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 05:09 · M2.2b1 Rebind 通过

%TEMP%/ovoni-endless-galaxy-8cabeb87-02e3-4856-93bb-c85ff9ca248a/ PASS。跨进程完整对照、错挂拒绝和双向冻融通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 05:10 · M2.2b1 Fault Save 待实测

双星目录版重新在写格、物品与目录完成后、保存前中断，验证保护与退出。 ./tests/EndlessGalaxy/run.ps1 -Case Fault -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav" -Stage Save，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 05:10 · M2.2b1 Fault Save 进行中

%TEMP%/ovoni-endless-galaxy-883b646c-54a6-4949-8c68-c29e7f50dbe7/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 05:11 · M2.2b1 Fault Save 通过

%TEMP%/ovoni-endless-galaxy-883b646c-54a6-4949-8c68-c29e7f50dbe7/ PASS。保存前失败 5999 写格、2 件物品，重复提交、手动和自动保存均拒绝，零个遗留原生阻止。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 05:11 · M2.2b1 Reload 待实测

目录 2 真实周期自动档兼容性回归。 ./tests/EndlessGalaxy/run.ps1 -Case Reload -Save "$env:TEMP/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/auto_save/input Cycle 8.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 05:11 · M2.2b1 Reload 进行中

%TEMP%/ovoni-endless-galaxy-f14b3aba-f1c0-4e8f-be37-aaacdd93f323/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 05:12 · M2.2b1 Reload 通过

%TEMP%/ovoni-endless-galaxy-f14b3aba-f1c0-4e8f-be37-aaacdd93f323/ PASS。T04 自动档 11 世界、4139 建筑、2 人 2 物品及舱室操作和库存通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 05:12 · M2.2b1 Retry 待实测

版本 3 新目录，完整母档再次尝试写入及登记物品和存档。 ./tests/EndlessGalaxy/run.ps1 -Case Retry -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 05:12 · M2.2b1 Retry 进行中

%TEMP%/ovoni-endless-galaxy-d111a922-a6a3-43b8-90ca-7c805d1eb866/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 05:12 · M2.2b1 Retry 通过

%TEMP%/ovoni-endless-galaxy-d111a922-a6a3-43b8-90ca-7c805d1eb866/ PASS。故障后重开，单星完整 5999 条消息、两件物品、目录及保存通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 05:12 · M2.2b1 Reopen 待实测

版本 3 有物品的档另起进程读回。 ./tests/EndlessGalaxy/run.ps1 -Case Reopen -Save "$env:TEMP/ovoni-endless-galaxy-d111a922-a6a3-43b8-90ca-7c805d1eb866/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 05:13 · M2.2b1 Reopen 进行中

%TEMP%/ovoni-endless-galaxy-62d2c09d-9b59-46a1-b48f-3ee679178512/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 05:13 · M2.2b1 Reopen 通过

%TEMP%/ovoni-endless-galaxy-62d2c09d-9b59-46a1-b48f-3ee679178512/ PASS。无迁移读回且原世界、地形、物品和计时对照一致。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 05:13 · M2.2b1 验证通过

双星接口、目录 3 的读写与旧档兼容通过，最终 Dual 手动档 CE7E4D1BF624CDC476B6DB20D69F61EBB4CE07CBEBC028C54280C990476E4D95，读写 JSON 0F2F13DD7482F5C7BDBBFCCC0F7C631E179BF345BFA7E5220EA65C5F9767A57D，新增警告抽查无差异。T02 两次物理及同构建对照、T04 两种档、T05 Save 与重试、T06 Catalog/Thaw 已回归。当前验证分别推进而非并发，两星都未登陆，容量指标维持原实测。

### 2027-01-01 05:14 · M2.2b1 提交前验证通过

git diff --check、git diff --cached --check、./scripts/build.ps1 -List、./scripts/build.ps1 -Mod endless-galaxy -Detailed、dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release（默认及 -p:T02=true）均通过，零警告零错误，正式包六件。链接 225、锚点 118，工坊描述本地预览 2313 字节，包内说明相同、两份清单无 BOM，根 README 的无尽星海暂缺工坊 ID。批量检查中的 rg 零匹配退出 1，单独复核没有遗留 TODO 等标记。

### 2027-01-01 05:14 · M2.2b2a 正式释放与复原接入

起点 51d30f9，T07。正式项目先验证已冻结空星在持锁内释放、原生索引和原址复原，包括暂停保护、中途取消、故障后回滚。未验证的状态暂由测试显式驱动。

### 2027-01-01 05:15 · M2.2b2a 确认正式分层与首批限制

现有 AsteroidPlacement、ArchiveEligibility、PlanetSnapshot 复用；以暂停与保存阻止内的原生操作作为小步。先限定连续编号的末项、贴底且外沿完整的 64×128 空星，使用独立正式方法处理清空、重配、回填与临时解绑。保留星图实体和区域对象、视觉标记、镜头和快捷键、材料选择及诊断设置。释放和新分配之间暂保持锁，按相同快照回滚。

### 2027-01-01 05:16 · M2.2b2a 网格与独立设置实现

SurfaceGrid 对分区多边形、视野、外围归属与物质和对象作检查，清空重配时按原生实际数据刷新缓存、显示和寻路，使用持久本地快照回填。网格部分正式详细构建通过。SurfaceSettings 按局部坐标保留镜头、快捷键，迁移全局材料和诊断项，已重设的全局按键优先。

### 2027-01-01 05:19 · M2.2b2a 正式释星和回填入口编译通过

SurfaceTransfer 串联末位空星的原生解绑、清空、原位重配与回填，PlanetCatalog 负责暂停和保存保护、边界与快照复核。./scripts/build.ps1 -Mod endless-galaxy -Detailed 零警告零错误。待游戏内检查原生索引、全图格值、引用与副作用。

### 2027-01-01 05:21 · M2.2b2a Detach 改用正式入口

独立探针保留原生 Reclaim 对照，Detach 改由正式目录解绑、分配并恢复。增加无锁、过早调用、重复调用、脏外围、错误多边形、保存保护、镜头与快捷键重设断言。dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release -p:T02=true 通过，零警告零错误。

### 2027-01-01 05:21 · M2.2b2a Detach 待实测

正式释放和原位回填首批，核对六类拒绝、快捷键及独立全图监督。 ./tests/EndlessGalaxy/run.ps1 -Case Detach -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 05:21 · M2.2b2a Detach 进行中

%TEMP%/ovoni-endless-galaxy-aef73f6a-28c9-45ee-b10e-6e4541e962ff/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 05:22 · M2.2b2a Detach 通过

%TEMP%/ovoni-endless-galaxy-aef73f6a-28c9-45ee-b10e-6e4541e962ff/ PASS。正式解绑重配通过。9 次拒绝及直接手动与自动保存拦截通过，19 张寻路表 18047 项变化后归零，890 个追踪重新唯一建立，清除两处快捷键，原位恢复一处并保留另一处的重设。223744 格、5135 对象、397 图格、322 格外沿完整，冻结及解冻各 50 正步。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 05:24 · M2.2b2a 补齐独占保护与原位预检

复用目录暂停计数和当前世界、会话、加载、相机、待拆舱与原生阻止计数检查。先对其余世界执行原生 BestFit 预演，校验其他星快照，再允许操作。网格写入限于目录内部，拒绝中途放锁及重建索引。增补外部持锁前后拒绝。正式及写探针构建和 git diff --check 通过。

### 2027-01-01 05:24 · M2.2b2a Detach 待实测

正式原位释放加固复测，包含前后外部锁。 ./tests/EndlessGalaxy/run.ps1 -Case Detach -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 05:24 · M2.2b2a Detach 进行中

%TEMP%/ovoni-endless-galaxy-972b88d1-aac7-42be-b6e9-a0dc7177c3a8/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 05:25 · M2.2b2a Detach 通过

%TEMP%/ovoni-endless-galaxy-972b88d1-aac7-42be-b6e9-a0dc7177c3a8/ PASS。13 项拒绝、保存保护、快捷键、19 张寻路表、镜头与材料、890 追踪、全图及冻融通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 05:25 · M2.2b2a Reclaim 待实测

复用 T06 故障与物理检查，独立复测格子回收和旧址回填。 ./tests/EndlessGalaxy/run.ps1 -Case Reclaim -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 05:25 · M2.2b2a Reclaim 进行中

%TEMP%/ovoni-endless-galaxy-f1401fe2-6344-4b2d-915b-48187241118b/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 05:26 · M2.2b2a Reclaim 通过

%TEMP%/ovoni-endless-galaxy-f1401fe2-6344-4b2d-915b-48187241118b/ PASS。各阶段外部 215230 格一致，重建 322 边沿，恢复后全部 223744 格、星图及对象无差异，50+50 步冻结与解冻、静音和保存保护通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 05:26 · M2.2b2a Freeze 待实测

回归 T06 运行中请求、用户暂停、抢占取消、快照及冻结保存。 ./tests/EndlessGalaxy/run.ps1 -Case Freeze -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 05:26 · M2.2b2a Freeze 进行中

%TEMP%/ovoni-endless-galaxy-3418eb29-9062-4ac1-a108-e1eee15dce39/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 05:27 · M2.2b2a Freeze 通过

%TEMP%/ovoni-endless-galaxy-3418eb29-9062-4ac1-a108-e1eee15dce39/ PASS。运行与暂停中请求、取消、冻结后 150 步、通知和手动保存通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 05:27 · M2.2b2a Thaw 待实测

重读刚生成的冻结档，复测目录读回、物理与损坏拒绝。 ./tests/EndlessGalaxy/run.ps1 -Case Thaw -Save "$env:TEMP/ovoni-endless-galaxy-3418eb29-9062-4ac1-a108-e1eee15dce39/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 05:28 · M2.2b2a Thaw 进行中

%TEMP%/ovoni-endless-galaxy-46432a46-110c-4858-92bd-d61c112373c2/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 05:29 · M2.2b2a Thaw 通过

%TEMP%/ovoni-endless-galaxy-46432a46-110c-4858-92bd-d61c112373c2/ PASS。新档、损坏拒绝、静音、冻结 150 正步和解冻 50 正步通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 05:29 · M2.2b2a Rebind 待实测

复核双星完整快照与暂停回读，分别恢复。 ./tests/EndlessGalaxy/run.ps1 -Case Rebind -Save "$env:TEMP/ovoni-endless-galaxy-53de589b-8ef5-47d9-9b56-58b600505977/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 05:29 · M2.2b2a Rebind 进行中

%TEMP%/ovoni-endless-galaxy-f04bcce4-c46b-4bce-b7c0-995e2de1537e/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 05:30 · M2.2b2a Rebind 通过

%TEMP%/ovoni-endless-galaxy-f04bcce4-c46b-4bce-b7c0-995e2de1537e/ PASS。两颗独立星体重读、绑定、各自解冻与物理推进通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 05:30 · M2.2b2a 验证通过

正式分阶段 API，Detach 和原 Reclaim 对照通过。Freeze 产生新手动档 A2CE5CF6E04FBA3044420FA391EE401D824C3574F5498A9CDD4611F649A91CCA，独立 Thaw 重读一致，双星 Rebind 通过。当前只在暂停锁内原位复原。已记录设置、阶段和验证边界，取消与自动回滚独立在下一小步实施。

### 2027-01-01 05:31 · M2.2b2a 提交前验证通过

git diff --check、git diff --cached --check、./scripts/build.ps1 -List、./scripts/build.ps1 -Mod endless-galaxy -Detailed、dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release（默认及 -p:T02=true）均通过，零警告零错误，正式包六件。链接 229、锚点 118、清单和包内文档相同，根 README 的无尽星海无工坊 ID。第二批起另见 PLib 提示急救室 Active 0.1.14 / Steam 0.1.24，3518867699 的 mod.yaml 解析提示增加工坊缓存路径，57 DLL 名单不变。

### 2027-01-01 05:31 · M2.2b2b 取消、回滚与失败保护

起点 c9cafeb，T07。用已知完整的静音冻结档，验证未释放取消、已释放取消、外部暂停与保存锁、操作超时，校验恢复后的索引和状态。若原生变更后无法安全回滚，必须隔离本局并拒绝续写。

### 2027-01-01 05:32 · M2.2b2b 核对状态机边界

ClusterManager.AddSaveBlocker 仅维护计数与非零序号，取消时只释放本请求的一次阻止。SpeedControlScreen 使用叠加暂停计数。沿用 T06 的最后一次 Unpause 保护，已开始写入时将解除暂停解释为撤销并等安全读回。外部保存锁暂阻原位复原，超时仍不可恢复或原生变更后校验失败时按 T05 隔离并保留上次完整档。

### 2027-01-01 05:33 · M2.2b2b 目录托管的回滚入口编译通过

StartRelease 申请暂停与保存阻止，目录 LateUpdate 等待回读、确认空闲并接受撤销。已释放时保留锁至复原核对通过。超时和外部保存阻止发起撤销，恢复时再次超时或校验失败则记永久键、原编号、偏移和阶段，隔离当局并禁止继续写星或保存。正式详细构建和 git diff --check 通过。

### 2027-01-01 05:35 · M2.2b2b Rollback 和 Isolate 构建通过

新增 Rollback 和 Isolate。独立核查立即取消和延迟复核，外来阻止、释放初期主动撤回、计时超限及 Unpause。隔离批在回填已开始时替换记录中的快照为零长度，恢复字节后继续核验隔离、原生阻止计数、最后一次解除暂停及保存拒绝。写探针构建零警告错误，git diff --check 通过。

### 2027-01-01 05:35 · M2.2b2b Rollback 待实测

验证预检后变化、四种中断及跨阶段原位复原。 ./tests/EndlessGalaxy/run.ps1 -Case Rollback -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 05:35 · M2.2b2b Rollback 进行中

%TEMP%/ovoni-endless-galaxy-b054094d-be17-472e-8d10-48b2c4f0e326/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 05:36 · M2.2b2b Rollback 通过

%TEMP%/ovoni-endless-galaxy-b054094d-be17-472e-8d10-48b2c4f0e326/ PASS。立即取消、等待中边界变更、外部保存阻止、已释放早期取消、超时以及最后一次 Unpause 均达到预期。4 次正式复原后各 223744 格、5135 对象、397 图格及 19 寻路表一致，解冻后再推进 50 正步。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 05:36 · M2.2b2b Isolate 待实测

在模拟回填期间注入快照异常，核验失败隔离和保存保护。 ./tests/EndlessGalaxy/run.ps1 -Case Isolate -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 05:37 · M2.2b2b Isolate 进行中

%TEMP%/ovoni-endless-galaxy-b60be2f8-b0a3-4057-bdb1-b9e3334414d1/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 05:37 · M2.2b2b Isolate 待复测

%TEMP%/ovoni-endless-galaxy-b60be2f8-b0a3-4057-bdb1-b9e3334414d1/。写后故障按预期隔离，拒绝解除暂停、重建、重新释放和两条保存路径，全图与原对象一致。最后探针 CheckBindings 调用了已锁的目录 Find，正确抛出 Incomplete planet transfer Writing 导致测试未完。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。隔离后直接核验原始绑定索引，并分别断言两种 Find 都被拒绝，再复测。

### 2027-01-01 05:38 · M2.2b2b 修复故障探针并覆盖视角变化

探针直接反查 byId 和 byLocation，隔离后额外验证 Find 按世界及坐标均拒绝。进入撤销后，允许在同一会话内另一有效、未锁定视角完成原位复原。测试通过改动锁内记录的原视角模拟不匹配。正式与探针构建和空白检查通过。

### 2027-01-01 05:38 · M2.2b2b Isolate 待实测

重新注入回填后快照故障，验证独立索引和隔离。 ./tests/EndlessGalaxy/run.ps1 -Case Isolate -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 05:38 · M2.2b2b Isolate 进行中

%TEMP%/ovoni-endless-galaxy-649482e2-dd87-4b4e-8884-a72a990f426a/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 05:39 · M2.2b2b Isolate 通过

%TEMP%/ovoni-endless-galaxy-649482e2-dd87-4b4e-8884-a72a990f426a/ PASS。写后阶段 Writing (-11,0) id=9 offset=(602,0)，预期缺失快照异常一条。两类 Find 被拒绝，原始索引、全图、物件、追踪、设置和星图均完整。原生保存阻止为零，最后一次暂停保留，阻止双通道保存和重试。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 05:39 · M2.2b2b Rollback 待实测

隔离之后从同一完整档重新启动，在五处中断并原位恢复。 ./tests/EndlessGalaxy/run.ps1 -Case Rollback -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 05:39 · M2.2b2b Rollback 进行中

%TEMP%/ovoni-endless-galaxy-43c4352c-023e-4cf1-ad36-fb491c7914cf/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 05:40 · M2.2b2b Rollback 通过

%TEMP%/ovoni-endless-galaxy-43c4352c-023e-4cf1-ad36-fb491c7914cf/ PASS。早期取消与改变预检目标拒绝、外部锁、释放初期撤销、超时、模拟视角记录变化和最后一次 Unpause，5 次完整回滚后解冻传播通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 05:40 · M2.2b2b Detach 待实测

正式原位释放加固复测，包含前后外部锁。 ./tests/EndlessGalaxy/run.ps1 -Case Detach -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 05:40 · M2.2b2b Detach 进行中

%TEMP%/ovoni-endless-galaxy-8016ff2e-56a7-44dd-a133-a10113f7dfdf/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 05:41 · M2.2b2b Detach 通过

%TEMP%/ovoni-endless-galaxy-8016ff2e-56a7-44dd-a133-a10113f7dfdf/ PASS。13 项拒绝、保存保护、快捷键、19 张寻路表、镜头与材料、890 追踪、全图及冻融通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 05:41 · M2.2b2b Thaw 待实测

原冻结档独立恢复，验证上次完整档与原生冻结流程。 ./tests/EndlessGalaxy/run.ps1 -Case Thaw -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 05:41 · M2.2b2b Thaw 进行中

%TEMP%/ovoni-endless-galaxy-37e0ac11-53f6-49b7-948a-fde2ae8794a2/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 05:41 · M2.2b2b Thaw 通过

%TEMP%/ovoni-endless-galaxy-37e0ac11-53f6-49b7-948a-fde2ae8794a2/ PASS。旧档、损坏拒绝、静音、冻结 150 正步和解冻 50 正步通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 05:42 · M2.2b2b 验证通过

Isolate 注入写后故障和原生计数释放通过。Rollback 重读原档后五次撤销复原与解冻通过，分阶段 Detach 和 T06 Thaw 回归通过。当前仅验证了暂停锁内对末项空星的取消和恢复，登记源码、实测和复现命令。

### 2027-01-01 05:42 · M2.2b2b 提交前验证通过

git diff --check、git diff --cached --check、./scripts/build.ps1 -List、./scripts/build.ps1 -Mod endless-galaxy -Detailed、dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release（默认及 -p:T02=true）均通过，零警告零错误，正式包六件。链接 233、锚点 120、包内文档与清单通过，根 README 的无尽星海暂缺工坊 ID。

### 2027-01-01 05:42 · M2.2b2c 跨编号与跨址交换

起点 9ba2a50，T07。从单星静音冻结档开始，A 释放后 B 占用旧址，A 以新编号和物理位置复原。首步覆盖持锁交换期间的索引、原生缓存、空星设置和地形，完整稳定后再允许保存。

### 2027-01-01 05:44 · M2.2b2c 核对换址字段与持久键

快照 Identity 和 Settings 都不写 world.id 或 worldOffset，序列为局部格。WorldContainer 的 worldOffset 和 worldSize 独立保存，overworldCell 只用于火箭舱，普通地表分区需按新坐标重新生成。WorldInventory 停用仍保留全局订阅，GenerateInventoryReport 会使用当前 worldId 枚举角色。移除后须排除对无效 ID 的库存与访问处理。先把独立释放状态保存在本局索引中，两端仍可重绑，直接保存须等复原并验证后开放。

### 2027-01-01 05:45 · M2.2b2c 独立的释星索引编译通过

按保留的星体根和永久位置校验已释放记录，脱离物理索引期间核对星图、设置、禁用库存、根组件与存档登记。对失效 id 的访问检测、库存通知和根清理加定向保护。目录校验与写盘能力区分，在未实现持久化前只允许已验证的中间态参与交换。./scripts/build.ps1 -Mod endless-galaxy -Detailed 零警告错误。

### 2027-01-01 05:46 · M2.2b2c 确认释放与换址恢复构建通过

SurfaceRequest 等到 Free 后可显式 CommitRelease，先校验独立根、原快照和其他冻结世界再解除原生锁。StartRestore 在独占期间校验当前分配位置，用新编号、分区、局部设置和旧快照重新绑定。新位置实体仍保持冻结，等待回读确认完整状态。详细构建和 git diff --check 通过。

### 2027-01-01 05:49 · M2.2b2c 交换与重读探针编译通过

Exchange 复用独立写入追踪和 Dual 物理、双星存档核对。A 在旧位解除绑定后 B 复用原编号与位置，分别保留 280/320 与 285/315 K 铜块、不同材料、镜头、诊断与定位键。保存时双星均恢复且冻结。Reswap 重新读档再释放两星并按相反顺序挂回，独立检查寻路和环境。写探针构建及 git diff --check 通过。

### 2027-01-01 05:49 · M2.2b2c Exchange 待实测

正式交换首批，9 号 B 占原址，10 号 A 换址。 ./tests/EndlessGalaxy/run.ps1 -Case Exchange -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 05:50 · M2.2b2c Exchange 进行中

%TEMP%/ovoni-endless-galaxy-9e2f8ed6-af01-4404-8ab9-66d54d3e94e2/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 05:51 · M2.2b2c Exchange 通过

%TEMP%/ovoni-endless-galaxy-9e2f8ed6-af01-4404-8ab9-66d54d3e94e2/ PASS。B 成功生成在 9 号 (602,0)，A 恢复到 10 号 (668,0)，独立铜块、镜头、定位键和诊断、材料各自对应，原位 19 张寻路表换址比对一致。两星冻结后手动保存，解冻 A 推进 50 正步，B 快照完整。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 05:51 · M2.2b2c Reswap 待实测

首批重读交换档并再交换回来，核对跨星设置和全图。 ./tests/EndlessGalaxy/run.ps1 -Case Reswap -Save "$env:TEMP/ovoni-endless-galaxy-9e2f8ed6-af01-4404-8ab9-66d54d3e94e2/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 05:51 · M2.2b2c Reswap 进行中

%TEMP%/ovoni-endless-galaxy-b3fce69f-eb36-4e2b-910a-3dcd4e50fa8b/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 05:53 · M2.2b2c Reswap 待复测

%TEMP%/ovoni-endless-galaxy-b3fce69f-eb36-4e2b-910a-3dcd4e50fa8b/。交换档读回辐射 256 格、两颗快照校验均通过，但 DescribePair 的世界顺序从 9、10 变为 10、9，重读 JSON 不同，尚未反向交换。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。核对差异是否只含顺序，定位原生世界加载和索引建立时机并修正，复测同一交换档。

### 2027-01-01 05:53 · M2.2b2c 定位重读逆序和库存钩子影响

return1 的 Time、People、Buildings 相同，交换 Worlds 和 Planets 末两项后全部严格一致。原生按根创建顺序追加容器，InitializeWorldGrid 后 DefineWorldOffsets 列表不含 id，StepTheSim 也按编号直接索引，需在网格建立前修正。另见本机运行时记录 direct-rail-bridges 对 WorldInventory.OnAddedFetchable 让位，OnRemovedFetchable 也有补丁冲突提示。核实三个原生订阅和 GameHashes 后，改为按库存自身句柄退订、重订。

### 2027-01-01 05:55 · M2.2b2c 修复连续编号加载顺序并切换库存订阅

InitializeWorldGrid 前仅在有模组标记且编号构成连续无重复排列时，按实际编号写回同一容器列表。释放时按 WorldInventory 的三个独立句柄退订，当事星复原后把相同回调只订阅一次，移除会干扰其他扩展的全局库存补丁。正式构建和空白检查通过。

### 2027-01-01 05:56 · M2.2b2c 接入顺序与库存独立检查

记录 SimMessages.DefineWorldOffsets 的实际矩形列表，与实际 world.id、容器索引和偏移逐项对照。库存通过宿主和全局 EventSystem.entryMap 的实际 context 个数独立核验，解绑为零、复原为一。探针构建和空白检查通过。

### 2027-01-01 05:56 · M2.2b2c Reswap 待实测

修正原生偏移发送顺序，复现上次失败的交换手动档。 ./tests/EndlessGalaxy/run.ps1 -Case Reswap -Save "$env:TEMP/ovoni-endless-galaxy-9e2f8ed6-af01-4404-8ab9-66d54d3e94e2/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 05:56 · M2.2b2c Reswap 进行中

%TEMP%/ovoni-endless-galaxy-6ca4e6ba-e2b4-46dc-97a4-4552a67c5079/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 05:57 · M2.2b2c Reswap 通过

%TEMP%/ovoni-endless-galaxy-6ca4e6ba-e2b4-46dc-97a4-4552a67c5079/ PASS。原失败存档通过，发给原生的 11 组矩形与列表编号一致。按 10、9 释放，再将 A 恢复到 9、B 到 10。三类库存订阅均从一减至零再回到一，设置与两颗快照分别匹配，解冻后传播通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 05:59 · M2.2b2c 加入占用、非末项和恢复中断验证

正式层增加真实物品索引、可用量与材料需求残留检查，分离取消和正在安全复原两种情况。新增未分配取消、分配位置归属被抢、原生分配后取消需继续到安全冻结状态、以及非末项编号拒绝。保留原档双星对照语义。正式与写探针构建、git diff --check 通过。

### 2027-01-01 05:59 · M2.2b2c Exchange 待实测

全新副本覆盖独立库存订阅，拒绝已被占用的位置并在分配后受控复原。 ./tests/EndlessGalaxy/run.ps1 -Case Exchange -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 05:59 · M2.2b2c Exchange 进行中

%TEMP%/ovoni-endless-galaxy-4f6f16d8-c73e-4096-a139-9154c4b71a77/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 06:00 · M2.2b2c Exchange 通过

%TEMP%/ovoni-endless-galaxy-4f6f16d8-c73e-4096-a139-9154c4b71a77/ PASS。9 号复用及 10 号换址成功，19 寻路表、手动档、已占用格拒绝和分配中断恢复通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 06:00 · M2.2b2c Reswap 待实测

重读新交换档，验证非末项拒绝和再次交换。 ./tests/EndlessGalaxy/run.ps1 -Case Reswap -Save "$env:TEMP/ovoni-endless-galaxy-4f6f16d8-c73e-4096-a139-9154c4b71a77/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 06:00 · M2.2b2c Reswap 进行中

%TEMP%/ovoni-endless-galaxy-ed3dff9b-bc95-43ac-abd4-d450c8daf2f8/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 06:01 · M2.2b2c Reswap 通过

%TEMP%/ovoni-endless-galaxy-ed3dff9b-bc95-43ac-abd4-d450c8daf2f8/ PASS。11 个编号与原生矩形对齐，跨进程对照、非末项拒绝、两次解绑恢复、库存订阅和物理通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 06:01 · M2.2b2c Rollback 待实测

隔离之后从同一完整档重新启动，在五处中断并原位恢复。 ./tests/EndlessGalaxy/run.ps1 -Case Rollback -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 06:01 · M2.2b2c Rollback 进行中

%TEMP%/ovoni-endless-galaxy-e6ba80dc-1f28-4d47-a4ec-75351770be48/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 06:02 · M2.2b2c Rollback 通过

%TEMP%/ovoni-endless-galaxy-e6ba80dc-1f28-4d47-a4ec-75351770be48/ PASS。早期取消与改变预检目标拒绝、外部锁、释放初期撤销、超时、模拟视角记录变化和最后一次 Unpause，5 次完整回滚后解冻传播通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 06:02 · M2.2b2c Isolate 待实测

重新注入回填后快照故障，验证独立索引和隔离。 ./tests/EndlessGalaxy/run.ps1 -Case Isolate -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 06:02 · M2.2b2c Isolate 进行中

%TEMP%/ovoni-endless-galaxy-9376a408-fe3f-4bb7-a305-136394ff5578/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 06:02 · M2.2b2c 对照指纹与地形回归

最终两批 Exchange / Reswap 产出手动档 652993851D491EF736E6D3081EFCE8D792ECC5FD4D970B250E8550D697A68477，expected.json、actual.json 同为 783D071F0FF7666876964164EC4F853D69F638BDC8FC6B2D1B5E39BBB277A3D5。dotnet run --project tests/EndlessGalaxy/TerrainChecks -c Release -- (& ./scripts/game-dir.ps1) 双地形各 135 种子、47 拒绝和重试通过。已更新文档、链接 237、锚点 122。继续排定回归。

### 2027-01-01 06:02 · M2.2b2c Isolate 通过

%TEMP%/ovoni-endless-galaxy-9376a408-fe3f-4bb7-a305-136394ff5578/ PASS。写后阶段 Writing (-11,0) id=9 offset=(602,0)，预期缺失快照异常一条。两类 Find 被拒绝，原始索引、全图、物件、追踪、设置和星图均完整。原生保存阻止为零，最后一次暂停保留，阻止双通道保存和重试。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 06:02 · M2.2b2c Dual 待实测

旧的先 A 后 B 两星冻结手动档回归。 ./tests/EndlessGalaxy/run.ps1 -Case Dual -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 06:03 · M2.2b2c Dual 进行中

%TEMP%/ovoni-endless-galaxy-981610d6-a0f3-4c52-995f-ca17468d4c22/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 06:03 · M2.2b2c Dual 通过

%TEMP%/ovoni-endless-galaxy-981610d6-a0f3-4c52-995f-ca17468d4c22/ PASS。5394 写格、225 铁矿、双星原地封存和保存完整性通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 06:03 · M2.2b2c Rebind 待实测

独立重读未交换的双星档。 ./tests/EndlessGalaxy/run.ps1 -Case Rebind -Save "$env:TEMP/ovoni-endless-galaxy-981610d6-a0f3-4c52-995f-ca17468d4c22/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 06:04 · M2.2b2c Rebind 进行中

%TEMP%/ovoni-endless-galaxy-9c23c58a-42a6-4945-92a7-39e888d8dffb/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 06:04 · M2.2b2c Rebind 通过

%TEMP%/ovoni-endless-galaxy-9c23c58a-42a6-4945-92a7-39e888d8dffb/ PASS。跨进程完整对照、错挂拒绝和双向冻融通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 06:04 · M2.2b2c Catalog 待实测

目录校验与 15 类损伤的旧档回归。 ./tests/EndlessGalaxy/run.ps1 -Case Catalog -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 06:05 · M2.2b2c Catalog 进行中

%TEMP%/ovoni-endless-galaxy-229e2420-9515-49a7-ac12-7e589cf6dcfe/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 06:06 · M2.2b2c Catalog 通过

%TEMP%/ovoni-endless-galaxy-229e2420-9515-49a7-ac12-7e589cf6dcfe/ PASS。15 类目录异常、重建保护和原始绑定恢复通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 06:06 · M2.2b2c Reload 待实测

目录 2 真实周期自动档兼容性回归。 ./tests/EndlessGalaxy/run.ps1 -Case Reload -Save "$env:TEMP/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/auto_save/input Cycle 8.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 06:06 · M2.2b2c Reload 进行中

%TEMP%/ovoni-endless-galaxy-b390ff13-8227-4ec8-9f34-f261d65e92e3/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 06:08 · M2.2b2c Reload Steam 清单延迟

%TEMP%/ovoni-endless-galaxy-b390ff13-8227-4ec8-9f34-f261d65e92e3/ 启动停在 CheckShaderDepotManifest 已超两分钟。上批 AutoCloud complete、Upload complete，核验上批退出、无游戏或更新、标记和脚本仍在，再按速查正常重启 Steam。

### 2027-01-01 06:09 · M2.2b2c Steam 恢复启动

06:08:59 正常重启 Steam，临时参数 -silent -tcp，06:09:05 已登录，06:09:22 请求同一批，06:09:34 进入游戏。此前同构建七批日志核对未再出现 WorldInventory.OnAddedFetchable 或 OnRemovedFetchable 让位记录。

### 2027-01-01 06:10 · M2.2b2c Reload 通过

%TEMP%/ovoni-endless-galaxy-b390ff13-8227-4ec8-9f34-f261d65e92e3/ PASS。原批恢复后读入 T04 自动档，11 世界、4139 建筑、2 人、2 物、8165 边界和 8192 星球格一致，520 kg 放出、航线和登舱通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 06:10 · M2.2b2c 验证通过

空星的旧编号和网格真实复用、异地重绑、重读后再交换均通过。已修复加载时逆序，库存订阅数按实际回调核对，8 次最终回归覆盖顺序交换、单项回滚、隔离、双星目录、损坏拒绝和旧周期载人档。此步仍在所有空星均重绑后才存档。

### 2027-01-01 06:11 · M2.2b2c 提交前验证通过

git diff --check、git diff --cached --check、./scripts/build.ps1 -List、./scripts/build.ps1 -Mod endless-galaxy -Detailed、dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release（默认及 -p:T02=true）均通过，零警告零错误，正式包六件。链接 237，锚点 122，包内文档与清单核验通过，根 README 的无尽星海暂缺工坊 ID。

### 2027-01-01 06:11 · M2.2b2d 释放态持久化和跨进程恢复

起点 43c4ec4，T07。A 处于已释放状态时 B 使用旧槽。先通过目录 4 保存 A 的地表与可恢复设置，并在独立进程中将 A 恢复到另一处。沿用初版目录兼容和损坏保护。

### 2027-01-01 06:13 · M2.2b2d 核对目录与根加载次序

SaveGame.OnPrefabInit 初始化 Instance，SaveLoadRoot.Load 激活实例后反序列化，WorldContainer.OnPrefabInit 自动登记并订阅。网格初始化前摘除带模组标记的 −1 号根并停用该库存的三类通知，等待 OnSpawnComplete 后按永久坐标恢复释放记录。VisFlags 为 byte，已定义低四位。附加状态使用版本化字节串，绑定完整快照摘要与根身份，保存外沿温度、8192 项遮罩、诊断、材料与相对镜头。

### 2027-01-01 06:14 · M2.2b2d 释放态编解码通过构建

目录升版 4，附加数据版本 1。设定与根 InstanceID、地表快照完整摘要绑定，含 8192 个可见性字节和外沿温度。字典按键稳定排列，材料标签兼容仅有哈希的原生 Tag，检查列表长度、诊断枚举、镜头范围和尾随数据。详细构建零警告错误、空白检查通过。

### 2027-01-01 06:15 · M2.2b2d 接通提交与读取，构建待复测

附加状态提交与独立恢复、网格初始化前脱离和读档屏蔽已接通。SurfaceTransfer 构造函数内部两个 surface 名冲突，正式构建 CS0136，空白检查通过。

### 2027-01-01 06:15 · M2.2b2d 释放态存读档正式构建通过

消除局部命名冲突，在注销前写出、解码，确认时提交独立状态。网格初始化前移除已释放根并按编号重排实际物理世界，读取后按星图坐标绑定，跳过非物理区域辐射回填。新旧目录共用保存前验证。正式详细构建零警告零错误。

### 2027-01-01 06:16 · M2.2b2d Offload 与 Reattach 接通

探针验证释放附加数据丢失和中间位翻转，存档前后逐项核对两星根永久标识、地表、设置、实际库存订阅、人物建筑和时钟。重读后 A 到 10 号并二次存档，再用 Reswap。写探针构建零警告错误和 git diff --check 通过。

### 2027-01-01 06:16 · M2.2b2d Offload 待实测

A 已释放、B 占旧位冻结，验证直接存档。 ./tests/EndlessGalaxy/run.ps1 -Case Offload -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 06:17 · M2.2b2d Offload 进行中

%TEMP%/ovoni-endless-galaxy-c24b7a97-9324-46fc-913e-77d79e38a0e0/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 06:18 · M2.2b2d Offload 通过

%TEMP%/ovoni-endless-galaxy-c24b7a97-9324-46fc-913e-77d79e38a0e0/ PASS。释放中的 A 与原区域的 B 独立存在，损坏拒绝、库存计数、50 正步及保存前后对照通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 06:18 · M2.2b2d Reattach 待实测

读回只保留根的 A 和占位 B，原快照异地复原后再保存。 ./tests/EndlessGalaxy/run.ps1 -Case Reattach -Save "$env:TEMP/ovoni-endless-galaxy-c24b7a97-9324-46fc-913e-77d79e38a0e0/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 06:18 · M2.2b2d Reattach 进行中

%TEMP%/ovoni-endless-galaxy-f07dc159-988c-402c-b076-91f4aab5dec3/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 06:19 · M2.2b2d Reattach 通过

%TEMP%/ovoni-endless-galaxy-f07dc159-988c-402c-b076-91f4aab5dec3/ PASS。已释放根重新识别、活动列表和原生矩形一致，B 辐射 128 格，A 换址和原有 B 保持冻结、手动档与 A 解冻通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 06:19 · M2.2b2d Reswap 待实测

从已恢复两星的二次手动档独立读回再交换。 ./tests/EndlessGalaxy/run.ps1 -Case Reswap -Save "$env:TEMP/ovoni-endless-galaxy-f07dc159-988c-402c-b076-91f4aab5dec3/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 06:19 · M2.2b2d Reswap 进行中

%TEMP%/ovoni-endless-galaxy-8823ce19-b47e-40a4-bbd3-206b2c652403/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 06:20 · M2.2b2d Reswap 待复测

%TEMP%/ovoni-endless-galaxy-8823ce19-b47e-40a4-bbd3-206b2c652403/。原生 11 项偏移已通过，但 Reattach 输出日志只记 Migration verified，脚本用 Catalog migrated= 判定旧档，误设 expect-migration=True，Reswap 先于交换退出。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。从可信批次类型识别已有目录的产物，保留初期 T04/T05 的迁移判据，复测同一输入。

### 2027-01-01 06:21 · M2.2b2d 修正重读判据和二次对照文件

按输出批次判断已有目录，版本早期的 Manual、Auto 和 Retry 继续从日志识别。Reattach 输入对照独立保存在 source-expected.json，输出新存档另用 expected.json。首批重读 actual.json 与源档对照均为 1CF9B796B2C1B7510518C6590480739F591AB3DCAF241E18CF1202EDAB763828，设置 9190 字节。写探针构建和空白检查通过。

### 2027-01-01 06:21 · M2.2b2d Reswap 待实测

同一 Reattach 产物复测既有目录判据与再次交换。 ./tests/EndlessGalaxy/run.ps1 -Case Reswap -Save "$env:TEMP/ovoni-endless-galaxy-f07dc159-988c-402c-b076-91f4aab5dec3/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 06:21 · M2.2b2d Reswap 进行中

%TEMP%/ovoni-endless-galaxy-7a1f068e-24db-47fa-b526-2492b648b581/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 06:22 · M2.2b2d Reswap 通过

%TEMP%/ovoni-endless-galaxy-7a1f068e-24db-47fa-b526-2492b648b581/ PASS。原 89D6B8C8… 二次输出重读通过，双星 JSON 683D25ED7AB532815175AE83B72BCDF9662F42862FE0FA2CBF3278A7AF4728EE，非末项拒绝、10→9 释放后再交换和解冻通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 06:23 · M2.2b2d 双释放探针构建通过

新入口 Vacate、Refill 从已释放 A 的档进一步释放 B，要求两颗 ID 均为 −1、无库存事件订阅、原 9 星列表和网格可复用。对调附加数据强制拒绝，重读时不得写任何释放区域，复原后解冻 B。写探针构建和空白检查通过。

### 2027-01-01 06:23 · M2.2b2d Vacate 待实测

释放第二颗模组星使世界列表只留九颗原星，验证两根、错挂拒绝、物理与存档。 ./tests/EndlessGalaxy/run.ps1 -Case Vacate -Save "$env:TEMP/ovoni-endless-galaxy-c24b7a97-9324-46fc-913e-77d79e38a0e0/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 06:23 · M2.2b2d Vacate 进行中

%TEMP%/ovoni-endless-galaxy-53234e3b-df30-45a0-9c82-c7bb4d8e9a03/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 06:24 · M2.2b2d Vacate 通过

%TEMP%/ovoni-endless-galaxy-53234e3b-df30-45a0-9c82-c7bb4d8e9a03/ PASS。9 个原星和两颗脱离的星图根共存，原生只推进母星 50 步，旧址可分配，设置互换拒绝，稳定存档通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 06:24 · M2.2b2d Refill 待实测

从两颗空星都已释放的档冷启动，验证零辐射回填、跨址恢复、B 解冻。 ./tests/EndlessGalaxy/run.ps1 -Case Refill -Save "$env:TEMP/ovoni-endless-galaxy-53234e3b-df30-45a0-9c82-c7bb4d8e9a03/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 06:24 · M2.2b2d Refill 进行中

%TEMP%/ovoni-endless-galaxy-80d5ae66-2bad-4311-939c-d011c66cf893/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 06:25 · M2.2b2d Refill 通过

%TEMP%/ovoni-endless-galaxy-80d5ae66-2bad-4311-939c-d011c66cf893/ PASS。冷启动前 9 个有效物理矩形、0 格辐射补写，对照一致。两根分别到 9、10，B 推进 50 步，A 快照完整。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 06:25 · M2.2b2d 双释放独立读回指纹通过

Vacate 保存 SHA-256 77EDAABE43322336ED217A65DBCDE1A0B3C1473200E0FF97275B096017D374FE，Refill 的 expected 与 actual 均为 BCCCF356666A59EAC788B9E001E332B51078007BEFEBC7832AF82F23502AD102。两根设置 9190 / 9172 字节，冷启只发送原有 9 个矩形，补辐射 0 格，无库存事件订阅。前后异址恢复均核对外侧 215230 格和 5138 对象、397 图格。文档链接 240、锚点 123。

### 2027-01-01 06:26 · M2.2b2d Reattach 待实测

独立输入对照副本修正后，重读 Offload、A 复原后保存。 ./tests/EndlessGalaxy/run.ps1 -Case Reattach -Save "$env:TEMP/ovoni-endless-galaxy-c24b7a97-9324-46fc-913e-77d79e38a0e0/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 06:26 · M2.2b2d Reattach 进行中

%TEMP%/ovoni-endless-galaxy-efa0f46d-9d8d-4236-ad0f-47c3c33038af/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 06:27 · M2.2b2d Reattach 通过

%TEMP%/ovoni-endless-galaxy-efa0f46d-9d8d-4236-ad0f-47c3c33038af/ PASS。已释放根重新识别、活动列表和原生矩形一致，B 辐射 128 格，A 换址和原有 B 保持冻结、手动档与 A 解冻通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 06:27 · M2.2b2d Reswap 待实测

读入新生成的二次手动档。 ./tests/EndlessGalaxy/run.ps1 -Case Reswap -Save "$env:TEMP/ovoni-endless-galaxy-efa0f46d-9d8d-4236-ad0f-47c3c33038af/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 06:27 · M2.2b2d Reswap 进行中

%TEMP%/ovoni-endless-galaxy-aa4ebcee-6529-41b2-ac85-0c20dd33cf3f/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 06:28 · M2.2b2d Reswap 通过

%TEMP%/ovoni-endless-galaxy-aa4ebcee-6529-41b2-ac85-0c20dd33cf3f/ PASS。11 个编号与原生矩形对齐，跨进程对照、非末项拒绝、两次解绑恢复、库存订阅和物理通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 06:28 · M2.2b2d Reswap 待实测

读取目录 3 的交换档验证跨版本重读、再次交换。 ./tests/EndlessGalaxy/run.ps1 -Case Reswap -Save "$env:TEMP/ovoni-endless-galaxy-4f6f16d8-c73e-4096-a139-9154c4b71a77/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 06:28 · M2.2b2d Reswap 进行中

%TEMP%/ovoni-endless-galaxy-7c4aa4e5-763f-401f-be56-6f2af80a2c94/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 06:29 · M2.2b2d Reswap 通过

%TEMP%/ovoni-endless-galaxy-7c4aa4e5-763f-401f-be56-6f2af80a2c94/ PASS。11 个编号与原生矩形对齐，跨进程对照、非末项拒绝、两次解绑恢复、库存订阅和物理通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 06:29 · M2.2b2d Catalog 待实测

目录校验与 15 类损伤的旧档回归。 ./tests/EndlessGalaxy/run.ps1 -Case Catalog -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 06:30 · M2.2b2d Catalog 进行中

%TEMP%/ovoni-endless-galaxy-0c7595b8-5c9f-4a0e-bf2e-b79f37439229/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 06:31 · M2.2b2d Catalog 通过

%TEMP%/ovoni-endless-galaxy-0c7595b8-5c9f-4a0e-bf2e-b79f37439229/ PASS。15 类目录异常、重建保护和原始绑定恢复通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 06:31 · M2.2b2d Reload 待实测

目录 2 真实周期自动档兼容性回归。 ./tests/EndlessGalaxy/run.ps1 -Case Reload -Save "$env:TEMP/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/auto_save/input Cycle 8.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 06:31 · M2.2b2d Reload 进行中

%TEMP%/ovoni-endless-galaxy-94601d96-76ca-4547-8c1c-15a1fd178464/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 06:32 · M2.2b2d Reload 通过

%TEMP%/ovoni-endless-galaxy-94601d96-76ca-4547-8c1c-15a1fd178464/ PASS。T04 自动档 11 世界、4139 建筑、2 人 2 物品及舱室操作和库存通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 06:32 · M2.2b2d Reload 待实测

有首访、人员和舱室的目录版本 1 手动档读回。 ./tests/EndlessGalaxy/run.ps1 -Case Reload -Save "$env:TEMP/ovoni-endless-galaxy-adb05941-af33-4dee-8dc8-28f617d5f501/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 06:32 · M2.2b2d Reload 进行中

%TEMP%/ovoni-endless-galaxy-58858d90-a1e1-4a28-a696-c6c2f757cdb3/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 06:33 · M2.2b2d Reload 通过

%TEMP%/ovoni-endless-galaxy-58858d90-a1e1-4a28-a696-c6c2f757cdb3/ PASS。T04 手动读回、首访和库存、交互通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 06:33 · M2.2b2d Reopen 待实测

无目录 M1 散料档迁移。 ./tests/EndlessGalaxy/run.ps1 -Case Reopen -Save "$env:TEMP/ovoni-endless-galaxy-950f81a9-2531-4106-a40c-7974ff0069b4/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 06:33 · M2.2b2d Reopen 进行中

%TEMP%/ovoni-endless-galaxy-91e75117-7d48-4b9e-814b-2d11db58fe17/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 06:35 · M2.2b2d Reopen 通过

%TEMP%/ovoni-endless-galaxy-91e75117-7d48-4b9e-814b-2d11db58fe17/ PASS。旧标记补录与 8192 格、散料和持久标识通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 06:35 · M2.2b2d Rollback 待实测

隔离之后从同一完整档重新启动，在五处中断并原位恢复。 ./tests/EndlessGalaxy/run.ps1 -Case Rollback -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 06:35 · M2.2b2d Rollback 进行中

%TEMP%/ovoni-endless-galaxy-57e8d1cc-83b9-4269-9897-c7cae17367f5/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 06:36 · M2.2b2d Rollback 通过

%TEMP%/ovoni-endless-galaxy-57e8d1cc-83b9-4269-9897-c7cae17367f5/ PASS。早期取消与改变预检目标拒绝、外部锁、释放初期撤销、超时、模拟视角记录变化和最后一次 Unpause，5 次完整回滚后解冻传播通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 06:37 · M2.2b2d 验证通过

目录版本 4，空星保持 0 或 1 个物理绑定的独立存读档通过。分支重读 1CF9B796…63828 和 683D25ED…728EE 一致，旧目录 3 的交换档 783D071F…7A3D5 一致。已复核 13 批通过进程日志。目录 2 自动和目录 1 手动档 11 世界、4139 建筑、人员、520 kg 及登舱通过，旧档迁移 True，版本化存档 False。另有 15 类损坏、5 次回滚。已登记附加状态与复现命令。

### 2027-01-01 06:37 · M2.2b2d 提交前验证通过

git diff --check、git diff --cached --check、./scripts/build.ps1 -List、./scripts/build.ps1 -Mod endless-galaxy -Detailed、dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release（默认及 -p:T02=true）均通过，零警告零错误，正式包六件。链接 241、锚点 124、包内文档与清单核验通过，根 README 的无尽星海暂缺工坊 ID。

### 2027-01-01 06:37 · M2.2c1a 地表实体卸载与重建试验

起点 19885a6，T07。使用 T05 Retry 的已知两种散料和持久编号为首批对象，先通过独立探针验证对象回收、重建、事件、位置和原始身份。不开放尚未核对的对象。

### 2027-01-01 06:40 · M2.2c1a 核对散料原生保存和登记路径

T05 Retry 8307AC60…83EDE 的 Granite 7112977 / Copper 7112978，17 / 23 kg。两件均有 ReachabilityMonitor、FetchableMonitor，交叉登记 SaveManager、拾取层和 Components.Pickupables。SaveLoadRoot.SaveWithoutTransform 与 Load 可分开传变换，销毁时 SaveLoadRoot 和 KPrefabID 分别解绑根与 ID，反序列化会重新注册。LoadInternal 可能捕获异常，需独立核对新实例和字段。

### 2027-01-01 06:42 · M2.2c1a 确定散料隔离验收

SaveLoader 保存前清空 KSerialization.Manager 的类型和读档映射，裸组件字节只能先试同一读档上下文。Pickupable 清理摘除格子链表、分区与拾取列表，SimTemperatureTransfer 同时释放原生热交换句柄，FetchableMonitor 依可达性发出增减事件。试验在一个 AsteroidWrite 保护期内新建 B，等零步读回，A→B→A 重建同两件物品。

### 2027-01-01 06:43 · M2.2c1a 接入 Stacks

显式 Retry 输入分支 Stacks，AsteroidWrite 在新建 B 及 A→B→A 往返期间持有存档保护。每次卸载核对 ID、热交换句柄、格子和库存清空，重建后核对变换、组件、状态机、字节与物质，独立比对其他根、格值、分区与星图。

### 2027-01-01 06:43 · M2.2c1a Stacks 待实测

T02 探针构建零警告零错误、git diff --check 通过。原生组件双向迁移，持保护、零步，不写档。 ./tests/EndlessGalaxy/run.ps1 -Case Stacks -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 06:43 · M2.2c1a Stacks 进行中

%TEMP%/ovoni-endless-galaxy-0ce3d659-2e11-48c3-95ad-9b6db951e1fd/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 06:45 · M2.2c1a Stacks 通过

%TEMP%/ovoni-endless-galaxy-0ce3d659-2e11-48c3-95ad-9b6db951e1fd/ PASS。T05 两件 384 字节原生组件，17/23 kg、295 K，无菌，局部 (30.5,110.5)/(32.5,110.5)，9→10→9 世界往返均 ID、标签、变换和原生组件字节一致。热交换句柄 1645/1646→16778862/16778861→33556077/33556078，旧句柄清空。两星均不可取，显式增减事件及各 3 订阅唯一。每次 223744 格、5129 个其余根、397 星图格一致。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 06:45 · M2.2c1a Reopen 待实测

回归同一专档 T05、T06 对象拒绝与默认全量比对。 ./tests/EndlessGalaxy/run.ps1 -Case Reopen -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 06:46 · M2.2c1a Reopen 进行中

%TEMP%/ovoni-endless-galaxy-42e7c49d-491a-481c-93f9-1942312506bc/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 06:46 · M2.2c1a Reopen 通过

%TEMP%/ovoni-endless-galaxy-42e7c49d-491a-481c-93f9-1942312506bc/ PASS。T05 Reopen 原拒绝和全对象比对回归。10 世界、4046 建筑、两件散料身份与原档一致，223744 格、5130 个根、397 星图格比对通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 06:47 · M2.2c1a 验证通过

T07 Stacks 原生同会话迁移和 Reopen 回归通过，补充接口和使用方法。

### 2027-01-01 06:48 · M2.2c1a 提交前验证通过

git diff --check、git diff --cached --check、./scripts/build.ps1 -List、./scripts/build.ps1 -Mod endless-galaxy -Detailed、dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release（默认及 -p:T02=true）均通过，零警告零错误，正式包六件。链接 243、锚点 125、包内文档与清单核验通过，根 README 的无尽星海暂缺工坊 ID。

### 2027-01-01 06:48 · M2.2c1b 独立散料恢复与拒绝条件

起点 4bd66b9，T07。使用 Retry 8307AC60…83EDE 的副本，先验证不依赖当前读档映射的散料快照和严格对象预检。逐项核对组件、活动引用、计时、永久编号及所有可序列化字段，未覆盖情形在卸载前拒绝。

### 2027-01-01 06:51 · M2.2c1b 确定显式字段和动态物理校验

Game.SaveSettings / LoadSettings 保存和恢复 NextUniqueID。Util.KInstantiate(..., initialize_id:false) 可在激活前按原 ID 注册，须在激活前核对编号未占用。原生根外另有 GameComps.Fallers / Gravities 的垂直速度和 elapsedTime。Pickupable、Clearable 和 Movable 有工时、已用次数、清扫标志及储物引用。预制体可附带通知管理字段。采用显式字段和实际原生字节交叉验证，探针在本批内清空读档映射再恢复。

### 2027-01-01 06:52 · M2.2c1b 显式散料读写与预检构建通过

新增 ArchivedStack、StackSupport，按永久编号、局部坐标、物质、病菌、优先级及下落进度读写，预检具体组件、引用、状态机、目标编号和材质。./scripts/build.ps1 -Mod endless-galaxy -Detailed 零警告零错误，git diff --check 通过。当前只由独立试验调用。

### 2027-01-01 06:53 · M2.2c1b Materials 待实测

已接通 Materials。T02 构建零警告零错误，git diff --check 通过。静置铁矿 12.5 kg、铜病菌 123、优先级 8 和运动状态，散料数据拒绝与映射清空恢复。 ./tests/EndlessGalaxy/run.ps1 -Case Materials -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 06:54 · M2.2c1b Materials 进行中

%TEMP%/ovoni-endless-galaxy-523cc0f2-5452-46d1-931c-fbaf5dfd9141/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 06:54 · M2.2c1b Materials 待复测

%TEMP%/ovoni-endless-galaxy-523cc0f2-5452-46d1-931c-fbaf5dfd9141/。首次 Materials 三件预检在 Clearable 工时中止。全部 Pickupable 实测 1.5/1.5，Movable 0/0，Clearable 的剩余为正无穷、标称 0，次数均 0。三项身份及旋转、缩放符合，铜和花岗岩具有重力，铁矿仅有 Faller。未开始卸载。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。核对 Clearable 初始化，区分初始值和部分完成的工作，补拒绝场景后重试。

### 2027-01-01 06:55 · M2.2c1b Materials 待实测

修复 Clearable 未调用 Workable.OnPrefabInit 引起的误拒绝，仍拒绝其零剩余和 Pickupable 剩余 0.75 的部分工时。回归未知组件、保留量、额外持久标签和清扫标志，复测独立重建。 ./tests/EndlessGalaxy/run.ps1 -Case Materials -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 06:55 · M2.2c1b Materials 进行中

%TEMP%/ovoni-endless-galaxy-98c88146-acb4-449e-a144-310688c11137/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 06:56 · M2.2c1b Materials 通过

%TEMP%/ovoni-endless-galaxy-98c88146-acb4-449e-a144-310688c11137/ PASS。修复后实测三件 46/59/34 字节，384 字节原生组件完全一致。两轮独立清空类型映射后可重建，保存 ID、落体进度、优先级、铜的病菌值 123 及静置铁矿 12.5 kg、311 K。30 次拒绝符合预期，5129 其他根、223744 格、397 星图格一致。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 06:57 · M2.2c1b Materials 待实测

补齐病菌、优先级、运动标志、落体进度和速度边界。与预制体逐项核对非持久标签差异及启用情况。 ./tests/EndlessGalaxy/run.ps1 -Case Materials -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 06:57 · M2.2c1b Materials 进行中

%TEMP%/ovoni-endless-galaxy-127c1b0b-f621-4dfa-adb0-b725c60a55fe/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 06:58 · M2.2c1b Materials 通过

%TEMP%/ovoni-endless-galaxy-127c1b0b-f621-4dfa-adb0-b725c60a55fe/ PASS。43 次拒绝通过，三种原生预制体额外标签一致，只有 Pickupable、HasChores，没有缺项或禁用组件，重建后相同。新增优先级、病菌、非布尔运动标志、落体进度、速度检查。相较 Stacks 无新增警告。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:00 · M2.2c1b Materials 待实测

补充拒绝未知运行时标签、禁用组件、静音规则和无效 ID。三种材料验证预制体标签和位移精度，按游戏计数器允许有效零号。 ./tests/EndlessGalaxy/run.ps1 -Case Materials -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:00 · M2.2c1b Materials 进行中

%TEMP%/ovoni-endless-galaxy-10953b5a-6e4d-4aad-a25e-dc09494d615c/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:01 · M2.2c1b Materials 通过

%TEMP%/ovoni-endless-galaxy-10953b5a-6e4d-4aad-a25e-dc09494d615c/ PASS。三件散料、主动变更优先级等状态，清空映射后两次恢复，已验证未知运行时标签、禁用组件、通知规则拒绝。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:01 · M2.2c1b Stacks 待实测

复用原先 Stacks 路径，同读档原生 384 字节、全量比对与库存事件。 ./tests/EndlessGalaxy/run.ps1 -Case Stacks -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:01 · M2.2c1b Stacks 进行中

%TEMP%/ovoni-endless-galaxy-1da442d5-ad4c-4ade-be50-b29d4813724c/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:02 · M2.2c1b Stacks 通过

%TEMP%/ovoni-endless-galaxy-1da442d5-ad4c-4ade-be50-b29d4813724c/ PASS。原生双向重建及库存、热交换句柄、原生组件和全图回归通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:03 · M2.2c1b 验证通过

Materials 49 次拒绝、显式字段及两轮清空原生映射后重建通过，Stacks 原生回归通过。查验组件清单、组件字节、身份、落体进度、原始标签、格值、事件、Steam 日志与无新增警告。

### 2027-01-01 07:04 · M2.2c1b 提交前验证通过

git diff --check、git diff --cached --check、./scripts/build.ps1 -List、./scripts/build.ps1 -Mod endless-galaxy -Detailed、dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release（默认及 -p:T02=true）均通过，零警告零错误，正式包六件。链接 247、锚点 126、包内文档与清单核验通过，根 README 的无尽星海暂缺工坊 ID。

### 2027-01-01 07:04 · M2.2c1c 正式散料封存冻结与恢复

起点 b977540，T07。在正式入口支持已验证的散料，预检清单后按永久编号和局部坐标写入快照，冻结期间必须移除原生热交换和运动对象，恢复后核对再允许保存。验证同址解冻、存档冷启和异常隔离。跨址复用及再交换单独验收。

### 2027-01-01 07:05 · M2.2c1c 确定封存事务时机

原生 GravityComponents.FixedUpdate 独立于格子区域，散料必须在冻结时直接卸载，留在世界内仍会下落。先三次零步后复核、采集并试读；卸载或重建后另等五次零步复核；执行中保持暂停与存档保护，写后错误隔离。地表版本 2 引入散料，保留读取版本 1。

### 2027-01-01 07:09 · M2.2c1c 正式接入首次构建待修

已接通版本 2、占用检查和受保护的两阶段切换。构建 CS0029，StackSupport 的 StaticFieldRefAccess<T,F>(string) 直接返回字典引用，和定义的 FieldRef 委托不匹配。

### 2027-01-01 07:10 · M2.2c1c 正式散料封存构建通过

已核实 SimTemperatureTransfer 清空同一张静态表，直接取用原生字典。修复后 ./scripts/build.ps1 -Mod endless-galaxy -Detailed 零警告零错误，git diff --check 通过。

### 2027-01-01 07:12 · M2.2c1c Cargo 待实测

接通 Cargo、Unpack、Quarantine，适配已知散料预检。T02 构建零警告零错误，git diff --check 通过。实测三件散料正式封存、50 正步和保存。 ./tests/EndlessGalaxy/run.ps1 -Case Cargo -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:12 · M2.2c1c Cargo 进行中

%TEMP%/ovoni-endless-galaxy-2cd0f43d-092c-47ef-a6a3-a9ec69453cd4/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:13 · M2.2c1c Cargo 通过

%TEMP%/ovoni-endless-galaxy-2cd0f43d-092c-47ef-a6a3-a9ec69453cd4/ PASS。T07 Cargo 通过，晚到保留量、缺失保存根和未知组件拒绝。正式封存三件，7112977/7112978/7113309，46/59/34 字节，地表版本 2 总 319957 字节。50 正步及实际手动保存前后完整对照一致。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:13 · M2.2c1c Unpack 待实测

FA6EA4DC…E64C0 冷启，核对解冻、再封存和运动恢复。 ./tests/EndlessGalaxy/run.ps1 -Case Unpack -Save "$env:TEMP/ovoni-endless-galaxy-2cd0f43d-092c-47ef-a6a3-a9ec69453cd4/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:14 · M2.2c1c Unpack 进行中

%TEMP%/ovoni-endless-galaxy-401e08ad-5610-4d75-bf3b-c6d0b5456494/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:14 · M2.2c1c Unpack 通过

%TEMP%/ovoni-endless-galaxy-401e08ad-5610-4d75-bf3b-c6d0b5456494/ PASS。Unpack 冷启后核对三件散料的完整持久字段、模拟暂停和恢复后运动。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:14 · M2.2c1c Quarantine 待实测

同档独立冷启，重建后提交前更换快照，检查隔离、暂停和手动自动保存阻止。 ./tests/EndlessGalaxy/run.ps1 -Case Quarantine -Save "$env:TEMP/ovoni-endless-galaxy-2cd0f43d-092c-47ef-a6a3-a9ec69453cd4/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:15 · M2.2c1c Quarantine 进行中

%TEMP%/ovoni-endless-galaxy-b3ba6279-b0d3-4f3e-86c0-9b62ed59583a/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:15 · M2.2c1c Quarantine 通过

%TEMP%/ovoni-endless-galaxy-b3ba6279-b0d3-4f3e-86c0-9b62ed59583a/ PASS。Quarantine 发生预期的 Changed planet snapshot，快照恢复后仍隔离，保持暂停且拒绝存档。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:16 · M2.2c1c Survey 待实测

同帧未登记、未知组件拒绝及登记后散料准入。 ./tests/EndlessGalaxy/run.ps1 -Case Survey -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:16 · M2.2c1c Survey 进行中

%TEMP%/ovoni-endless-galaxy-8a322f6e-2bcf-443a-a99a-e6bb4f240214/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:17 · M2.2c1c Survey 通过

%TEMP%/ovoni-endless-galaxy-8a322f6e-2bcf-443a-a99a-e6bb4f240214/ PASS。原 T06 组件异常、同帧未登记拒绝及完整登记后准入通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:17 · M2.2c1c Tasks 待实测

搬运任务和跨星移动阻塞回归。 ./tests/EndlessGalaxy/run.ps1 -Case Tasks -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:17 · M2.2c1c Tasks 进行中

%TEMP%/ovoni-endless-galaxy-b08b219d-da50-49e4-b982-f64dba43bc2f/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:18 · M2.2c1c 说明与工坊字节核验

更新中英文玩家说明、持久化规则及测试命令。./scripts/update-steam-description.ps1 -Mod endless-galaxy 仅本地预览，dist/steam/endless-galaxy.bbcode 为 2685 字节，工坊尚无 itemId。

### 2027-01-01 07:18 · M2.2c1c Tasks 通过

%TEMP%/ovoni-endless-galaxy-b08b219d-da50-49e4-b982-f64dba43bc2f/ PASS。T06 移动、预订搬运目标、取消后的准入及保存检查。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:18 · M2.2c1c Transport 待实测

传送和载荷引用回归。 ./tests/EndlessGalaxy/run.ps1 -Case Transport -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:18 · M2.2c1c Transport 进行中

%TEMP%/ovoni-endless-galaxy-000d9e45-ae19-4a17-86f4-0e8f64483f2a/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:19 · M2.2c1c Transport 通过

%TEMP%/ovoni-endless-galaxy-000d9e45-ae19-4a17-86f4-0e8f64483f2a/ PASS。T06 传送、载荷及清理后的准入检查。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:19 · M2.2c1c Passengers 待实测

设备与储存乘员回归。 ./tests/EndlessGalaxy/run.ps1 -Case Passengers -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:19 · M2.2c1c Passengers 进行中

%TEMP%/ovoni-endless-galaxy-4406f2c2-93a7-4838-a55b-baca31b3c267/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:20 · M2.2c1c Passengers 通过

%TEMP%/ovoni-endless-galaxy-4406f2c2-93a7-4838-a55b-baca31b3c267/ PASS。T06 储存乘员、目标设备与保留世界编号检查。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:20 · M2.2c1c Catalog 待实测

变更末项散料准入后，原 15 种目录损坏拒绝回归。 ./tests/EndlessGalaxy/run.ps1 -Case Catalog -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:20 · M2.2c1c Catalog 进行中

%TEMP%/ovoni-endless-galaxy-c30b7ae5-8b47-4b25-98dc-0193324b21be/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:21 · M2.2c1c Catalog 通过

%TEMP%/ovoni-endless-galaxy-c30b7ae5-8b47-4b25-98dc-0193324b21be/ PASS。15 类损坏、跨会话绑定及最终成功重建通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:21 · M2.2c1c Reopen 待实测

原无目录存档迁移及散料准入。 ./tests/EndlessGalaxy/run.ps1 -Case Reopen -Save "$env:TEMP/ovoni-endless-galaxy-950f81a9-2531-4106-a40c-7974ff0069b4/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:21 · M2.2c1c Reopen 进行中

%TEMP%/ovoni-endless-galaxy-1e0d675e-7dc9-4af3-b328-ac2dc92f0815/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:22 · M2.2c1c Reopen 通过

%TEMP%/ovoni-endless-galaxy-1e0d675e-7dc9-4af3-b328-ac2dc92f0815/ PASS。无目录旧档迁移，完整身份、格值、散料通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:22 · M2.2c1c 正式散料冷启与原档兼容回归通过

Cargo 独立读入的两个 actual.json 对照均 E974C1AE…BD927。Unpack 两次重建后 10 正步，三件质量 52.5 kg、y 为 92.16、94.16、24.01。Quarantine 发生唯一预期隔离错误。另有 Survey、Tasks、Transport、Passengers、Catalog、Reopen 六批通过。加入带完整校验值的五类坏字段、冻结星意外实物及库存残留复核，最终提交前复查绑定。

### 2027-01-01 07:23 · M2.2c1c Unpack 待实测

正式与 T02 构建零警告零错误。验证存档里 5 类完整摘要的坏字段、冻结地表多余散料、原母星及成功重试。 ./tests/EndlessGalaxy/run.ps1 -Case Unpack -Save "$env:TEMP/ovoni-endless-galaxy-2cd0f43d-092c-47ef-a6a3-a9ec69453cd4/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:23 · M2.2c1c Unpack 进行中

%TEMP%/ovoni-endless-galaxy-074158ff-69ef-4b9a-9d9b-ee336643e4d8/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:24 · M2.2c1c Unpack 通过

%TEMP%/ovoni-endless-galaxy-074158ff-69ef-4b9a-9d9b-ee336643e4d8/ PASS。损坏数量、重复编号、重复格、占用根编号和非数质量，均阻止写入与恢复。意外加入实物触发阻止。移除后照常解冻及恢复运动。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:24 · M2.2c1c Cargo 待实测

最终复测三件冻结、保护、保存和库存移除。 ./tests/EndlessGalaxy/run.ps1 -Case Cargo -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:24 · M2.2c1c Cargo 进行中

%TEMP%/ovoni-endless-galaxy-c45ac488-bec5-4b13-810b-15f8b3f88b74/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:25 · M2.2c1c Cargo 通过

%TEMP%/ovoni-endless-galaxy-c45ac488-bec5-4b13-810b-15f8b3f88b74/ PASS。三件散料按版本 2 保存，首次拒绝、复试和冻结期间 50 正步成功。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:25 · M2.2c1c Quarantine 待实测

最终从新 Cargo 档注入提交前快照替换，防止写坏档和继续运行。 ./tests/EndlessGalaxy/run.ps1 -Case Quarantine -Save "$env:TEMP/ovoni-endless-galaxy-c45ac488-bec5-4b13-810b-15f8b3f88b74/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:25 · M2.2c1c Quarantine 进行中

%TEMP%/ovoni-endless-galaxy-071a12b9-6bbd-45a8-9be5-fc50fb9da70c/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:26 · M2.2c1c Quarantine 通过

%TEMP%/ovoni-endless-galaxy-071a12b9-6bbd-45a8-9be5-fc50fb9da70c/ PASS。唯一预期故障 Changed planet snapshot，验证隔离保持暂停和不可保存。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:26 · M2.2c1c Unpack 待实测

故障后同一完整存档的新副本验证拒绝、再次解冻及运动。 ./tests/EndlessGalaxy/run.ps1 -Case Unpack -Save "$env:TEMP/ovoni-endless-galaxy-c45ac488-bec5-4b13-810b-15f8b3f88b74/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:26 · M2.2c1c Unpack 进行中

%TEMP%/ovoni-endless-galaxy-3638d6a8-8cbc-41dc-b901-76f6270f4481/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:27 · M2.2c1c Unpack 通过

%TEMP%/ovoni-endless-galaxy-3638d6a8-8cbc-41dc-b901-76f6270f4481/ PASS。五项损坏和冻结星入侵检查、健康档再次冻结及恢复成功。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:27 · M2.2c1c Freeze 待实测

从原初输入创建并冻结无物体的标准地表，回归暂停、直接保存和气液热。 ./tests/EndlessGalaxy/run.ps1 -Case Freeze -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:27 · M2.2c1c Freeze 进行中

%TEMP%/ovoni-endless-galaxy-212537bc-e384-4b97-bb3e-a3740041a51e/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:28 · M2.2c1c Freeze 通过

%TEMP%/ovoni-endless-galaxy-212537bc-e384-4b97-bb3e-a3740041a51e/ PASS。版本 1 空星快照、初始锁、从正步暂停、150 步冻结与气液热恢复正确。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:28 · M2.2c1c Menu 待实测

从本轮空星档走玩家星图确认、受阻、菜单关闭及保存流程。 ./tests/EndlessGalaxy/run.ps1 -Case Menu -Save "$env:TEMP/ovoni-endless-galaxy-212537bc-e384-4b97-bb3e-a3740041a51e/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:28 · M2.2c1c Menu 进行中

%TEMP%/ovoni-endless-galaxy-18a286d1-5f4e-4851-9455-f09cd8546a46/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:29 · M2.2c1c Menu 通过

%TEMP%/ovoni-endless-galaxy-18a286d1-5f4e-4851-9455-f09cd8546a46/ PASS。星图确认、取消、分页阻止、损坏、切换与再次保存通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:29 · M2.2c1c Isolate 待实测

重新注入回填后快照故障，验证独立索引和隔离。 ./tests/EndlessGalaxy/run.ps1 -Case Isolate -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:29 · M2.2c1c Isolate 进行中

%TEMP%/ovoni-endless-galaxy-472497f9-a67e-409b-82ae-693d29981456/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:30 · M2.2c1c Isolate 通过

%TEMP%/ovoni-endless-galaxy-472497f9-a67e-409b-82ae-693d29981456/ PASS。写后阶段 Writing (-11,0) id=9 offset=(602,0)，预期缺失快照异常一条。两类 Find 被拒绝，原始索引、全图、物件、追踪、设置和星图均完整。原生保存阻止为零，最后一次暂停保留，阻止双通道保存和重试。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:30 · M2.2c1c Rollback 待实测

隔离之后从同一完整档重新启动，在五处中断并原位恢复。 ./tests/EndlessGalaxy/run.ps1 -Case Rollback -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:30 · M2.2c1c Rollback 进行中

%TEMP%/ovoni-endless-galaxy-92a3ab0e-be4b-4f94-839a-305e30c59346/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:30 · M2.2c1c 说明、工坊与弹窗复查

PowerShell 语法、18 文件 UTF-8 控制字符、链接 251、锚点 128 及 git diff --check 通过。查看 Menu 自动截图确认恢复、封存和英文正文样本均可见，分页和损坏提示显示完整。前 9 批、后 4 批分别核对正式 DLL、产物指纹及标记，第二份 Cargo 档 0BAF30B2…940DB，两次重读对照 AF17B905…869CE 一致。

### 2027-01-01 07:31 · M2.2c1c Rollback 通过

%TEMP%/ovoni-endless-galaxy-92a3ab0e-be4b-4f94-839a-305e30c59346/ PASS。早期取消与改变预检目标拒绝、外部锁、释放初期撤销、超时、模拟视角记录变化和最后一次 Unpause，5 次完整回滚后解冻传播通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:31 · M2.2c1c Reswap 待实测

旧目录 4 交换档的再次交换，回归非末项阻止和另星冻结。 ./tests/EndlessGalaxy/run.ps1 -Case Reswap -Save "$env:TEMP/ovoni-endless-galaxy-efa0f46d-9d8d-4236-ad0f-47c3c33038af/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:31 · M2.2c1c Reswap 进行中

%TEMP%/ovoni-endless-galaxy-c94e2162-181f-4a60-bc79-0f3f6c04df89/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:32 · M2.2c1c Reswap 通过

%TEMP%/ovoni-endless-galaxy-c94e2162-181f-4a60-bc79-0f3f6c04df89/ PASS。旧双星读取后，原顺序和逆序绑定、释放及激活均通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:32 · M2.2c1c Eligibility 待实测

T06 引用 11 项及 T03 从实际建舱至载人返航、储存和残余散料完整回归。 ./tests/EndlessGalaxy/run.ps1 -Case Eligibility -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:32 · M2.2c1c Eligibility 进行中

%TEMP%/ovoni-endless-galaxy-9b6c905b-98a2-47a4-a039-f99458ce9acd/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:33 · M2.2c1c Eligibility 通过

%TEMP%/ovoni-endless-galaxy-9b6c905b-98a2-47a4-a039-f99458ce9acd/ PASS。实际载人建舱、着陆、储存、返航与 11 项综合引用通过，成就拦截及摘要隔离复查。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:34 · M2.2c1c 回归通过，修正汇总复核的来源

6 批回归均 PASS。额外汇总时把 Menu 读取时的 actual.json 与该批写出时的 expected.json 对比，得到不同哈希。核对入口和清单，Menu 在读入后重新封存另存，输入对照来自 Freeze，均为 D23A90C1…E2892，独立输出为 5ED83316…13D45。实机当时已逐项对齐。

### 2027-01-01 07:35 · M2.2c1c 验证通过

T07 三散料正式封存与重读、保护及拒绝通过。本阶段首版 9 批和最终 10 批分别核对正式程序集相同、输出指纹和硬错误。空星 Freeze、Menu、Isolate、Rollback 及旧双星 Reswap，T06 载人 11 项、目录 15 类、T05 旧档回归通过。说明、脚本语法、分发及预览已核对。

### 2027-01-01 07:35 · M2.2c1c 提交前验证通过

git diff --check、git diff --cached --check、./scripts/build.ps1 -List、./scripts/build.ps1 -Mod endless-galaxy -Detailed、dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release（默认及 -p:T02=true）均通过，零警告零错误，正式包六件。链接 251、锚点 128、工坊说明本地预览 2685 字节、包内文档与清单核验通过，根 README 的无尽星海暂缺工坊 ID。

### 2027-01-01 07:36 · M2.2c1d 散料封存跨址交换和独立恢复

起点 ec1c54a，T07。使用 Cargo 档 0BAF30B2…940DB 和 FA6EA4DC…E64C0 的独立副本。释放冻结三件散料星 A，让 B 复用旧位置和编号，在相同局部格放置另一批散料。比较释放态、换址归位与重读逆序交换，逐件校验永久编号、质量、热交换、状态机、旧订阅与计时。

### 2027-01-01 07:37 · M2.2c1d 三个交换用例接通

Freight 从 Cargo 完整档读入并注销 A，B 在原格放置另一份铜和花岗岩，封存后手动保存。Relocate 注入跨星编号重复、核对重建和库存事件、再封存及另存。Reverse 独立读入再交换并验证单星模拟。复用 Exchange、Offload、Cargo 的核验。

### 2027-01-01 07:37 · M2.2c1d Freight 待实测

T02 编译无警告无错误、脚本语法和 git diff --check 通过。A 持有三件散料，释放后 B 在相同旧格放置两件不同物资并封存，另存。 ./tests/EndlessGalaxy/run.ps1 -Case Freight -Save "$env:TEMP/ovoni-endless-galaxy-c45ac488-bec5-4b13-810b-15f8b3f88b74/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:39 · M2.2c1d Freight 进行中

%TEMP%/ovoni-endless-galaxy-015abdde-89b4-4e74-9e32-c15986a997ff/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:39 · M2.2c1d Freight 通过

%TEMP%/ovoni-endless-galaxy-015abdde-89b4-4e74-9e32-c15986a997ff/ PASS。冻结三件散料的 A 释放后，B 占用 9 号和原格，铜 29 kg、花岗岩 13 kg 归入另一份快照并成功保存。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:39 · M2.2c1d Relocate 待实测

独立读取 Freight，测试两份快照重号拒绝、原位 B 和 A 换址，全部恢复后比对两份散料并再次冻结和保存。 ./tests/EndlessGalaxy/run.ps1 -Case Relocate -Save "$env:TEMP/ovoni-endless-galaxy-015abdde-89b4-4e74-9e32-c15986a997ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:39 · M2.2c1d Relocate 进行中

%TEMP%/ovoni-endless-galaxy-16c97f57-e12f-4057-a06b-d45040d60bf3/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:40 · M2.2c1d Relocate 通过

%TEMP%/ovoni-endless-galaxy-16c97f57-e12f-4057-a06b-d45040d60bf3/ PASS。两颗冻结星同一永久编号拒绝，A 在 10 号、B 在 9 号复原，共 94.5 kg，五个不同 ID 和热交换句柄，事件唯一，二次保存成功。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:40 · M2.2c1d Reverse 待实测

从 Relocate 的新副本恢复再按 A、B 原顺序交换，验证 B 推进期间 A 计时保持。 ./tests/EndlessGalaxy/run.ps1 -Case Reverse -Save "$env:TEMP/ovoni-endless-galaxy-16c97f57-e12f-4057-a06b-d45040d60bf3/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:40 · M2.2c1d Reverse 进行中

%TEMP%/ovoni-endless-galaxy-1524166b-f1f1-4df4-b80e-b380c4c2460e/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:41 · M2.2c1d Reverse 通过

%TEMP%/ovoni-endless-galaxy-1524166b-f1f1-4df4-b80e-b380c4c2460e/ PASS。逆序交换时 5 份物资和事件复核通过，B 独立 10 正步后保持 42 kg，A 三件物资及下落进度精确。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:42 · M2.2c1d 补强判据

三批首次跨址、两次存档和两次重读对照、日志及产物校验通过，单份正式 DLL。增加写入 B 后 A 每件字段逐字节比对、五件逐件所属世界和同局部格异物质检查。T02 构建零警告零错误、PowerShell 语法和 git diff --check 通过。

### 2027-01-01 07:42 · M2.2c1d Freight 待实测

T02 编译无警告无错误、脚本语法和 git diff --check 通过。A 持有三件散料，释放后 B 在相同旧格放置两件不同物资并封存，另存。 ./tests/EndlessGalaxy/run.ps1 -Case Freight -Save "$env:TEMP/ovoni-endless-galaxy-2cd0f43d-092c-47ef-a6a3-a9ec69453cd4/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:42 · M2.2c1d Freight 进行中

%TEMP%/ovoni-endless-galaxy-d7ede8db-cfca-4817-8c75-a0cc429acf34/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:43 · M2.2c1d Freight 通过

%TEMP%/ovoni-endless-galaxy-d7ede8db-cfca-4817-8c75-a0cc429acf34/ PASS。冻结三件散料的 A 释放后，B 占用 9 号和原格，铜 29 kg、花岗岩 13 kg 归入另一份快照并成功保存。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:43 · M2.2c1d Relocate 待实测

独立读取 Freight，测试两份快照重号拒绝、原位 B 和 A 换址，全部恢复后比对两份散料并再次冻结和保存。 ./tests/EndlessGalaxy/run.ps1 -Case Relocate -Save "$env:TEMP/ovoni-endless-galaxy-d7ede8db-cfca-4817-8c75-a0cc429acf34/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:43 · M2.2c1d Relocate 进行中

%TEMP%/ovoni-endless-galaxy-3d29a9bc-cd01-4ce6-b1dc-a5798a78e9c3/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:44 · M2.2c1d Relocate 通过

%TEMP%/ovoni-endless-galaxy-3d29a9bc-cd01-4ce6-b1dc-a5798a78e9c3/ PASS。两颗冻结星同一永久编号拒绝，A 在 10 号、B 在 9 号复原，共 94.5 kg，五个不同 ID 和热交换句柄，事件唯一，二次保存成功。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:44 · M2.2c1d Reverse 待实测

从 Relocate 的新副本恢复再按 A、B 原顺序交换，验证 B 推进期间 A 计时保持。 ./tests/EndlessGalaxy/run.ps1 -Case Reverse -Save "$env:TEMP/ovoni-endless-galaxy-3d29a9bc-cd01-4ce6-b1dc-a5798a78e9c3/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:45 · M2.2c1d Reverse 进行中

%TEMP%/ovoni-endless-galaxy-0a387d80-413b-492e-9f16-c0f95b8e7966/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:45 · M2.2c1d Reverse 通过

%TEMP%/ovoni-endless-galaxy-0a387d80-413b-492e-9f16-c0f95b8e7966/ PASS。逆序交换时 5 份物资和事件复核通过，B 独立 10 正步后保持 42 kg，A 三件物资及下落进度精确。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:45 · M2.2c1d Offload 待实测

A 已释放、B 占旧位冻结，验证直接存档。 ./tests/EndlessGalaxy/run.ps1 -Case Offload -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:46 · M2.2c1d Offload 进行中

%TEMP%/ovoni-endless-galaxy-9974afd3-12d8-47d9-a7bf-ac515b84b26f/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:46 · M2.2c1d Offload 通过

%TEMP%/ovoni-endless-galaxy-9974afd3-12d8-47d9-a7bf-ac515b84b26f/ PASS。释放中的 A 与原区域的 B 独立存在，损坏拒绝、库存计数、50 正步及保存前后对照通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:46 · M2.2c1d Reattach 待实测

读回只保留根的 A 和占位 B，原快照异地复原后再保存。 ./tests/EndlessGalaxy/run.ps1 -Case Reattach -Save "$env:TEMP/ovoni-endless-galaxy-9974afd3-12d8-47d9-a7bf-ac515b84b26f/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:46 · M2.2c1d Reattach 进行中

%TEMP%/ovoni-endless-galaxy-bf044157-c9f9-4f65-b225-4225256ff6d5/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:47 · M2.2c1d Reattach 通过

%TEMP%/ovoni-endless-galaxy-bf044157-c9f9-4f65-b225-4225256ff6d5/ PASS。已释放根重新识别、活动列表和原生矩形一致，B 辐射 128 格，A 换址和原有 B 保持冻结、手动档与 A 解冻通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:47 · M2.2c1d Reswap 待实测

从已恢复两星的二次手动档独立读回再交换。 ./tests/EndlessGalaxy/run.ps1 -Case Reswap -Save "$env:TEMP/ovoni-endless-galaxy-bf044157-c9f9-4f65-b225-4225256ff6d5/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:47 · M2.2c1d Reswap 进行中

%TEMP%/ovoni-endless-galaxy-543c4362-2d14-4b80-985b-02f58a8b047c/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:48 · M2.2c1d Reswap 通过

%TEMP%/ovoni-endless-galaxy-543c4362-2d14-4b80-985b-02f58a8b047c/ PASS。11 个编号与原生矩形对齐，跨进程对照、非末项拒绝、两次解绑恢复、库存订阅和物理通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:48 · M2.2c1d Unpack 待实测

读回另一批 Cargo，复核损坏拒绝、存储和两次卸载及下落。 ./tests/EndlessGalaxy/run.ps1 -Case Unpack -Save "$env:TEMP/ovoni-endless-galaxy-c45ac488-bec5-4b13-810b-15f8b3f88b74/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:48 · M2.2c1d Unpack 进行中

%TEMP%/ovoni-endless-galaxy-f506e579-9e3f-48f4-b690-5453144adf82/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:49 · M2.2c1d Unpack 通过

%TEMP%/ovoni-endless-galaxy-f506e579-9e3f-48f4-b690-5453144adf82/ PASS。损坏拒绝、单星两次卸载、下落与静置、病菌、优先级、总量及故障保护回归通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:50 · M2.2c1d 验证通过

10 个独立进程，正式 DLL 指纹相同。两批 Cargo 各跑 Freight、Relocate、Reverse，另跑 Offload、Reattach、Reswap、Unpack。共 5 个不同永久编号和热交换句柄，94.5 kg，A 的下落时间 0.25 秒，B 运行 10 正步仍为 42 kg。跨星重号拒绝，四次交换均核对库存事件。所有产物按清单、读档对照和日志核验通过，未见新增警告。脚本语法和文本检查通过。

### 2027-01-01 07:51 · M2.2c1d 提交前验证通过

git diff --check、git diff --cached --check、./scripts/build.ps1 -List、./scripts/build.ps1 -Mod endless-galaxy -Detailed、dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release（默认及 -p:T02=true）均通过，零警告零错误，正式包六件。链接 254、锚点 130、包内文档与清单核验通过，根 README 的无尽星海暂缺工坊 ID。

### 2027-01-01 07:51 · M2.2c2a 开始

起点 ea1d4d5，提交后工作区干净。M2.2c2a 从 T04 已返航档及 T06 已知失效层复盘开始，盘点真实开采、储存箱、箱内物品与平台引用，在测试副本原生卸载和重建验证建筑及库存。 新建独立 T07 探针，用 T04 的输出新副本，自动操作，禁止写档。判据为查清 62467 与已登记对象的关系，两类物件、材料、容量和过滤设置、物质总质量、原生登记、层、关联及热交换对照，其他星和格值完整。

### 2027-01-01 07:54 · M2.2c2a 接口核对

release 766861。挖掘格 (643,84) 即 62467，Diggable.OnSpawn 写第 7 层 DigPlacer，OnCleanUp 触发 digDestroyedLayer 但该方法没有摘掉原字典引用，需在返航时比对原标志。RocketClusterDestinationSelector.SetDestinationPad(null) 仅通知，保留原目的地缓存。Storage.Serialize 内嵌库存物，Storage.OnQueueDestroyObject 会抛出余物，先按原生 ConsumeIgnoringDisease 注销已完整捕获的库存，再移除建筑。BuildingComplete.OnCleanUp 会解绑建筑清单、温度和占用格。

### 2027-01-01 07:55 · M2.2c2a 接入

Locker 仅接受通过 T04 的手动或自动存档新副本，先复核输入，再原地两轮原生储存往返，对照物质、登记、热交换、格值、关联、原生字节和时钟。通过后复用 T04 过滤放出、选路和登舱。Eligibility 保留原 DigTool 标志核实 DigPlacer。构建 T02 零警告零错误，脚本语法、文本和 git diff --check 通过。

### 2027-01-01 07:55 · M2.2c2a Locker 待实测

T04 自动档 85F98005…1ABE1，独立暂停重读核验格 62467、余料和两轮原地储存箱迁移。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/auto_save/input Cycle 8.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:56 · M2.2c2a Locker 进行中

%TEMP%/ovoni-endless-galaxy-c9e2965e-7870-4c09-9189-85d08d7aa2fe/ 构建通过。首次回报晚于构建窗口，已接回原进程继续核验。

### 2027-01-01 07:57 · M2.2c2a Locker 通过

%TEMP%/ovoni-endless-galaxy-c9e2965e-7870-4c09-9189-85d08d7aa2fe/ PASS。T04 自动档存储箱#7113126、箱内#7113128 同目录原生字节 3720 两轮精确复原。建筑与箱内热交换 2445/1662 → 16779661/16778878 → 33556877/33556094，223744 格、5240 个其余对象、397 星图格完整。实际放出为 520 kg，登舱与航线正常。重读后 62467 的 DigPlacer 不在，真实散料在 Pickupable 工时判据阻塞，余时 1.5。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:58 · M2.2c2a Locker 待实测

T02 零警告零错误、脚本语法和 git diff --check 通过。增加工时和次数、热交换总数、订阅、任务和平台空参数验证。复测同一自动档。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/auto_save/input Cycle 8.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:58 · M2.2c2a Locker 进行中

%TEMP%/ovoni-endless-galaxy-3b8ef5b6-12cf-4a0a-8828-b23f98b45acc/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 07:59 · M2.2c2a Locker 通过

%TEMP%/ovoni-endless-galaxy-3b8ef5b6-12cf-4a0a-8828-b23f98b45acc/ PASS。返航后的满箱在两次重建后保留原生字节、编号、过滤、订阅、温度和原平台，卸载时两个热交换映射各减少一条。原生路线、重新登舱与放出 520 kg 通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 07:59 · M2.2c2a Locker 待实测

使用带目录的手动返航档，复测重读后原地卸载及重新登舱。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-adb05941-af33-4dee-8dc8-28f617d5f501/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 07:59 · M2.2c2a Locker 进行中

%TEMP%/ovoni-endless-galaxy-11de4d50-1c15-4171-90f3-b9f40fe3b115/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:00 · M2.2c2a Locker 通过

%TEMP%/ovoni-endless-galaxy-11de4d50-1c15-4171-90f3-b9f40fe3b115/ PASS。返航后的满箱在两次重建后保留原生字节、编号、过滤、订阅、温度和原平台，卸载时两个热交换映射各减少一条。原生路线、重新登舱与放出 520 kg 通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 08:00 · M2.2c2a Eligibility 待实测

完整重复挖矿、造箱、送货及返航，用 DigTool 的原引用验证 DigPlacer 失效层，记录余料的工时和使用次数，回归 11 点。 ./tests/EndlessGalaxy/run.ps1 -Case Eligibility -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:00 · M2.2c2a Eligibility 进行中

%TEMP%/ovoni-endless-galaxy-430111ea-2797-4b25-97d5-89c452ef723b/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:02 · M2.2c2a Eligibility 通过

%TEMP%/ovoni-endless-galaxy-430111ea-2797-4b25-97d5-89c452ef723b/ PASS。完整开采到返航及 11 项引用通过，层 7 键仍在、与原标志引用相同，Unity 对象已失效。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 08:03 · M2.2c2a 实测判据

参考 Eligibility 430111ea…723b，62467 的失效引用与实际 DigTool 标志完全同一对象，层 7 键仍在，Unity 判等为空。自动档和手动档重读后均消失。三次实测余料工时 1.5/1.5、无占用、已使用 3 次，Workable.numberOfUses 是独立保存的使用履历。新增历史次数、工时复位和库存有效断言。手动档 3716 字节、自动档 3720 字节均两次重建一致，原生空平台参数后仍保留原指向。T02 构建、语法和 git diff --check 通过。

### 2027-01-01 08:03 · M2.2c2a Locker 待实测

回归无目录的 M1 手动档 98489167…2EF97，新增断言实际拾取履历、工时复位、无保留和库存参与保存。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-617df051-ff37-4297-92e7-9410933d8561/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:03 · M2.2c2a Locker 进行中

%TEMP%/ovoni-endless-galaxy-9704ed40-6fc2-447b-9afb-ce29e31b5f74/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:05 · M2.2c2a Locker 通过

%TEMP%/ovoni-endless-galaxy-9704ed40-6fc2-447b-9afb-ce29e31b5f74/ PASS。返航后的满箱在两次重建后保留原生字节、编号、过滤、订阅、温度和原平台，卸载时两个热交换映射各减少一条。原生路线、重新登舱与放出 520 kg 通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 08:05 · M2.2c2a Locker 待实测

T02 零警告零错误、脚本语法和 git diff --check 通过。增加工时和次数、热交换总数、订阅、任务和平台空参数验证。复测同一自动档。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/auto_save/input Cycle 8.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:05 · M2.2c2a Locker 进行中

%TEMP%/ovoni-endless-galaxy-613318ce-d73c-432b-ae1d-1278a0db0e47/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:06 · M2.2c2a Locker 通过

%TEMP%/ovoni-endless-galaxy-613318ce-d73c-432b-ae1d-1278a0db0e47/ PASS。返航后的满箱在两次重建后保留原生字节、编号、过滤、订阅、温度和原平台，卸载时两个热交换映射各减少一条。原生路线、重新登舱与放出 520 kg 通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 08:06 · M2.2c2a Locker 待实测

使用带目录的手动返航档，复测重读后原地卸载及重新登舱。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-adb05941-af33-4dee-8dc8-28f617d5f501/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:06 · M2.2c2a Locker 进行中

%TEMP%/ovoni-endless-galaxy-fc5a3e7a-b3e3-4dc0-a1fb-2f44ccaaa3a8/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:08 · M2.2c2a Locker 通过

%TEMP%/ovoni-endless-galaxy-fc5a3e7a-b3e3-4dc0-a1fb-2f44ccaaa3a8/ PASS。返航后的满箱在两次重建后保留原生字节、编号、过滤、订阅、温度和原平台，卸载时两个热交换映射各减少一条。原生路线、重新登舱与放出 520 kg 通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 08:08 · M2.2c2a Eligibility 待实测

完整重复挖矿、造箱、送货及返航，用 DigTool 的原引用验证 DigPlacer 失效层，记录余料的工时和使用次数，回归 11 点。 ./tests/EndlessGalaxy/run.ps1 -Case Eligibility -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:08 · M2.2c2a Eligibility 进行中

%TEMP%/ovoni-endless-galaxy-a0d974f6-6c56-4c6a-a8ae-c6a284f8b0f5/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:09 · M2.2c2a Eligibility 通过

%TEMP%/ovoni-endless-galaxy-a0d974f6-6c56-4c6a-a8ae-c6a284f8b0f5/ PASS。完整开采到返航及 11 项引用通过，层 7 键仍在、与原标志引用相同，Unity 对象已失效。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 08:09 · M2.2c2a Reload 待实测

从同一份 Auto 直接重读，不做储存操作，按 T04 验证。 ./tests/EndlessGalaxy/run.ps1 -Case Reload -Save "$env:TEMP/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/auto_save/input Cycle 8.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:10 · M2.2c2a Reload 进行中

%TEMP%/ovoni-endless-galaxy-789ccb54-dd1a-4e0a-8eaa-5a22e591cb8c/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:10 · M2.2c2a Reload 通过

%TEMP%/ovoni-endless-galaxy-789ccb54-dd1a-4e0a-8eaa-5a22e591cb8c/ PASS。T04 直接读回自动档，满箱、放出、航线和登舱正确。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 08:10 · M2.2c2a Reload 待实测

从 T04 的手动档新副本复核原 Reload 路径和太空零质量归一。 ./tests/EndlessGalaxy/run.ps1 -Case Reload -Save "$env:TEMP/ovoni-endless-galaxy-adb05941-af33-4dee-8dc8-28f617d5f501/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:11 · M2.2c2a Reload 进行中

%TEMP%/ovoni-endless-galaxy-31bb3b8e-00cd-46a0-a21e-158cbabcec26/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:11 · M2.2c2a Reload 通过

%TEMP%/ovoni-endless-galaxy-31bb3b8e-00cd-46a0-a21e-158cbabcec26/ PASS。T04 直接读回手动档，已知太空零质量温差、放出、航线和登舱通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 08:12 · M2.2c2a 验证通过

共 10 个独立进程，6 批 Locker 读三个来源，在同次读档上下文共重建 12 次，2 批原生返航 Eligibility 与 2 批原 Reload 回归通过。三套档箱内外温度、编号、原生字节、全部格子和登记核验通过；手动档已知太空 (33,101) 零质量 CO₂ 温度归一，全部工况与旧 T04 对照一致。两批返航确认原挖掘标志及三次拾取。日志同原路径，无新增警告，均仅一份输入副本。

### 2027-01-01 08:13 · M2.2c2a 提交前验证通过

git diff --check、git diff --cached --check、./scripts/build.ps1 -List、./scripts/build.ps1 -Mod endless-galaxy -Detailed、dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release（默认及 -p:T02=true）均通过，零警告零错误，正式包六件。链接 261、锚点 134、包内文档与清单核验通过，根 README 的无尽星海暂缺工坊 ID。

### 2027-01-01 08:13 · M2.2c2b 开始

起点 4cc4e3f，提交后工作区干净。M2.2c2b 适配真实开采后多次拾取的普通散料，保留历史使用次数，兼容 1、2 版快照，实测原生字节、冷启动、跨址与损坏拒绝。 T07 以 Locker 所用两个 T04 档检验真实搬运史，显式历史计数、截断和异常值、2 版冰冻星输入和新保存重读，原有任务、保留量和进行中的部分工时继续拒绝。

### 2027-01-01 08:15 · M2.2c2b 显式计数

Workable 在工作开始累加 numberOfUses，停止时复位剩余工时，两者分开检查。仅 Pickupable 支持保存使用次数，保留其余任务、未复位工时和保留量阻止。地表版本 3 扩展原运动标记的第二位，存在历史才追加 4 字节。空星与无使用史的散料仍写原版本。读取按版本限定可用位，拒绝零、负数及继续加一将溢出的异常历史值。正式构建零警告零错误。

### 2027-01-01 08:15 · M2.2c2b Locker 待实测

T02 零警告零错误、PowerShell 语法和 git diff --check 通过。两次箱体往返后单独移除真实 370 kg 散料，清空类型目录，恢复显式字段，对照原生字节、使用次数和后续操作。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/auto_save/input Cycle 8.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:15 · M2.2c2b Locker 进行中

%TEMP%/ovoni-endless-galaxy-bf37ac50-d32f-49e1-ab4c-83e56a3fbf3f/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:17 · M2.2c2b Locker 通过

%TEMP%/ovoni-endless-galaxy-bf37ac50-d32f-49e1-ab4c-83e56a3fbf3f/ PASS。T04 自动档中的 370 kg Granite#7113117，局部 (41.75,84.26)，299.99063 K，工作 1.5/1.5，完成拾取次数 3。清空类型目录后由显式字段重建，384 原生字节、编号、计数完整，注销旧热交换 1661 并登记 16778877，放出后 520 kg 与登舱正确。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 08:18 · M2.2c2b History 待实测

T02 构建、语法和 git diff --check 通过。Retry 新副本在铜及铁矿写入测试用使用次数 7、3，验证无历史、运动和静置三态同时封存。 ./tests/EndlessGalaxy/run.ps1 -Case History -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:18 · M2.2c2b History 进行中

%TEMP%/ovoni-endless-galaxy-20a06488-c700-442c-9aa7-1c08fb9c8220/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:19 · M2.2c2b History 通过

%TEMP%/ovoni-endless-galaxy-20a06488-c700-442c-9aa7-1c08fb9c8220/ PASS。无效负数、溢出上限、其他动作履历、未完成拾取均拒绝，0/7/3 在版本 3 中封存，暂停 50 正步及保存成功。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 08:19 · M2.2c2b Unpack 待实测

重读 History，带完整摘要注入旧版标记、零计数、负数及溢出，复核再冻结、恢复下落和计数。 ./tests/EndlessGalaxy/run.ps1 -Case Unpack -Save "$env:TEMP/ovoni-endless-galaxy-20a06488-c700-442c-9aa7-1c08fb9c8220/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:19 · M2.2c2b Unpack 进行中

%TEMP%/ovoni-endless-galaxy-730add9f-e715-46ed-9e48-7f26d5dd80c0/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:20 · M2.2c2b Unpack 通过

%TEMP%/ovoni-endless-galaxy-730add9f-e715-46ed-9e48-7f26d5dd80c0/ PASS。含历史的快照重读和两次复原，9 种损坏与意外实物阻止。三堆 52.5 kg，10 正步后实测次数 0/7/3。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 08:20 · M2.2c2b Freight 待实测

T02 编译无警告无错误、脚本语法和 git diff --check 通过。A 持有三件散料，释放后 B 在相同旧格放置两件不同物资并封存，另存。 ./tests/EndlessGalaxy/run.ps1 -Case Freight -Save "$env:TEMP/ovoni-endless-galaxy-20a06488-c700-442c-9aa7-1c08fb9c8220/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:21 · M2.2c2b Freight 进行中

%TEMP%/ovoni-endless-galaxy-d25e9b78-1135-4dc9-8b76-dede8f42671a/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:22 · M2.2c2b Freight 通过

%TEMP%/ovoni-endless-galaxy-d25e9b78-1135-4dc9-8b76-dede8f42671a/ PASS。冻结三件散料的 A 释放后，B 占用 9 号和原格，铜 29 kg、花岗岩 13 kg 归入另一份快照并成功保存。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 08:22 · M2.2c2b Relocate 待实测

独立读取 Freight，测试两份快照重号拒绝、原位 B 和 A 换址，全部恢复后比对两份散料并再次冻结和保存。 ./tests/EndlessGalaxy/run.ps1 -Case Relocate -Save "$env:TEMP/ovoni-endless-galaxy-d25e9b78-1135-4dc9-8b76-dede8f42671a/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:22 · M2.2c2b Relocate 进行中

%TEMP%/ovoni-endless-galaxy-28fc21a3-6b8e-4efe-a24f-ba047f140551/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:23 · M2.2c2b Relocate 通过

%TEMP%/ovoni-endless-galaxy-28fc21a3-6b8e-4efe-a24f-ba047f140551/ PASS。两颗冻结星同一永久编号拒绝，A 在 10 号、B 在 9 号复原，共 94.5 kg，五个不同 ID 和热交换句柄，事件唯一，二次保存成功。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 08:23 · M2.2c2b Reverse 待实测

从 Relocate 的新副本恢复再按 A、B 原顺序交换，验证 B 推进期间 A 计时保持。 ./tests/EndlessGalaxy/run.ps1 -Case Reverse -Save "$env:TEMP/ovoni-endless-galaxy-28fc21a3-6b8e-4efe-a24f-ba047f140551/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:23 · M2.2c2b Reverse 进行中

%TEMP%/ovoni-endless-galaxy-ff31182e-ccd6-4067-86b0-34a7067c9261/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:24 · M2.2c2b Reverse 通过

%TEMP%/ovoni-endless-galaxy-ff31182e-ccd6-4067-86b0-34a7067c9261/ PASS。逆序交换时 5 份物资和事件复核通过，B 独立 10 正步后保持 42 kg，A 三件物资及下落进度精确。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 08:24 · M2.2c2b 补测首次封存场景

带历史档 319965 字节，46/63/38 字节物品。三种状态、损坏、跨址与再交换通过。玩家说明已同步，./scripts/update-steam-description.ps1 -Mod endless-galaxy 预览 2837 字节。观察到 370 kg 余料重读时为 50 字节，即原生加载初期地表实物仍有重力记录。补上真实开采返航后、存档前已静止的同一位置作为单独场景，验证首次卸载后支持状态匹配。T02、脚本语法和 git diff --check 通过。

### 2027-01-01 08:24 · M2.2c2b Eligibility 待实测

开采和两类搬运全部完成、返航后在本局暂停，首次重建已落地散料。 ./tests/EndlessGalaxy/run.ps1 -Case Eligibility -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:25 · M2.2c2b Eligibility 进行中

%TEMP%/ovoni-endless-galaxy-21cf0f21-7fea-4615-b85d-b5cfae75e662/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:26 · M2.2c2b Eligibility 待复测

%TEMP%/ovoni-endless-galaxy-21cf0f21-7fea-4615-b85d-b5cfae75e662/。真实挖掘、搬运、返航后本局首次卸载 370 kg Granite#7113119，原生已落地 (643.68,84.26)，显式 38 字节。重建时仍有重力，groundOffset=0.2，ArchivedStack.RestoreMotion 抛 Changed stack support。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。按原生 Faller 的落地回调，在确有脚下支撑和原静止记录时恢复监听，复验原位置和撤除支撑后的运动。

### 2027-01-01 08:29 · M2.2c2b 修复落地监听

复现返航时真实 370 kg 已落地余料，按 FallerComponents 原生接触阈值检查支撑，再由原生回调摘重力和接回支撑监听。检查原生 384 字节、全图、编号和使用 3 次，再撤去支撑并推进 2 秒。 读取改用 Gravities.Has 识别待清理记录，落地物复原前检查下格同世界且实心。正式、T02 构建零警告零错误，脚本语法和 git diff --check 通过。

### 2027-01-01 08:29 · M2.2c2b Eligibility 待实测

复现返航时真实 370 kg 已落地余料，按 FallerComponents 原生接触阈值检查支撑，再由原生回调摘重力和接回支撑监听。检查原生 384 字节、全图、编号和使用 3 次，再撤去支撑并推进 2 秒。 ./tests/EndlessGalaxy/run.ps1 -Case Eligibility -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:29 · M2.2c2b Eligibility 进行中

%TEMP%/ovoni-endless-galaxy-da6d16c3-0943-4975-a3ef-06c464b0a53d/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:31 · M2.2c2b Eligibility 待复测

%TEMP%/ovoni-endless-galaxy-da6d16c3-0943-4975-a3ef-06c464b0a53d/。首次修正仍在 CheckSupport 失败。Grid.PosToCell 在 y 上加 0.05，84.26−0.2−0.07+0.05 仍落到第 84 行。开采产量 920 kg 和剩余 370 kg 对应原生碰撞半径 0.25、0.2。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。补采挖掘、搬运、静止与重建后碰撞半径、位置、落地监听、尺寸动画和物质档位，按实测保存必要状态。

### 2027-01-01 08:32 · M2.2c2b Eligibility 待实测

T02 构建、语法、git diff --check 通过。复核实际开采、建箱、搬运、重建各时点半径、事件和动画，与 groundOffset 及 Grid.PosToCell 的 y 修正量比对。 ./tests/EndlessGalaxy/run.ps1 -Case Eligibility -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:32 · M2.2c2b Eligibility 进行中

%TEMP%/ovoni-endless-galaxy-3ceabfe7-56c6-439f-be7d-2e64a6f50112/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:33 · M2.2c2b Eligibility 待复测

%TEMP%/ovoni-endless-galaxy-3ceabfe7-56c6-439f-be7d-2e64a6f50112/。新采样在复制人与火箭还位于 9 号星时，直接对所有 Pickupables 取 Single 失败，开采产量已为 920 kg。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。按已有 GraniteMass 的花岗岩及无仓储条件选择样本后复试。

### 2027-01-01 08:34 · M2.2c2b Eligibility 待实测

T02 零警告零错误及 git diff --check 通过。按物质及散料筛选重测尺寸与监听。 ./tests/EndlessGalaxy/run.ps1 -Case Eligibility -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:34 · M2.2c2b Eligibility 进行中

%TEMP%/ovoni-endless-galaxy-2626b6d1-fc3e-45b9-ac18-099e7ff082de/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:35 · M2.2c2b Eligibility 待复测

%TEMP%/ovoni-endless-galaxy-2626b6d1-fc3e-45b9-ac18-099e7ff082de/。返航实测同一堆 920→520→370 kg 在高度 84.26 保持半径与落地偏移 0.25、idle3、监听已登记。新建 370 kg 走当前质量档位，半径和偏移降为 0.2、idle2，开始重力且无脚下监听。故第一次按质量和最终碰撞体检查无法通过。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。按实测把非默认矿堆尺寸存入版本 3，恢复原半径、动画和下落组件偏移后复原监听，复验原位置与移除支撑。

### 2027-01-01 08:36 · M2.2c2b 按实测保存尺寸

加入 OreSize。读取并核对 OreSizeVisualizers 的 Ores 档位、动画、碰撞半径、下落偏移。标记第 3～4 位保存不同于当前质量的原档位，恢复半径、动画和落地偏移，静止时回调接回监听，下落时校正运动外沿。复原前按目标位置和留存尺寸验支撑。正式及 T02 构建零警告零错误，脚本语法和 git diff --check 通过。

### 2027-01-01 08:36 · M2.2c2b Eligibility 待实测

复现返航时真实 370 kg 已落地余料，按 FallerComponents 原生接触阈值检查支撑，再由原生回调摘重力和接回支撑监听。检查原生 384 字节、全图、编号和使用 3 次，再撤去支撑并推进 2 秒。 ./tests/EndlessGalaxy/run.ps1 -Case Eligibility -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:37 · M2.2c2b Eligibility 进行中

%TEMP%/ovoni-endless-galaxy-2f0c1ae5-2d41-4397-86e4-10e0eff4e9aa/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:38 · M2.2c2b Eligibility 通过

%TEMP%/ovoni-endless-galaxy-2f0c1ae5-2d41-4397-86e4-10e0eff4e9aa/ PASS。真实返航余料 370 kg、0.25/idle3、使用次数 3，原生生成 0.2/idle2 后恢复原半径、动画和监听，静止且原生组件 384 字节相同。撤去 62467 下方支撑后重新下落，2 秒后停在 61731，y=83.26。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 08:40 · M2.2c2b 覆盖尺寸和贴地边界

Grid.PosToCell 的纵向 0.05 偏移同样用于快照内局部格查重，读取时核验占用格、支撑材质和尺寸。保留落地尺寸，若贴地运动物在重建时静止，则按原生 FallerComponents.AddGravity 接回运动。新增 History 缩小重量保留尺寸、贴地运动、局部别名和支撑损坏。正式和 T02 构建零警告零错误，脚本语法和 git diff --check 通过。

### 2027-01-01 08:40 · M2.2c2b History 待实测

重跑混合三堆。铁矿从 920 改到 12.5 kg 且保留首次挖出时的偏移和半径，核对 v3 冷启前状态。 ./tests/EndlessGalaxy/run.ps1 -Case History -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:40 · M2.2c2b History 进行中

%TEMP%/ovoni-endless-galaxy-01370c2c-043a-4b7a-a37c-efd8274d1aad/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:43 · M2.2c2b History 通过

%TEMP%/ovoni-endless-galaxy-01370c2c-043a-4b7a-a37c-efd8274d1aad/ PASS。落地铁矿半径 0.25、监听、拾取次数 3。三堆 0/7/3 按版本 3 写入。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 08:44 · M2.2c2b Unpack 待实测

读回 v3 非默认尺寸。增加原生同格别名、越过上沿、无效尺寸和支撑缺失。 ./tests/EndlessGalaxy/run.ps1 -Case Unpack -Save "$env:TEMP/ovoni-endless-galaxy-01370c2c-043a-4b7a-a37c-efd8274d1aad/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:44 · M2.2c2b Unpack 进行中

%TEMP%/ovoni-endless-galaxy-726aed16-d660-45e0-8a8a-9a672da29d9e/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:44 · M2.2c2b Unpack 通过

%TEMP%/ovoni-endless-galaxy-726aed16-d660-45e0-8a8a-9a672da29d9e/ PASS。13 处带摘要损坏和额外实物阻止，恢复后计数 0/7/3，半径与物质状态完整。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 08:45 · M2.2c2b Materials 待实测

在清空原生映射基础上验证贴地仍运动时恢复速度和下落进度。 ./tests/EndlessGalaxy/run.ps1 -Case Materials -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:45 · M2.2c2b Materials 进行中

%TEMP%/ovoni-endless-galaxy-e600a41b-a2f3-4863-a19d-d5813e75d5f3/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:46 · M2.2c2b Materials 通过

%TEMP%/ovoni-endless-galaxy-e600a41b-a2f3-4863-a19d-d5813e75d5f3/ PASS。原三件显式跨址、标签和未知组件拒绝、新增贴地运动恢复通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 08:46 · M2.2c2b Eligibility 待实测

复现返航时真实 370 kg 已落地余料，按 FallerComponents 原生接触阈值检查支撑，再由原生回调摘重力和接回支撑监听。检查原生 384 字节、全图、编号和使用 3 次，再撤去支撑并推进 2 秒。 ./tests/EndlessGalaxy/run.ps1 -Case Eligibility -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:46 · M2.2c2b Eligibility 进行中

%TEMP%/ovoni-endless-galaxy-cde82678-ee47-4e75-be62-002b9bd2204b/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:48 · M2.2c2b Eligibility 通过

%TEMP%/ovoni-endless-galaxy-cde82678-ee47-4e75-be62-002b9bd2204b/ PASS。真实返航余料 370 kg、0.25/idle3、使用次数 3，原生生成 0.2/idle2 后恢复原半径、动画和监听，静止且原生组件 384 字节相同。撤去 62467 下方支撑后重新下落，2 秒后停在 61731，y=83.26。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 08:48 · M2.2c2b Freight 待实测

T02 编译无警告无错误、脚本语法和 git diff --check 通过。A 持有三件散料，释放后 B 在相同旧格放置两件不同物资并封存，另存。 ./tests/EndlessGalaxy/run.ps1 -Case Freight -Save "$env:TEMP/ovoni-endless-galaxy-01370c2c-043a-4b7a-a37c-efd8274d1aad/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:48 · M2.2c2b Freight 进行中

%TEMP%/ovoni-endless-galaxy-2aa857ef-7941-422e-81cd-e40cd67293cf/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:49 · M2.2c2b Freight 通过

%TEMP%/ovoni-endless-galaxy-2aa857ef-7941-422e-81cd-e40cd67293cf/ PASS。冻结三件散料的 A 释放后，B 占用 9 号和原格，铜 29 kg、花岗岩 13 kg 归入另一份快照并成功保存。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 08:49 · M2.2c2b Relocate 待实测

独立读取 Freight，测试两份快照重号拒绝、原位 B 和 A 换址，全部恢复后比对两份散料并再次冻结和保存。 ./tests/EndlessGalaxy/run.ps1 -Case Relocate -Save "$env:TEMP/ovoni-endless-galaxy-2aa857ef-7941-422e-81cd-e40cd67293cf/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:49 · M2.2c2b Relocate 进行中

%TEMP%/ovoni-endless-galaxy-76c8b044-6788-4813-b3f4-737a5a642b18/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:50 · M2.2c2b Relocate 通过

%TEMP%/ovoni-endless-galaxy-76c8b044-6788-4813-b3f4-737a5a642b18/ PASS。两颗冻结星同一永久编号拒绝，A 在 10 号、B 在 9 号复原，共 94.5 kg，五个不同 ID 和热交换句柄，事件唯一，二次保存成功。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 08:50 · M2.2c2b Reverse 待实测

从 Relocate 的新副本恢复再按 A、B 原顺序交换，验证 B 推进期间 A 计时保持。 ./tests/EndlessGalaxy/run.ps1 -Case Reverse -Save "$env:TEMP/ovoni-endless-galaxy-76c8b044-6788-4813-b3f4-737a5a642b18/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:50 · M2.2c2b Reverse 进行中

%TEMP%/ovoni-endless-galaxy-00e8130d-24a8-436a-b112-95c72fe4fc41/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:51 · M2.2c2b Reverse 通过

%TEMP%/ovoni-endless-galaxy-00e8130d-24a8-436a-b112-95c72fe4fc41/ PASS。逆序交换时 5 份物资和事件复核通过，B 独立 10 正步后保持 42 kg，A 三件物资及下落进度精确。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 08:51 · M2.2c2b Locker 待实测

T04 手动返航档，复测另一个真实散料的三次拾取、原生字节和箱内物。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-adb05941-af33-4dee-8dc8-28f617d5f501/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:51 · M2.2c2b Locker 进行中

%TEMP%/ovoni-endless-galaxy-14814f98-7eda-4eb5-90f3-d0f00d976975/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:52 · M2.2c2b Locker 通过

%TEMP%/ovoni-endless-galaxy-14814f98-7eda-4eb5-90f3-d0f00d976975/ PASS。真实手动档里搬运后剩余 370 kg 的花岗岩以显式字段重建，384 原生字节、编号、计数相同，库存、航线和登舱正确。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 08:52 · M2.2c2b Quarantine 待实测

v3 带历史次数实物重建后、提交前更换快照。 ./tests/EndlessGalaxy/run.ps1 -Case Quarantine -Save "$env:TEMP/ovoni-endless-galaxy-01370c2c-043a-4b7a-a37c-efd8274d1aad/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:52 · M2.2c2b Quarantine 进行中

%TEMP%/ovoni-endless-galaxy-c3e70ba6-cbe1-402c-8581-bd3d4f2f1fa7/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:53 · M2.2c2b Quarantine 通过

%TEMP%/ovoni-endless-galaxy-c3e70ba6-cbe1-402c-8581-bd3d4f2f1fa7/ PASS。预期的 Changed planet snapshot，隔离后保持暂停且拒绝存档。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 08:53 · M2.2c2b Unpack 待实测

隔离后以同一完整档新副本恢复。 ./tests/EndlessGalaxy/run.ps1 -Case Unpack -Save "$env:TEMP/ovoni-endless-galaxy-01370c2c-043a-4b7a-a37c-efd8274d1aad/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:53 · M2.2c2b Unpack 进行中

%TEMP%/ovoni-endless-galaxy-d189af24-5f4d-4119-b6e9-f350a808ff5c/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:54 · M2.2c2b Unpack 通过

%TEMP%/ovoni-endless-galaxy-d189af24-5f4d-4119-b6e9-f350a808ff5c/ PASS。十三项注入拒绝、重读两次解冻、恢复计数 0/7/3 和运动均通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 08:54 · M2.2c2b Unpack 待实测

重读旧版 2 的 Cargo，确认无历史并阻止透传新标记。 ./tests/EndlessGalaxy/run.ps1 -Case Unpack -Save "$env:TEMP/ovoni-endless-galaxy-c45ac488-bec5-4b13-810b-15f8b3f88b74/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:54 · M2.2c2b Unpack 进行中

%TEMP%/ovoni-endless-galaxy-6f9e5027-9042-4d01-bfef-ea87a0b2d60d/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:55 · M2.2c2b Unpack 通过

%TEMP%/ovoni-endless-galaxy-6f9e5027-9042-4d01-bfef-ea87a0b2d60d/ PASS。旧散料计数 0/0/0，八种损坏与意外实物阻止，恢复后运动与总量正确。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 08:55 · M2.2c2b Cargo 待实测

新版本在无使用记录时的版本 2 写入对照。 ./tests/EndlessGalaxy/run.ps1 -Case Cargo -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:56 · M2.2c2b Cargo 进行中

%TEMP%/ovoni-endless-galaxy-e6621eb8-e5ab-4ee1-a652-f808e5345df0/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:57 · M2.2c2b Cargo 通过

%TEMP%/ovoni-endless-galaxy-e6621eb8-e5ab-4ee1-a652-f808e5345df0/ PASS。新版本保留 2 版格式，0/0/0 封存及保存通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 08:57 · M2.2c2b Thaw 待实测

从旧 Menu 读回空星冻结档，核对原地解冻、损坏、静音与物理。 ./tests/EndlessGalaxy/run.ps1 -Case Thaw -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:57 · M2.2c2b Thaw 进行中

%TEMP%/ovoni-endless-galaxy-f9de02de-31f6-43a2-b16a-574bb7e06675/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:58 · M2.2c2b Thaw 通过

%TEMP%/ovoni-endless-galaxy-f9de02de-31f6-43a2-b16a-574bb7e06675/ PASS。1 版空星解冻与模拟回归通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 08:58 · M2.2c2b Tasks 待实测

搬运任务和跨星移动阻塞回归。 ./tests/EndlessGalaxy/run.ps1 -Case Tasks -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 08:58 · M2.2c2b Tasks 进行中

%TEMP%/ovoni-endless-galaxy-e83dd7f4-0c3f-4b32-bf83-bb7b7c883605/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 08:59 · M2.2c2b Tasks 通过

%TEMP%/ovoni-endless-galaxy-e83dd7f4-0c3f-4b32-bf83-bb7b7c883605/ PASS。T06 移动、预订搬运目标、取消后的准入及保存检查。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 08:59 · M2.2c2b 十四批汇总

正式 DLL BBB5B30A…5057B。History、Unpack、Materials、Eligibility、Freight、Relocate、Reverse、Locker、Quarantine、Unpack 两次、Cargo、Thaw、Tasks 全部通过。核验各批保存指纹、实际与预期 JSON、关键拒绝次数、Player.log 和退出，只有手动返航档原有太空零质量归一。

### 2027-01-01 09:00 · M2.2c2b Materials 待实测

增加非原生半径、错位下落偏移、错用其他物种尺寸三类拒绝，另查物理边界和贴地监听。 ./tests/EndlessGalaxy/run.ps1 -Case Materials -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 09:00 · M2.2c2b Materials 进行中

%TEMP%/ovoni-endless-galaxy-1acb71a6-ca62-4575-abe5-e107dca07601/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 09:01 · M2.2c2b Materials 通过

%TEMP%/ovoni-endless-galaxy-1acb71a6-ca62-4575-abe5-e107dca07601/ PASS。三种异常全部拒绝，复原后两轮换址和贴地运动、原生碰撞边界和监听一致。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 09:01 · M2.2c2b Locker 待实测

取上轮真实自动档重读后，在原生目录清除后复核三次拾取、尺寸、此时的下落状态和箱内物。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/auto_save/input Cycle 8.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 09:01 · M2.2c2b Locker 进行中

%TEMP%/ovoni-endless-galaxy-81486d20-06f4-4c05-8ea5-bf27bebde5d4/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 09:02 · M2.2c2b Locker 通过

%TEMP%/ovoni-endless-galaxy-81486d20-06f4-4c05-8ea5-bf27bebde5d4/ PASS。原生自动存档重读后，370 kg 花岗岩的 3 次拾取和 50 字节状态通过，满箱往返、放料、登舱正确。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 09:02 · M2.2c2b Unpack 待实测

独立读取本轮 Cargo 生成的二版档，解冻和复冻，再恢复物理。 ./tests/EndlessGalaxy/run.ps1 -Case Unpack -Save "$env:TEMP/ovoni-endless-galaxy-e6621eb8-e5ab-4ee1-a652-f808e5345df0/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 09:03 · M2.2c2b Unpack 进行中

%TEMP%/ovoni-endless-galaxy-e307f50a-00cc-40da-80d8-12fc81eb36db/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 09:04 · M2.2c2b Unpack 通过

%TEMP%/ovoni-endless-galaxy-e307f50a-00cc-40da-80d8-12fc81eb36db/ PASS。新写二版档通过旧标记、摘要正确的八处损坏、外来物阻止及二次解冻，拾取次数 0/0/0，质量 52.5 kg。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 09:04 · M2.2c2b Unpack 待实测

新增物理断言后复读非默认尺寸的三版档。 ./tests/EndlessGalaxy/run.ps1 -Case Unpack -Save "$env:TEMP/ovoni-endless-galaxy-01370c2c-043a-4b7a-a37c-efd8274d1aad/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 09:04 · M2.2c2b Unpack 进行中

%TEMP%/ovoni-endless-galaxy-d3f0e72e-d9b8-4762-9d88-b2a6bae53ad8/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 09:05 · M2.2c2b Unpack 通过

%TEMP%/ovoni-endless-galaxy-d3f0e72e-d9b8-4762-9d88-b2a6bae53ad8/ PASS。新三版档再次通过拒绝、复冻与恢复，铁矿保持 0.25，三堆履历和落地一致。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 09:06 · M2.2c2b 验证通过

地表版本 3 用标记记录拾取次数和偏离质量档位的实际尺寸，按原生格坐标及接地阈值检查。返航 370 kg 余料原生 384 字节及下方监听通过，真实自动和手动档另验原生重读后的下落。14 批整组加 4 批补测，52+14 次散料拒绝、两版含摘要损坏 8/13 处、隔离再试、双星 94.5 kg、空星及任务回归通过。测试说明、存档设计和速查同步。./scripts/update-steam-description.ps1 -Mod endless-galaxy 本地预览 2837 字节。

### 2027-01-01 09:06 · M2.2c2b 提交前验证通过

git diff --check、git diff --cached --check、./scripts/build.ps1 -List、./scripts/build.ps1 -Mod endless-galaxy -Detailed、dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release（默认及 -p:T02=true）均通过，零警告零错误，正式包六件。链接 267、锚点 138、包内文档与清单核验通过，根 README 的无尽星海暂缺工坊 ID。

### 2027-01-01 09:07 · M2.2c2c 开始

起点 30b823b，T07 挖掘后标记。只放行原生已销毁且无任务的 DigPlacer，核对其他层、活动对象和在途任务仍被拦截。

### 2027-01-01 09:09 · M2.2c2c 核对原生生命周期

766861 的 Diggable.OnSpawn 在第 7 层登记，OnCleanUp 由 KMonoBehaviour.OnDestroy 调用，释放三处监听、触发 digDestroyedLayer、注销 Components.Diggables，未删格子键。Grid.Objects 的 setter 会额外广播，SurfaceGrid.SyncEmpty 会拒绝残留键。

### 2027-01-01 09:10 · M2.2c2c Eligibility 待实测

支持按原引用移除已销毁且无任务的 DigPlacer，正式构建零警告错误。实测开采、建箱、搬运、返航后目标格与矿堆。 ./tests/EndlessGalaxy/run.ps1 -Case Eligibility -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 09:10 · M2.2c2c Eligibility 进行中

%TEMP%/ovoni-endless-galaxy-3db958ac-19a0-4d93-af03-d3fff4e1887d/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 09:12 · M2.2c2c Eligibility 通过

%TEMP%/ovoni-endless-galaxy-3db958ac-19a0-4d93-af03-d3fff4e1887d/ PASS。原生挖掘 1840 kg 后返航，原 62467 的 DigPlacer 已销毁、键已消失。储存箱、箱内物、平台和重复航行仍阻止。移除支撑后余料在 61731 停稳。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 09:12 · M2.2c2c Dig 待实测

Dig 条目、T02 构建和脚本检查通过。从 Retry 的两件散料档开始，先受锁后新增挖掘、撤销、空对象与替换测试，再释放并交换 9/10 号。 ./tests/EndlessGalaxy/run.ps1 -Case Dig -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 09:12 · M2.2c2c Dig 进行中

%TEMP%/ovoni-endless-galaxy-e249f534-2c70-4cde-8922-33b95ddc8b19/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 09:13 · M2.2c2c Dig 待复测

%TEMP%/ovoni-endless-galaxy-e249f534-2c70-4cde-8922-33b95ddc8b19/。Dig 活动和临时新增均阻止，17541 直接发送 Cancel 后连续五帧暂停，DigPlacer#7113309 仍在，chore #3442 未完成。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。核实玩家取消工具和原生动画时机，保持活动标记阻止，按真实路径复测。

### 2027-01-01 09:15 · M2.2c2c Dig 待实测

CancellableDig 收到 Cancel 会延时 0.1 秒后播放 ScaleDown，结束才 DeleteObject。按真实动画等待销毁再过五个零步，动画期间检查任务仍阻止。正式限定 Diggable 及 DigPlacerConfig.ID。两项目构建零警告错误。 ./tests/EndlessGalaxy/run.ps1 -Case Dig -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 09:15 · M2.2c2c Dig 进行中

%TEMP%/ovoni-endless-galaxy-5a9785b9-e8b5-49b8-9ad9-03bcf0da7412/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 09:16 · M2.2c2c Dig 通过

%TEMP%/ovoni-endless-galaxy-5a9785b9-e8b5-49b8-9ad9-03bcf0da7412/ PASS。原生 Dig#3442 和 DigPlacer#7113309 双重阻止。取消动画结束后 destroyed=True、done=False、isNull=True，键消失。字典真空值、重复放入的同一失效对象、其他层假空值全部拒绝，替换登记原样保留。A 释放后 B9 复用，A10 两件恢复。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 09:16 · M2.2c2c Dig 待实测

原生撤销及被替换登记对照后，另在母星选择可见、无其他对象的可挖格，取消同一类原生标志，确认原生键保留后撤去探针注入。 ./tests/EndlessGalaxy/run.ps1 -Case Dig -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 09:16 · M2.2c2c Dig 进行中

%TEMP%/ovoni-endless-galaxy-d29e0943-3a67-4edd-b3e7-45ffd61acecc/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 09:17 · M2.2c2c Dig 通过

%TEMP%/ovoni-endless-galaxy-d29e0943-3a67-4edd-b3e7-45ffd61acecc/ PASS。原生母星保留取消后键。远征星仅清除已销毁且任务已失效的原引用。冻结、释放、复用和 10 号恢复完整。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 09:17 · M2.2c2c Eligibility 待实测

复查原生开采、建箱、搬运、返航、挖掘标志和建筑航线阻止、地面矿堆重新落地。 ./tests/EndlessGalaxy/run.ps1 -Case Eligibility -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 09:17 · M2.2c2c Eligibility 进行中

%TEMP%/ovoni-endless-galaxy-7a7ea6c1-336f-4d61-b631-02d26c386679/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 09:24 · M2.2c2c 中断恢复

%TEMP%/ovoni-endless-galaxy-7a7ea6c1-336f-4d61-b631-02d26c386679/ Eligibility。系统 09:19 关机，09:19:52 再启动，测试脚本异常退出 1073807364，Player.log 止于读档，不计验证。确认游戏已退出、标记已消费，按 build.txt 核对两个 DLL 后转存回该批目录，归档中断时的 Player.log 和配置。两份备份与上一批一致，恢复后哈希相同，源档和副本均 0AA1FF30…C86D0，旧摘要及截图无变化。

### 2027-01-01 09:25 · M2.2c2c Eligibility 待实测

09:24 Steam 登录已恢复。复查原生开采、建箱、搬运、返航、挖掘标志和建筑航线阻止、地面矿堆重新落地。 ./tests/EndlessGalaxy/run.ps1 -Case Eligibility -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 09:27 · M2.2c2c 用户暂停

暂停时已启动的 ./tests/EndlessGalaxy/run.ps1 -Case Eligibility 已自动收尾，%TEMP%/ovoni-endless-galaxy-debb3dd6-7f05-4f64-88d2-86bf95c1d7f0/ PASS。62467 的 DigPlacer 已销毁且键消失，关联平台、满箱与重复航行仍阻止。370 kg 余料重新落地于 61731。57 DLL，游戏、脚本退出 0。临时文件已清理，配置、输入与副本、原摘要和截图哈希通过。当前更改保留在工作区，最近提交 30b823b。

### 2027-01-01 09:36 · M2.2c2c 接续

从 30b823b 及原有十个未提交文件继续。已确认暂停前 Eligibility PASS，启动后游戏已退出、测试文件清除，两份配置及摘要和截图指纹一致。Retry 8307AC60…83EDE，History 09B0D8C3…8ECC1。

### 2027-01-01 09:36 · M2.2c2c Tasks 待实测

移动目标、预约和取消任务阻止回归。 ./tests/EndlessGalaxy/run.ps1 -Case Tasks -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 09:37 · M2.2c2c Tasks 进行中

%TEMP%/ovoni-endless-galaxy-c2150b7e-0df2-41a5-aa15-89b6c1e5d0f8/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 09:38 · M2.2c2c Tasks 通过

%TEMP%/ovoni-endless-galaxy-c2150b7e-0df2-41a5-aa15-89b6c1e5d0f8/ PASS。移动订单、搬运和取消检查通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 09:38 · M2.2c2c Unpack 待实测

读回 History，检查散料销毁和重建、损坏数据隔离、温度和尺寸。 ./tests/EndlessGalaxy/run.ps1 -Case Unpack -Save "$env:TEMP/ovoni-endless-galaxy-01370c2c-043a-4b7a-a37c-efd8274d1aad/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 09:39 · M2.2c2c Unpack 进行中

%TEMP%/ovoni-endless-galaxy-5218558b-5b8d-4c97-9996-2df97c8871c9/ 目录输出延迟，沿用正在运行的原进程，确认两项目已构建、History 指纹 09B0D8C3…8ECC1。脚本负责退出和清理。

### 2027-01-01 09:39 · M2.2c2c Unpack 通过

%TEMP%/ovoni-endless-galaxy-5218558b-5b8d-4c97-9996-2df97c8871c9/ PASS。三版 13 处带摘要损坏阻止，恢复计数 0/7/3 和铁矿半径 0.25。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 09:39 · M2.2c2c Dig 待实测

二次独立运行，检查取消动画帧差异、同格替换和原生世界。 ./tests/EndlessGalaxy/run.ps1 -Case Dig -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 09:40 · M2.2c2c Dig 进行中

%TEMP%/ovoni-endless-galaxy-c5ab57d4-414f-42a8-aa55-08f44a17bbc2/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 09:41 · M2.2c2c Dig 通过

%TEMP%/ovoni-endless-galaxy-c5ab57d4-414f-42a8-aa55-08f44a17bbc2/ PASS。原生原引用、替换、母星、其他层与世界交换再次通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 09:42 · M2.2c2c 验证通过

T07 挖掘撤销、真实采掘、任务与旧档回归通过。原生 Diggable.OnCleanUp 后仅登记模组星上仍拥有对应格的原标志，LateUpdate 复核 Unity 已销毁、任务已完成或失效且引用未替换后移除原键。保留母星 6628 原生键，17541 撤销后可释放、复用和跨址恢复，62467 真实返航不再阻塞于失效格。其他层、字典中的 null、重放失效对象和替换仍拦截。 同版六批 PASS，57 DLL。Tasks 和 Unpack 的急救室 0.1.14 / 0.1.24 及 3518867699 清单解析提示与旧 Unpack 相同。

### 2027-01-01 09:43 · M2.2c2c 提交前验证通过

git diff --check、git diff --cached --check、./scripts/build.ps1 -List、./scripts/build.ps1 -Mod endless-galaxy -Detailed、dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release（默认及 -p:T02=true）均通过，零警告零错误，正式包六件。链接 272、锚点 140、包内文档与清单核验通过，根 README 的无尽星海暂缺工坊 ID。

### 2027-01-01 09:43 · M2.2c2d1 开始

起点 674f2d4。T07 储存箱独立重建。先用 T04 手动档与自动档确认脱离原生读档目录后能在原格重建满箱，校验原生组件数据、编号、物质、温度、登记及重新放出。后续另步接入地表、跨进程换址和故障回归。

### 2027-01-01 09:46 · M2.2c2d1 核对储存箱原生接口

SaveLoadRoot.Load 先用 KInstantiate 关闭自动分配编号，再 SetActive 和组件恢复。Storage.Deserialize 以内嵌物的绝对坐标 Load，禁用动画、撤销独立根后以 is_deserializing 存放并调用 Pickupable.OnStore。Manager.DeserializeDirectory 会清空全局读档目录。

### 2027-01-01 09:46 · M2.2c2d1 Locker 待实测

T02 编译零警告错误。核对自动档真实满箱的保存字段、坐标和模组组件。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/auto_save/input Cycle 8.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 09:47 · M2.2c2d1 Locker 进行中

%TEMP%/ovoni-endless-galaxy-b2d80292-09a3-4122-871c-c3e8c7b0d4db/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 09:49 · M2.2c2d1 Locker 通过

%TEMP%/ovoni-endless-galaxy-b2d80292-09a3-4122-871c-c3e8c7b0d4db/ PASS。自动档满箱 3720 字节，Storage 450 字节含花岗岩，StateMachineController 占 2255，Operational 有起始时间和 uptimeData，Storage.numberOfUses=1。两次重建与放料、登舱通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 09:54 · M2.2c2d1 核对计时与事件

Operational.OnSerializing 会累计活动或空闲时长并更新两个起点，捕获时须纯读并计入尚未结算的间隔。原生在 OnPrefabInit 订阅 GameClock.NewDay，检查实际移除后有无遗留订阅。Storage 先将库存变为内嵌保存根，再按物品回调登记。

### 2027-01-01 09:56 · M2.2c2d1 接通独立重建对照

Locker 增加第三轮显式重建，按实际箱体参数与库存状态逐项恢复，记录订阅数、状态机、位置、动画和原生字节差异。首次探针构建缺少 Require 引用，已补 LayoutProbe。

### 2027-01-01 09:56 · M2.2c2d1 Locker 待实测

原生两轮和显式一轮，记录时钟事件、状态机、父子节点与首个组件差异。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/auto_save/input Cycle 8.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 09:57 · M2.2c2d1 Locker 进行中

%TEMP%/ovoni-endless-galaxy-cd8660f6-e199-4b60-b589-9e19c2383974/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 09:58 · M2.2c2d1 Locker 待复测

%TEMP%/ovoni-endless-galaxy-cd8660f6-e199-4b60-b589-9e19c2383974/。水生行星包安装后首批 release 766861-SCRPA，原自动档 DLC5_ID=Disabled。原生两轮及清空目录后按值重建均与 3720 字节相同，原物件注销及散料重建后 Changed time or references。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。拆开时钟与阻止项差异，复核原生销毁后监听。先补水生行星包已安装、旧档禁用的 Layout 和 Commit 环境基线。

### 2027-01-01 09:59 · M2.2c2d1 复核新增水生行星包

用户告知已购买水生行星包。Steam App 4310080、库 4310081 于本地 09:55:51 挂载完成，游戏 BuildID 27244950。两份程序集仍为 CBA727D5…F9E5、1D90137A…2154。Player.log 已加载 DLC5_ID，当前旧档混合关闭。所有探针入口记录本机启用内容、存档实际内容和 Game.IsDlcActiveForCurrentSave，逐批复核。前一批三次原生销毁均仍有 1 处 Operational.OnNewDay。

### 2027-01-01 10:00 · M2.2c2d1 Layout 待实测

水生行星包安装后首批只读 T01，核对专用旧档 DLC、布局、七项格值、舱预算。 ./tests/EndlessGalaxy/run.ps1 -Case Layout -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 10:00 · M2.2c2d1 Layout 进行中

%TEMP%/ovoni-endless-galaxy-d402dd42-2428-4802-8dfd-88373aa52785/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 10:01 · M2.2c2d1 Layout 通过

%TEMP%/ovoni-endless-galaxy-d402dd42-2428-4802-8dfd-88373aa52785/ PASS。DLC runtime 含 DLC5_ID，专用旧档仅 EXPANSION1、DLC2、3、4，aquatic=False。9 星、223744 格和舱位 95→85 与 T01 一致，新增两行日志为隔离确认和 DLC 取证。 56 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 10:01 · M2.2c2d1 Commit 待实测

水生行星包已装、旧档未启用，原专用输入同帧分配、写格、元素表和原世界完整性。 ./tests/EndlessGalaxy/run.ps1 -Case Commit -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 10:01 · M2.2c2d1 Commit 进行中

%TEMP%/ovoni-endless-galaxy-9a6be993-74e8-4c87-ba6c-e1dececfd3b8/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 10:03 · M2.2c2d1 Commit 通过

%TEMP%/ovoni-endless-galaxy-9a6be993-74e8-4c87-ba6c-e1dececfd3b8/ PASS。同档 DLC5 已装且本档关闭。766861 构建的七项元素索引和物性与 T02 初测一致，9 号、(602,0)、8192 格、5999 次写格和 8064 处分区，原有 5127 对象及 397 星图格通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 10:03 · M2.2c2d1 水生行星包环境基线通过

在 gameplay、roadmap 和 verification 将水生混合模板纳入 M4.1/T12 的依赖与组合验证，两种现有模板与原创海洋星仍分别验收。只读探针及正式写入探针验证了已安装、旧档关闭场景。游戏内启用水生内容和实际生成留待 T12。

### 2027-01-01 10:04 · M2.2c2d1 水生行星包基线 提交前验证通过

git diff --check、git diff --cached --check、./scripts/build.ps1 -List、./scripts/build.ps1 -Mod endless-galaxy -Detailed、dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release（默认及 -p:T02=true）均通过，零警告零错误，正式包六件。链接 273、锚点 141、包内文档与清单核验通过。原专用档在历史批也报告模组指纹提示，本批急救室版本及可恢复的 mod.yaml 提示同前。根 README 的无尽星海暂缺工坊 ID。

### 2027-01-01 10:04 · M2.2c2d1 Locker 待实测

26717ca 后继续验证。显式退订时钟、检查旧回调清零。逐轮记录阻止项和精确时刻，保持最终逐项比对。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/auto_save/input Cycle 8.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 10:05 · M2.2c2d1 Locker 进行中

%TEMP%/ovoni-endless-galaxy-f0abfe7b-bee4-44fa-9267-4ee8982228d6/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 10:07 · M2.2c2d1 Locker 待复测

%TEMP%/ovoni-endless-galaxy-f0abfe7b-bee4-44fa-9267-4ee8982228d6/。T04 自动档 4216.9928150177 秒恒定，三轮移除后各无旧时钟监听，恢复后各有 1 处，均还原 3720 字节。原始阻止项 StorageLocker#7113126 cell=63936，重建后依次为 63200、63936、63200。ArchiveObjects 取多格建筑遍历时最后一格，随层键重插改变，导致阻止项比对失败。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。按所有登记格和占用格最小值固定报告位置，保留阻止项逐项完整校验。单独复测多格、层内孤立对象和实际储存箱。

### 2027-01-01 10:07 · M2.2c2d1 固定多格对象报告位置

ArchiveObjects 按登记点和格子层中最低的格号报告对象。ObjectProbe 在同一层加入相邻两格，移除后重插并要求报告相同。Locker 每次重建都完整比对阻止项，仍需核对实际解绑和子对象。

### 2027-01-01 10:07 · M2.2c2d1 Locker 待实测

自动档三轮原位满箱、时钟退订和阻止项回归。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/auto_save/input Cycle 8.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 10:08 · M2.2c2d1 Locker 进行中

%TEMP%/ovoni-endless-galaxy-d9f2c600-16c7-45b8-be7c-fd9a449b54e7/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 10:09 · M2.2c2d1 Locker 通过

%TEMP%/ovoni-endless-galaxy-d9f2c600-16c7-45b8-be7c-fd9a449b54e7/ PASS。原生两轮与独立一轮，箱体、内嵌物、全量原生 3720 字节、原世界、时刻和阻止明细全部吻合。三轮旧时钟订阅已清零，新订阅各 1。放料与登舱通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 10:09 · M2.2c2d1 Survey 待实测

空星、未登记对象、双格同物和层重插、未完成登记的散料拒绝。 ./tests/EndlessGalaxy/run.ps1 -Case Survey -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 10:10 · M2.2c2d1 Survey 进行中

%TEMP%/ovoni-endless-galaxy-c256460a-b97a-4a4c-9791-e3d6053f8aa3/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 10:11 · M2.2c2d1 Survey 通过

%TEMP%/ovoni-endless-galaxy-c256460a-b97a-4a4c-9791-e3d6053f8aa3/ PASS。两格同物只报告 81593，键重插后相同，试验移除后恢复。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 10:11 · M2.2c2d1 Dig 待实测

挖掘标记层、同格替换和母星回归。 ./tests/EndlessGalaxy/run.ps1 -Case Dig -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 10:12 · M2.2c2d1 Dig 进行中

%TEMP%/ovoni-endless-galaxy-fffcdbf3-1a92-489f-b79b-63af42e3a564/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 10:13 · M2.2c2d1 Dig 通过

%TEMP%/ovoni-endless-galaxy-fffcdbf3-1a92-489f-b79b-63af42e3a564/ PASS。活动任务、失效引用、其他层、原星和回收换址复验通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 10:13 · M2.2c2d1 多格位置回归通过

M2.2c2d1 满箱重建的辅助修复通过。T06 层内、未登记和多格对象，T07 原生双轮、按值重建一轮和挖掘标志已验证。储存箱的独立原型仍在工作区，待接入正式代码并扩大回归。

### 2027-01-01 10:14 · M2.2c2d1 多格位置 提交前验证通过

git diff --check、git diff --cached --check、./scripts/build.ps1 -List、./scripts/build.ps1 -Mod endless-galaxy -Detailed、dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release（默认及 -p:T02=true）均通过，零警告零错误，正式包六件。链接 273、锚点 141、包内文档及清单通过，无尽星海暂缺工坊 ID。两份探针及正式构建正常，3 批使用同一正式 DLL。满箱档 15402 和 1417 的管网端点提示与已有 Reload、Locker 相同。

### 2027-01-01 10:14 · M2.2c2d1 正式满箱读写

从 f80f1aa 接续。原生 Storage 的内嵌物与散料共用元素、编号、工时、温度和尺寸验证。首步仅接受地面两格占用完整、无工作、状态机空闲、无损坏和满载单种单堆的 StorageLocker。按本地格与运行时间保存，实测恢复后原生数据相同。

### 2027-01-01 10:17 · M2.2c2d1 正式读写接通

正式构建零警告错误。ArchivedLocker 写入局部位置、建材、温度、名称、优先级、工作历史、建筑年龄、运行时间及内嵌散料。组件、子节点、状态机和附加模组按已知结构校验。移除前再次核对，解除时钟订阅再清库存。探针改用正式接口并同时比对显式及原生数据。

### 2027-01-01 10:18 · M2.2c2d1 Locker 待实测

正式满箱读写首测，首次回读后检查组件、冷态状态和原生二轮，第三轮清目录后重新读取显式数据。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/auto_save/input Cycle 8.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 10:18 · M2.2c2d1 Locker 进行中

%TEMP%/ovoni-endless-galaxy-273b993e-913a-48c6-8d59-66b4f0db873d/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 10:20 · M2.2c2d1 Locker 通过

%TEMP%/ovoni-endless-galaxy-273b993e-913a-48c6-8d59-66b4f0db873d/ PASS。首次正式满箱捕获，局部 5478，显式记录 123 字节。三次移除重建都保持原生 3720 字节、编号 7113126/7113128、旧时钟退订和新时钟唯一。第三轮清空读档目录后重新读取 123 字节生成，七项工作计时、平台关联、库存 520 kg 和登舱通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 10:21 · M2.2c2d1 接通拒绝与重试

LockerPayloadProbe 加入读写边界与截断、编号冲突、格号、位置、组件、容量、建材、优先级、年龄、使用和历史等错误注入。实况再注入未知组件、子节点、禁用、标志、订单、预约、模组设置与最后时刻改名。检查拒绝前后完整场景、时钟、热交换及保存保护。

### 2027-01-01 10:21 · M2.2c2d1 Locker 待实测

正式满箱在加载时、实际卸载前、重建后检验，加入拒绝与重试。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/auto_save/input Cycle 8.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 10:22 · M2.2c2d1 Locker 进行中

%TEMP%/ovoni-endless-galaxy-f1d6d2c2-5eb1-4468-8193-d99d45dea44b/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 10:23 · M2.2c2d1 Locker 通过

%TEMP%/ovoni-endless-galaxy-f1d6d2c2-5eb1-4468-8193-d99d45dea44b/ PASS。旧自动档含一条时钟历史，24 项载荷和占号拒绝、13 项现场变更拒绝，全部保持原物与时钟订阅。显式 123 字节、原生 3720 字节、T04 两次快照、放料和登舱均通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 10:23 · M2.2c2d1 Locker 待实测

T04 M2 手动返航档。三轮独立校验与拒绝，并完整回归重新登舱和放出存储。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-adb05941-af33-4dee-8dc8-28f617d5f501/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 10:24 · M2.2c2d1 Locker 进行中

%TEMP%/ovoni-endless-galaxy-27f9cf39-817a-421b-ab25-c8817cd83fa7/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 10:25 · M2.2c2d1 Locker 通过

%TEMP%/ovoni-endless-galaxy-27f9cf39-817a-421b-ab25-c8817cd83fa7/ PASS。手动重读，已知单个真空 0 kg CO₂ 温度归一。两轮原生、一轮显式，原生字节、计时、拒绝、库存和航线正确。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 10:25 · M2.2c2d1 Locker 待实测

M1 无目录手动档，新副本自动补录后按相同条件复验。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-617df051-ff37-4297-92e7-9410933d8561/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 10:25 · M2.2c2d1 Locker 进行中

%TEMP%/ovoni-endless-galaxy-4337d7b8-82f1-4bae-b9c1-02a5fff4899e/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 10:26 · M2.2c2d1 Locker 通过

%TEMP%/ovoni-endless-galaxy-4337d7b8-82f1-4bae-b9c1-02a5fff4899e/ PASS。M1 无目录档可补录，三轮重建、计时、放料和登舱均通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 10:27 · M2.2c2d1 接入本局实建满箱

M2 手动档与 M1 无目录档分别还原 3716 字节，两份各过三轮。新增 SaveLoadRoot 的外层及内嵌登记断言和错误独立登记拒绝。Eligibility 完成正式开采、建造、配送、返航后，直接验证本局新箱，清目录后显式重建，不经过原生读档。

### 2027-01-01 10:27 · M2.2c2d1 Eligibility 待实测

专用输入复制人现场完成造箱、满载、返航，取同次游戏中满箱与散料显式往返，核对物理。 ./tests/EndlessGalaxy/run.ps1 -Case Eligibility -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 10:27 · M2.2c2d1 Eligibility 进行中

%TEMP%/ovoni-endless-galaxy-1a3f0219-58c8-4550-8efb-37d8b9f654af/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 10:29 · M2.2c2d1 Eligibility 待复测

%TEMP%/ovoni-endless-galaxy-1a3f0219-58c8-4550-8efb-37d8b9f654af/。原生造箱首测，返航 StorageLocker#7113129、Granite#7113131，原生 3716 字节、时钟和热交换通过。捕获在 StackSupport.CheckComponents 拒绝 Disabled stack component KSelectable。已重读档的内嵌物能通过。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。核对 Pickupable.OnStore、KSelectable 和储存修饰符的实际禁用状态，保留新箱和重读两种行为。

### 2027-01-01 10:31 · M2.2c2d1 区分本局送入与读档隐藏状态

Storage.MakeItemInvisible 在交货时关闭动画及 KSelectable，读档初始化会跳过。原生 Storage.Deserialize 单独关闭动画，两条路径仍由 Pickupable.OnStore 把 selectable 置为假。仅内嵌物允许这两种状态，单独写入一字节并校验和恢复，散料仍拒绝所有禁用组件。

### 2027-01-01 10:31 · M2.2c2d1 Eligibility 待实测

新箱交货隐藏状态保留，占用格检查、热交换和定时器二次实测。 ./tests/EndlessGalaxy/run.ps1 -Case Eligibility -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 10:31 · M2.2c2d1 Eligibility 进行中

%TEMP%/ovoni-endless-galaxy-81dd56a4-2ac0-43c4-957a-7c86122c2bdf/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 10:33 · M2.2c2d1 Eligibility 通过

%TEMP%/ovoni-endless-galaxy-81dd56a4-2ac0-43c4-957a-7c86122c2bdf/ PASS。复制人现场挖出 920 kg 并造箱。StorageLocker#7113130、Granite#7113132，原生 3716 字节，显式 120 字节，交货隐藏状态保留。时刻 4099.983795166016 秒，箱体和物品 299.90768/300.00043 K，时钟 0/1，额外散料移除支撑后落在 61731，11 个引用点通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 10:34 · M2.2c2d1 补验交货后取出

在 Reload 和同局开采的 Eligibility 里，移除花岗岩过滤后立刻核对原编号、单个独立根、重新可选、动画、现场归属和 520 kg。继续核对原有三秒推进及登舱。

### 2027-01-01 10:35 · M2.2c2d1 Locker 待实测

计入储存物误登记后重验自动档，拒绝与三轮保存数据对照。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/auto_save/input Cycle 8.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 10:35 · M2.2c2d1 Locker 进行中

%TEMP%/ovoni-endless-galaxy-ec59f0d4-08f4-4ec9-a983-7e8293fa7f9a/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 10:36 · M2.2c2d1 Locker 通过

%TEMP%/ovoni-endless-galaxy-ec59f0d4-08f4-4ec9-a983-7e8293fa7f9a/ PASS。自动档保留一条时钟历史，内嵌物被独立登记时拒绝。显式 124 字节、原生 3720 字节完整，重新放出库存和登舱通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 10:36 · M2.2c2d1 Eligibility 待实测

T01 新副本开采、交货、返航、按值重建满箱和散料，移除过滤要求同一物品重新可选、动画恢复。 ./tests/EndlessGalaxy/run.ps1 -Case Eligibility -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 10:36 · M2.2c2d1 Eligibility 进行中

%TEMP%/ovoni-endless-galaxy-2e9ba3dc-70eb-4f1c-892b-ef573b104072/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 10:38 · M2.2c2d1 Eligibility 通过

%TEMP%/ovoni-endless-galaxy-2e9ba3dc-70eb-4f1c-892b-ef573b104072/ PASS。首局交货的 KSelectable 隐藏状态恢复，370 kg 余料下落，150 kg 箱内物放出后原编号可选，合计 520 kg。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 10:38 · M2.2c2d1 Locker 待实测

重验带目录手动返航档的状态、拒绝与恢复。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-adb05941-af33-4dee-8dc8-28f617d5f501/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 10:39 · M2.2c2d1 Locker 进行中

%TEMP%/ovoni-endless-galaxy-59295ac4-c6dc-4d3e-a2ef-a2d147d8c294/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 10:40 · M2.2c2d1 Locker 通过

%TEMP%/ovoni-endless-galaxy-59295ac4-c6dc-4d3e-a2ef-a2d147d8c294/ PASS。手动档原生 3716 字节与显式 120 字节。仅 T04 已核实的太空单格归一，库存与平台完整。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 10:40 · M2.2c2d1 Locker 待实测

M1 无目录手动档，复核迁移与变更拒绝保护。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-617df051-ff37-4297-92e7-9410933d8561/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 10:40 · M2.2c2d1 Locker 进行中

%TEMP%/ovoni-endless-galaxy-4d7a8d40-bb34-49fd-a469-5f5ba36acb39/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 10:41 · M2.2c2d1 Locker 通过

%TEMP%/ovoni-endless-galaxy-4d7a8d40-bb34-49fd-a469-5f5ba36acb39/ PASS。M1 档重读补录、4153 建筑、两件物品、3716/120 字节、订阅及登舱通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 10:42 · M2.2c2d1 交货和读档四批通过

同一正式 DLL，自动档 39 项拒绝，两个手动档各 38 项。3 批各 11 项日志审计，本局交货另核对 6 项，取出皆 520 kg，原编号、动画、可选状态与保存根恢复。dotnet run --project tests/EndlessGalaxy/TerrainChecks -c Release -- (& ./scripts/game-dir.ps1) 开放及封闭各 135 个种子、47 项拒绝和正常重试通过。

### 2027-01-01 10:42 · M2.2c2d1 Materials 待实测

回归普通散料及运动检查，拒绝未支持的标签、改碰撞和工作。 ./tests/EndlessGalaxy/run.ps1 -Case Materials -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 10:42 · M2.2c2d1 Materials 进行中

%TEMP%/ovoni-endless-galaxy-9e46a0f5-beeb-4ddf-b72d-8fbe4ca54cd0/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 10:44 · M2.2c2d1 Materials 通过

%TEMP%/ovoni-endless-galaxy-9e46a0f5-beeb-4ddf-b72d-8fbe4ca54cd0/ PASS。三种异常全部拒绝，复原后两轮换址和贴地运动、原生碰撞边界和监听一致。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 10:44 · M2.2c2d1 Unpack 待实测

拾取记录、独立三堆损坏拒绝、原始尺寸和重新落地。 ./tests/EndlessGalaxy/run.ps1 -Case Unpack -Save "$env:TEMP/ovoni-endless-galaxy-01370c2c-043a-4b7a-a37c-efd8274d1aad/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 10:44 · M2.2c2d1 Unpack 进行中

%TEMP%/ovoni-endless-galaxy-f95c9cad-11f0-41e9-b602-822065de48e9/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 10:45 · M2.2c2d1 Unpack 通过

%TEMP%/ovoni-endless-galaxy-f95c9cad-11f0-41e9-b602-822065de48e9/ PASS。三版 13 处带摘要损坏阻止，恢复计数 0/7/3 和铁矿半径 0.25。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 10:45 · M2.2c2d1 Unpack 待实测

无历史的旧版散料读档和两轮解冻。 ./tests/EndlessGalaxy/run.ps1 -Case Unpack -Save "$env:TEMP/ovoni-endless-galaxy-c45ac488-bec5-4b13-810b-15f8b3f88b74/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 10:46 · M2.2c2d1 Unpack 进行中

%TEMP%/ovoni-endless-galaxy-c1bd0ad0-03d5-41eb-bdf6-32c93f453390/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 10:49 · M2.2c2d1 Unpack 通过

%TEMP%/ovoni-endless-galaxy-c1bd0ad0-03d5-41eb-bdf6-32c93f453390/ PASS。版本 2 散料仍可读，履历 0/0/0，属性、质量与落地通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 10:49 · M2.2c2d1 Reverse 待实测

读取 3 版双星异址档，回归五堆散料与运动，核验跨星 ID 和库存。 ./tests/EndlessGalaxy/run.ps1 -Case Reverse -Save "$env:TEMP/ovoni-endless-galaxy-76c8b044-6788-4813-b3f4-737a5a642b18/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 10:49 · M2.2c2d1 Reverse 进行中

%TEMP%/ovoni-endless-galaxy-283b7a58-7879-4c68-97c4-347d2a37b994/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 10:50 · M2.2c2d1 Reverse 待复测

%TEMP%/ovoni-endless-galaxy-283b7a58-7879-4c68-97c4-347d2a37b994/。Reverse 从安装水生行星包之前的 Relocate 3 版存档（1E9E2CE6…3D42）读取，A10 B9 转回 A9 B10，两个快照和绑定通过。ExchangeProbe.CheckPlanet 报 Mixed transferred settings。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。核对旧档设置、复原字段与新本机环境的差异，保持严格判据，在相同档回归。

### 2027-01-01 10:52 · M2.2c2d1 定位水生包跟踪器差异

对照购买前 Reverse 与失败批。镜头、花岗岩、压力诊断、静音项均相同，ExchangeProbe.CheckPlanet 固定要求 890 个跟踪器，本机新增水生包后实际 966。正式代码无此数量常量。

### 2027-01-01 10:54 · M2.2c2d1 Reverse 待实测

TrackerTool.AddNewWorldTrackers 依据已安装预制件、食物、元素和本档职业组生成。探针与未迁移母星按类型、标签、工作组和对象逐项对照，解绑全量对照其余实例。T02 构建、差异空白检查通过。原失败档新副本重试。 ./tests/EndlessGalaxy/run.ps1 -Case Reverse -Save "$env:TEMP/ovoni-endless-galaxy-76c8b044-6788-4813-b3f4-737a5a642b18/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 10:54 · M2.2c2d1 Reverse 进行中

%TEMP%/ovoni-endless-galaxy-a11c2075-2012-45d6-a0a5-2526777c0a7b/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 10:56 · M2.2c2d1 Reverse 通过

%TEMP%/ovoni-endless-galaxy-a11c2075-2012-45d6-a0a5-2526777c0a7b/ PASS。同一输入从 A10 B9 成功回到 A9 B10。追踪器各 966，920 个资源标签均唯一、17 个事务组，1932 个旧实例全部移除。镜头、诊断、热键、库存、五件散料与 94.5 kg 总量、B 运行 10 正步通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 10:56 · M2.2c2d1 Detach 待实测

从 Menu 的单星冻结副本验证解绑和原位回挂，逐项对照母星追踪器。 ./tests/EndlessGalaxy/run.ps1 -Case Detach -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 10:56 · M2.2c2d1 Detach 进行中

%TEMP%/ovoni-endless-galaxy-01f7fe58-0257-4c7e-a301-3cdb55ea9911/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 10:58 · M2.2c2d1 Detach 通过

%TEMP%/ovoni-endless-galaxy-01f7fe58-0257-4c7e-a301-3cdb55ea9911/ PASS。9 号解绑后追踪清空，原地回挂对象重建，导航、行和根完整。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 10:58 · M2.2c2d1 Exchange 待实测

全新副本覆盖独立库存订阅，拒绝已被占用的位置并在分配后受控复原。 ./tests/EndlessGalaxy/run.ps1 -Case Exchange -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 10:58 · M2.2c2d1 Exchange 进行中

%TEMP%/ovoni-endless-galaxy-9009f16f-b0ff-47e1-8552-507c81edf4ff/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 10:59 · M2.2c2d1 Exchange 待复测

%TEMP%/ovoni-endless-galaxy-9009f16f-b0ff-47e1-8552-507c81edf4ff/。Exchange 同档经释放、B 复用、占位拒绝、A 受控恢复到 10 号，追踪器与母星逐项相同。DetachProbe.CheckRelocated 在设置、对象引用和多边形的组合条件失败。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。分项取证，核对 M2.2b 从原位迁移到随档释放以后的设置字典处理，保持身份、值和隔离要求。

### 2027-01-01 11:01 · M2.2c2d1 复核释放设置的字典身份

19885a6 开始 SurfaceTransfer 在提交前对释放数据做 Encode、Decode，正式恢复取解码后的设置。原位回滚用原实例，提交后跨址重建新字典。原 Exchange 的 CheckRelocated 沿用此前的引用相等判断。

### 2027-01-01 11:01 · M2.2c2d1 Exchange 待实测

同档 Exchange 重验。诊断设置原生注入非空 CheckStressed，核对全量值和独立实例。 ./tests/EndlessGalaxy/run.ps1 -Case Exchange -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 11:02 · M2.2c2d1 Exchange 进行中

%TEMP%/ovoni-endless-galaxy-f599ff6d-07f2-4291-9a03-2962cd4023f1/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 11:03 · M2.2c2d1 Exchange 通过

%TEMP%/ovoni-endless-galaxy-f599ff6d-07f2-4291-9a03-2962cd4023f1/ PASS。A 字典和各列表均重新建立，全部设置一致且与 B 独立。复用、换址、19 寻路表和中断恢复通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 11:03 · M2.2c2d1 Reswap 待实测

重读新交换档，验证非末项拒绝和再次交换。 ./tests/EndlessGalaxy/run.ps1 -Case Reswap -Save "$env:TEMP/ovoni-endless-galaxy-f599ff6d-07f2-4291-9a03-2962cd4023f1/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 11:03 · M2.2c2d1 Reswap 进行中

%TEMP%/ovoni-endless-galaxy-b5cd6686-e1f2-484a-971f-7acfa1531731/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 11:04 · M2.2c2d1 Reswap 通过

%TEMP%/ovoni-endless-galaxy-b5cd6686-e1f2-484a-971f-7acfa1531731/ PASS。11 个编号与原生矩形对齐，跨进程对照、非末项拒绝、两次解绑恢复、库存订阅和物理通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 11:04 · M2.2c2d1 Offload 待实测

A 已释放、B 占旧位冻结，验证直接存档。 ./tests/EndlessGalaxy/run.ps1 -Case Offload -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 11:05 · M2.2c2d1 Offload 进行中

%TEMP%/ovoni-endless-galaxy-84c2d144-f80c-45bd-890d-01bd315cab84/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 11:05 · M2.2c2d1 Offload 通过

%TEMP%/ovoni-endless-galaxy-84c2d144-f80c-45bd-890d-01bd315cab84/ PASS。释放中的 A 与原区域的 B 独立存在，损坏拒绝、库存计数、50 正步及保存前后对照通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 11:05 · M2.2c2d1 Reattach 待实测

读回只保留根的 A 和占位 B，原快照异地复原后再保存。 ./tests/EndlessGalaxy/run.ps1 -Case Reattach -Save "$env:TEMP/ovoni-endless-galaxy-84c2d144-f80c-45bd-890d-01bd315cab84/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 11:06 · M2.2c2d1 Reattach 进行中

%TEMP%/ovoni-endless-galaxy-1838faf4-7786-49bf-b76e-7483268db015/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 11:08 · M2.2c2d1 Reattach 通过

%TEMP%/ovoni-endless-galaxy-1838faf4-7786-49bf-b76e-7483268db015/ PASS。已释放根重新识别、活动列表和原生矩形一致，B 辐射 128 格，A 换址和原有 B 保持冻结、手动档与 A 解冻通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 11:08 · M2.2c2d1 Rollback 待实测

隔离之后从同一完整档重新启动，在五处中断并原位恢复。 ./tests/EndlessGalaxy/run.ps1 -Case Rollback -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 11:08 · M2.2c2d1 Rollback 进行中

%TEMP%/ovoni-endless-galaxy-53cbd1c9-996b-4b09-af93-7a738b363022/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 11:09 · M2.2c2d1 Rollback 通过

%TEMP%/ovoni-endless-galaxy-53cbd1c9-996b-4b09-af93-7a738b363022/ PASS。早期取消与改变预检目标拒绝、外部锁、释放初期撤销、超时、模拟视角记录变化和最后一次 Unpause，5 次完整回滚后解冻传播通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 11:10 · M2.2c2d1 水生包安装后跨址回归通过

Reverse 沿用安装前版本 3 的双星散料档，Detach 单星重挂，Exchange、Reswap 跨进程，Offload、Reattach 释放存读档，Rollback 五种原位复原均通过。追踪器与母星按类型、920 个标签、17 个工作组逐项对照。跨址保持禁用条件和诊断选择。满箱独立记录与其文档正在验证，保留在工作区。

### 2027-01-01 11:12 · M2.2c2d1 追踪与设置回归 提交前验证通过

git diff --check、git diff --cached --check、./scripts/build.ps1 -List、./scripts/build.ps1 -Mod endless-galaxy -Detailed、dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release（默认及 -p:T02=true）均通过，零警告零错误，正式包六件。7 批均使用工作区当时构建 B7986F09…A8E4。首次批量复核把 Exchange 新写的双星基准误作输入基准，按各自来源复核后，输入快照、生成档哈希与关键断言全部通过。280 个链接、142 个锚点、包内文档及清单通过。无尽星海尚缺工坊 ID。

### 2027-01-01 11:13 · M2.2c2d1 复核容量条清理

接 fb47246。原生 MeterController.Initialize 直接复制未登记的显示节点。KPrefabID.OnCleanUp 把除 -1 以外的编号交给 Unregister，后者按编号直接移除。测试复制档，移除前若 0 号空闲则放一个未激活的对照对象，移除后验证原持有者，探针退出前主动清理对照。

### 2027-01-01 11:13 · M2.2c2d1 Locker 待实测

确认其他零号持有者能否在移除未注册的容量条后继续使用。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/auto_save/input Cycle 8.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 11:13 · M2.2c2d1 Locker 进行中

%TEMP%/ovoni-endless-galaxy-b3331ed6-e906-4044-984c-b06cce2a3c96/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 11:14 · M2.2c2d1 Locker 待复测

%TEMP%/ovoni-endless-galaxy-b3331ed6-e906-4044-984c-b06cce2a3c96/。自动返航档 85F98005…ABE1。原生容量条 InstanceID=0，追踪器 0 号空闲。探针设置未激活的 0 号对照，销毁前 owner=True。第一轮移除储存箱、五次暂停回读后报 Locker meter destroyed an unrelated owner of ID 0。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。限定到 FilteredStorage 确认的未登记原生容量条，在移除前取消该显示对象的默认 0 号，增加被改编号的拒绝断言，原档新副本复测。

### 2027-01-01 11:15 · M2.2c2d1 Locker 待实测

正式与探针构建零警告零错误。对确认过父子关系、标签、控制器和默认编号且未登记的容量条，销毁前只将该节点编号设为 -1。自动档新副本复测 0 号并拒绝改号。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/auto_save/input Cycle 8.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 11:16 · M2.2c2d1 Locker 进行中

%TEMP%/ovoni-endless-galaxy-44425cd0-f03c-49fa-b343-9e7084d4756c/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 11:17 · M2.2c2d1 Locker 通过

%TEMP%/ovoni-endless-galaxy-44425cd0-f03c-49fa-b343-9e7084d4756c/ PASS。自动档一条时钟历史，容量条改号和内嵌物登记时拒绝，三轮 0 号对照保持。124/3720 字节、库存和登舱通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 11:17 · M2.2c2d1 Eligibility 待实测

T01 新副本开采、交货、返航、按值重建满箱和散料，移除过滤要求同一物品重新可选、动画恢复。 ./tests/EndlessGalaxy/run.ps1 -Case Eligibility -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 11:18 · M2.2c2d1 Eligibility 进行中

%TEMP%/ovoni-endless-galaxy-1a4704a2-7614-4e4a-8f4f-2faf1b3f9665/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 11:20 · M2.2c2d1 Eligibility 通过

%TEMP%/ovoni-endless-galaxy-1a4704a2-7614-4e4a-8f4f-2faf1b3f9665/ PASS。首局交货的 KSelectable 隐藏状态恢复，370 kg 余料下落，150 kg 箱内物放出后原编号可选，合计 520 kg。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 11:20 · M2.2c2d1 Locker 待实测

重验带目录手动返航档的状态、拒绝与恢复。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-adb05941-af33-4dee-8dc8-28f617d5f501/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 11:20 · M2.2c2d1 Locker 进行中

%TEMP%/ovoni-endless-galaxy-c494376e-2d5d-42a8-ad01-b63c55f5aabb/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 11:23 · M2.2c2d1 Locker Steam 清单延迟

%TEMP%/ovoni-endless-galaxy-c494376e-2d5d-42a8-ad01-b63c55f5aabb/ 启动停在 CheckShaderDepotManifest 已超两分钟。上批 AutoCloud complete、Upload complete，核验上批退出、无游戏或更新、标记和脚本仍在，再按速查正常重启 Steam。

### 2027-01-01 11:24 · M2.2c2d1 Locker 通过

%TEMP%/ovoni-endless-galaxy-c494376e-2d5d-42a8-ad01-b63c55f5aabb/ PASS。手动档原生 3716 字节与显式 120 字节。仅 T04 已核实的太空单格归一，库存与平台完整。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 11:24 · M2.2c2d1 Locker 待实测

M1 无目录手动档，复核迁移与变更拒绝保护。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-617df051-ff37-4297-92e7-9410933d8561/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 11:25 · M2.2c2d1 Locker 进行中

%TEMP%/ovoni-endless-galaxy-b4a6c406-27e9-4242-a97b-fb85878faabf/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 11:26 · M2.2c2d1 Locker 通过

%TEMP%/ovoni-endless-galaxy-b4a6c406-27e9-4242-a97b-fb85878faabf/ PASS。M1 档重读补录、4153 建筑、两件物品、3716/120 字节、订阅及登舱通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 11:26 · M2.2c2d1 容量条与四批满箱重建通过

手动档经 Steam 登录后同批启动并完成。自动档、手动档和 M1 档分别 40、39、39 项拒绝，三档共九轮原生与按值对照，本局交货再一轮。十次销毁均保住独立 0 号对照且未留时钟订阅。全部已核验日志、文件和 DLL 一致。dotnet run --project tests/EndlessGalaxy/TerrainChecks -c Release -- (& ./scripts/game-dir.ps1) 两套各 135 种子、47 拒绝和重试通过。

### 2027-01-01 11:26 · M2.2c2d1 Materials 待实测

回归普通散料及运动检查，拒绝未支持的标签、改碰撞和工作。 ./tests/EndlessGalaxy/run.ps1 -Case Materials -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 11:27 · M2.2c2d1 Materials 进行中

%TEMP%/ovoni-endless-galaxy-910fde81-004b-40d8-8dad-395440fb82d3/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 11:28 · M2.2c2d1 Materials 通过

%TEMP%/ovoni-endless-galaxy-910fde81-004b-40d8-8dad-395440fb82d3/ PASS。三种异常全部拒绝，复原后两轮换址和贴地运动、原生碰撞边界和监听一致。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 11:28 · M2.2c2d1 Unpack 待实测

拾取记录、独立三堆损坏拒绝、原始尺寸和重新落地。 ./tests/EndlessGalaxy/run.ps1 -Case Unpack -Save "$env:TEMP/ovoni-endless-galaxy-01370c2c-043a-4b7a-a37c-efd8274d1aad/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 11:28 · M2.2c2d1 Unpack 进行中

%TEMP%/ovoni-endless-galaxy-fc45eb3b-b1db-4e5d-b0e8-24de5b83bb7d/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 11:29 · M2.2c2d1 Unpack 通过

%TEMP%/ovoni-endless-galaxy-fc45eb3b-b1db-4e5d-b0e8-24de5b83bb7d/ PASS。三版 13 处带摘要损坏阻止，恢复计数 0/7/3 和铁矿半径 0.25。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 11:29 · M2.2c2d1 Unpack 待实测

无历史的旧版散料读档和两轮解冻。 ./tests/EndlessGalaxy/run.ps1 -Case Unpack -Save "$env:TEMP/ovoni-endless-galaxy-c45ac488-bec5-4b13-810b-15f8b3f88b74/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 11:30 · M2.2c2d1 Unpack 进行中

%TEMP%/ovoni-endless-galaxy-5a6ef4ad-d253-475f-9bdd-2fa2bdf6236b/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 11:31 · M2.2c2d1 Unpack 通过

%TEMP%/ovoni-endless-galaxy-5a6ef4ad-d253-475f-9bdd-2fa2bdf6236b/ PASS。版本 2 散料仍可读，履历 0/0/0，属性、质量与落地通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 11:31 · M2.2c2d1 Reverse 待实测

读取 3 版双星异址档，回归五堆散料与运动，核验跨星 ID 和库存。 ./tests/EndlessGalaxy/run.ps1 -Case Reverse -Save "$env:TEMP/ovoni-endless-galaxy-76c8b044-6788-4813-b3f4-737a5a642b18/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 11:31 · M2.2c2d1 Reverse 进行中

%TEMP%/ovoni-endless-galaxy-04589c9b-8486-4f1f-a171-c49b177d90b0/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 11:33 · M2.2c2d1 Reverse 通过

%TEMP%/ovoni-endless-galaxy-04589c9b-8486-4f1f-a171-c49b177d90b0/ PASS。双星五堆、温度与拾取历史、余量和地面监听均验证。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 11:33 · M2.2c2d1 Reload 待实测

从同一份 Auto 直接重读，不做储存操作，按 T04 验证。 ./tests/EndlessGalaxy/run.ps1 -Case Reload -Save "$env:TEMP/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/auto_save/input Cycle 8.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 11:33 · M2.2c2d1 Reload 进行中

%TEMP%/ovoni-endless-galaxy-e04fb188-f294-43a4-8d5d-a707a92671b7/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 11:34 · M2.2c2d1 Reload 通过

%TEMP%/ovoni-endless-galaxy-e04fb188-f294-43a4-8d5d-a707a92671b7/ PASS。T04 直接读回自动档，满箱、放出、航线和登舱正确。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 11:34 · M2.2c2d1 Reload 待实测

从 T04 的手动档新副本复核原 Reload 路径和太空零质量归一。 ./tests/EndlessGalaxy/run.ps1 -Case Reload -Save "$env:TEMP/ovoni-endless-galaxy-adb05941-af33-4dee-8dc8-28f617d5f501/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 11:35 · M2.2c2d1 Reload 进行中

%TEMP%/ovoni-endless-galaxy-6845030a-20fc-4567-b854-6221d8409ff0/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 11:36 · M2.2c2d1 Reload 通过

%TEMP%/ovoni-endless-galaxy-6845030a-20fc-4567-b854-6221d8409ff0/ PASS。T04 直接读回手动档，已知太空零质量温差、放出、航线和登舱通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 11:36 · M2.2c2d1 验证通过

T07 满箱显式读写通过。独立原生交货、带目录的手动和自动档、M1 无目录档都在原生目录清空后复原。记录 120 或 124 字节，对照全部 3716 或 3720 原生字节，验证两格、编号、热交换、库存、时钟、选择状态、动画、拾取和放出。确认并修复容量条销毁时误删其他 0 号对象的情况，10 次销毁均保留独立登记。自动档 40 处拒绝，两份手动档少一条非空周期历史注入。普通散料、V2、V3、跨址、取出和重新登舱回归。同一正式构建共 10 批，按来源核验输入期望和日志，手动档仅 T04 同一太空格归一。

### 2027-01-01 11:38 · M2.2c2d1 提交前验证通过

git diff --check、git diff --cached --check、./scripts/build.ps1 -List、./scripts/build.ps1 -Mod endless-galaxy -Detailed、dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release（默认及 -p:T02=true）均通过，零警告零错误，正式包六件。链接 280、锚点 142、包内文档与清单核验通过，根 README 的无尽星海暂缺工坊 ID。

### 2027-01-01 11:38 · M2.2c2d2 开始

从 c25b68b 干净工作区开始。M2.2c2d2 在 PlanetSnapshot 中接入满箱记录，按本地格和永久编号核对放置、内嵌物、散料关系，保留地表版本 1～3，测试解码损坏、拒绝和跨进程读回。在无平台的单星副本经原生建筑和库存接口构造样本，检查一箱及多箱、散料分层、损坏与占用、正式封存和解冻、计时及库存。T07 后续再测双星交换。

### 2027-01-01 11:42 · M2.2c2d2 接入地表版本 4

正式构建零警告零错误、差异空白检查通过。旧版 1～3 按原条件写入。有储存箱时写散料数和满箱数，按建筑编号排序，校验两格与支撑、内嵌关系、散料及箱体编号。ObjectTransfer 在首个写操作前对照所有对象、格子和登记。解绑后核对注销，重建后比对每件。

### 2027-01-01 11:42 · M2.2c2d2 Locker 待实测

自动返航档用原生箱验证指向平台的两项独立阻止、容量条和库存。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/auto_save/input Cycle 8.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 11:43 · M2.2c2d2 Locker 进行中

%TEMP%/ovoni-endless-galaxy-7abdab0e-66a5-44cf-beca-f8da51c20162/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 11:45 · M2.2c2d2 Locker 通过

%TEMP%/ovoni-endless-galaxy-7abdab0e-66a5-44cf-beca-f8da51c20162/ PASS。旧返航档的关联平台和平台实体均继续阻止，储存箱及其内嵌矿石通过条件，累计三轮移除重建和登舱通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 11:47 · M2.2c2d2 Bins 待实测

从 Menu 的单星副本解冻，在本地 (47,22) 和 (50,22) 建满箱，测试单箱及双箱同格散料、临时占用、封存解冻及 160 正步后保存。T02 编译和脚本语法通过。 ./tests/EndlessGalaxy/run.ps1 -Case Bins -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 11:47 · M2.2c2d2 Bins 进行中

%TEMP%/ovoni-endless-galaxy-2aed6139-cae0-4930-8399-1017bbb89636/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 11:48 · M2.2c2d2 Bins 待复测

%TEMP%/ovoni-endless-galaxy-2aed6139-cae0-4930-8399-1017bbb89636/。Menu 旧档解冻后首个满箱原生建造成功。五次零步后在按值记录时拒绝 Unsupported locker state machine。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。检查实际状态、建筑动画和库存事件时序，先走正常模拟推进，待状态稳定再封存。

### 2027-01-01 11:49 · M2.2c2d2 Bins 待实测

按原生 StorageController 检查两个时点。零步下核实初始设置、质量和温度，各运行 25 正步后再封存，按推进后的实际物性逐字节对照。 ./tests/EndlessGalaxy/run.ps1 -Case Bins -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 11:50 · M2.2c2d2 Bins 进行中

%TEMP%/ovoni-endless-galaxy-d78ebaf9-1118-4380-860c-fcf2fd542e39/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 11:51 · M2.2c2d2 Bins 待复测

%TEMP%/ovoni-endless-galaxy-d78ebaf9-1118-4380-860c-fcf2fd542e39/。首箱原生 Store 零步，StorageController 为 root.working，另两项健康及维修状态正确。探针继续输出状态名时在 BinArchiveProbe.Build 报空引用。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。对运行中的箱子断言正常拒绝封存，补全空槽、状态名和运行标志取证。继续推进 25 正步核对转移。

### 2027-01-01 11:51 · M2.2c2d2 Bins 待实测

取证建造交互与 25 正步后箱体的状态机、工作和温度。 ./tests/EndlessGalaxy/run.ps1 -Case Bins -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 11:52 · M2.2c2d2 Bins 进行中

%TEMP%/ovoni-endless-galaxy-0e893d8a-1300-4468-82ae-5a62d5aca42b/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 11:55 · M2.2c2d2 Bins Steam 清单延迟

%TEMP%/ovoni-endless-galaxy-0e893d8a-1300-4468-82ae-5a62d5aca42b/ 启动停在 CheckShaderDepotManifest 已超两分钟。上批 AutoCloud complete、Upload complete，核验上批退出、无游戏或更新、标记和脚本仍在，再按速查正常重启 Steam。

### 2027-01-01 11:56 · M2.2c2d2 Bins 待复测

%TEMP%/ovoni-endless-galaxy-0e893d8a-1300-4468-82ae-5a62d5aca42b/。零步时箱体处于 root.working，另有未启动的 FetchChore.StatesInstance 和 StorageFetch#3443。推进 25 正步，状态已回到 root.on，内物 308→307.92883 K，队列仍有未启动的 FetchChore，正确拒绝。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。复核原生 FilteredStorage 的任务建立和取消时机。保留待命任务的拒绝，对直接填充的对照用例改用不创建无人配送委托的顺序。

### 2027-01-01 11:57 · M2.2c2d2 Bins 待实测

直接 Store 不能结束复制人的 FetchChore。先按尚余 25 kg 容量下达配送并要求引用检查阻止，再用公开 UserMaxCapacity 调到实际存量，触发 FilteredStorage.FilterChanged 原生取消。复核 25 正步后状态。 ./tests/EndlessGalaxy/run.ps1 -Case Bins -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 11:57 · M2.2c2d2 Bins 进行中

%TEMP%/ovoni-endless-galaxy-9b73b3d8-6b1e-4899-b574-a50a5078a3d6/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 11:58 · M2.2c2d2 Bins 待复测

%TEMP%/ovoni-endless-galaxy-9b73b3d8-6b1e-4899-b574-a50a5078a3d6/。UserMaxCapacity 调整后，原生 StorageFetch#3443 及临时状态机均已撤销，三项稳定状态正确。正式拒绝 Invalid locker time 7113648。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。检查 BuildingDef.Build 默认 timeBuilt 和正常施工完成时的时间，取证创建时间、累计与时钟。

### 2027-01-01 11:59 · M2.2c2d2 Bins 待实测

BuildingComplete.SetCreationTime 直接写入实参，BuildingDef.Build 默认 -1。探针对齐 Constructable，用 GameClock.GetTime 建造，同时验证零步 FetchOrder 和满箱停工。接入独立重读时 19 项带摘要损坏校验。 ./tests/EndlessGalaxy/run.ps1 -Case Bins -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 12:00 · M2.2c2d2 Bins 进行中

%TEMP%/ovoni-endless-galaxy-6edfc080-3103-4951-a250-3d59f3635867/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 12:01 · M2.2c2d2 Bins 通过

%TEMP%/ovoni-endless-galaxy-6edfc080-3103-4951-a250-3d59f3635867/ PASS。单箱和双箱均正确阻止独立登记与晚调容量，重建单箱时无散料，双箱时有一堆同格散料。两件箱体和所存物 7113648/7113649、7113651/7113652。冻结 160 正步 32.0255126953125 秒后手动存档，快照 320042 字节，单箱各 93 字节。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 12:01 · M2.2c2d2 Rebuild 待实测

独立进程核对双箱和同格铁矿。对 19 处带摘要异常同时检查两类保存阻止和恢复拒绝。恢复后要求状态和温度字节相等，第一箱有效年龄 10±1 秒、第二箱 5±0.5 秒。再冻 50 步，恢复后释放铜并推进 20 步。 ./tests/EndlessGalaxy/run.ps1 -Case Rebuild -Save "$env:TEMP/ovoni-endless-galaxy-6edfc080-3103-4951-a250-3d59f3635867/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 12:02 · M2.2c2d2 Rebuild 进行中

%TEMP%/ovoni-endless-galaxy-e6e5949e-884c-4e7e-b5e1-b1f8f2ea36e1/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 12:03 · M2.2c2d2 Rebuild 通过

%TEMP%/ovoni-endless-galaxy-e6e5949e-884c-4e7e-b5e1-b1f8f2ea36e1/ PASS。重读快照和原星 JSON 相同。19 项摘要有效的损坏全部拒绝。经过 32.0255 秒后解冻，两箱年龄仅 9.930908、4.965332 秒。再冻结 50 正步复原，放出 7113652 的铜后推进 20 正步，花岗岩 150、铜 55、铁矿 23 kg，共 228 kg。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 12:05 · M2.2c2d2 Bins 待实测

增加对已销毁的保存根和额外占用格检查。重跑单箱和两箱，共享格子的建筑与散料分层验证，生成四版手动档。正式和探针构建通过。 ./tests/EndlessGalaxy/run.ps1 -Case Bins -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 12:05 · M2.2c2d2 Bins 进行中

%TEMP%/ovoni-endless-galaxy-7adf92bc-b72d-4876-9404-868a67f6d29d/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 12:06 · M2.2c2d2 Bins 通过

%TEMP%/ovoni-endless-galaxy-7adf92bc-b72d-4876-9404-868a67f6d29d/ PASS。单箱无散料与双箱一堆均通过。额外登记、额外占用、待配送与晚到容量变更被拒。原件、时钟和保存根清理完整。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 12:06 · M2.2c2d2 Rebuild 待实测

从四版手动档读回，复验带摘要损坏和新增的晚到占位，第二次用原生星图菜单提交封存与恢复并在操作期间关图。 ./tests/EndlessGalaxy/run.ps1 -Case Rebuild -Save "$env:TEMP/ovoni-endless-galaxy-7adf92bc-b72d-4876-9404-868a67f6d29d/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 12:07 · M2.2c2d2 Rebuild 进行中

%TEMP%/ovoni-endless-galaxy-62299b1a-8858-445d-9eda-1c660c7db372/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 12:08 · M2.2c2d2 Rebuild 通过

%TEMP%/ovoni-endless-galaxy-62299b1a-8858-445d-9eda-1c660c7db372/ PASS。19 项损坏以及晚到的箱体上格占用均拒绝，星图两次点击及重复提交、关图、恢复暂停数、物理和放出通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 12:09 · M2.2c2d2 星图跨进程往返通过

加入已销毁保存根的引用检查及状态机空状态保护。四版重读后，使用玩家星图动作、确认回调和重复提交，经两次关图异步恢复，暂停 1→1。封存 50 正步、恢复后物理 20 正步，228 kg 完整。玩家文档同步，./scripts/update-steam-description.ps1 -Mod endless-galaxy 本地预览 3544 UTF-8 字节。

### 2027-01-01 12:09 · M2.2c2d2 Eligibility 待实测

用真实采矿、搬运、返航复核新准入边界、平台引用和 0 号保护。 ./tests/EndlessGalaxy/run.ps1 -Case Eligibility -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 12:09 · M2.2c2d2 Eligibility 进行中

%TEMP%/ovoni-endless-galaxy-964f38bf-89be-4200-813b-c9576f4fd3a7/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 12:10 · M2.2c2d2 Eligibility 通过

%TEMP%/ovoni-endless-galaxy-964f38bf-89be-4200-813b-c9576f4fd3a7/ PASS。11 处引用、已销毁的挖掘标志、平台、原生满箱和矿堆通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 12:10 · M2.2c2d2 Locker 待实测

复验自动档 40 项拒绝、原生满箱和楼层归属。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/auto_save/input Cycle 8.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 12:11 · M2.2c2d2 Locker 进行中

%TEMP%/ovoni-endless-galaxy-f8f4e7ea-d133-4a3f-9778-1bc3573134c2/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 12:12 · M2.2c2d2 Locker 通过

%TEMP%/ovoni-endless-galaxy-f8f4e7ea-d133-4a3f-9778-1bc3573134c2/ PASS。自动档一条时钟历史，容量条改号和内嵌物登记时拒绝，三轮 0 号对照保持。124/3720 字节、库存和登舱通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 12:12 · M2.2c2d2 Survey 待实测

空星、未登记对象、双格同物和层重插、未完成登记的散料拒绝。 ./tests/EndlessGalaxy/run.ps1 -Case Survey -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 12:13 · M2.2c2d2 Survey 进行中

%TEMP%/ovoni-endless-galaxy-2a41370d-8092-46c6-a02f-2fc81bbacbd9/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 12:14 · M2.2c2d2 Survey 通过

%TEMP%/ovoni-endless-galaxy-2a41370d-8092-46c6-a02f-2fc81bbacbd9/ PASS。两格同物只报告 81593，键重插后相同，试验移除后恢复。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 12:14 · M2.2c2d2 Tasks 待实测

移动目标、预约和取消任务阻止回归。 ./tests/EndlessGalaxy/run.ps1 -Case Tasks -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 12:14 · M2.2c2d2 Tasks 进行中

%TEMP%/ovoni-endless-galaxy-dfa4053c-2006-41d3-a908-ee6789e98e94/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 12:15 · M2.2c2d2 Tasks 通过

%TEMP%/ovoni-endless-galaxy-dfa4053c-2006-41d3-a908-ee6789e98e94/ PASS。移动订单、搬运和取消检查通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 12:15 · M2.2c2d2 Thaw 待实测

从旧 Menu 读回空星冻结档，核对原地解冻、损坏、静音与物理。 ./tests/EndlessGalaxy/run.ps1 -Case Thaw -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 12:16 · M2.2c2d2 Thaw 进行中

%TEMP%/ovoni-endless-galaxy-2567791c-ae22-42d1-811b-ddffa0d3f638/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 12:17 · M2.2c2d2 Thaw 通过

%TEMP%/ovoni-endless-galaxy-2567791c-ae22-42d1-811b-ddffa0d3f638/ PASS。1 版空星解冻与模拟回归通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 12:17 · M2.2c2d2 Quarantine 待实测

v3 带历史次数实物重建后、提交前更换快照。 ./tests/EndlessGalaxy/run.ps1 -Case Quarantine -Save "$env:TEMP/ovoni-endless-galaxy-01370c2c-043a-4b7a-a37c-efd8274d1aad/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 12:17 · M2.2c2d2 Quarantine 进行中

%TEMP%/ovoni-endless-galaxy-5d7df653-76ca-47a5-9337-b0d94b1d8d82/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 12:18 · M2.2c2d2 Quarantine 通过

%TEMP%/ovoni-endless-galaxy-5d7df653-76ca-47a5-9337-b0d94b1d8d82/ PASS。预期的 Changed planet snapshot，隔离后保持暂停且拒绝存档。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 12:18 · M2.2c2d2 Unpack 待实测

拾取记录、独立三堆损坏拒绝、原始尺寸和重新落地。 ./tests/EndlessGalaxy/run.ps1 -Case Unpack -Save "$env:TEMP/ovoni-endless-galaxy-01370c2c-043a-4b7a-a37c-efd8274d1aad/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 12:18 · M2.2c2d2 Unpack 进行中

%TEMP%/ovoni-endless-galaxy-9fc0868e-beed-49a1-896c-5f4d61579df3/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 12:19 · M2.2c2d2 Unpack 通过

%TEMP%/ovoni-endless-galaxy-9fc0868e-beed-49a1-896c-5f4d61579df3/ PASS。三版 13 处带摘要损坏阻止，恢复计数 0/7/3 和铁矿半径 0.25。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 12:19 · M2.2c2d2 Unpack 待实测

无历史的旧版散料读档和两轮解冻。 ./tests/EndlessGalaxy/run.ps1 -Case Unpack -Save "$env:TEMP/ovoni-endless-galaxy-c45ac488-bec5-4b13-810b-15f8b3f88b74/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 12:20 · M2.2c2d2 Unpack 进行中

%TEMP%/ovoni-endless-galaxy-1486b235-adf3-4167-aa96-c7d2e0489342/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 12:21 · M2.2c2d2 Unpack 通过

%TEMP%/ovoni-endless-galaxy-1486b235-adf3-4167-aa96-c7d2e0489342/ PASS。版本 2 散料仍可读，履历 0/0/0，属性、质量与落地通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 12:21 · M2.2c2d2 Reverse 待实测

读取 3 版双星异址档，回归五堆散料与运动，核验跨星 ID 和库存。 ./tests/EndlessGalaxy/run.ps1 -Case Reverse -Save "$env:TEMP/ovoni-endless-galaxy-76c8b044-6788-4813-b3f4-737a5a642b18/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 12:21 · M2.2c2d2 Reverse 进行中

%TEMP%/ovoni-endless-galaxy-fb98f4ec-26c7-4aaf-8f0d-0f6e75fada86/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 12:22 · M2.2c2d2 Reverse 通过

%TEMP%/ovoni-endless-galaxy-fb98f4ec-26c7-4aaf-8f0d-0f6e75fada86/ PASS。双星五堆、温度与拾取历史、余量和地面监听均验证。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 12:22 · M2.2c2d2 Dig 待实测

挖掘标记层、同格替换和母星回归。 ./tests/EndlessGalaxy/run.ps1 -Case Dig -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 12:23 · M2.2c2d2 Dig 进行中

%TEMP%/ovoni-endless-galaxy-44163d4a-1a09-423d-8372-d8ac87e9421f/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 12:23 · M2.2c2d2 Dig 通过

%TEMP%/ovoni-endless-galaxy-44163d4a-1a09-423d-8372-d8ac87e9421f/ PASS。活动任务、失效引用、其他层、原星和回收换址复验通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 12:25 · M2.2c2d2 验证通过

同一正式构建 12 批。T07 Bins / Rebuild 从单星旧档解冻，真实储存设置、配送阻止、单箱和混合地表、损坏与迟到冲突通过，已验证玩家星图动作的锁定和重复确认。两箱加一堆共 228 kg，320042 字节，公开操作前后计时与库存正确。Eligibility、Locker 的满箱通过准入，仍保留平台关联和平台本体的两项阻止。Survey、Tasks、Thaw、Quarantine、Unpack 版本 2 和 3、Reverse、Dig 回归。正式 DLL B2EEE6DE…F5E7。Survey 的存档模组组合提示在同档前批已出现。隔离批只有预期的 Changed planet snapshot，重读同档成功。TerrainChecks 两种配置各 135 种子、47 项拒绝和重试通过。

### 2027-01-01 12:28 · M2.2c2d2 提交前验证通过

git diff --check、git diff --cached --check、./scripts/build.ps1 -List、./scripts/build.ps1 -Mod endless-galaxy -Detailed、dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release（默认及 -p:T02=true）均通过，零警告零错误，正式包六件。链接 283、锚点 144、包内文档与清单核验通过，根 README 的无尽星海暂缺工坊 ID。

### 2027-01-01 12:28 · M2.2c2d3 开始

从 5c8d124 干净工作区开始。T07 满箱双星交换。复用 Bins 的地表版 4 专用档，以第二颗星覆盖旧位，核验释放与重新分配、跨星编号拒绝、箱体与内物归属、时钟、订阅、工作和保存根，再读档交换回原位。

### 2027-01-01 12:30 · M2.2c2d3 复核就绪

复读 7adf92bc…/expected.json，A 快照时钟 3966.749664，读档时钟 3998.675201。建箱的 50 正步已使 100 kg 铜标记从 280/320 K 变为约 299.69/300.31 K。A 按原快照逐格比，保留空星和散料固定温度断言。B 待建箱结束后再写 285/315 K 铜标记。

### 2027-01-01 12:33 · M2.2c2d3 探针接通

新加 BinExchangeProbe 四种显式写入测试和上游清单门禁。复用单星建箱和时钟校验，分两星两格检查箱体与物品、不同材质与设置和同格散料，增加多箱移除 0 号占位对照。dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release -p:T02=true 零警告零错误，脚本语法、git diff --check 通过。

### 2027-01-01 12:33 · M2.2c2d3 BinReuse 待实测

从 A 两箱和一堆重读，释放九号和旧区域，用 B 同处两箱、覆盖铜标记、封存 50 步后保存。 ./tests/EndlessGalaxy/run.ps1 -Case BinReuse -Save "$env:TEMP/ovoni-endless-galaxy-7adf92bc-b72d-4876-9404-868a67f6d29d/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 12:34 · M2.2c2d3 BinReuse 进行中

%TEMP%/ovoni-endless-galaxy-13c0fa54-547c-42d9-a33c-193f4b4a108d/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 12:35 · M2.2c2d3 BinReuse 待复测

%TEMP%/ovoni-endless-galaxy-13c0fa54-547c-42d9-a33c-193f4b4a108d/。第一批在检查测试名称时退出，case.txt 实为 Binreuse，调用前的 ToTitleCase 丢失词中大写，未进入地表操作。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。按 ValidateSet 的规范拼写映射大小写并测试旧名称和新名称。

### 2027-01-01 12:35 · M2.2c2d3 BinReuse 待实测

修复命名，已按脚本参数段检查默认和全部枚举名原始、小写、大写三种输入，重试释放满载 A 和 B 复用。 ./tests/EndlessGalaxy/run.ps1 -Case BinReuse -Save "$env:TEMP/ovoni-endless-galaxy-7adf92bc-b72d-4876-9404-868a67f6d29d/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 12:35 · M2.2c2d3 BinReuse 进行中

%TEMP%/ovoni-endless-galaxy-cc7c4cc7-8b55-4ccf-a9ac-9f25bffe24b2/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 12:37 · M2.2c2d3 BinReuse 通过

%TEMP%/ovoni-endless-galaxy-cc7c4cc7-8b55-4ccf-a9ac-9f25bffe24b2/ PASS。A 的两箱加散料原快照 320042 字节未变，释放设置 9190 字节。B 接手编号 9 和 (602,0)，同位置两箱编号 7113991/7113992、7113993/7113994，底格 13 kg 铜，B 快照 320038 字节。冻结 50 步后物理世界 10、目录 2，0 号对照保留。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 12:37 · M2.2c2d3 BinMove 待实测

检查错挂及 3×3 跨星编号占用，恢复 A 到 10 号，两星解冻重冻后保存。 ./tests/EndlessGalaxy/run.ps1 -Case BinMove -Save "$env:TEMP/ovoni-endless-galaxy-cc7c4cc7-8b55-4ccf-a9ac-9f25bffe24b2/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 12:37 · M2.2c2d3 BinMove 进行中

%TEMP%/ovoni-endless-galaxy-d50f1c21-8e72-456e-9397-a95ddebd1b68/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 12:38 · M2.2c2d3 BinMove 通过

%TEMP%/ovoni-endless-galaxy-d50f1c21-8e72-456e-9397-a95ddebd1b68/ PASS。重读释放态匹配，错挂与九类跨星冲突均在写前拒绝。A10 与 B9 同时恢复，十编号、四建筑与六物品热交换均唯一，共 351 kg。两星再冻后各保留 320042 和 320038 字节，手动保存。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 12:38 · M2.2c2d3 BinSwap 待实测

再次读档，先后释放 A、B 并逆向重建，独立模拟后保存两星活动状态。 ./tests/EndlessGalaxy/run.ps1 -Case BinSwap -Save "$env:TEMP/ovoni-endless-galaxy-d50f1c21-8e72-456e-9397-a95ddebd1b68/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 12:39 · M2.2c2d3 BinSwap 进行中

%TEMP%/ovoni-endless-galaxy-4b2b9268-b615-4b3e-a82f-5c759d3e1bea/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 12:40 · M2.2c2d3 BinSwap 通过

%TEMP%/ovoni-endless-galaxy-4b2b9268-b615-4b3e-a82f-5c759d3e1bea/ PASS。再次重读完成 A10、B9 的逆向释放，恢复 A9、B10。分别独立运行 25 正步，活动星地板温度变化，冻结星逐格、箱体与库存字节未变。活动档共 4050 建筑、4 箱、6 件 351 kg，手动保存成功。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 12:40 · M2.2c2d3 BinLoad 待实测

从双星均活动档重读，核对双方设置与 16384 格和物品，先封 B 再封 A。 ./tests/EndlessGalaxy/run.ps1 -Case BinLoad -Save "$env:TEMP/ovoni-endless-galaxy-4b2b9268-b615-4b3e-a82f-5c759d3e1bea/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 12:40 · M2.2c2d3 BinLoad 进行中

%TEMP%/ovoni-endless-galaxy-ea30627b-0ef4-4ab2-92d6-ed12e99246e3/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 12:42 · M2.2c2d3 BinLoad 待复测

%TEMP%/ovoni-endless-galaxy-ea30627b-0ef4-4ab2-92d6-ed12e99246e3/。已写 actual.json，只有四份箱体第 92 字节发生 1 → 0，均长 93。两张星图、16384 个格子、散料、建筑和人员一致。该字节为 !KSelectable.enabled，原生 Storage.OnSpawn 以 is_initializing=true 恢复物件，与记录中的普通读档行为相符。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。针对活动档校验加载前后已知选择组件和实际不可选、动画隐藏。地表版 4 恢复仍检查全部字节。

### 2027-01-01 12:42 · M2.2c2d3 BinSwap 待实测

按 Storage.OnSpawn 预先生成活动档读取期望。保存前要求四件已交货物的隐藏位为 1，预测读取的隐藏位为 0。其余字节不变，另核对四件库存与箱体温差收敛、建造时刻。 ./tests/EndlessGalaxy/run.ps1 -Case BinSwap -Save "$env:TEMP/ovoni-endless-galaxy-d50f1c21-8e72-456e-9397-a95ddebd1b68/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 12:43 · M2.2c2d3 BinSwap 进行中

%TEMP%/ovoni-endless-galaxy-af6863fd-7915-4383-897d-de0119e84f4f/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 12:44 · M2.2c2d3 BinSwap 通过

%TEMP%/ovoni-endless-galaxy-af6863fd-7915-4383-897d-de0119e84f4f/ PASS。两星 25 步后四件内物温差均收敛，A 返航箱的铜从 311.41403 到 310.85715 K。交换和两次暂停校验后仍为 351 kg。已按原生读取行为在保存前生成对照，确认交货态实际为 1。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 12:44 · M2.2c2d3 BinLoad 待实测

复验活动状态重读，对比读取预期和实际两份字节、箱体、格子、散料，检查填充物动画与不可选择。 ./tests/EndlessGalaxy/run.ps1 -Case BinLoad -Save "$env:TEMP/ovoni-endless-galaxy-af6863fd-7915-4383-897d-de0119e84f4f/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 12:45 · M2.2c2d3 BinLoad 进行中

%TEMP%/ovoni-endless-galaxy-a4133991-3cd5-4f2d-9a8b-633141c26e5f/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 12:46 · M2.2c2d3 BinLoad 通过

%TEMP%/ovoni-endless-galaxy-a4133991-3cd5-4f2d-9a8b-633141c26e5f/ PASS。两个活跃世界、4050 建筑、两人、16384 格和物体数据与事先写入的加载预期一致。四件内物均为原生读取状态，动画隐藏且不可选，箱体与物品的四加六热交换和设置均匹配。先封 B 后封 A，保留两次 0 号对照。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 12:46 · M2.2c2d3 Bins 待实测

重新构建地表版 4 单、双箱回归。 ./tests/EndlessGalaxy/run.ps1 -Case Bins -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 12:47 · M2.2c2d3 Bins 进行中

%TEMP%/ovoni-endless-galaxy-af5e07fe-51a4-4ee1-981c-267f12dc927d/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 12:48 · M2.2c2d3 Bins 通过

%TEMP%/ovoni-endless-galaxy-af5e07fe-51a4-4ee1-981c-267f12dc927d/ PASS。单箱与双箱同时通过，原有额外登记、第三格及延迟容量修改被拒。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 12:48 · M2.2c2d3 Rebuild 待实测

复读本次单星档，验证损坏与动作。 ./tests/EndlessGalaxy/run.ps1 -Case Rebuild -Save "$env:TEMP/ovoni-endless-galaxy-af5e07fe-51a4-4ee1-981c-267f12dc927d/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 12:48 · M2.2c2d3 Rebuild 进行中

%TEMP%/ovoni-endless-galaxy-1a6d3211-ca81-4c5c-9dde-5cd3ae2aecb8/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 12:50 · M2.2c2d3 Rebuild 通过

%TEMP%/ovoni-endless-galaxy-1a6d3211-ca81-4c5c-9dde-5cd3ae2aecb8/ PASS。19 项损坏、额外占位、两轮星图操作与 228 kg 质量通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 12:50 · M2.2c2d3 Locker 待实测

复验自动档 40 项拒绝、原生满箱和楼层归属。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/auto_save/input Cycle 8.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 12:51 · M2.2c2d3 Locker 进行中

%TEMP%/ovoni-endless-galaxy-e3b20fdd-cc97-4e72-82f1-27fce3e6a69c/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 12:52 · M2.2c2d3 Locker 通过

%TEMP%/ovoni-endless-galaxy-e3b20fdd-cc97-4e72-82f1-27fce3e6a69c/ PASS。自动档一条时钟历史，容量条改号和内嵌物登记时拒绝，三轮 0 号对照保持。124/3720 字节、库存和登舱通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 12:52 · M2.2c2d3 Reverse 待实测

读取 3 版双星异址档，回归五堆散料与运动，核验跨星 ID 和库存。 ./tests/EndlessGalaxy/run.ps1 -Case Reverse -Save "$env:TEMP/ovoni-endless-galaxy-76c8b044-6788-4813-b3f4-737a5a642b18/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 12:52 · M2.2c2d3 Reverse 进行中

%TEMP%/ovoni-endless-galaxy-4f82f91e-542e-452e-90e5-58fe89400727/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 12:53 · M2.2c2d3 Reverse 通过

%TEMP%/ovoni-endless-galaxy-4f82f91e-542e-452e-90e5-58fe89400727/ PASS。双星五堆、温度与拾取历史、余量和地面监听均验证。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 12:53 · M2.2c2d3 Reswap 待实测

再验证空星冻结档交换和原样铜标记。 ./tests/EndlessGalaxy/run.ps1 -Case Reswap -Save "$env:TEMP/ovoni-endless-galaxy-1838faf4-7786-49bf-b76e-7483268db015/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 12:54 · M2.2c2d3 Reswap 进行中

%TEMP%/ovoni-endless-galaxy-a359b9f1-614d-4961-b102-ee6d50f6c347/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 12:54 · M2.2c2d3 Reswap 通过

%TEMP%/ovoni-endless-galaxy-a359b9f1-614d-4961-b102-ee6d50f6c347/ PASS。地表版 1 双星旧档回读、逆向恢复、铜温度、50 步物理通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 12:54 · M2.2c2d3 Unpack 待实测

无历史的旧版散料读档和两轮解冻。 ./tests/EndlessGalaxy/run.ps1 -Case Unpack -Save "$env:TEMP/ovoni-endless-galaxy-c45ac488-bec5-4b13-810b-15f8b3f88b74/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 12:55 · M2.2c2d3 Unpack 进行中

%TEMP%/ovoni-endless-galaxy-a723a993-ee75-479c-a789-6d2459360af5/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 12:56 · M2.2c2d3 Unpack 通过

%TEMP%/ovoni-endless-galaxy-a723a993-ee75-479c-a789-6d2459360af5/ PASS。版本 2 散料仍可读，履历 0/0/0，属性、质量与落地通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 12:56 · M2.2c2d3 Layout 待实测

回归默认只读探针条件，从专用输入新副本加载 Layout，校验原编号、格子与隔离。 ./tests/EndlessGalaxy/run.ps1 -Case Layout -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 12:56 · M2.2c2d3 Layout 进行中

%TEMP%/ovoni-endless-galaxy-0b0ecb7c-2156-47e0-9233-071efcbf049d/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 12:57 · M2.2c2d3 Layout 通过

%TEMP%/ovoni-endless-galaxy-0b0ecb7c-2156-47e0-9233-071efcbf049d/ PASS。只载入探针，56 DLL，9 行星、无火箭舱、下一编号 9，223744 格七项一致。水生已安装，旧档 aquatic=False。配置、输入、摘要和清理核验通过。

### 2027-01-01 12:57 · M2.2c2d3 验证通过

双星 BinReuse、BinMove、BinSwap、BinLoad 和 Bins、Rebuild、Locker、Reverse、Reswap、Unpack 10 批正式 DLL 一致 8C3CEA06…7C1D。复核输出目录散列、存读前后 JSON、4 箱 6 件共 351 kg、热交换、同格分层、时钟、0 号占位和原生保存防护。自动返航档 3 轮 0 号对照和原生 3720 字节，空星、散料、拾取历史、满箱版本 1～4 通过。Rebuild 回归时 KleiAccount 有一次 SSL 连接重试提示，游戏完成 19 类损坏与晚到占位拒绝、两次星图提交和 228 kg 操作。另跑 Layout 默认只读配置 56 DLL。参数规范化覆盖默认值及 59 种大小写各 3 组。

### 2027-01-01 12:59 · M2.2c2d3 提交前验证通过

git diff --check、git diff --cached --check、./scripts/build.ps1 -List、./scripts/build.ps1 -Mod endless-galaxy -Detailed、dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release（默认及 -p:T02=true）均通过，零警告零错误，正式包六件。链接 288、锚点 148、包内文档与清单核验通过，根 README 的无尽星海暂缺工坊 ID。

### 2027-01-01 12:59 · M2.2c2d4 开始

从 fc5b100 干净工作区开始，复用 BinMove 的双冻结档。T07 时钟验证，B9 活动而 A10 冻结，穿过 4096 秒精度分界和新周期。检查箱龄、累计空闲与历史、退订、库存，重冻后重新载入和恢复。

### 2027-01-01 13:00 · M2.2c2d4 时钟接口

GameClock.AddTime 自然跨 600 秒时先递增 cycle，再依次通知全局与各世界 NewDay。Operational.OnNewDay 结算空闲时长，追加使用率并清空累计。核对 B 两箱回调各一次和一项使用率，A 冻结期间始终无实例。仅读取存档副本，自动保存间隔为 SaveGame 实例字段，长跑期间临时设 0，结束后立即复原。快照时间和箱龄当前只检查非负有限及读档时钟，拟验证早于建档和未来时刻的拒绝。

### 2027-01-01 13:02 · M2.2c2d4 BinClock 待实测

BinClock 探针编译及脚本检查通过。B9 解冻，A10 继续冻结，连续三段各运行 300 正步，核对第 7 周期事件、时钟、两星重冻和手动保存。 ./tests/EndlessGalaxy/run.ps1 -Case BinClock -Save "$env:TEMP/ovoni-endless-galaxy-d50f1c21-8e72-456e-9397-a95ddebd1b68/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 13:02 · M2.2c2d4 BinClock 进行中

%TEMP%/ovoni-endless-galaxy-a8cea853-6d96-467a-8582-ff39661444bb/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 13:04 · M2.2c2d4 BinClock 待复测

%TEMP%/ovoni-endless-galaxy-a8cea853-6d96-467a-8582-ff39661444bb/。BinClock 900 正步时钟完成，B 在 4200.026062 秒两次回调各一次，A 无实例且原快照 320042 字节不变。但专用副本中的母星两人随后死亡，保存前 Dual colony state 因原有人员数量不符而拒绝，未创建检查点。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。核对母星失效原因和先前的生存补给准备，保留两人完整性要求后重试。

### 2027-01-01 13:05 · M2.2c2d4 定位与补给

失败日志在 4148.472 秒至第 7 周期前记录两次 Duplicant death Suffocation。出错目录只有 input.sav。用既有 RocketTrial.Provision 在运行前为两人各配一套满氧服，保持自然模拟，加入呼吸、穿戴、存活、余量、母星归属逐段和重读检查。

### 2027-01-01 13:05 · M2.2c2d4 BinClock 待实测

按 T03 生存准备，核对两名复制人满氧服和母星归属、原有建筑。900 正步跨周期后原位封存双星保存。 ./tests/EndlessGalaxy/run.ps1 -Case BinClock -Save "$env:TEMP/ovoni-endless-galaxy-d50f1c21-8e72-456e-9397-a95ddebd1b68/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 13:06 · M2.2c2d4 BinClock 进行中

%TEMP%/ovoni-endless-galaxy-946b778b-1ee6-44a0-baef-0183f648ca8c/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 13:08 · M2.2c2d4 BinClock 通过

%TEMP%/ovoni-endless-galaxy-946b778b-1ee6-44a0-baef-0183f648ca8c/ PASS。B9 仓储跨 6 → 7 周期，2 箱共 2 次回调，箱龄 189.92236 和 184.82349 秒，空闲 8.466797 秒，历史均 1 项。A10 仍为 320042 字节，B9 从 320038 变为 320046。两人呼吸各 100，剩余氧量各 57.008347 kg。时钟 4208.492729，写入双冻结档。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 13:08 · M2.2c2d4 BinWake 待实测

重读双冻结档，验证超前、非数、箱龄或空闲累计早于存档及活动时间超范围的 5 项重算摘要测试，先检查 SaveError。 ./tests/EndlessGalaxy/run.ps1 -Case BinWake -Save "$env:TEMP/ovoni-endless-galaxy-946b778b-1ee6-44a0-baef-0183f648ca8c/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 13:09 · M2.2c2d4 BinWake 进行中

%TEMP%/ovoni-endless-galaxy-139f0865-f2c5-4d45-9018-e27d9e5f4676/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 13:10 · M2.2c2d4 BinWake 待复测

%TEMP%/ovoni-endless-galaxy-139f0865-f2c5-4d45-9018-e27d9e5f4676/。用 4208.492729 秒重读档和冻结于 4028.567902 的 A，重算摘要后 3 项不合理时间通过了 SaveError。偏移 162 时刻超前 1 秒、319865 箱龄及 319877 空闲累计超过冻结时刻 1 秒。非数时刻和 601 秒活动时长均已拒绝。只运行预检并还原数据，未将无效状态保存。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。快照时钟限定到本局当前时刻。读取箱体按快照时刻上限验证年龄和累计，不允许用冻结期间的时间放宽条件。

### 2027-01-01 13:10 · M2.2c2d4 时间修复

正式 PlanetSnapshot 使用 GameClock.GetTimeAsDouble 检查快照时刻，向 ArchivedLocker 传入捕获时刻的原生单精度值，校验箱龄和累计空闲。实物捕获和独立读写仍按当前时钟校验。正式与写入探针构建通过。

### 2027-01-01 13:11 · M2.2c2d4 BinWake 待实测

原失败输入全新副本，5 项时间损坏全部测试手动与自动拒绝，恢复 A、B，验证 4 箱时间与取整。 ./tests/EndlessGalaxy/run.ps1 -Case BinWake -Save "$env:TEMP/ovoni-endless-galaxy-946b778b-1ee6-44a0-baef-0183f648ca8c/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 13:11 · M2.2c2d4 BinWake 进行中

%TEMP%/ovoni-endless-galaxy-012f8a51-8dc7-4a84-9473-8ee9be7cfd1c/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 13:12 · M2.2c2d4 BinWake 通过

%TEMP%/ovoni-endless-galaxy-012f8a51-8dc7-4a84-9473-8ee9be7cfd1c/ PASS。5 项非法时刻和累计值均拒绝保存及恢复，完整快照恢复并复冻。A 箱龄 9.897705078125 秒在新时钟上取最近可表示值 9.89794921875 秒，偏差为 0.000244140625，第二件和两件 B 均无差，A 第二次恢复一致。余下字节、两星热交换和库存、呼吸余量检查通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 13:12 · M2.2c2d4 BinClock 待实测

正式修复构建从 BinMove 开始复验 900 正步和 B 新周期回调。 ./tests/EndlessGalaxy/run.ps1 -Case BinClock -Save "$env:TEMP/ovoni-endless-galaxy-d50f1c21-8e72-456e-9397-a95ddebd1b68/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 13:13 · M2.2c2d4 BinClock 进行中

%TEMP%/ovoni-endless-galaxy-963ccc0f-a66c-456e-b8aa-d2c61da847a0/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 13:14 · M2.2c2d4 BinClock 待复测

%TEMP%/ovoni-endless-galaxy-963ccc0f-a66c-456e-b8aa-d2c61da847a0/。修复版 BinClock 通过 900 步，两名人员状态正常，B 的周期事件两次正常。随后封 B 时发现 KPrefabID.NextUniqueID 变化，尚未另存，保留同输入上批通过记录。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。追踪暂停帧中编号申请者、时刻、对象与原生保存根，复核是否移除动作引起。

### 2027-01-01 13:15 · M2.2c2d4 BinClock 待实测

临时跟踪第三段暂停期 KPrefabID.GetUniqueID 调用栈和 KPrefabIDTracker.Register 的实例，保留计数器严格相等断言。 ./tests/EndlessGalaxy/run.ps1 -Case BinClock -Save "$env:TEMP/ovoni-endless-galaxy-d50f1c21-8e72-456e-9397-a95ddebd1b68/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 13:16 · M2.2c2d4 BinClock 进行中

%TEMP%/ovoni-endless-galaxy-e7e41c4a-856e-451d-98ad-cf32a154acba/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 13:18 · M2.2c2d4 BinClock 通过

%TEMP%/ovoni-endless-galaxy-e7e41c4a-856e-451d-98ad-cf32a154acba/ PASS。同秒 4208.459395，临时编号跟踪批次第 1034 → 1043 帧封存时计数 7114723 → 7114723，只有对照编号 0 登记，随后 25 暂停帧没有新号，尚待定位原批变化。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 13:18 · M2.2c2d4 BinClock 待实测

定位批次。每 10 正步取一次暂停样本，每次另看 10 个暂停帧，合计 90 处。核对 0 号占位和暂停时原生后台是否消耗编号。 ./tests/EndlessGalaxy/run.ps1 -Case BinClock -Save "$env:TEMP/ovoni-endless-galaxy-d50f1c21-8e72-456e-9397-a95ddebd1b68/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 13:19 · M2.2c2d4 BinClock 待实测

上次探针编译 CS0136，临时编号初值与起始时刻重名，未启动游戏。改用 initialId 后重试 90 个暂停采样点。 ./tests/EndlessGalaxy/run.ps1 -Case BinClock -Save "$env:TEMP/ovoni-endless-galaxy-d50f1c21-8e72-456e-9397-a95ddebd1b68/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 13:20 · M2.2c2d4 BinClock 进行中

%TEMP%/ovoni-endless-galaxy-99ba65c8-e7e5-4d62-a2a2-677d0395906d/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 13:22 · M2.2c2d4 BinClock 通过

%TEMP%/ovoni-endless-galaxy-99ba65c8-e7e5-4d62-a2a2-677d0395906d/ PASS。90 组暂停点、900 个额外暂停帧均未发现新编号。计数 7114723 前后一致，跨日回调与保存通过，暂停帧唯一一次登记来自测试对照 0。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 13:22 · M2.2c2d4 BinClock 待实测

正式修复构建从 BinMove 开始复验 900 正步和 B 新周期回调。 ./tests/EndlessGalaxy/run.ps1 -Case BinClock -Save "$env:TEMP/ovoni-endless-galaxy-d50f1c21-8e72-456e-9397-a95ddebd1b68/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 13:23 · M2.2c2d4 BinClock 进行中

%TEMP%/ovoni-endless-galaxy-dc7a0e95-4487-452a-ab9d-ef448b725c83/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 13:24 · M2.2c2d4 BinClock 通过

%TEMP%/ovoni-endless-galaxy-dc7a0e95-4487-452a-ab9d-ef448b725c83/ PASS。三段各 300 步通过，B 两个满箱各处理 1 次周期事件，A 两箱全程冻结，保存双星。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 13:24 · M2.2c2d4 BinWake 待实测

重读修复版 900 步档，再验早于创建、超前和非数时刻与累计、生命周期。 ./tests/EndlessGalaxy/run.ps1 -Case BinWake -Save "$env:TEMP/ovoni-endless-galaxy-dc7a0e95-4487-452a-ab9d-ef448b725c83/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 13:25 · M2.2c2d4 BinWake 进行中

%TEMP%/ovoni-endless-galaxy-2ce88c9d-b9ca-4c38-8378-7873a4f6fb8c/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 13:26 · M2.2c2d4 BinWake 通过

%TEMP%/ovoni-endless-galaxy-2ce88c9d-b9ca-4c38-8378-7873a4f6fb8c/ PASS。5 项时间拒绝，A 时钟历史 0、B 历史 1。箱龄单精度检查及余下数据全字节通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 13:26 · M2.2c2d4 BinMove 待实测

回归释放态绑定、时间检查与异址恢复。 ./tests/EndlessGalaxy/run.ps1 -Case BinMove -Save "$env:TEMP/ovoni-endless-galaxy-cc7c4cc7-8b55-4ccf-a9ac-9f25bffe24b2/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 13:26 · M2.2c2d4 BinMove 进行中

%TEMP%/ovoni-endless-galaxy-ef5c2b17-6002-478b-8e57-ffc06bc4432d/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 13:27 · M2.2c2d4 BinMove 通过

%TEMP%/ovoni-endless-galaxy-ef5c2b17-6002-478b-8e57-ffc06bc4432d/ PASS。重读 4 版释放态，双方 4 箱 6 件重建，9 种重复和错挂均拒绝。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 13:27 · M2.2c2d4 Rebuild 待实测

复读本次单星档，验证损坏与动作。 ./tests/EndlessGalaxy/run.ps1 -Case Rebuild -Save "$env:TEMP/ovoni-endless-galaxy-af5e07fe-51a4-4ee1-981c-267f12dc927d/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 13:28 · M2.2c2d4 Rebuild 进行中

%TEMP%/ovoni-endless-galaxy-3ec48c4c-6c89-4504-b132-b898018897f8/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 13:29 · M2.2c2d4 Rebuild 通过

%TEMP%/ovoni-endless-galaxy-3ec48c4c-6c89-4504-b132-b898018897f8/ PASS。19 项损坏、额外占位、两轮星图操作与 228 kg 质量通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 13:29 · M2.2c2d4 Locker 待实测

复验自动档 40 项拒绝、原生满箱和楼层归属。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/auto_save/input Cycle 8.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 13:29 · M2.2c2d4 Locker 进行中

%TEMP%/ovoni-endless-galaxy-d794f155-4a27-46a9-9b23-a916d79c10a4/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 13:30 · M2.2c2d4 Locker 通过

%TEMP%/ovoni-endless-galaxy-d794f155-4a27-46a9-9b23-a916d79c10a4/ PASS。自动档一条时钟历史，容量条改号和内嵌物登记时拒绝，三轮 0 号对照保持。124/3720 字节、库存和登舱通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 13:30 · M2.2c2d4 Reverse 待实测

读取 3 版双星异址档，回归五堆散料与运动，核验跨星 ID 和库存。 ./tests/EndlessGalaxy/run.ps1 -Case Reverse -Save "$env:TEMP/ovoni-endless-galaxy-76c8b044-6788-4813-b3f4-737a5a642b18/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 13:31 · M2.2c2d4 Reverse 进行中

%TEMP%/ovoni-endless-galaxy-46275bd5-f680-4c48-90f6-508d85b3d6d2/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 13:32 · M2.2c2d4 Reverse 通过

%TEMP%/ovoni-endless-galaxy-46275bd5-f680-4c48-90f6-508d85b3d6d2/ PASS。双星五堆、温度与拾取历史、余量和地面监听均验证。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 13:32 · M2.2c2d4 Reswap 待实测

再验证空星冻结档交换和原样铜标记。 ./tests/EndlessGalaxy/run.ps1 -Case Reswap -Save "$env:TEMP/ovoni-endless-galaxy-1838faf4-7786-49bf-b76e-7483268db015/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 13:32 · M2.2c2d4 Reswap 进行中

%TEMP%/ovoni-endless-galaxy-3a6a7db1-2332-40a4-b555-f2055da5c658/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 13:33 · M2.2c2d4 Reswap 通过

%TEMP%/ovoni-endless-galaxy-3a6a7db1-2332-40a4-b555-f2055da5c658/ PASS。地表版 1 双星旧档回读、逆向恢复、铜温度、50 步物理通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 13:33 · M2.2c2d4 Unpack 待实测

无历史的旧版散料读档和两轮解冻。 ./tests/EndlessGalaxy/run.ps1 -Case Unpack -Save "$env:TEMP/ovoni-endless-galaxy-c45ac488-bec5-4b13-810b-15f8b3f88b74/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 13:34 · M2.2c2d4 Unpack 进行中

%TEMP%/ovoni-endless-galaxy-b20dc045-e87e-4879-b87f-f95c9ae03bce/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 13:35 · M2.2c2d4 Unpack 通过

%TEMP%/ovoni-endless-galaxy-b20dc045-e87e-4879-b87f-f95c9ae03bce/ PASS。版本 2 散料仍可读，履历 0/0/0，属性、质量与落地通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 13:36 · M2.2c2d4 验证通过

正式 DLL A0E4E3C6…F7CB 同版 9 批 PASS。BinClock 从原始双星档自然推进 900 步，A 冻结、B 累计一条历史。BinWake 新旧两个输入均通过 5 项时间拒绝、手动自动阻止各 10 次、双星共 351 kg 和再次恢复。A 单精度最大舍入 1/4096 秒，其余字节相同。BinMove、Rebuild、Locker、Reverse、Reswap、Unpack 覆盖地表版本 1～4 和释放态重读。Locker 仍有急救室及 3518867699 清单提示。此前编号变化经两次跟踪和一次无跟踪正常复验均未再出现，未归因。dotnet run --project tests/EndlessGalaxy/TerrainChecks -c Release 两配置各 135 种子、47 项拒绝及重试通过。

### 2027-01-01 13:37 · M2.2c2d4 提交前验证通过

git diff --check、git diff --cached --check、./scripts/build.ps1 -List、./scripts/build.ps1 -Mod endless-galaxy -Detailed、dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release（默认及 -p:T02=true）均通过，零警告零错误，正式包六件。链接 292、锚点 151、包内文档与清单核验通过，根 README 的无尽星海暂缺工坊 ID。

### 2027-01-01 13:37 · M2.2c3a 开始

从 84271d3 干净工作区开始，T07 管网对照。在无平台无工作封闭星的新副本上放置基础液管、气管，按原生连接表、热交换、准入、管内质量和病菌、存档与重读逐项测量。先验证可独立还原的封闭网络。

### 2027-01-01 13:41 · M2.2c3a 原生接口

release 766861 的普通气管、液管均使用 Conduit，结构温度就绪后才 AddToNetworks 和 Connect。KAnimGraphTileVisualizer 存连接掩码，实物层与图层分离。Game.Update 在暂停时仍更新两种 UtilityNetworkManager，发生变化会整表重建 ConduitFlow 的温度与病菌句柄。原生内容另存格号、元素、质量、温度、病菌哈希与数量。Conduit.OnCleanUp 会调用 EmptyConduit 向地表排放，需先完整取出管内物并断言零排放。

### 2027-01-01 13:43 · M2.2c3a 探针接通

Pipes 从 Menu/Freeze 的第 9 星解冻，拟在真空四格上叠放折线基础液管与气管各四段，含空段、带菌和满管，记录两层登记、可见和实物连接、流表、管壳、其他世界与原生重读。PipeLoad 拟标记排空再撤消、取出内容移除管线并截取格写入，复测空星封存。写入探针构建零警告零错误，PowerShell、63 名称和 diff 检查通过。

### 2027-01-01 13:43 · M2.2c3a Pipes 待实测

四格同址两种管道，检查热交换、连接和实物登记，填充后 25 正步，保存。 ./tests/EndlessGalaxy/run.ps1 -Case Pipes -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 13:44 · M2.2c3a Pipes 进行中

%TEMP%/ovoni-endless-galaxy-fa0d90e2-6487-48df-bbc8-38c2a1251753/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 13:46 · M2.2c3a Pipes 启动失败

%TEMP%/ovoni-endless-galaxy-fa0d90e2-6487-48df-bbc8-38c2a1251753/。Harmony 把类内 Prepare(world, folder) 识别成补丁准备方法，期望 bool，载入阶段退出 1。未进入存档。脚本已排除临时文件，输入及配置一致。另核对本地 camera-zoom 仍已启用。

### 2027-01-01 13:46 · M2.2c3a Pipes 待实测

Prepare 更名 CreatePipes，重跑原生 4+4 段测试。 ./tests/EndlessGalaxy/run.ps1 -Case Pipes -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 13:46 · M2.2c3a Pipes 进行中

%TEMP%/ovoni-endless-galaxy-0caa0e0c-e505-4033-94f5-0f6c5fc018f5/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 13:49 · M2.2c3a Pipes Steam 清单延迟

%TEMP%/ovoni-endless-galaxy-0caa0e0c-e505-4033-94f5-0f6c5fc018f5/ 启动停在 CheckShaderDepotManifest 已超两分钟。上批 AutoCloud complete、Upload complete，核验上批退出、无游戏或更新、标记和脚本仍在，再按速查正常重启 Steam。

### 2027-01-01 13:52 · M2.2c3a Pipes 通过

%TEMP%/ovoni-endless-galaxy-0caa0e0c-e505-4033-94f5-0f6c5fc018f5/ PASS。A9 同格液气管各 4 段，11 外部包位置不变。25 步后两组热交换，满管菌量 19913/19771，8 项不支持对象拒绝，原生手动档 1270354 字节。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 13:52 · M2.2c3a PipeLoad 待实测

重读原生管道、排空工单、无排放移除、再封存。 ./tests/EndlessGalaxy/run.ps1 -Case PipeLoad -Save "$env:TEMP/ovoni-endless-galaxy-0caa0e0c-e505-4033-94f5-0f6c5fc018f5/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 13:53 · M2.2c3a PipeLoad 进行中

%TEMP%/ovoni-endless-galaxy-d55c113c-8b74-416c-bf1e-495e11fdb302/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 13:54 · M2.2c3a PipeLoad 通过

%TEMP%/ovoni-endless-galaxy-d55c113c-8b74-416c-bf1e-495e11fdb302/ PASS。原生重读和 8 段实物指纹 FAC0EBEE…0B78 逐字节一致。排空触发 PendingChore EmptyStorage#3443，取消后仍与原指纹一致。移除 8 段，0 次地表写入，11 个外部管段原位，核验空星再封存、退出配置与来源。另见 PLib 位移信标工坊版本差异提示。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 13:55 · M2.2c3a 断言补齐

将上批已观测的排空工单、无源汇流向、空段和移除后整包、端点状态设为显式断言。确认 AddRemoveSubstance 最终经 ModifyCell。写入探针构建通过，旧用例的检查点和产物分类核对通过，63 名称大小写及默认只读入口通过。

### 2027-01-01 13:55 · M2.2c3a Pipes 待实测

收紧空管完整结构、无流向及工单数量断言，复测同格管网原生保存。 ./tests/EndlessGalaxy/run.ps1 -Case Pipes -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 13:56 · M2.2c3a Pipes 进行中

%TEMP%/ovoni-endless-galaxy-25fc7004-b62b-495e-89c2-05858cd8dd04/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 13:57 · M2.2c3a Pipes 通过

%TEMP%/ovoni-endless-galaxy-25fc7004-b62b-495e-89c2-05858cd8dd04/ PASS。两层 4+4 段同格，空管、满管、部分装载、带菌、温差、无源汇和流向均通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 13:57 · M2.2c3a PipeLoad 待实测

从收紧断言后的 Pipes 重读，复核排空工单计数和空管完整结构。 ./tests/EndlessGalaxy/run.ps1 -Case PipeLoad -Save "$env:TEMP/ovoni-endless-galaxy-25fc7004-b62b-495e-89c2-05858cd8dd04/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 13:57 · M2.2c3a PipeLoad 进行中

%TEMP%/ovoni-endless-galaxy-ff6f19c7-1126-4347-957c-7c0e9490063b/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 13:58 · M2.2c3a PipeLoad 通过

%TEMP%/ovoni-endless-galaxy-ff6f19c7-1126-4347-957c-7c0e9490063b/ PASS。重读一致；排空工单 0→1→0，8 个流表槽清空且无端点残留，零排放，其他星管段保持，空星可再封存。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 13:58 · M2.2c3a BinSwap 待实测

回归旧版双星满箱检查点来源、读入比对和另存清单。 ./tests/EndlessGalaxy/run.ps1 -Case BinSwap -Save "$env:TEMP/ovoni-endless-galaxy-d50f1c21-8e72-456e-9397-a95ddebd1b68/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 13:59 · M2.2c3a BinSwap 进行中

%TEMP%/ovoni-endless-galaxy-60cb80a5-997d-4e20-9d25-41a0a506e770/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 14:00 · M2.2c3a BinSwap 通过

%TEMP%/ovoni-endless-galaxy-60cb80a5-997d-4e20-9d25-41a0a506e770/ PASS。双星满箱从 BinMove 检查点重读后反向换址和写盘通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 14:00 · M2.2c3a BinLoad 待实测

回归旧双星满箱末批只读输入。 ./tests/EndlessGalaxy/run.ps1 -Case BinLoad -Save "$env:TEMP/ovoni-endless-galaxy-60cb80a5-997d-4e20-9d25-41a0a506e770/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 14:01 · M2.2c3a BinLoad 进行中

%TEMP%/ovoni-endless-galaxy-156c34e8-15a3-49ec-af41-da850dcc792f/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 14:02 · M2.2c3a BinLoad 通过

%TEMP%/ovoni-endless-galaxy-156c34e8-15a3-49ec-af41-da850dcc792f/ PASS。BinSwap 活动档重读、身份、库存和封存均通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 14:03 · M2.2c3a 验证通过

按原生对照补充测试入口与速查。探针收紧后 Pipes 和 PipeLoad 的指纹 A6F60035…7324 相同。两轮独立新建之间仅 GameClock 不同，分别 3961.81753540039、3961.65090942383 秒，管段响应相同。复查本步 6 批 PASS，4 批最终探针含旧 BinSwap 与 BinLoad，输入副本、输出清单、其他星 11 管段（含空段）、手动档指纹、退出与配置核验通过。

### 2027-01-01 14:04 · M2.2c3a 提交前验证通过

git diff --check、git diff --cached --check、./scripts/build.ps1 -List、./scripts/build.ps1 -Mod endless-galaxy -Detailed、dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release（默认及 -p:T02=true）均通过，零警告零错误，正式包六件。链接 296、锚点 154、包内文档与清单核验通过，根 README 的无尽星海暂缺工坊 ID。

### 2027-01-01 14:04 · M2.2c3b 开始

从 1021fc5 干净工作区开始。T07 基础气液管独立记录，限完整且无源汇的普通管网，原生 Pipes 手动档新副本作对照。先覆盖实物与预制体校验、连接、管内物与病菌、逐段移除与恢复、封存前负例和跨网影响。

### 2027-01-01 14:07 · M2.2c3b 原生状态核对

对照 U60-766861。ConduitFlow.SOAInfo 清表前同步温度与病菌整数，重建时按管内物质分配新的温度和病菌数据。病菌模拟依赖增长规则、分配时质量和累计小数，SetData(ref contents) 只跟进病菌种类、数量和部分规则。KCompactedVector.SetData 可在新句柄上还原其余数据。UtilityConnections 与 FlowDirections 的四向枚举位序不同，须逐向比对。

### 2027-01-01 14:10 · M2.2c3b 公共结构检查

从 LockerSupport 和 ArchivedLocker 提取 BuildingSupport，复用完整组件、建材、登记、无工单、健康状态、结构温度和按旧编号重建逻辑，增加热交换载荷与建筑引用一致性检查。./scripts/build.ps1 -Mod endless-galaxy -Detailed 零警告零错误，git diff --check 通过。

### 2027-01-01 14:13 · M2.2c3b 显式记录接通

ArchivedPipe、PipeSupport、PipeContents、PipeTransfer 已能校验预制体、实物、双向连接、局部索引、建材、时间与病菌，按格重建。首次构建 CS0472 定位到游戏 Action 枚举遮蔽 System.Action，字段已显式限定。复建零警告零错误。未接入封存。

### 2027-01-01 14:15 · M2.2c3b PipeCopy 待实测

PipeCopy 构建零警告零错误，64 用例三种大小写和默认模式、UTF-8、脚本语法与 diff 通过。首批验证热交换登记、原生保存字节、载荷损坏、排空、无排放、连续两次原址重建和正步病菌。 ./tests/EndlessGalaxy/run.ps1 -Case PipeCopy -Save "$env:TEMP/ovoni-endless-galaxy-25fc7004-b62b-495e-89c2-05858cd8dd04/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 14:16 · M2.2c3b PipeCopy 进行中

%TEMP%/ovoni-endless-galaxy-7b77a36b-c321-4a5e-a677-46ccc2939a65/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 14:17 · M2.2c3b PipeCopy 通过

%TEMP%/ovoni-endless-galaxy-7b77a36b-c321-4a5e-a677-46ccc2939a65/ PASS。8 段两轮原址重建，实物的原生保存 24288 字节与显式记录 538 字节分别精确重现。35 项拒绝，25 步后水 316.518 K、19844 个病菌、余数 −0.442307，氧 289.3755 K、19544 个病菌、余数 −0.097169876。两次暂停的下一个编号分别保持 7113986、7113987。0 排放，原星 11 管段未变。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 14:20 · M2.2c3b PipeCopy 待实测

补充末段替换层与滞留内容阻止、同层断开、四段环与五段十字、刚装填的分配状态。正式版校验病菌温度句柄。正式与探针构建、65 名称和 diff 通过。 ./tests/EndlessGalaxy/run.ps1 -Case PipeCopy -Save "$env:TEMP/ovoni-endless-galaxy-25fc7004-b62b-495e-89c2-05858cd8dd04/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 14:20 · M2.2c3b PipeCopy 进行中

%TEMP%/ovoni-endless-galaxy-1b09abb7-d1dd-4860-83d5-8547f2df3677/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 14:21 · M2.2c3b PipeCopy 通过

%TEMP%/ovoni-endless-galaxy-1b09abb7-d1dd-4860-83d5-8547f2df3677/ PASS。两轮原址重建、损坏记录、现场占用和不同拓扑的直接装填重建与清理通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 14:21 · M2.2c3b PipePhysics 待实测

同源原生管道完整保留 25 正步，实测原生状态对照。 ./tests/EndlessGalaxy/run.ps1 -Case PipePhysics -Save "$env:TEMP/ovoni-endless-galaxy-25fc7004-b62b-495e-89c2-05858cd8dd04/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 14:22 · M2.2c3b PipePhysics 进行中

%TEMP%/ovoni-endless-galaxy-67ffcaf0-6530-4445-b7d0-9d8cecc02b0a/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 14:22 · M2.2c3b PipePhysics 通过

%TEMP%/ovoni-endless-galaxy-67ffcaf0-6530-4445-b7d0-9d8cecc02b0a/ PASS。原生 25 步温度与病菌对照完成，另比对两批 pipe-physics.json。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 14:23 · M2.2c3b 同源物理对照通过

PipeCopy 与 PipePhysics 同一手动档复本各 25 正步。8 段温度、病菌整数与余数、分配数据等 pipe-physics.json 同为 688E371E2A6C74E1ABB6E1EF3ABC446297CA7427214426555647703EB7E318B2。37 项拒绝，含末段两种占位。另测断开的单气管、四段环和五段十字，直接装填后分配数据仍为 Vacuum/0。重建 10 段显式 770、原生 30380 字节均一致，零地表排放。

### 2027-01-01 14:23 · M2.2c3b Locker 待实测

公共建筑检查回归。计入储存物误登记后重验自动档，拒绝与三轮保存数据对照。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/auto_save/input Cycle 8.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 14:23 · M2.2c3b Locker 进行中

%TEMP%/ovoni-endless-galaxy-d13c7775-63c0-45d5-9fbe-f8366806371a/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 14:25 · M2.2c3b Locker 待复测

%TEMP%/ovoni-endless-galaxy-d13c7775-63c0-45d5-9fbe-f8366806371a/。自动档 Locker 在 LockerPayloadProbe.CheckRejected 把工作进度故障注入 Storage 后，BuildingSupport.CheckIdle 正常阻止移除，但信息从 Locker has work progress 变为小写 locker，WriteProbe.Reject 的 Ordinal 前缀不匹配。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。恢复完整原有错误文案，保留既有探针断言，先重跑同源 Locker 再跑其他箱体和管网。

### 2027-01-01 14:26 · M2.2c3b 工作进度诊断修复

还原原有 Locker 开头的工作进度和修饰项文案、热交换失败上下文，保留大小写严格检查。另按原生定义校验实物、可见和替换三层类型，避免未知层索引参与转移。正式构建零警告零错误。

### 2027-01-01 14:26 · M2.2c3b Locker 待实测

检查工作进度拒绝原文，复测原失败自动档。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-88d06662-b23d-45fc-9f22-6e4802ca824d/auto_save/input Cycle 8.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 14:27 · M2.2c3b Locker 进行中

%TEMP%/ovoni-endless-galaxy-ee2705bd-c0ca-4bac-833d-38133305285f/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 14:29 · M2.2c3b Locker 启动延迟

%TEMP%/ovoni-endless-galaxy-ee2705bd-c0ca-4bac-833d-38133305285f/ 启动时停在 CheckShaderDepotManifest 137 秒，上批已完成云同步，复核后 Steam 自行创建游戏进程。延用原脚本。

### 2027-01-01 14:30 · M2.2c3b Locker 通过

%TEMP%/ovoni-endless-galaxy-ee2705bd-c0ca-4bac-833d-38133305285f/ PASS。自动档保留一条时钟历史，内嵌物被独立登记时拒绝。显式 124 字节、原生 3720 字节完整，重新放出库存和登舱通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 14:30 · M2.2c3b PipeCopy 待实测

按正式层定义检查，重跑同源原址两轮和复杂管网。 ./tests/EndlessGalaxy/run.ps1 -Case PipeCopy -Save "$env:TEMP/ovoni-endless-galaxy-25fc7004-b62b-495e-89c2-05858cd8dd04/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 14:31 · M2.2c3b PipeCopy 进行中

%TEMP%/ovoni-endless-galaxy-91c20816-216d-4135-b679-02bba2cc421d/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 14:32 · M2.2c3b PipeCopy 通过

%TEMP%/ovoni-endless-galaxy-91c20816-216d-4135-b679-02bba2cc421d/ PASS。两轮原址重建、损坏记录、现场占用和不同拓扑的直接装填重建与清理通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 14:32 · M2.2c3b PipePhysics 待实测

同源原生管道完整保留 25 正步，实测原生状态对照。 ./tests/EndlessGalaxy/run.ps1 -Case PipePhysics -Save "$env:TEMP/ovoni-endless-galaxy-25fc7004-b62b-495e-89c2-05858cd8dd04/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 14:32 · M2.2c3b PipePhysics 进行中

%TEMP%/ovoni-endless-galaxy-5a863c27-0095-4294-bbf0-13bd66ec8986/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 14:33 · M2.2c3b PipePhysics 通过

%TEMP%/ovoni-endless-galaxy-5a863c27-0095-4294-bbf0-13bd66ec8986/ PASS。原生 25 步温度与病菌对照完成，另比对两批 pipe-physics.json。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 14:33 · M2.2c3b Locker 待实测

公共建筑检查回归。重验带目录手动返航档的状态、拒绝与恢复。 ./tests/EndlessGalaxy/run.ps1 -Case Locker -Save "$env:TEMP/ovoni-endless-galaxy-adb05941-af33-4dee-8dc8-28f617d5f501/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 14:34 · M2.2c3b Locker 进行中

%TEMP%/ovoni-endless-galaxy-978d4816-7b96-42ee-93ef-95af35770b35/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 14:34 · M2.2c3b Locker 通过

%TEMP%/ovoni-endless-galaxy-978d4816-7b96-42ee-93ef-95af35770b35/ PASS。手动档原生 3716 字节与显式 120 字节。仅 T04 已核实的太空单格归一，库存与平台完整。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 14:34 · M2.2c3b Bins 待实测

公共建筑检查回归。增加对已销毁的保存根和额外占用格检查。重跑单箱和两箱，共享格子的建筑与散料分层验证，生成四版手动档。正式和探针构建通过。 ./tests/EndlessGalaxy/run.ps1 -Case Bins -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 14:35 · M2.2c3b Bins 进行中

%TEMP%/ovoni-endless-galaxy-7c4f38c9-7c6a-44f6-bf00-636c846e3ddf/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 14:36 · M2.2c3b Bins 通过

%TEMP%/ovoni-endless-galaxy-7c4f38c9-7c6a-44f6-bf00-636c846e3ddf/ PASS。单箱无散料与双箱一堆均通过。额外登记、额外占用、待配送与晚到容量变更被拒。原件、时钟和保存根清理完整。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 14:36 · M2.2c3b Rebuild 待实测

公共建筑检查回归。从四版手动档读回，复验带摘要损坏和新增的晚到占位，第二次用原生星图菜单提交封存与恢复并在操作期间关图。 ./tests/EndlessGalaxy/run.ps1 -Case Rebuild -Save "$env:TEMP/ovoni-endless-galaxy-7c4f38c9-7c6a-44f6-bf00-636c846e3ddf/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 14:36 · M2.2c3b Rebuild 进行中

%TEMP%/ovoni-endless-galaxy-614cfcae-4476-46d2-ae78-a126c7388cd8/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 14:37 · M2.2c3b Rebuild 通过

%TEMP%/ovoni-endless-galaxy-614cfcae-4476-46d2-ae78-a126c7388cd8/ PASS。19 项损坏以及晚到的箱体上格占用均拒绝，星图两次点击及重复提交、关图、恢复暂停数、物理和放出通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 14:37 · M2.2c3b BinSwap 待实测

公共建筑检查回归。回归旧版双星满箱检查点来源、读入比对和另存清单。 ./tests/EndlessGalaxy/run.ps1 -Case BinSwap -Save "$env:TEMP/ovoni-endless-galaxy-d50f1c21-8e72-456e-9397-a95ddebd1b68/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 14:38 · M2.2c3b BinSwap 进行中

%TEMP%/ovoni-endless-galaxy-b97713a3-4ca9-44c1-b8d5-c04db93a09b2/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 14:39 · M2.2c3b BinSwap 通过

%TEMP%/ovoni-endless-galaxy-b97713a3-4ca9-44c1-b8d5-c04db93a09b2/ PASS。双星满箱从 BinMove 检查点重读后反向换址和写盘通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 14:39 · M2.2c3b BinLoad 待实测

公共建筑检查回归。回归旧双星满箱末批只读输入。 ./tests/EndlessGalaxy/run.ps1 -Case BinLoad -Save "$env:TEMP/ovoni-endless-galaxy-b97713a3-4ca9-44c1-b8d5-c04db93a09b2/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 14:39 · M2.2c3b BinLoad 进行中

%TEMP%/ovoni-endless-galaxy-12f84d8b-9338-429d-92d9-52c5b3282d65/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 14:40 · M2.2c3b BinLoad 通过

%TEMP%/ovoni-endless-galaxy-12f84d8b-9338-429d-92d9-52c5b3282d65/ PASS。BinSwap 活动档重读、身份、库存和封存均通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 14:40 · M2.2c3b PipeLoad 待实测

原生独立管网不经显式载荷，复核排空、移除和准入。 ./tests/EndlessGalaxy/run.ps1 -Case PipeLoad -Save "$env:TEMP/ovoni-endless-galaxy-25fc7004-b62b-495e-89c2-05858cd8dd04/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 14:41 · M2.2c3b PipeLoad 进行中

%TEMP%/ovoni-endless-galaxy-9ebec975-37f4-4709-ba76-1d022387fcae/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 14:42 · M2.2c3b PipeLoad 通过

%TEMP%/ovoni-endless-galaxy-9ebec975-37f4-4709-ba76-1d022387fcae/ PASS。原生 8 段保留和移除、工单、空星再封存通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 14:42 · M2.2c3b 验证通过

完成独立管段编解码与原址往返。修复工作进度文案后同版 9 批 PASS，正式 DLL E5442C00…88C4。原生、重建各两轮的 25 步对照文件同一指纹。37 个管段负例、8 段往返两次、10 段直接装填与三种相邻拓扑、原生排空与移除通过。Locker 自动与手动档各三轮 3720/124 和 3716/120 字节，保留原有工作进度拒绝，端点 15402 和 1417 提示与旧两批相同。手动档仅已知单格零质量二氧化碳温度归一。版本 4 Bins、Rebuild、BinSwap、BinLoad 回归通过。脚本 65 种名称三种大小写及默认入口、示例命令、配置恢复、批次指纹与警告核对通过。

### 2027-01-01 14:44 · M2.2c3b 提交前验证通过

git diff --check、git diff --cached --check、./scripts/build.ps1 -List、./scripts/build.ps1 -Mod endless-galaxy -Detailed、dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release（默认及 -p:T02=true）均通过，零警告零错误，正式包六件。链接 304、锚点 156、包内文档与清单核验通过，根 README 的无尽星海暂缺工坊 ID。

### 2027-01-01 14:44 · M2.2c3c 开始

从 8d366f2 干净工作区开始。接入 T07 封闭管道正式封存、保存和恢复。新地表格式兼容 1～4 版，核对同格不同层、与其他物品联合、跨记录编号和接入未适配端点时的准入。

### 2027-01-01 14:48 · M2.2c3c 正式入口接通

地表版本 5 只在有基础管道时使用。沿用旧散料与储存箱列表，允许为空，再写非空管段列表。按实物层和 TileLayer 核对对应物件，检查跨类型和跨星编号、封存后残留的管内物，移除与恢复共用原有暂停及保存保护。版本 4 改成 5 缺少管段数时显式报错。正式构建零警告零错误，diff 检查通过。

### 2027-01-01 14:49 · M2.2c3c PipeLoad 待实测

补中英文玩家说明。./scripts/update-steam-description.ps1 -Mod endless-galaxy 本地预览 4194 字节。探针构建无警告错误。先验证正式准入与排空工作阻止、移除后空星。 ./tests/EndlessGalaxy/run.ps1 -Case PipeLoad -Save "$env:TEMP/ovoni-endless-galaxy-25fc7004-b62b-495e-89c2-05858cd8dd04/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 14:49 · M2.2c3c PipeLoad 进行中

%TEMP%/ovoni-endless-galaxy-a1780e53-e5d3-40a4-922e-65a319a9340a/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 14:51 · M2.2c3c PipeLoad 通过

%TEMP%/ovoni-endless-galaxy-a1780e53-e5d3-40a4-922e-65a319a9340a/ PASS。8 段完好无端点时无阻止。首段标记排空后仅 PendingChore EmptyStorage#3443 和 UnsupportedObject LiquidConduit#7113648，取消后可封存。原生移除无排放。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 14:54 · M2.2c3c 正式验证入口

新增 PipeArchive、PipeWake、PipeReload 与 PipeMixed，复用 CargoProbe 的保护窗口与故障断言、星图菜单、箱体和存读探针。编译通过、69 个用例三种大小写与默认入口、diff 检查通过。强化共格气管在正步的温度和病菌断言。

### 2027-01-01 14:54 · M2.2c3c PipeArchive 待实测

实际网络源汇、额外层、晚到工单阻止，封存 8 段，推进 160 步，写版 5 手动档。 ./tests/EndlessGalaxy/run.ps1 -Case PipeArchive -Save "$env:TEMP/ovoni-endless-galaxy-25fc7004-b62b-495e-89c2-05858cd8dd04/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 14:54 · M2.2c3c PipeArchive 进行中

%TEMP%/ovoni-endless-galaxy-7148aa66-9fe6-409e-a473-9008d5749300/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 14:55 · M2.2c3c PipeArchive 通过

%TEMP%/ovoni-endless-galaxy-7148aa66-9fe6-409e-a473-9008d5749300/ PASS。源汇、额外登记和锁定后排空拒绝，整网移除，8 段封存满 160 步后保存。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 14:55 · M2.2c3c PipeWake 待实测

版 5 冻结档重读，破坏记录并重算摘要、注入目标余料，正常恢复，星图操作，再运行 25 步写活动档。 ./tests/EndlessGalaxy/run.ps1 -Case PipeWake -Save "$env:TEMP/ovoni-endless-galaxy-7148aa66-9fe6-409e-a473-9008d5749300/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 14:56 · M2.2c3c PipeWake 进行中

%TEMP%/ovoni-endless-galaxy-8ca5f07f-60cd-4607-b310-256b284d6ddc/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 14:59 · M2.2c3c PipeWake 待复测

%TEMP%/ovoni-endless-galaxy-8ca5f07f-60cd-4607-b310-256b284d6ddc/。首批 PipeWake 原生重读逐格校验通过，正式补辐射 0 格，探针按有正步的旧样本要求 128 格失败。独立解包上批原始快照的 8192 格辐射全零，活动档重读到封存间没有正步。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。显式断言零辐射样本和零消息，复用相同冻结档重新验证。

### 2027-01-01 14:59 · M2.2c3c PipeWake 待实测

版 5 冻结档重读，破坏记录并重算摘要、注入目标余料，正常恢复，星图操作，再运行 25 步写活动档。 ./tests/EndlessGalaxy/run.ps1 -Case PipeWake -Save "$env:TEMP/ovoni-endless-galaxy-7148aa66-9fe6-409e-a473-9008d5749300/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 15:00 · M2.2c3c PipeWake 进行中

%TEMP%/ovoni-endless-galaxy-1058a28b-8b53-4e9b-a79c-8ded838196e7/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 15:02 · M2.2c3c PipeWake 通过

%TEMP%/ovoni-endless-galaxy-1058a28b-8b53-4e9b-a79c-8ded838196e7/ PASS。纯管网损坏和晚到管内物拒绝，原址两轮恢复、星图入口、冻结和物理恢复及活动手动档均通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 15:02 · M2.2c3c PipeReload 待实测

重读 8 段原生活动档，与满箱和地上散料共格增加 2 段，10 段混合封存 160 步，写版 5 手动档。 ./tests/EndlessGalaxy/run.ps1 -Case PipeReload -Save "$env:TEMP/ovoni-endless-galaxy-1058a28b-8b53-4e9b-a79c-8ded838196e7/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 15:03 · M2.2c3c PipeReload 进行中

%TEMP%/ovoni-endless-galaxy-0d0fb345-0b70-413c-93d7-e71f0ea52539/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 15:04 · M2.2c3c PipeReload 通过

%TEMP%/ovoni-endless-galaxy-0d0fb345-0b70-413c-93d7-e71f0ea52539/ PASS。原生活动管道重读通过，箱体、散料、液管与气管同格握有独立登记，混合冻结后保存。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 15:04 · M2.2c3c PipeMixed 待实测

版 5 混合档重读，跨种类编号冲突与损坏拒绝、恢复、正步热交换和再封存。 ./tests/EndlessGalaxy/run.ps1 -Case PipeMixed -Save "$env:TEMP/ovoni-endless-galaxy-0d0fb345-0b70-413c-93d7-e71f0ea52539/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 15:05 · M2.2c3c PipeMixed 进行中

%TEMP%/ovoni-endless-galaxy-d76625e2-d4e1-46e1-bcdf-8bef0c488baf/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 15:06 · M2.2c3c PipeMixed 待复测

%TEMP%/ovoni-endless-galaxy-d76625e2-d4e1-46e1-bcdf-8bef0c488baf/。我将立即封存的零辐射条件同时用于混合档，PipeMixed 报 Expected zero radiation before first step。PipeReload 构建两箱已分别推进 25 步，独立取样为 8064 格零和顶部 128 格 250，读档按预期补 128 格。PipeWake 重读与原生对照的 8 项建造时刻均按冻结时间后移 41.8564453125 秒，年龄 4.798828125 秒，其余管道和病菌字段一致。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。只对 PipeWake 明确要求零辐射，PipeMixed 按已推进样本要求补 128 格，复用 PipeReload 档新副本。

### 2027-01-01 15:06 · M2.2c3c PipeMixed 待实测

版 5 混合档重读，跨种类编号冲突与损坏拒绝、恢复、正步热交换和再封存。 ./tests/EndlessGalaxy/run.ps1 -Case PipeMixed -Save "$env:TEMP/ovoni-endless-galaxy-0d0fb345-0b70-413c-93d7-e71f0ea52539/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 15:07 · M2.2c3c PipeMixed 进行中

%TEMP%/ovoni-endless-galaxy-8241af10-7f6a-44b6-8f70-f2cdc27e7270/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 15:08 · M2.2c3c PipeMixed 待复测

%TEMP%/ovoni-endless-galaxy-8241af10-7f6a-44b6-8f70-f2cdc27e7270/。混合档 128 格辐射和 23 类损坏、末段残留、10 管段及箱体恢复通过。25 正步气管 305→297.38098 K，4500→4449 菌。再次封存暂停回读全局号 7114993→7114994，首项 CrabEgg (87.50,4.01)，在母星范围，命中严格诊断。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。查原生登记时机与封存写入边界，核实母星变化并增加可复现检查，重读相同副本。

### 2027-01-01 15:09 · M2.2c3c PipeMixed 待实测

保留换物阶段全局编号与原世界核验，在 25 正步后另测 45 个无写入暂停帧，记录母星 CrabEgg 登记调用栈和时序。 ./tests/EndlessGalaxy/run.ps1 -Case PipeMixed -Save "$env:TEMP/ovoni-endless-galaxy-0d0fb345-0b70-413c-93d7-e71f0ea52539/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 15:10 · M2.2c3c PipeMixed 进行中

%TEMP%/ovoni-endless-galaxy-de3e3d34-ab13-414d-a9a7-accd4e24ac00/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 15:11 · M2.2c3c PipeMixed 通过

%TEMP%/ovoni-endless-galaxy-de3e3d34-ab13-414d-a9a7-accd4e24ac00/ PASS。组合载荷拒绝和 4 层同格恢复、温度和病菌更新、重复封存验证通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 15:11 · M2.2c3c 母星产卵取证通过

%TEMP%/ovoni-endless-galaxy-de3e3d34-ab13-414d-a9a7-accd4e24ac00/ 第 234 帧在无封存请求、暂停且时钟 4055.294708251953 时，Game.LateUpdate → BrainScheduler.RenderEveryTick → Brain.UpdateChores → LayEggStates.LayEgg → FertilityMonitor.Instance.LayEgg → Util.KInstantiate → Register，母星 (87.50,4.01) 新增 CrabEgg#7114994。45 个独立零步后，原地 8192 格和全部载荷一致，接着再封存，严格编号与 223744 格、5139 个对象、397 个星图格核对通过。早前跨周期样本缺少对象证据，独立保留。

### 2027-01-01 15:12 · M2.2c3c 准备回归

移除临时登记补丁。保留混合档暂停 45 零步的对照，若计数变化，仅允许母星 (87,4) 新增单个 CrabEgg；正式转移期仍严格要求编号不变。./scripts/update-steam-description.ps1 -Mod endless-galaxy 仅本地预览，未绑定工坊。TerrainChecks 双地表各 135 种子、47 项拒绝及重试 PASS，69 个用例三种大小写及默认入口、68 条示例命令与默认 Layout 写法、git diff --check 通过。

### 2027-01-01 15:12 · M2.2c3c PipeArchive 待实测

实际网络源汇、额外层、晚到工单阻止，封存 8 段，推进 160 步，写版 5 手动档。 ./tests/EndlessGalaxy/run.ps1 -Case PipeArchive -Save "$env:TEMP/ovoni-endless-galaxy-25fc7004-b62b-495e-89c2-05858cd8dd04/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 15:13 · M2.2c3c PipeArchive 进行中

%TEMP%/ovoni-endless-galaxy-7bb52ae2-5277-4793-ad48-c4f0f627add9/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 15:14 · M2.2c3c PipeArchive 通过

%TEMP%/ovoni-endless-galaxy-7bb52ae2-5277-4793-ad48-c4f0f627add9/ PASS。源汇、额外登记和锁定后排空拒绝，整网移除，8 段封存满 160 步后保存。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 15:14 · M2.2c3c PipeWake 待实测

版 5 冻结档重读，破坏记录并重算摘要、注入目标余料，正常恢复，星图操作，再运行 25 步写活动档。 ./tests/EndlessGalaxy/run.ps1 -Case PipeWake -Save "$env:TEMP/ovoni-endless-galaxy-7bb52ae2-5277-4793-ad48-c4f0f627add9/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 15:14 · M2.2c3c PipeWake 进行中

%TEMP%/ovoni-endless-galaxy-aeebbcf1-6619-40aa-92b4-0ac547d25019/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 15:16 · M2.2c3c PipeWake 通过

%TEMP%/ovoni-endless-galaxy-aeebbcf1-6619-40aa-92b4-0ac547d25019/ PASS。纯管网损坏和晚到管内物拒绝，原址两轮恢复、星图入口、冻结和物理恢复及活动手动档均通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 15:16 · M2.2c3c PipeReload 待实测

重读 8 段原生活动档，与满箱和地上散料共格增加 2 段，10 段混合封存 160 步，写版 5 手动档。 ./tests/EndlessGalaxy/run.ps1 -Case PipeReload -Save "$env:TEMP/ovoni-endless-galaxy-aeebbcf1-6619-40aa-92b4-0ac547d25019/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 15:16 · M2.2c3c PipeReload 进行中

%TEMP%/ovoni-endless-galaxy-ccb7250a-7d2c-4d92-96d6-358c6f0918ee/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 15:17 · M2.2c3c PipeReload 通过

%TEMP%/ovoni-endless-galaxy-ccb7250a-7d2c-4d92-96d6-358c6f0918ee/ PASS。原生活动管道重读通过，箱体、散料、液管与气管同格握有独立登记，混合冻结后保存。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 15:17 · M2.2c3c PipeMixed 待实测

版 5 混合档重读，跨种类编号冲突与损坏拒绝、恢复、正步热交换和再封存。 ./tests/EndlessGalaxy/run.ps1 -Case PipeMixed -Save "$env:TEMP/ovoni-endless-galaxy-ccb7250a-7d2c-4d92-96d6-358c6f0918ee/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 15:18 · M2.2c3c PipeMixed 进行中

%TEMP%/ovoni-endless-galaxy-8728efd4-340a-454e-9b03-c942a8c56c69/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 15:20 · M2.2c3c PipeMixed 待复测

%TEMP%/ovoni-endless-galaxy-8728efd4-340a-454e-9b03-c942a8c56c69/。重跑全链到 PipeMixed 在独立零步对照时计数 7114992→7114993，未满足上批单胞样本的全部条件，本次异常未输出归属与位置。PipeArchive、PipeWake、PipeReload 均通过。PipeWake 按时钟差 41.789794921875 秒校准后的 8 段与原生对照一致。 57 DLL，游戏退出 0，脚本失败，恢复和哈希检查通过。从原生 LayEgg 获取新增实例并核对实际母体、世界、唯一编号和登记，用当前混合档和首个产卵档交叉复测，转移窗口仍要求编号不变。

### 2027-01-01 15:21 · M2.2c3c PipeMixed 待实测

临时对照改为监测母星原生产卵事件，要求产卵与实际登记唯一对应，再按原断言检查转移。最近混合档复测。 ./tests/EndlessGalaxy/run.ps1 -Case PipeMixed -Save "$env:TEMP/ovoni-endless-galaxy-ccb7250a-7d2c-4d92-96d6-358c6f0918ee/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 15:21 · M2.2c3c PipeMixed 进行中

%TEMP%/ovoni-endless-galaxy-74c66304-b557-45d9-9ca8-3ee668e79915/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 15:23 · M2.2c3c PipeMixed 通过

%TEMP%/ovoni-endless-galaxy-74c66304-b557-45d9-9ca8-3ee668e79915/ PASS。组合载荷拒绝和 4 层同格恢复、温度和病菌更新、重复封存验证通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 15:23 · M2.2c3c PipeMixed 待实测

临时对照改为监测母星原生产卵事件，要求产卵与实际登记唯一对应，再按原断言检查转移。首个产卵副本回归。 ./tests/EndlessGalaxy/run.ps1 -Case PipeMixed -Save "$env:TEMP/ovoni-endless-galaxy-0d0fb345-0b70-413c-93d7-e71f0ea52539/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 15:24 · M2.2c3c PipeMixed 进行中

%TEMP%/ovoni-endless-galaxy-5766dc8a-25d8-4e1e-898f-84ca49e1f47e/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 15:25 · M2.2c3c PipeMixed 通过

%TEMP%/ovoni-endless-galaxy-5766dc8a-25d8-4e1e-898f-84ca49e1f47e/ PASS。组合载荷拒绝和 4 层同格恢复、温度和病菌更新、重复封存验证通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 15:25 · M2.2c3c PipeCopy 待实测

地表 5 回归。按正式层定义检查，重跑同源原址两轮和复杂管网。 ./tests/EndlessGalaxy/run.ps1 -Case PipeCopy -Save "$env:TEMP/ovoni-endless-galaxy-25fc7004-b62b-495e-89c2-05858cd8dd04/null"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 15:25 · M2.2c3c PipeCopy 进行中

%TEMP%/ovoni-endless-galaxy-9ac926a8-c9ed-4938-bb2e-011d3017c099/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 15:26 · M2.2c3c PipeCopy 启动参数修正

我在回归队列中遗漏部分手动档文件名，转成了 null。上条自动记录的 %TEMP%/ovoni-endless-galaxy-9ac926a8-c9ed-4938-bb2e-011d3017c099/ 只完成构建并创建空目录，Get-FileHash 失败，尚未安装、启动或写档。已核对上批清理与配置、原输入 FB5FEA24…D083，补全 manual.sav 并修正空值处理。PipeMixed 两个输入已通过，母星产卵位置随母体变化，以实际 LayEgg、母体同格和新增的唯一登记对象比对，分别为 CrabEgg#7114992 格 3014 和 #7114993 格 3028。正式转移期间全局编号未变。

### 2027-01-01 15:26 · M2.2c3c PipeCopy 待实测

地表 5 回归。按正式层定义检查，重跑同源原址两轮和复杂管网。 ./tests/EndlessGalaxy/run.ps1 -Case PipeCopy -Save "$env:TEMP/ovoni-endless-galaxy-25fc7004-b62b-495e-89c2-05858cd8dd04/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 15:27 · M2.2c3c PipeCopy 进行中

%TEMP%/ovoni-endless-galaxy-9b4b8c51-7f04-402c-9fca-7b8465cf8bc3/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 15:28 · M2.2c3c PipeCopy 通过

%TEMP%/ovoni-endless-galaxy-9b4b8c51-7f04-402c-9fca-7b8465cf8bc3/ PASS。两轮原址重建、损坏记录、现场占用和不同拓扑的直接装填重建与清理通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 15:28 · M2.2c3c PipePhysics 待实测

地表 5 回归。同源原生管道完整保留 25 正步，实测原生状态对照。 ./tests/EndlessGalaxy/run.ps1 -Case PipePhysics -Save "$env:TEMP/ovoni-endless-galaxy-25fc7004-b62b-495e-89c2-05858cd8dd04/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 15:28 · M2.2c3c PipePhysics 进行中

%TEMP%/ovoni-endless-galaxy-f3628ab1-6a0f-429a-a243-5dbab8bf4716/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 15:29 · M2.2c3c PipePhysics 通过

%TEMP%/ovoni-endless-galaxy-f3628ab1-6a0f-429a-a243-5dbab8bf4716/ PASS。原生 25 步温度与病菌对照完成，另比对两批 pipe-physics.json。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 15:29 · M2.2c3c Pipes 待实测

重跑两层折线搭建、25 步物理，确认封闭网络可正常封存。 ./tests/EndlessGalaxy/run.ps1 -Case Pipes -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 15:29 · M2.2c3c Pipes 进行中

%TEMP%/ovoni-endless-galaxy-333d1115-1a29-4f59-a9b9-9ec9859d1277/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 15:30 · M2.2c3c Pipes 通过

%TEMP%/ovoni-endless-galaxy-333d1115-1a29-4f59-a9b9-9ec9859d1277/ PASS。两层折线 8 个普通管段均通过准入，原生物理与保存通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 15:30 · M2.2c3c PipeLoad 待实测

地表 5 回归。原生独立管网不经显式载荷，复核排空、移除和准入。 ./tests/EndlessGalaxy/run.ps1 -Case PipeLoad -Save "$env:TEMP/ovoni-endless-galaxy-333d1115-1a29-4f59-a9b9-9ec9859d1277/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 15:31 · M2.2c3c PipeLoad 进行中

%TEMP%/ovoni-endless-galaxy-09f9f878-b527-44af-ad77-44cffeaf4156/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 15:32 · M2.2c3c PipeLoad 通过

%TEMP%/ovoni-endless-galaxy-09f9f878-b527-44af-ad77-44cffeaf4156/ PASS。原生 8 段保留和移除、工单、空星再封存通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 15:32 · M2.2c3c Rebuild 待实测

地表 5 回归。旧地表 4 箱体与散料读档，增验版本 5 缺管道计数与版本 6 超前及星图命令。 ./tests/EndlessGalaxy/run.ps1 -Case Rebuild -Save "$env:TEMP/ovoni-endless-galaxy-7c4f38c9-7c6a-44f6-bf00-636c846e3ddf/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 15:32 · M2.2c3c Rebuild 进行中

%TEMP%/ovoni-endless-galaxy-9b685358-19b1-4243-ad6c-ccc868a08dea/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 15:33 · M2.2c3c Rebuild 通过

%TEMP%/ovoni-endless-galaxy-9b685358-19b1-4243-ad6c-ccc868a08dea/ PASS。20 项损坏及晚到占位拒绝，星图封存、恢复、物理、放出通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 15:33 · M2.2c3c BinSwap 待实测

地表 5 回归。回归旧版双星满箱检查点来源、读入比对和另存清单。 ./tests/EndlessGalaxy/run.ps1 -Case BinSwap -Save "$env:TEMP/ovoni-endless-galaxy-d50f1c21-8e72-456e-9397-a95ddebd1b68/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 15:34 · M2.2c3c BinSwap 进行中

%TEMP%/ovoni-endless-galaxy-e20dbcaa-a6b5-4b5e-b121-04c4c29d9774/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 15:35 · M2.2c3c BinSwap 通过

%TEMP%/ovoni-endless-galaxy-e20dbcaa-a6b5-4b5e-b121-04c4c29d9774/ PASS。双星满箱从 BinMove 检查点重读后反向换址和写盘通过。额外日志核验命中两条 MOTD Error。复查是同一时刻的原生公告请求超时和无法取得 JSON，单独核对两条文本及其余异常、完整性、DLC、退出和清理通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 15:36 · M2.2c3c BinLoad 待实测

地表 5 回归。回归旧双星满箱末批只读输入。 ./tests/EndlessGalaxy/run.ps1 -Case BinLoad -Save "$env:TEMP/ovoni-endless-galaxy-e20dbcaa-a6b5-4b5e-b121-04c4c29d9774/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 15:36 · M2.2c3c BinLoad 进行中

%TEMP%/ovoni-endless-galaxy-3bb11b11-d273-41da-a0dc-517f0d1553a2/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 15:37 · M2.2c3c BinLoad 通过

%TEMP%/ovoni-endless-galaxy-3bb11b11-d273-41da-a0dc-517f0d1553a2/ PASS。BinSwap 活动档重读、身份、库存和封存均通过。公告超时两条已核对。有 Klei 服务 SSL 重试。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 15:38 · M2.2c3c Thaw 待实测

地表 5 回归。从旧 Menu 读回空星冻结档，核对原地解冻、损坏、静音与物理。 ./tests/EndlessGalaxy/run.ps1 -Case Thaw -Save "$env:TEMP/ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 15:38 · M2.2c3c Thaw 进行中

%TEMP%/ovoni-endless-galaxy-3bccc55c-f4dc-4b6b-ad82-70a62565b023/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 15:41 · M2.2c3c Thaw 通过

%TEMP%/ovoni-endless-galaxy-3bccc55c-f4dc-4b6b-ad82-70a62565b023/ PASS。1 版空星解冻与模拟回归通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 15:41 · M2.2c3c Unpack 待实测

地表 5 回归。无历史的旧版散料读档和两轮解冻。 ./tests/EndlessGalaxy/run.ps1 -Case Unpack -Save "$env:TEMP/ovoni-endless-galaxy-c45ac488-bec5-4b13-810b-15f8b3f88b74/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 15:41 · M2.2c3c Unpack 进行中

%TEMP%/ovoni-endless-galaxy-a9bfcd3b-907d-4850-b243-4a192f2f9a44/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 15:42 · M2.2c3c Unpack 通过

%TEMP%/ovoni-endless-galaxy-a9bfcd3b-907d-4850-b243-4a192f2f9a44/ PASS。版本 2 散料仍可读，履历 0/0/0，属性、质量与落地通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 15:42 · M2.2c3c Unpack 待实测

地表 5 回归。拾取记录、独立三堆损坏拒绝、原始尺寸和重新落地。 ./tests/EndlessGalaxy/run.ps1 -Case Unpack -Save "$env:TEMP/ovoni-endless-galaxy-01370c2c-043a-4b7a-a37c-efd8274d1aad/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 15:43 · M2.2c3c Unpack 进行中

%TEMP%/ovoni-endless-galaxy-cc54f5f4-acb5-4a2e-9dcc-b881377b62e9/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 15:44 · M2.2c3c Unpack 通过

%TEMP%/ovoni-endless-galaxy-cc54f5f4-acb5-4a2e-9dcc-b881377b62e9/ PASS。三版 13 处带摘要损坏阻止，恢复计数 0/7/3 和铁矿半径 0.25。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 15:44 · M2.2c3c Quarantine 待实测

地表 5 回归。v3 带历史次数实物重建后、提交前更换快照。 ./tests/EndlessGalaxy/run.ps1 -Case Quarantine -Save "$env:TEMP/ovoni-endless-galaxy-01370c2c-043a-4b7a-a37c-efd8274d1aad/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 15:44 · M2.2c3c Quarantine 进行中

%TEMP%/ovoni-endless-galaxy-fcfed1d4-51da-44e5-8cbb-4df3a247fae5/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 15:46 · M2.2c3c Quarantine 通过

%TEMP%/ovoni-endless-galaxy-fcfed1d4-51da-44e5-8cbb-4df3a247fae5/ PASS。预期的 Changed planet snapshot，隔离后保持暂停且拒绝存档。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 15:46 · M2.2c3c Eligibility 待实测

地表 5 回归。用真实采矿、搬运、返航复核新准入边界、平台引用和 0 号保护。 ./tests/EndlessGalaxy/run.ps1 -Case Eligibility -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 15:46 · M2.2c3c Eligibility 进行中

%TEMP%/ovoni-endless-galaxy-e167ae30-df0f-4ef5-a367-6523bc8fc326/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 15:48 · M2.2c3c Eligibility 通过

%TEMP%/ovoni-endless-galaxy-e167ae30-df0f-4ef5-a367-6523bc8fc326/ PASS。11 处引用、已销毁的挖掘标志、平台、原生满箱和矿堆通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 15:48 · M2.2c3c Tasks 待实测

地表 5 回归。移动目标、预约和取消任务阻止回归。 ./tests/EndlessGalaxy/run.ps1 -Case Tasks -Save "$env:TEMP/ovoni-endless-galaxy-ea6792ca-c170-4c84-9aba-56a34b7ec0ff/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 15:49 · M2.2c3c Tasks 进行中

%TEMP%/ovoni-endless-galaxy-8e99a182-ac2f-4371-8147-e88332b8f1ba/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 15:50 · M2.2c3c Tasks 通过

%TEMP%/ovoni-endless-galaxy-8e99a182-ac2f-4371-8147-e88332b8f1ba/ PASS。移动订单、搬运和取消检查通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 15:50 · M2.2c3c Survey 待实测

地表 5 回归。空星、未登记对象、双格同物和层重插、未完成登记的散料拒绝。 ./tests/EndlessGalaxy/run.ps1 -Case Survey -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 15:50 · M2.2c3c Survey 进行中

%TEMP%/ovoni-endless-galaxy-26ea3e57-7647-4aba-8e97-a3db1561cd72/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 15:51 · M2.2c3c Survey 通过

%TEMP%/ovoni-endless-galaxy-26ea3e57-7647-4aba-8e97-a3db1561cd72/ PASS。两格同物只报告 81593，键重插后相同，试验移除后恢复。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 15:51 · M2.2c3c Layout 待实测

默认只读模式回归单独探针。 ./tests/EndlessGalaxy/run.ps1 -Case Layout -Save "$env:TEMP/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 15:52 · M2.2c3c Layout 进行中

%TEMP%/ovoni-endless-galaxy-d83ead31-a48d-447e-aa25-58c30ca61531/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 15:53 · M2.2c3c Layout 通过

%TEMP%/ovoni-endless-galaxy-d83ead31-a48d-447e-aa25-58c30ca61531/ PASS。T01 只读地形和世界布局通过。 56 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 15:54 · M2.2c3c 验证通过

正式地表版本 5 和管段封存接入。最终复核同一正式 DLL F9CC717B…D11E 下共 19 批写入探针和 1 批 Layout，只读配置 56 DLL。纯管 320364 字节、8 段，混合 320738 字节、10 段、2 箱、3 件 228 kg。两组损坏 20 和 23 类及末段余料拒绝。活动手动档重读、星图二次封存、关闭和恢复、两份混合档原生产卵对照通过。与同源原生 25 步相比，建造时刻精确后移 41.789794921875 秒，8 段温度、质量、病菌及余数相同。37 项独立负例、两份物理对照 688E371E…18B2、复杂拓扑、排空和移除通过。旧版地表 1～4 解冻通过，版本 4 另验 20 类损坏和两次星图操作，双星满箱交换、351 kg 库存、真实采矿返航、任务和对象归属通过。三批上游与末批之间仅调整混合档取证，写入探针两版。Eligibility 端点与运输提示和旧同用例一致。Quarantine 预置快照被替换，按预期隔离。网络有 Klei 服务 SSL 重试和原生公告超时，逐批核对其他日志与输入、配置、清理和摘要指纹。TerrainChecks 每种地表 135 种子、47 项拒绝与重试通过。./scripts/update-steam-description.ps1 -Mod endless-galaxy 本地预览 4194 字节。

### 2027-01-01 15:56 · M2.2c3c 提交前验证通过

git diff --check、git diff --cached --check、./scripts/build.ps1 -List、./scripts/build.ps1 -Mod endless-galaxy -Detailed、dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release（默认及 -p:T02=true）均通过，零警告零错误，正式包六件。链接 310、锚点 159、包内文档与清单核验通过，根 README 的无尽星海暂缺工坊 ID。

### 2027-01-01 15:56 · M2.2c3d 开始

从 fe693c2 继续 T07。M2.2c3d 使用 PipeReload 的混合档和既有双星换址检查，在 tests/EndlessGalaxy/T07 验证 A 释放、B 重用旧号及旧格、A 异址恢复、重读与反向交换。检查其他星活动管内数据和管龄。输入 %TEMP%/ovoni-endless-galaxy-ccb7250a-7d2c-4d92-96d6-358c6f0918ee/manual.sav，地表 5 已验证 10 段，A 两箱及散料 228 kg。

### 2027-01-01 15:58 · M2.2c3d 确定双星对照

沿用 BinExchangeProbe、ExchangeProbe、OffloadProbe、DualProbe 已验证的编号、网格、相机和库存检查。A 10 段；B 复用 PipeTopologyProbe 的 10 段环、十字、相邻独立管，另在首箱底格放液管和气管。两星共 22 段、4 箱、6 件共 351 kg。计划在双星活动时验证重建另一星不会改变病菌累计值、网络和编号，活动存读按原生分配规则核对。

### 2027-01-01 16:00 · M2.2c3d 写入探针构建通过

BinExchangeProbe 共用换址逻辑，PipeExchangeProbe 核对不同拓扑及质量、余数与原生活动重读。PipeProbe.Outside 追加核对其他网段的分配元素、质量及病菌小数。73 个用例三种大小写及默认入口通过，dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release -p:T02=true 零警告错误，git diff --check 通过。

### 2027-01-01 16:01 · M2.2c3d PipeReuse 待实测

A 10 段、两箱和散料释放后，在旧号旧位建立 B 的 12 段和不同箱料，封存 B 后母星推进，保存释放档。 ./tests/EndlessGalaxy/run.ps1 -Case PipeReuse -Save "$env:TEMP/ovoni-endless-galaxy-ccb7250a-7d2c-4d92-96d6-358c6f0918ee/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 16:01 · M2.2c3d PipeReuse 进行中

%TEMP%/ovoni-endless-galaxy-4234c159-4398-4fb3-9051-a79ba617651e/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 16:02 · M2.2c3d PipeReuse 通过

%TEMP%/ovoni-endless-galaxy-4234c159-4398-4fb3-9051-a79ba617651e/ PASS。旧编号及格子复用，B 四层实物和五个无源汇网络，A 已释放快照逐字节不变，手动档通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 16:02 · M2.2c3d PipeMove 待实测

重读 A 释放、B 占旧号的档，破坏记录与跨星冲突，A 换号换址，恢复两星验证活动管网后重新封存。 ./tests/EndlessGalaxy/run.ps1 -Case PipeMove -Save "$env:TEMP/ovoni-endless-galaxy-4234c159-4398-4fb3-9051-a79ba617651e/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 16:03 · M2.2c3d PipeMove 进行中

%TEMP%/ovoni-endless-galaxy-667418ec-3dbb-45e0-8a61-53e1db8ab4b0/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 16:04 · M2.2c3d PipeMove 通过

%TEMP%/ovoni-endless-galaxy-667418ec-3dbb-45e0-8a61-53e1db8ab4b0/ PASS。错星快照和 16 类跨星编号冲突拒绝，A10/B9 互验 22 段、351 kg 和其他世界，重新封存并写盘。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 16:04 · M2.2c3d PipeSwap 待实测

重读换址冻结档，再交换编号和矩形，先后单星推进 25 步，同时活动复核全局重建、保存活动档。 ./tests/EndlessGalaxy/run.ps1 -Case PipeSwap -Save "$env:TEMP/ovoni-endless-galaxy-667418ec-3dbb-45e0-8a61-53e1db8ab4b0/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 16:04 · M2.2c3d PipeSwap 进行中

%TEMP%/ovoni-endless-galaxy-dbde81e6-f539-400e-abf7-dee83e281b77/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 16:07 · M2.2c3d PipeSwap 通过

%TEMP%/ovoni-endless-galaxy-dbde81e6-f539-400e-abf7-dee83e281b77/ PASS。二次交换回 A9/B10，逐星 25 步温度、病菌、管龄及另一星隔离通过，双活动档写盘。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 16:07 · M2.2c3d PipePairLoad 待实测

原生双星活动档重读，对照分配值、建筑与载荷，再先后移除两星管道和满箱检查保存保护。 ./tests/EndlessGalaxy/run.ps1 -Case PipePairLoad -Save "$env:TEMP/ovoni-endless-galaxy-dbde81e6-f539-400e-abf7-dee83e281b77/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 16:08 · M2.2c3d PipePairLoad 进行中

%TEMP%/ovoni-endless-galaxy-edd0a689-aced-487e-a332-1245f8da3238/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 16:09 · M2.2c3d PipePairLoad 通过

%TEMP%/ovoni-endless-galaxy-edd0a689-aced-487e-a332-1245f8da3238/ PASS。活动双星重读、原生分配值和计数比对、再次封存时另一星管网、物料与其他原世界保持。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 16:09 · M2.2c3d 四批主路径通过

PipeReuse、PipeMove、PipeSwap、PipePairLoad 同正式与探针指纹。独立核对 30 处日志、四批上游与存档清单。A 10 段地表 320738 字节，B 12 段 320966 字节。16 类跨星冲突和错星快照拒绝。两个位置 16841、16907 四层换址成功，32 个实物编号、26 个建筑和 6 件物品热交换唯一，351 kg。B9/A10 双冻结重读后逆换，两星分别推进 25 步，重新打开 B 后 A 的气管计数余数 −0.69222593 保持，B 余数 −0.17882276 恢复。活动档预测与重读指纹 900C64CB…E940。

### 2027-01-01 16:09 · M2.2c3d PipeCopy 待实测

管网换址回归。原先独立管段往返与三种拓扑。 ./tests/EndlessGalaxy/run.ps1 -Case PipeCopy -Save "$env:TEMP/ovoni-endless-galaxy-25fc7004-b62b-495e-89c2-05858cd8dd04/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 16:10 · M2.2c3d PipeCopy 进行中

%TEMP%/ovoni-endless-galaxy-67f04ae0-d62f-462d-b259-9d78e14d6aa7/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 16:11 · M2.2c3d PipeCopy 通过

%TEMP%/ovoni-endless-galaxy-67f04ae0-d62f-462d-b259-9d78e14d6aa7/ PASS。独立记录、37 处负例和环、十字、相邻互不连接的清理通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 16:11 · M2.2c3d PipeWake 待实测

管网换址回归。旧纯管档及增强外部病菌比对。 ./tests/EndlessGalaxy/run.ps1 -Case PipeWake -Save "$env:TEMP/ovoni-endless-galaxy-7bb52ae2-5277-4793-ad48-c4f0f627add9/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 16:11 · M2.2c3d PipeWake 进行中

%TEMP%/ovoni-endless-galaxy-7c2c21f6-1fed-43b0-a82d-e0ce4aca78d4/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 16:12 · M2.2c3d PipeWake 通过

%TEMP%/ovoni-endless-galaxy-7c2c21f6-1fed-43b0-a82d-e0ce4aca78d4/ PASS。纯管 8 段、两次恢复、星图提交与其他网段病菌核对通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 16:12 · M2.2c3d PipeMixed 待实测

管网换址回归。旧混合档原址读入、正步与再封存。 ./tests/EndlessGalaxy/run.ps1 -Case PipeMixed -Save "$env:TEMP/ovoni-endless-galaxy-ccb7250a-7d2c-4d92-96d6-358c6f0918ee/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 16:13 · M2.2c3d PipeMixed 进行中

%TEMP%/ovoni-endless-galaxy-e76269b0-b1d8-4732-b07c-2bb786c7479c/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 16:14 · M2.2c3d PipeMixed 通过

%TEMP%/ovoni-endless-galaxy-e76269b0-b1d8-4732-b07c-2bb786c7479c/ PASS。原址 10 段、23 个带摘要损坏及占位拒绝通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 16:14 · M2.2c3d BinReuse 待实测

管网换址回归。旧四版冻结档按双星入口复用。 ./tests/EndlessGalaxy/run.ps1 -Case BinReuse -Save "$env:TEMP/ovoni-endless-galaxy-7adf92bc-b72d-4876-9404-868a67f6d29d/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 16:14 · M2.2c3d BinReuse 进行中

%TEMP%/ovoni-endless-galaxy-f13dd85f-a88a-48c6-96a8-93a5195bb003/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 16:15 · M2.2c3d BinReuse 通过

%TEMP%/ovoni-endless-galaxy-f13dd85f-a88a-48c6-96a8-93a5195bb003/ PASS。原编号重用、双箱散料、设置、原星释放状态一致。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 16:15 · M2.2c3d BinMove 待实测

管网换址回归。满箱无管网版本的九类跨星冲突和异址恢复。 ./tests/EndlessGalaxy/run.ps1 -Case BinMove -Save "$env:TEMP/ovoni-endless-galaxy-f13dd85f-a88a-48c6-96a8-93a5195bb003/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 16:16 · M2.2c3d BinMove 进行中

%TEMP%/ovoni-endless-galaxy-228eb61c-5eaf-4ddc-b7b6-288afd499c49/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 16:17 · M2.2c3d BinMove 通过

%TEMP%/ovoni-endless-galaxy-228eb61c-5eaf-4ddc-b7b6-288afd499c49/ PASS。九类冲突全部拒绝、异址复原、两星载荷写盘通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 16:17 · M2.2c3d BinSwap 待实测

管网换址回归。反向换址与单星正步。 ./tests/EndlessGalaxy/run.ps1 -Case BinSwap -Save "$env:TEMP/ovoni-endless-galaxy-228eb61c-5eaf-4ddc-b7b6-288afd499c49/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 16:18 · M2.2c3d BinSwap 进行中

%TEMP%/ovoni-endless-galaxy-68109fe2-ceda-4902-9b0b-d73bb0a28986/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 16:19 · M2.2c3d BinSwap 通过

%TEMP%/ovoni-endless-galaxy-68109fe2-ceda-4902-9b0b-d73bb0a28986/ PASS。四版 A9/B10、两次单星物理、351 kg 库存及活动档保存通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 16:19 · M2.2c3d BinLoad 待实测

管网换址回归。同批活动双星重读。 ./tests/EndlessGalaxy/run.ps1 -Case BinLoad -Save "$env:TEMP/ovoni-endless-galaxy-68109fe2-ceda-4902-9b0b-d73bb0a28986/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 16:19 · M2.2c3d BinLoad 进行中

%TEMP%/ovoni-endless-galaxy-490c2f13-9c04-4ae4-ad41-aec4fdf2a18b/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 16:20 · M2.2c3d BinLoad 通过

%TEMP%/ovoni-endless-galaxy-490c2f13-9c04-4ae4-ad41-aec4fdf2a18b/ PASS。活动档重读与同时冻结保护通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 16:20 · M2.2c3d BinLoad 待实测

管网换址回归。历史活动档读取兼容。 ./tests/EndlessGalaxy/run.ps1 -Case BinLoad -Save "$env:TEMP/ovoni-endless-galaxy-af6863fd-7915-4383-897d-de0119e84f4f/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 16:21 · M2.2c3d BinLoad 进行中

%TEMP%/ovoni-endless-galaxy-8843580a-b4d4-41c0-87c2-fc52c3e79e4c/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 16:21 · M2.2c3d BinLoad 通过

%TEMP%/ovoni-endless-galaxy-8843580a-b4d4-41c0-87c2-fc52c3e79e4c/ PASS。原格式活动档比较与再次封存通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 16:21 · M2.2c3d BinWake 待实测

管网换址回归。跨周期满箱旧档读回，时刻与额外管网检查。 ./tests/EndlessGalaxy/run.ps1 -Case BinWake -Save "$env:TEMP/ovoni-endless-galaxy-dc7a0e95-4487-452a-ab9d-ef448b725c83/manual.sav"，每批 %TEMP%/ovoni-endless-galaxy-<GUID>/。恢复见 tests/EndlessGalaxy/README.md。

### 2027-01-01 16:22 · M2.2c3d BinWake 进行中

%TEMP%/ovoni-endless-galaxy-d319ac4e-7018-4364-92c1-a1f4f67f4812/ 从专用副本启动。构建通过。脚本负责退出及清理，意外中断按游戏测试文档核对备份、临时文件和哈希。

### 2027-01-01 16:23 · M2.2c3d BinWake 通过

%TEMP%/ovoni-endless-galaxy-d319ac4e-7018-4364-92c1-a1f4f67f4812/ PASS。按单精度重建两星箱龄，其他字节及原世界核对通过。 57 DLL、已知早期提示同前，游戏与脚本退出 0，配置、标记清理和输入哈希通过。

### 2027-01-01 16:24 · M2.2c3d 验证通过

双星管网复用、换址与反向交换 4 批，独立拓扑、管网原址恢复、纯满箱换址链、新旧 BinSwap 活动档与跨周期满箱 9 批，均为同一正式及探针 DLL。新增逐段比对外部管网病菌分配与累计小数。离线核对释放和换址两档的物件段 924/1156 字节相同，实测各星 25 正步，按 4080.221954345703、4085.054107666016、4090.186187744141 三个时刻的单精度表示验算 22 段管龄与实际读回完全一致。原独立物理和原生对照指纹 688E371E…18B2。工坊 3518867699、3793606130 的 mod.yaml 可恢复提示及急救室、位移信标版本提示已复核。脚本 73 种入口各 3 组大小写、默认值、文档示例和手动档来源通过。

### 2027-01-01 16:26 · M2.2c3d 提交前验证通过

git diff --check、git diff --cached --check、./scripts/build.ps1 -List、./scripts/build.ps1 -Mod endless-galaxy -Detailed、dotnet build tests/EndlessGalaxy/GalaxyProbe.csproj -c Release（默认及 -p:T02=true）均通过，零警告零错误，正式包六件。链接 314、锚点 161、包内文档与清单核验通过，根 README 的无尽星海暂缺工坊 ID。

## 追加记录模板

复制以下字段，按时间在“历次记录”末尾追加。小步可压缩为一行，保留结论、证据和下一步。

```text
日期与时间 · 步骤编号 · 状态 · 版本或工作区说明
完成与变更：文件、类或方法、实际结果和设计决定
验证与证据：用例、环境、命令、输入、结果、日志位置及关键数值
未通过或未运行：原因、复现方式、已试方案、仍需条件
下一步与现场：下一操作、目标文件、通过条件、断点及待清理项
```
