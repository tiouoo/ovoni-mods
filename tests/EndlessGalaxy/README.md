# Endless Galaxy 测试

在仓库根目录用 PowerShell 7。按[游戏内自动化测试](../../docs/agents/game-testing.md)准备 Steam、已启用的本地 `camera-zoom` 和[专用档](../../docs/endless-galaxy/runtime-reference.md#t01-实测基线)。游戏退出后每次执行一条命令，脚本为每批复制新输入。

## 运行

```powershell
dotnet run --project tests/EndlessGalaxy/TerrainChecks -c Release -- (& ./scripts/game-dir.ps1)
$save = Read-Host '本批输入存档的绝对路径'
./tests/EndlessGalaxy/run.ps1 -Save $save
./tests/EndlessGalaxy/run.ps1 -Case Commit -Save $save
./tests/EndlessGalaxy/run.ps1 -Case Fault -Stage Allocate -Save $save
```

- 首行离线验证地形、不同种子、异常拒绝与重试。默认 `Layout` 只读。其他用例用下表名称替换 `Commit`，按对应上游重设 `$save`。仅 `Fault` 需指定 `-Stage`，依次测 `Allocate`、`Bind`、`Cells`、`Objects`、`Save`。
- [run.ps1](run.ps1) 核对冲突并构建独立探针。写入用例另核对两份游戏程序集及输入指纹，构建正式项目。运行目录为 `%TEMP%/ovoni-endless-galaxy-<GUID>/`。
- 表中“专用档”指 T01 输入。“冻结档”指 `Freeze` 或 `Menu` 输出。其他上游默认取通过批次的 `manual.sav`，`Auto` 取 `auto_save` 下的存档。保留同目录 `case.txt`、`result.log`、`expected.json`、`output.json`，供脚本验证来源和哈希。

## 用例与上游输入

| 用例 | 上游 | 核对内容 |
| --- | --- | --- |
| `Layout` | 专用档 | T01 版本、DLC、世界、七项格值、待拆舱、空位与舱位预算 |
| `Commit`、`Allocation` | 专用档 | T02 拒绝零副作用、同帧注册与写入、原生分配外沿 |
| `Control`、`Physics` | 专用档 | 零写入和物理推进，见下方对照 |
| `Surface`、`Rocket`、`Board` | 专用档 | T03 开放地表、切换、建舱、选点与登舱 |
| `Flight`、`Return`、`Mine`、`Build`、`Store` | 专用档 | 载人航行、出舱、返航、挖掘、建造和取放 |
| `Manual`、`Auto` | 专用档 | T04 往返后手动与自动保存 |
| `Reload`、`Locker` | `Manual` 或 `Auto` | 独立进程重读、操作能力与真实储存箱 |
| `Fault` | 专用档 | T05 五个阶段分别注入失败，隔离本局 |
| `Retry` | `Fault` 的 `input.sav` | 同位置重试并保存 |
| `Reopen`、`Catalog` | `Retry` | 重读、目录迁移、异常绑定 |
| `Eligibility`、`Survey`、`Region`、`Freeze` | 专用档 | T06 准入、对象盘点、活动矩形及封存 |
| `Transport`、`Passengers`、`Tasks` | `Retry` | 跨星运输、乘员、设备、移动与搬运 |
| `Thaw`、`Access`、`Menu` | 冻结档 | 解冻、访问限制和原生星图确认 |
| `Reclaim`、`Detach`、`Rollback`、`Isolate` | 冻结档 | T07 格子回收、末位解绑、撤销和故障隔离 |
| `Dual`、`Exchange`、`Offload` | 冻结档 | 双星目录、换址、持久化释放 |
| `Rebind` | `Dual` | 重读并独立恢复 |
| `Reattach`、`Vacate` | `Offload` | 恢复或继续腾空 |
| `Refill` | `Vacate` | 重读释放态并回填 |
| `Reswap` | `Exchange` 或 `Reattach` | 再次交换，复核归属与旧编号 |
| `Stacks`、`Materials`、`Cargo`、`History`、`Dig` | `Retry` | 散料原生及独立读写、封存、拾取历史、已结束挖掘 |
| `Unpack`、`Quarantine`、`Freight` | `Cargo` 或 `History` | 散料解冻、异常隔离、双星复用 |
| `Relocate` | `Freight` | 带货换址 |
| `Reverse` | `Relocate` | 反向恢复与资源隔离 |
| `Bins`、`Pipes` | 冻结档 | 满箱封存或管网原生存读基准 |
| `Rebuild`、`BinReuse` | `Bins` | 满箱重建或复用编号 |
| `BinMove` | `BinReuse` | 满箱双星换址与编号冲突 |
| `BinSwap`、`BinClock` | `BinMove` | 反向换址或只推进一星跨日 |
| `BinLoad` | `BinSwap` | 活动双星重读 |
| `BinWake` | `BinClock` | 跨日重读与计时损坏拒绝 |
| `PipeLoad`、`PipeCopy`、`PipePhysics`、`PipeArchive` | `Pipes` | 管网原生重读、显式复制、模拟和封存 |
| `PipeWake` | `PipeArchive` | 冻结重读、恢复与再封存 |
| `PipeReload` | `PipeWake` | 恢复后重读与混合地表封存 |
| `PipeMixed`、`PipeReuse` | `PipeReload` | 混合读回、损坏拒绝或释放复用 |
| `PipeMove` | `PipeReuse` | 双星管网换址、跨星冲突 |
| `PipeSwap`、`PipeClock` | `PipeMove` | 反向换址或 A 冻结、B 跨日 |
| `PipePairLoad` | `PipeSwap` | 两星活动网络重读 |
| `PipeDay` | `PipeClock` | 跨日重读、计时损坏、管龄与病菌、再次封存 |
| `Nature` | 冻结档 | 野生米虱木与热水喷泉原生存读基准 |
| `NatureLoad`、`NatureCopy` | `Nature` | 原生重读或独立重建、准入、成长和喷发 |

## T02 原世界对照

同一构建连续跑两次 `Control` 和一次 `Physics`，用 Python 3 比较三个运行目录。按[隔离判据](../../docs/endless-galaxy/persistence.md#t02-隔离验证)复核原世界动态差异、物理守恒和边界。

```powershell
python -X utf8 tests/EndlessGalaxy/compare.py (Read-Host 'Control A 目录') (Read-Host 'Control B 目录') (Read-Host 'Physics 目录')
```

## 结果与恢复

- [验收](../../docs/endless-galaxy/verification.md)要求 `result.log` 末行 PASS、写入批有对应 verified、`Player.log` 加载与 DLC 正确、异常已核实，`process.txt` 对应 `exit.txt` 退出码 0。复核输入、配置和输出哈希。跨运行时按双精度时钟和已知单精度字段的位值核对。
- [TestPaths](TestPaths.cs) 将存档、摘要及周期截图限制在本批目录。核对 `Isolated summary and timelapse paths`，拦截意外保存与成就写入。出现 SetAchievement 或 StoreStats 判失败。
- 脚本限时 5 分钟。中断时按[超时与恢复](../../docs/agents/game-testing.md#超时与恢复)核对进程与标记。退出后清理本批在 `Local/camera-zoom` 临时安装的 `GalaxyProbe.run`、`GalaxyProbe.dll` 和写入批 `EndlessGalaxy.dll`，从本批恢复 `mods.json`、`kplayerprefs.yaml` 并校验哈希。
