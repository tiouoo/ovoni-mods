# Endless Galaxy 测试

## T02 局部地形离线检查

在仓库根目录用 PowerShell 和配置好的游戏目录运行，末行应为 PASS，失败退出码为 1。

```powershell
dotnet run --project tests/EndlessGalaxy/TerrainChecks -c Release -- (& ./scripts/game-dir.ps1)
```

[独立控制台项目](TerrainChecks/TerrainChecks.csproj)编译正式项目的 [LocalTerrain.cs](../../src/Mods/endless-galaxy/LocalTerrain.cs)，用游戏的 Element 类型和[构建 766861 的物性](../../docs/endless-galaxy/runtime-reference.md#t02-元素约束)建立隔离表。检查 703825761 的 8192 格逐项一致和固定摘要，比较 703825762 的变化，再检查 128 个后续种子及 5 个整数边界样本。覆盖四周及顶部、地形与矿层、封闭气液腔、真空隔热铜格，注入错误长度、缺格、坏表、异常物性、漏口与异常矿层，最后用原输入重试。

摘要按局部索引递增，逐格小端写入 SimHashes 的 Int32、质量与温度的两个 Single 后取 SHA-256。各样本坐标见[局部地形基准](../../docs/endless-galaxy/persistence.md#局部地形基准)。此命令仅验证数据，运行中写入和物理响应另按 [T02 隔离验证](../../docs/endless-galaxy/persistence.md#t02-隔离验证)测试。

## T02 同帧提交

在仓库根目录用 [T01 专用输入](../../docs/endless-galaxy/runtime-reference.md#t01-实测基线)运行。默认 Layout 只编译和加载只读探针。T02 各批次均构建正式项目和带 T02 的探针，校验两份游戏程序集及专用输入哈希，检查同名 DLL 与启用项冲突。

```powershell
./tests/EndlessGalaxy/run.ps1 -Case Commit -Save (Read-Host 'T01 专用存档副本的绝对路径')
```

脚本在 T01 同一加载目录临时加入 EndlessGalaxy.dll，记录本批 case.txt 和 build.txt。读档后先通过 T01，然后按[隔离流程](../../docs/endless-galaxy/persistence.md#t02-隔离验证)检查拒绝和单次提交。Harmony 记录分配、注册、分区和 ModifyCell，要求各 1、1、8064、5999 次，逐项核对消息、保存阻止与归属。比较同帧原世界、目标外格值、保存对象、星图和迷雾。末尾应有 T02 Commit verified 和 PASS。退出后核对 Player.log 和清理结果，超时按 T01 的恢复步骤额外移除本批 EndlessGalaxy.dll。此批只检查同帧结果，物理回读另测。

## T02 模拟采样

用相同专用输入各建新副本，沿用上节的加载和恢复步骤。Control 通过游戏速度接口推进模拟，保留现有 9 个世界。

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Allocation -Save (Read-Host 'T01 专用存档副本的绝对路径')
./tests/EndlessGalaxy/run.ps1 -Case Control -Save (Read-Host 'T01 专用存档副本的绝对路径')
./tests/EndlessGalaxy/run.ps1 -Case Physics -Save (Read-Host 'T01 专用存档副本的绝对路径')
~~~

Allocation 仅在起点预检后调用原生 Grid.GetFreeGridSpace，保持保存阻止到相对第 5 步，检查[原生外沿](../../docs/endless-galaxy/runtime-reference.md#t02-原生分配外沿)后退出。Control 的 648 格外围含 80 格旧屏障和 568 格真空。Allocation、Physics 分配后须有 322 格符合新增原生屏障，其余 80 格旧屏障和 246 格真空保持原值。

Physics 在起点采样后对 (-11,0) 复用 Commit 全部断言，保存阻止持续至最后一个采样点。检查目标区域进入 150 个正步，记录前 4 步的格子值。每个后续检查点逐格核对边界、矿层、真空、铜和样本，记录气液源格、目标格、分腔质量、下落水和铜格温度。按[数值判据](../../docs/endless-galaxy/persistence.md#物理与原世界对照)在 10 秒和 30 秒核对水已落地、氧气扩散和铜格换热。两批均通过后再比较原世界。

从 OnSpawnComplete 开始观察每次 NewGameFrame 的活动区域和 UnsafeSim200ms 返回。以第 50 个正步为起点，此时先执行 T01。相对步 0、5、50、150 对应 0、1、10、30 模拟秒。Control 和 Physics 要求 200 个 0.2 秒正步，零时长帧另计。每次检查世界、格子归属及存活复制人，输出 layout.txt、step-步号.bin 和 step-步号.tsv。二进制按全图格号依次保存归属、元素、质量、温度、病菌编号、病菌数和属性，格式为小端 B H f f B i B。对象表每行按制表符分隔持久编号、类型、类别、所在世界和格号。所有采样留在本批临时目录。

### T02 原世界对照

同一提交连续跑两次 Control 和一次 Physics，在仓库根目录执行下列命令。Python 3 只使用标准库。

~~~powershell
python -X utf8 tests/EndlessGalaxy/compare.py (Read-Host 'Control A 目录') (Read-Host 'Control B 目录') (Read-Host 'Physics 目录')
~~~

核对输入档、DLL 指纹、加载列表、原布局、模拟步、原世界边界、属性、格子归属、外围与所有无主格。检查初始对象身份与所在世界，固定建筑另查位置。写入前的自然掉落可能令各批对象数不同，要求至少一个对照起点匹配。原有对象按持久编号追踪，后续新增对象的编号会因新星注册而错开，按类型、世界和数量比较。对象或结构异常返回非零。另按[物理与原世界对照](../../docs/endless-galaxy/persistence.md#物理与原世界对照)复核输出的动态差异、实际加载与游戏日志。无法解释的差异须继续复跑。

## T03 地表

同一专用输入用下列命令验证地表。执行 T01，检查母星附近未揭示空格、地形生效、星图可见性、相机和原生世界列表切换。两种地形的离线检查共用 TerrainChecks，开放地表为局部 x=16～47、y=84 的花岗岩平地，y=99 起为太空分区。

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Surface -Save (Read-Host 'T01 专用存档副本的绝对路径')
~~~

### T03 火箭准备与选点

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Rocket -Save (Read-Host 'T01 专用存档副本的绝对路径')
~~~

沿用 Surface，随后由 [RocketTrial](T03/RocketTrial.cs) 直接准备两座平台、二氧化碳引擎和小型太空舱。只在调用 AddBaseModule 时临时启用沙盒建造，恢复原开关后加注。检查真实内外门、控制站、舱世界、原世界归属、舱室切换、航程和降落条件。经星图选择真实目标格和平台。此批结束时火箭仍停在母星。

### T03 驾驶员登舱

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Board -Save (Read-Host 'T01 专用存档副本的绝对路径')
~~~

沿用 Rocket。专用输入有两名复制人处于真空。[登舱探针](T03/Boarding.cs) 在解暂停前给两人装备充氧太空服，为呼吸值较高者补驾驶技能，分配为唯一乘员，设置在母星平台外门旁。此后由游戏执行登舱指令。检查一次 RocketEnterExit 过门及两端门格、驾驶员身份、乘员 1/1、舱内存活人员列表、太空服氧气、控制台可达和正常发射就绪。Board 再观察 180 模拟秒，每 10 秒检查两人存活、呼吸、失能状态和驾驶员供氧。末行应为 PASS。

### T03 载人去程

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Flight -Save (Read-Host 'T01 专用存档副本的绝对路径')
~~~

沿用 Board 至登舱就绪，接着执行[飞行测试](T03/Flight.cs)。由 CraftModuleInterface.TriggerLaunch 发起请求，核对驾驶员操作控制站、发射、飞行、着陆、停靠的顺序，实测两格路径与耗油。抵达后核对新旧平台、引擎、乘员、舱室父世界和全图归属。此批结束时驾驶员仍在舱内。

### T03 驾驶员往返

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Return -Save (Read-Host 'T01 专用存档副本的绝对路径')
~~~

完成 Flight 后切到新星，释放乘员，按游戏移动指令让驾驶员出舱走到平台外地表。核对移动任务、内外门格、到达格、人员列表和回程可达。用星图选择母星，重新呼叫登舱，复用同一舱室和余油返航，再次出舱到母星平台。两次航行都要通过发射、降落和耗油检查。

首次到访要求新星在观察、发现、切换和载人停靠后仍未访问。出舱后恰有一次该星的 NewWorldVisited，事件触发时驾驶员已在新星，DupeVisitedTimestamp 为正。返航后时间不变，舱室保持原访问状态。

### T03 地表开采

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Mine -Save (Read-Host 'T01 专用存档副本的绝对路径')
~~~

按 Return 去程出舱后，由[地表任务](T03/SurfaceWork.cs)使用挖掘工具给 (643,84) 的 1840 kg 花岗岩下单。驾驶员在准备阶段获得坚硬挖掘技能。验证 WorkStarted 的工人、唯一一次 WorldDamage.OnDigComplete 的位置和元素质量、挖空格及该世界 920 kg 花岗岩碎料，容差 0.01 kg。随后按 Return 再登舱返航。

### T03 地表施工

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Build -Save (Read-Host 'T01 专用存档副本的绝对路径')
~~~

沿用 Mine，开采后等待本地库存可用，通过 BuildingDef.TryPlace 在 (640,85) 下单花岗岩储物箱。要求初始工地无材料，施工开始时实物数量符合配方，施工者为驾驶员，成品为本星空储物箱。核对建筑质量与剩余碎料合计 920 kg，容差 0.01 kg。随后返航。

### T03 地表取放与往返验收

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Store -Save (Read-Host 'T01 专用存档副本的绝对路径')
~~~

沿用 Build。新箱容量设为 150 kg，仅接受花岗岩。按顺序检查驾驶员背包与目的箱的 OnStorageChange，取走和入箱各 150 kg，驾驶员完成后背包无花岗岩。建材 400 kg、库存 150 kg、散料 370 kg，散料误差小于 0.01 kg。返航后复核库存、设置、挖空格，并按[出发快照](T03/DepartureSnapshot.cs)核对原世界布局、星图、边界、原有建筑和人员。末尾应有 T03 Store verified 及 PASS。

## T04 手动保存

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Manual -Save (Read-Host 'T01 专用存档副本的绝对路径')
~~~

沿用 Store，撤离和原世界检查通过后解除阻止。暂停，记录 [expected.json 的字段](T04/SaveSnapshot.cs)，通过手动保存使用的 SaveLoader.Save 写入本批 manual.sav。核对活动指针、文件头、模拟时刻、加载和退出。脚本将存档与对照数据的 SHA-256 写入 output.json。按[隔离与判据](../../docs/endless-galaxy/persistence.md#t04-隔离保存与重读)核对写入路径与重读结果。

### T04 手动档重读

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Reload -Save (Read-Host '通过 Manual 的批次目录下 manual.sav 的绝对路径')
~~~

脚本检查写入批次 PASS 及 output.json 中的两个哈希。游戏读取新副本，在 OnSpawnComplete 暂停并等待 45 帧，写出 actual.json，与原时刻的快照比较。再执行[重读操作](T04/ReloadOperations.cs)，切换世界、取消过滤释放 150 kg、核对本地 520 kg 散料、切回母星、选两格航线、检查技能和太空服并重新登舱。重读操作随进程退出丢弃。

### T04 自动保存

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Auto -Save (Read-Host 'T01 专用存档副本的绝对路径')
~~~

新副本重复 Store，全程保护输入。在本批空目录核对活动指针和轮换路径，存档内自动保存间隔设为 1，正常推进到下一周期。监听 GameClock.DoAutoSave，只允许该周期经原生延迟流程写入 auto_save 子目录的预期文件。保存入口保留 at-save.json，写盘返回后立即暂停，取[同刻首次零步回读](../../docs/endless-galaxy/runtime-reference.md#t04-保存与重读接口)作为 expected.json。检查自动档文件头、周期、活动路径、唯一输出与 output.json。

### T04 自动档重读

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Reload -Save (Read-Host '通过 Auto 的批次目录下 auto_save 内 .sav 的绝对路径')
~~~

脚本按 auto_save 父目录找到写入批次，对照 case.txt、output.json 和结果。使用新副本验证头 isAutoSave=true、活动指针、同刻快照和与手动档相同的操作。核对 Player.log 中实际加载位置，比较 expected.json 与 actual.json。

## T05 故障隔离

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Fault -Stage Allocate -Save (Read-Host 'T01 专用存档副本的绝对路径')
~~~

按[五个故障点](../../docs/endless-galaxy/persistence.md#t05-失败隔离与重试)分别运行 Allocate、Bind、Cells、Objects、Save。每批独立启动，先核对 T01，再由 [FaultProbe](T05/FaultProbe.cs) 触发指定异常。检查 result.log 的 Injected、Trace、阻止计数和两次保存拒绝，Player.log 的 Incomplete asteroid 提示，以及输出仅有一个 input.sav。正式保护优先于测试目录的兜底拦截，出现 Unexpected save blocked 即失败。

### T05 重试与读回

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Retry -Save (Read-Host '上批 Fault 目录内 input.sav 的绝对路径')
./tests/EndlessGalaxy/run.ps1 -Case Reopen -Save (Read-Host '上批 Retry 目录内 manual.sav 的绝对路径')
~~~

[RecoveryProbe](T05/RecoveryProbe.cs) 每批从新副本进入 T01。Retry 复用同帧提交检查，在原位置放 17 kg 花岗岩和 23 kg 铜，保持暂停，等待 5 帧。验证 8192 格归属、地形、质量、分区和唯一星图实体，确认后解除阻止，存入本批 manual.sav。Reopen 校验写入批 case、结果和指纹，再独立读档复核相同断言和存档时刻、世界、建筑、人员、物品标识及格号。

## T06 目录与迁移

用 Retry 和 Manual 分别生成封闭与开放星球，再用 Reopen 和 Reload 读各自的 manual.sav。也用 M1 的 Retry 和 Auto 产物独立读档。脚本根据已通过写入批的 result.log 是否有 Catalog migrated 取证行确定迁移预期。要求新档读回为 False、M1 档为 True。按[目录接口](../../docs/endless-galaxy/runtime-reference.md#t06-目录与绑定接口)复核原星和舱排除、坐标与反向索引、模板、分区、访问和时间。开放星除封闭样本外，按[读档判据](../../docs/endless-galaxy/persistence.md#t04-隔离保存与重读)比较全部正质量格和非太空格温度，另查 Zero mass in space 日志。

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Catalog -Save (Read-Host '带目录的 Retry 批 manual.sav 绝对路径')
~~~

[CatalogProbe](T06/CatalogProbe.cs) 在暂停时逐项替换内存中的版本、身份、殖民地与地形种子、生成规则、列表、记录、坐标、名称、分区、访问数据或封存标记与快照。重建前后都要拒绝封存与两类直接保存，重建发现错误后还要拒绝写星。另查缺失目标、失效和缺失的运行时索引。每次恢复原字段并重新绑定，核对全图格值、持久对象、星图与原存档。Player.log 会记录各类目录错误，result.log 应有十五组目录拒绝。

### T06 世界与火箭引用

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Eligibility -Save (Read-Host 'T01 专用存档副本的绝对路径')
~~~

复用 Store。在母星、其他原版星、刚生成的新星、当前视角、舱室、已选目的地、航行中途、停靠、人员落地、返航后和开启重复航行后检查[世界引用](../../src/Mods/endless-galaxy/ArchiveEligibility.cs)。每次比较全部格值、分区、星图、原对象和保存阻止。要求 11 条 T06 检查以及原有 T03 Store 结果。新星在暂停 5 帧完成登记后应通过引用检查，写入结束前封存请求返回 Busy。通过 [ArchiveProbe.Reject](T06/ArchiveProbe.cs) 调用正式 ArchiveRequest.Start，核对原因、目标、暂停计数、活动请求和最后一次保存阻止编号，并用 ArchiveEligibility.Check 复核。Transport 与 Tasks 同时要求准确识别两件散料。

### T06 投递与传送

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Transport -Save (Read-Host '带目录的 Retry 批 manual.sav 绝对路径')
~~~

[TransportProbe](T06/TransportProbe.cs) 暂停时在标准导航表添加临时入站和出站关系并移除，另用真实 RailGunPayload 组件调用 Launch。检查起飞和只保留目标世界编号两种状态，再移除测试投递物。通过综合入口检查[运输引用](../../src/Mods/endless-galaxy/ArchiveTransport.cs) 及前后格子、对象、星图与保存许可。此处覆盖导航表和投递组件的直接调用，未运行完整发射器生产流程。

### T06 乘员与设备

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Passengers -Save (Read-Host '带目录的 Retry 批 manual.sav 绝对路径')
~~~

[PassengerProbe](T06/PassengerProbe.cs) 在暂停的专用副本建造母星投递器，指定新星后清除。远星放传送接收器和未开封的休眠舱。另创建一名测试复制人，存入逃生舱后启动 TravellingCargoLander，改选母星。分别核对设备、舱室和保留的目标编号，原两名复制人、额外乘员和各对象仍可定位。测试覆盖选择、装载与在途状态，退出丢弃准备工作。

### T06 移动与搬运

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Tasks -Save (Read-Host '带目录的 Retry 批 manual.sav 绝对路径')
~~~

[TaskProbe](T06/TaskProbe.cs) 暂停时用母星复制人的 MoveToLocationMonitor 指向新星，取消后留下过期目标格。另给母星 StorageFetch 指定新星散料再取消。要求仅活动引用存在时命中，保留原对象、物品、星图、格值和保存许可。测试通过 API 构造跨星关系，未实际执行跨星搬运。

### T06 封闭星盘点

```powershell
./tests/EndlessGalaxy/run.ps1 -Case Survey -Save (Read-Host 'T01 专用副本绝对路径')
./tests/EndlessGalaxy/run.ps1 -Case Reopen -Save (Read-Host '已通过 Retry 的 manual.sav 绝对路径')
```

[SurveyProbe](T06/SurveyProbe.cs) 在创建后暂停 5 帧，查世界根、存档列表、格子各层、散料、组件和状态机。再按 Retry 放置两堆散料，暂停 5 帧复查。要求分别有 1 和 3 个根，检查前后格子、星图与存档对象完整。Reopen 在原有校验后复用第二组断言。对照 result.log 的 Survey 行确认加载前后清单。

### T06 对象准入

沿用[封闭星盘点](#t06-封闭星盘点)的两条命令。[ObjectProbe](T06/ObjectProbe.cs) 在 Survey 的空星上逐项挂载测试组件、停用子节点和独立对象，模拟仅有格子层记录、缺失根登记、额外状态机、活动警报、缺失键名的静音设置和季节。注入仅发生在副本内，逐项核验原状态并还原。要求空星和还原后仅因写入进行中拒绝，异常均给出具体引用。无通知控制模组时跳过静音设置注入。两件散料在同帧尚未登记时应各命中一次。全部登记完成后及 Reopen 读回时，两件均应通过预检，仍保留原实例。

### T06 活动区域冻结

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Region -Save (Read-Host 'T01 专用副本绝对路径')
~~~

[RegionProbe](T06/RegionProbe.cs) 创建封闭星，推进 50 个 0.2 秒模拟步等水沉降。暂停后重设两块铜为 280 和 320 K，等待读回。独立探针在 SimMessages.NewGameFrame 中仅保留母星区域，分别在 5、50、150 步后等 3 个零时长帧，要求[17 项格值](../../docs/endless-galaxy/runtime-reference.md#t06-活动区域冻结)逐格完全一致。恢复该星区域 50 步后再验热传导、氧气扩散、物质总量、边界和星图。全程沿用创建阶段的保存阻止，退出时归零。

### T06 快照编解码

沿用 [Region](#t06-活动区域冻结)。[SnapshotProbe](T06/SnapshotProbe.cs) 在暂停时核对三次捕获字节一致、全部 8192 格数据与直接取值相同，检查空数据、截断、翻转一位、版本 99、错误殖民地和交换轴坐标的拒绝原因。冻结的三次采样都要与快照匹配，恢复后检查能定位到变化格。

### T06 封存与解冻

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Freeze -Save (Read-Host 'T01 专用副本绝对路径')
./tests/EndlessGalaxy/run.ps1 -Case Thaw -Save (Read-Host '已通过 Freeze 的 manual.sav 绝对路径')
~~~

[FreezeProbe](T06/FreezeProbe.cs) 直接调用正式 [ArchiveRequest](../../src/Mods/endless-galaxy/PlanetArchive.cs)。在创建期间、锁内、重复取消、另有保存阻止和锁后出现未知组件时检查拒绝、暂停计数、手动与自动保存保护。与重设铜温同帧请求封存，记录稳定后快照。探针只观察实际区域，母星推进 150 个正步，冻结星保持 8192 格及星图唯一。写独立 manual.sav 和 expected.json，验证保存前后相同，再解冻推进 50 正步。正常运行中再请求封存，外部解除暂停后同帧重暂停，检查取消和计数。再试一次，确认自动恢复速度和后续 10 正步的冻结区。

装有“通知管理”时，[ObjectProbe](T06/ObjectProbe.cs) 在封存后、写档前调用目标的 MuteAll。要求保存和解冻成功，已保存的标签与读回值完全相同，解冻后可以重新封存或解除静音。空表省略该对照字段，兼容旧批次。

Thaw 另启进程。要求恢复辐射的 128 次调用仅作用于目标的两个顶部太空行，期间暂停并阻止保存。以存档前的时钟、世界列表、星体编号、原有建筑和人员、快照完整字节对照 actual.json，在内存中模拟快照丢失、位翻转、版本 99 和封存后新增组件。检查解冻请求及直接手动与自动保存均拒绝，未生成额外存档。还原后复核对照数据，继续冻结 150 正步再解冻。两批各验证恢复后的氧气扩散、水量和热传导。

### T06 封存期间的查看与航线

```powershell
./tests/EndlessGalaxy/run.ps1 -Case Access -Save (Read-Host '已通过 Freeze 的 manual.sav 绝对路径')
```

[AccessProbe](T06/AccessProbe.cs) 独立读档并复用 Thaw 的逐格与 JSON 检查。以真实世界行、数字快捷键、星图侧栏、双击、相机定位及跟随尝试查看，核对视角、雾区、缩放、选中项和封存提示。周期截图的混合与全封存队列分别保留母星和清空。比较原世界、所有格值和对象。保留 locked.png 核对游戏实际显示。

母星新建投递器和火箭，允许探索迷雾，分别调用寻路、指定目的地和星图悬停点选。要求目标未改变、显示恢复提示、紧急落点跳过封存星。解冻后核对火箭原版无平台提示，在目标真空区放置平台后应可寻路并指定平台。最近落点重新指向 9，查看按钮和列表可用。这里只验证远处目标的路径与选择，燃料范围和人员往返由 Eligibility 验收。

### T06 星图封存与恢复

```powershell
./tests/EndlessGalaxy/run.ps1 -Case Menu -Save (Read-Host '通过 Freeze 的 manual.sav 绝对路径')
./tests/EndlessGalaxy/run.ps1 -Case Thaw -Save (Read-Host '通过 Menu 的 manual.sav 绝对路径')
```

[MenuProbe](T06/MenuProbe.cs) 在左侧边界选中封存星，使用原生 KButton、ConfirmDialogScreen 和 KScreenManager 验证取消、Esc、改选母星、重复提交及确认后的等待状态。一次加入 5 个测试组件验收 4+1 分页，另在内存损坏快照检查失败恢复。所有拒绝均应保留目标、暂停计数和保存许可。关闭模态后确认恢复与重新封存，检查侧栏、世界列表和星图，其他世界继续模拟 150 步并手动保存。再试确认后关闭星图、当前世界拒绝和运行中封存。复用 Thaw 另启进程核对存档和传播。

在批次内核对 restore.png 与 archive.png 的图标、界面位置、原生监管按钮和世界列表。以两张确认图、blocked.png、damaged.png 核对措辞、布局和点击范围。确认正文的 -sample.png 来自临时英文样本文字，只验证原生控件的自动布局。测试使用游戏内输入事件。

## T07 格子回收

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Reclaim -Save (Read-Host '通过 Menu 或 Freeze 的 manual.sav 绝对路径')
~~~

[ReclaimProbe](T07/ReclaimProbe.cs) 独立读回封存手动档，先做 Thaw 同样的输入校验。在原地保留 9 号星及其归属、分区和快照，分别发送释放、重配和回填消息。每段暂停等待 5 次零步，核对保存阻止、原生元素、托管元素、固体、温度和辐射。外部 215230 格七项和两种缓存始终一致。要求清空 8514 格，重配后仅重建 322 格外沿。回填外沿原值及区域快照后，全部格子、世界、对象、星图和时钟均与回收前一致。再冻结 50 正步，解冻后复用 Thaw 的静音、错误操作、物质守恒与传播检查。批次禁止写档。

### T07 末项解绑

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Detach -Save (Read-Host '通过 Menu 或 Freeze 的 manual.sav 绝对路径')
~~~

[DetachProbe](T07/DetachProbe.cs) 独立校验待移除多边形覆盖范围，写入可区分的镜头、定位快捷键、材料和诊断选择。由[正式入口](../../src/Mods/endless-galaxy/SurfaceTransfer.cs)执行解绑和原位恢复。先验证无锁、尚未同步、其他保存阻止、损坏外沿和异动多边形均会拒绝，再验证重复调用、提前推进、中途放锁、重建索引和直接手动与自动保存受阻。

末项注销后要求 9 号和物理区域均可重新分配，库存停用、诊断和追踪解绑，旧世界行已销毁，原生星图仍能选择原实体，静音设置保留。两处全局定位键先清空，将其中一处改到母星。恢复时要求第一处回到原位置，第二处保留新值。以同一根重新挂接，检查全部寻路表、可见性、显示与世界编号、库存、恢复的选择设置及无重复追踪，复用 Reclaim 全量核对及冻融检查。临时解绑期间必须阻止保存，探针退出后丢弃本批副本中的变更。

### T07 释放撤销与隔离

~~~powershell
$save = Read-Host '通过 Menu 或 Freeze 的 manual.sav 绝对路径'
./tests/EndlessGalaxy/run.ps1 -Case Isolate -Save $save
./tests/EndlessGalaxy/run.ps1 -Case Rollback -Save $save
~~~

[RollbackProbe](T07/RollbackProbe.cs) 分两次从完整档新副本启动。两批均先做重复请求、直接保存、立即撤销与等待读回时改变外沿的拒绝验证。Isolate 在原位回填后的最后一次校验前清空快照字节，检查告警包含阶段和星球身份。恢复字节后仍要求最后一次暂停生效、两种保存与目录查询均拒绝、原生阻止计数归零。直接反查绑定并核对完整性。

Rollback 分别插入外部保存阻止、移除后立即撤销、把请求截止时间设为已过期、模拟锁内原视角与当前视角不符，以及在运行中请求并尝试解除最后一次暂停。每次复原后核对 Detach 的格子、对象、星图、导航、设置与追踪，最后解冻并推进 50 正步。两批都只保留输入副本。

### T07 双星与独立恢复

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Dual -Save (Read-Host '通过 Menu 或 Freeze 的 manual.sav 绝对路径')
./tests/EndlessGalaxy/run.ps1 -Case Rebind -Save (Read-Host '通过 Dual 的 manual.sav 绝对路径')
~~~

[DualProbe](T07/DualProbe.cs) 从旧规则封存星 A 开始。验证重复坐标、空名称、缺失 A 的快照拒绝和恢复。B 位于 (r=0,q=−2)，封闭地形种子 −1619280120，核对同帧全图、写格追踪、殖民地身份和 A 的快照。只推进 B 与母星 50 正步，再冻结 B，仅母星推进 50 正步，保存及复核星体、人员、建筑与两份完整快照。

Rebind 重读后核对两颗星顶部的 256 格辐射恢复，比较 actual.json 与 expected.json。把 A 的快照引用改成 B 的，直接保存和解冻均应拒绝。复原后解冻 A，保持 B 完全冻结 50 正步。再冻 A、解冻 B，推进 50 正步，逐格检查 A 冻结和 B 的传播、铁矿与边界。两次都检查氧气、水量与铜温。

### T07 空星跨址交换

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Exchange -Save (Read-Host '通过 Menu 或 Freeze 的 manual.sav 绝对路径')
./tests/EndlessGalaxy/run.ps1 -Case Reswap -Save (Read-Host '通过 Exchange 的 manual.sav 绝对路径')
~~~

[ExchangeProbe](T07/ExchangeProbe.cs) 释放 9 号 A，保持原星图目标和冻结快照。B 使用新规则在 A 的旧位生成，复用 Dual 的初始写入与物理检查。A 的两个 100 kg 铜格为 280 和 320 K，B 另设为 285 和 315 K 后封存。测试恢复前取消、目标格被抢后拒绝、分配后中断继续回填。A 用 10 号和新区域复原，核对原来 8192 格的可见性、19 张寻路表和环境。两个世界均绑定且保持冻结时写手动档。

Reswap 检查独立进程中原生偏移列表逐项对应世界编号，实际与预期 JSON 完全一致。拒绝释放非末项后，先释放 10 号 A，再释放 9 号 B，再以 A、B 顺序复原到 9、10。每次回填都核对其余 215230 格、星图和存档对象，解绑前后按事件系统的实际回调对象统计库存订阅。检查两组镜头和定位键、诊断、材料、静音与追踪器，解冻 A 运行 50 正步并复核 B 完整快照。

[TrackerProbe](T07/TrackerProbe.cs) 用同一进程的母星对照每颗远征星的追踪器类型、资源标签和工作组，检查对象和标签唯一。即使旧档没有勾选新增的行星包，本机载入的预制件也会改变追踪器数量。释放后核验其他世界的实例和顺序，复用后核验已退出的实例均未出现。原位回滚验证同一诊断设置字典。提交释放后按值验证解码出的各组和禁用条件，逐一排除列表共用。Exchange 和 Offload 用原生接口关闭 A 的 CheckStressed 条件，保留 B 的相同条件，重读后分别查验。

### T07 释放态存读档

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Offload -Save (Read-Host '通过 Menu 或 Freeze 的 manual.sav 绝对路径')
$offload = Read-Host '通过 Offload 的 manual.sav 绝对路径'
./tests/EndlessGalaxy/run.ps1 -Case Reattach -Save $offload
./tests/EndlessGalaxy/run.ps1 -Case Reswap -Save (Read-Host '通过 Reattach 的 manual.sav 绝对路径')
./tests/EndlessGalaxy/run.ps1 -Case Vacate -Save $offload
./tests/EndlessGalaxy/run.ps1 -Case Refill -Save (Read-Host '通过 Vacate 的 manual.sav 绝对路径')
~~~

[OffloadProbe](T07/OffloadProbe.cs) 在 Exchange 中 A 已释放、B 复用旧位且已冻结时做手动保存。Reattach 从新副本恢复 A 到另一位置并再次手动保存，Reswap 继续重读并反向交换。Vacate 从同一 Offload 输入新副本再释放 B，验证只余 9 个原世界时保存。Refill 重读，恢复 A、B 并解冻 B。

包含释放态的档按星图位置验证永久根身份、完整快照、设置和通知，按实际物理列表核对原生偏移、库存订阅、人员建筑和时钟。读取时只有 B 占用物理空间应补 128 格辐射，两颗都已释放应补 0 格。模拟附加状态丢失、字节损坏和跨星对调，验证拒绝保存及恢复，修复后复核。读入同时另存一份的批次使用 source-expected.json 与 actual.json 比较输入，expected.json 对应本批次的新输出。

### T07 散料原生往返

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Stacks -Save (Read-Host '通过 Retry 的 manual.sav 绝对路径')
~~~

[StackProbe](T07/StackProbe.cs) 在暂停和保存保护下建立 10 号 B，将 9 号 A 上的两件散料按局部位置移到 B，再原路返回。每次只销毁已核对的两件物品，等 5 个零步确认移除后再加载，另等 5 个零步复核新实例。比对永久编号、原生组件字节、物质、变换、拾取物链表、热交换句柄、保存根和两类状态机。无人星的散料不可达时显式触发一对库存增减事件，检查只有所属星登记。每阶段全量比对其余对象、星图、分区与格值。测试要求同一读档上下文并禁止写档。

### T07 独立散料读写

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Materials -Save (Read-Host '通过 Retry 的 manual.sav 绝对路径')
~~~

[MaterialProbe](T07/MaterialProbe.cs) 在 Stacks 的两件散料之外加入静止铁矿，改铜的病菌、优先级和下落进度。用 [ArchivedStack](../../src/Mods/endless-galaxy/ArchivedStack.cs) 读写，再清空本次进程的 KSerialization.Manager 类型目录，按局部坐标独立重建。两轮都比对显式字段字节、原生组件字节、全部标签和格子。只在不写档的独立测试中清空原生目录。

启用通知管理时，三件样本先检查 52 次拒绝，覆盖未知和禁用组件、静音规则、保留量、持久和临时标签、清扫任务、部分工时、碰撞半径、下落偏移、尺寸分组，以及无效编号、坐标、元素、质量、温度、计数、优先级和运动数据。另给紧贴地面的铁矿施加向上速度，重复 14 次拒绝检查。重建后核对速度、下落进度、碰撞边界和支撑监听。

### T07 散料封存与重读

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Cargo -Save (Read-Host '通过 Retry 的 manual.sav 绝对路径')
$cargo = Read-Host '通过 Cargo 的 manual.sav 绝对路径'
./tests/EndlessGalaxy/run.ps1 -Case Unpack -Save $cargo
./tests/EndlessGalaxy/run.ps1 -Case Quarantine -Save $cargo
~~~

[CargoProbe](T07/CargoProbe.cs) 在正式封存前准备三件散料，检查保留量、未知组件和缺失保存根。封存后核对三件原生物品已注销，地表及其余对象、星图、事件和时钟完整。母星前进 50 步后保存。Unpack 重读后向版本 2 快照注入八处含正确摘要的无效数据，并在冻结地表放置额外散料，逐项核对拒绝恢复和保存。移除注入后复原、再封存 50 步、再次复原，比较原编号、物质、病菌、优先级和下落状态，再运行 10 步检查运动和质量。Quarantine 在物品重建后、最终确认前临时替换快照，要求隔离、暂停和拒绝保存，Player.log 中应有 Changed planet snapshot。

### T07 拾取次数

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case History -Save (Read-Host '通过 Retry 的 manual.sav 绝对路径')
$history = Read-Host '通过 History 的 manual.sav 绝对路径'
./tests/EndlessGalaxy/run.ps1 -Case Unpack -Save $history
./tests/EndlessGalaxy/run.ps1 -Case Freight -Save $history
~~~

[History](T07/CargoProbe.cs) 在 Cargo 的三件样本中分别设置 0、7、3 次。铜处于下落中。铁矿从 920 kg 改为 12.5 kg，仍保留 0.25 的半径和地面监听。封存前测试负数、溢出上限、其他动作履历、工时未复位。Unpack 对版本 3 验证 13 处损坏，包含版本降级、零次标记、负值和上限、原生坐标判为同格、超出上沿、无效尺寸和失去支撑。重读、复冻与再运行后核对三件的计数和铁矿的尺寸。Freight 后可按下节继续 Relocate 和 Reverse。

[Locker](#t07-满箱原生往返) 使用 T04 真实开采和多次搬运后留下的 370 kg 花岗岩。满箱往返后单独移除散料，清空 KSerialization 的类型目录，使用正式显式字段重建。原生组件字节、编号、工作次数、格子和库存均需一致。

### T07 双星散料交换

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Freight -Save (Read-Host '通过 Cargo 或 History 的 manual.sav 绝对路径')
./tests/EndlessGalaxy/run.ps1 -Case Relocate -Save (Read-Host '通过 Freight 的 manual.sav 绝对路径')
./tests/EndlessGalaxy/run.ps1 -Case Reverse -Save (Read-Host '通过 Relocate 的 manual.sav 绝对路径')
~~~

[FreightProbe](T07/FreightProbe.cs) 从含三件散料的封存档开始。A 释放后，B 在原区域的相同两个格子对调铜和花岗岩，改用 29 和 13 kg，检查 A 的三件物资逐字节一致。母星独立运行 50 正步，A 保持释放、B 保持冻结并保存。Relocate 读回后把 A 的首个编号写入 B 的快照并重算摘要，确认重复编号阻止手动、自动保存和恢复。撤掉注入，复原 A 到 10 号并解冻两颗，复核物品后再封存、保存。

Reverse 从第二份输出新副本启动，依次释放 A、B，改回 A 为 9 号、B 为 10 号。两次交换都核对原生偏移、五件物品的独立字节、所属世界、热交换句柄、总质量、库存的订阅与收发事件。单独复冻 A，推进 B 十个正步，检查 B 下落且总量守恒，A 再解冻后保留原速度和下落进度。

### T07 满箱原生往返

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Locker -Save (Read-Host '通过 Manual 的 manual.sav 绝对路径')
./tests/EndlessGalaxy/run.ps1 -Case Locker -Save (Read-Host '通过 Auto 的周期存档绝对路径')
~~~

[LockerProbe](T07/LockerProbe.cs) 在 [T04 重读](#t04-手动档重读)的两次快照比对之间，以同一次读档的原生组件目录重建两次地表储存箱。记录 (643,84) 的散料、拾取工时和使用次数，确认重读时挖掘标志已清理。传入空平台参数后复查火箭仍记得 9 号星的平台。

在暂停和保存阻止期间，[LockerPayloadProbe](T07/LockerPayloadProbe.cs) 先检查占号、错误载荷、截断、未支持组件、附加设置、损坏、预约和工作进度。撤销注入后验证原对象、格值和订阅。先给容量条改号并验证移除被拒，复位后各轮销毁都核对 0 号登记仍指向原持有者。若 0 号空闲，由探针临时登记一个未激活的对照对象，在 finally 中清理。记录本身须计入尚未统计的空闲时间，读取前后原始计时起点相同。

前两轮原生对照后，第三轮清空本测试进程的读档目录，重新解析 [ArchivedLocker](../../src/Mods/endless-galaxy/ArchivedLocker.cs) 的显式数据。三轮各移除箱内物和建筑，等五次零步确认原编号、占用格、热交换、登记和时钟事件全部撤销。重建后再等五次零步，比对全部显式和原生字节、储存和建筑登记、事件订阅、温度和过滤设置。每次复核全图、星图、其余对象、工时和平台。退锁后走原有改过滤、放出物品、选路和登舱。每批只读输入副本。

[Eligibility](T06/ArchiveProbe.cs) 在建舱、开采、建箱、搬运、返航的同一进程内留存 DigTool 返回的对象引用，在返回后比对原格子的 DigPlacer 层。随后暂停，在同一局清空探针的原生读档目录，直接重建复制人刚装满的箱子和已经落地的 370 kg 余料。核对箱内物交货后的选择状态、余料尺寸与脚下监听。在保护期内移除正下方测试格，再运行两秒，检查落到下一格、质量完整。

### T07 满箱封存与重读

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Bins -Save (Read-Host '通过 Menu 或 Freeze 的 manual.sav 绝对路径')
./tests/EndlessGalaxy/run.ps1 -Case Rebuild -Save (Read-Host '通过 Bins 的 manual.sav 绝对路径')
~~~

[BinArchiveProbe](T07/BinArchiveProbe.cs) 从没有平台的单星手动档解冻。在局部 (47,22) 和 (50,22) 用原生 BuildingDef.Build、Storage.Store 创建有不同建材、优先级、名称和温度的储存箱。放入 150 kg 花岗岩和 55 kg 铜。每次先保留 25 kg 余量，要求配送订单阻止封存。通过 UserMaxCapacity 把容量调到存量，推进 25 正步等原生动画和工作结束。校验首件箱子单独封存恢复，添加第二箱时在第一箱底格另放 23 kg 铁矿。比对实际物性、独立记录和登记。额外保存根、第三占用格和锁定后改变容量均须拒绝。封存 160 正步后手动保存。

Rebuild 重读并对照世界、人员、建筑、星体和整份快照。改动版本、数量、编号、内嵌物、位置、材料和设置后重算摘要，要求保存与恢复均被拒绝。锁定后占用第二箱上半格，确认原冲突对象和快照保留。恢复后箱龄须分别在 9～11 秒和 4.5～5.5 秒内，物性和库存逐字节一致。第二轮由探针调用星图动作和确认按钮，核对重复提交、关闭星图及暂停计数。封存 50 正步再恢复。从过滤列表移除铜，运行 20 正步后核验同一件铜、150 kg 库存和 228 kg 总量。

### T07 挖掘标记

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case Dig -Save (Read-Host '通过 Retry 的 manual.sav 绝对路径')
~~~

[DigProbe](T07/DigProbe.cs) 在正式封存开始后、实际写入前投放挖掘指令。检查原生任务、格子和挖掘组件均在场，第一次请求和活动时的新请求都被拒绝。发送 Cancel，在动画中验证阻止，等标志销毁再等五个暂停回读。只允许移除确认为原对象的键。

分别注入字典空值、已经销毁的旧对象及其他层的失效引用，另在原生清理与目录更新之间替换占用对象。每次都要阻止封存并保留现场。对照母星上新建和取消的挖掘标记，确认其原生行为后撤去探针注入。比较原格值、分区、星图、保存对象和两件散料。最后让 B 复用 9 号，A 以 10 号恢复。另在 [Eligibility](T06/ArchiveProbe.cs) 的实际开采和返航中确认原来的 (643,84) 格只保留散料。

### T07 双星满箱换址

```powershell
./tests/EndlessGalaxy/run.ps1 -Case BinReuse -Save (Read-Host '通过 Bins 的 manual.sav 绝对路径')
./tests/EndlessGalaxy/run.ps1 -Case BinMove -Save (Read-Host '通过 BinReuse 的 manual.sav 绝对路径')
./tests/EndlessGalaxy/run.ps1 -Case BinSwap -Save (Read-Host '通过 BinMove 的 manual.sav 绝对路径')
./tests/EndlessGalaxy/run.ps1 -Case BinLoad -Save (Read-Host '通过 BinSwap 的 manual.sav 绝对路径')
```

[BinExchangeProbe](T07/BinExchangeProbe.cs) 从地表版本 4 的两箱一堆开始。前 3 批各自读取上批的副本，对比 source-expected.json，另存 manual.sav 和新的 expected.json。最后一批只从活动档副本验证。每批先校验上游用例、成功标记和摘要。

- BinReuse 释放 A 的 9 号世界。B 在同一对局部格建箱，箱名、优先级、材质、储量和散料都与 A 有别。预热后再写 285/315 K 铜标记并冻结。A 使用原始快照中的实际温度。
- BinMove 重读 A 已释放、B 占原位的状态。在 B 快照分别改箱体、内物、散料编号与 A 的三种对象冲突，重算摘要。错挂和九种冲突都须在保存及分配前拒绝。A 换到 10 号后同时重建两星库存，再封存保存。
- BinSwap 重读后依次释放 10、9，恢复 A9、B10。核对四箱、六件、351 kg、10 个永久编号、两类热交换和 6 个独立保存根。各星单独推进 25 正步，核对另一星快照、计时与库存，再保存活动档。
- BinLoad 核对星体、人员、建筑、16384 格、库存与设置。活动档按[原生交货和加载差异](../../docs/endless-galaxy/runtime-reference.md#t07-满箱显式读写)在保存前写入选择组件预期，分别要求交货时关闭、重读时启用，内物两次都不可选且动画隐藏。按地表快照恢复时逐字节比较。最后按 B、A 顺序封存，核验旧时钟回调清零及 0 号对照。

### T07 满箱跨周期

```powershell
./tests/EndlessGalaxy/run.ps1 -Case BinClock -Save (Read-Host '通过 BinMove 的 manual.sav 绝对路径')
./tests/EndlessGalaxy/run.ps1 -Case BinWake -Save (Read-Host '通过 BinClock 的 manual.sav 绝对路径')
```

[BinClockProbe](T07/BinClockProbe.cs) 从双星换址后的第 6 周期读回，起点为 4020～4035 秒。母星两名复制人处在真空中，沿用 T03 的 Provision，两人各穿一套满氧服，每段检查呼吸、穿戴、余量、存活及母星归属。在副本内暂时将 SaveGame.AutoSaveCycleInterval 设为 0，三段模拟后复原，再写本批专用手动档。

- BinClock 让 A10 保持冻结，B9 连续运行三段各 300 正步。对比 A 的全部格子和快照，按操作组件实例统计 B 的 NewDay。B 每箱只应有一次回调和一项值为零的使用率，空闲时间从第 7 周期开始重新累计。复核建造时刻、库存、人员、建筑和 B 的实际温度变化。
- BinWake 重读双冻结档，破坏快照时刻、箱龄、活动或空闲时间并重算摘要，分别验证手动与自动保存和恢复均拒绝。按[跨周期精度](../../docs/endless-galaxy/runtime-reference.md#t07-满箱跨周期)严格预测重建的建造时刻，其余物件字节须相同。两星恢复后重新封存，再次恢复 A 并单独运行 25 正步，核验 B 保持冻结。

### T07 基础管道原生往返

```powershell
./tests/EndlessGalaxy/run.ps1 -Case Pipes -Save (Read-Host '通过 Menu 或 Freeze 的 manual.sav 绝对路径')
./tests/EndlessGalaxy/run.ps1 -Case PipeLoad -Save (Read-Host '通过 Pipes 的 manual.sav 绝对路径')
```

[PipeProbe](T07/PipeProbe.cs) 用无源汇、无阀门的独立管道建立[原生存读对照](../../docs/endless-galaxy/runtime-reference.md#t07-基础管道原生往返)。

- Pipes 解冻 A9，在同样的四格上放置基础液管和气管。核验四向流表、两层连接、建材、优先级、保存身份和结构热交换。分别装入水和氧，含空段、部分装载和带菌满段。暂停安装前后比对其他世界的管段。推进 25 正步后核对管内外温差缩小，再检查封存准入、手动保存和本批指纹。
- PipeLoad 从上批输出重新启动。对比全部管段、时间、建筑和人员，标记首段液管排空，核对任务后取消，重新逐字节比较。持有保存阻止标记，先取出每段的全部内容再移除实物。检查格写入、结构热交换、流表、端点、回调、保存根、其他世界和空星封存。此批只读入副本。

### T07 基础管道显式读写

~~~powershell
$inputPipe = Read-Host '通过 Pipes 的 manual.sav 绝对路径'
./tests/EndlessGalaxy/run.ps1 -Case PipeCopy -Save $inputPipe
./tests/EndlessGalaxy/run.ps1 -Case PipePhysics -Save $inputPipe
$restored = Read-Host 'PipeCopy 的批次目录'
$control = Read-Host 'PipePhysics 的批次目录'
if ((Get-FileHash -LiteralPath "$restored/pipe-physics.json").Hash -ne (Get-FileHash -LiteralPath "$control/pipe-physics.json").Hash) {
    throw 'Different pipe physics'
}
~~~

两次输入使用同一个 Pipes 输出，各自加载全新副本。两批均取消一次排空工单，推进 25 正步，输出 8 段的管壁、内容、温度、病菌数量、分配质量和累计小数，核对两批文件完全相同。PipePhysics 保留原管，用作原生对照。两批均验证结束后空星可再次封存。

- [PipeCopy](T07/PipeCopyProbe.cs) 在推进前后各往返一次。暂停且持有保存阻止时，按编号排序，分别记录原生保存根和显式数据。检查排空、受损载荷、缺段、重复占位、连接错位和内容变化等拒绝原因。全部移除后在最后一段注入替换占用和流表余料，均须在首段重建前拒绝。恢复后核对两份字节、注册表、温度句柄、编号、星图和全图格值。
- [额外连接组合](T07/PipeTopologyProbe.cs) 先移除折线，在同星按非路径顺序建管。独立气管紧贴未与之相接的四段环，另放五段十字液管。使用砂岩、二氧化碳和污染水，按各段指定质量装入带菌物质后立即验证移除和重建。核对三组网络、分配状态和完整实物。原址重建及清理均要求地表写入为零。

### T07 基础管道封存与重读

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case PipeArchive -Save (Read-Host '通过 Pipes 的 manual.sav 绝对路径')
./tests/EndlessGalaxy/run.ps1 -Case PipeWake -Save (Read-Host '通过 PipeArchive 的 manual.sav 绝对路径')
./tests/EndlessGalaxy/run.ps1 -Case PipeReload -Save (Read-Host '通过 PipeWake 的 manual.sav 绝对路径')
./tests/EndlessGalaxy/run.ps1 -Case PipeMixed -Save (Read-Host '通过 PipeReload 的 manual.sav 绝对路径')
~~~

[正式管网封存](T07/PipeArchiveProbe.cs)按原生管道、纯管网冻结、活动重读和混合冻结四种输入顺序运行。前三批分别另存手动档和指纹。对每次状态转移检查地表格写入、其他世界的管段、保存锁和操作后的准入状态。

- PipeArchive 依次在液管接入源、气管接入汇，要求只拒绝有端点的整组管道。另在管段增加错误层，在提交后标记排空，确认拒绝后原物和引用完整。全部清除后封存，核对 160 正步后快照和 8192 格，保存版本 5 手动档。
- PipeWake 输入在活动档重读后立即封存，要求 8192 格辐射均为零且读档时补写零次。用[损坏探针](T07/PipeDamageProbe.cs)重算摘要并分别尝试手动、自动保存和恢复。恢复锁定后向末段位置注入管内物，检查首次写入前退出。移除冲突后恢复。再通过星图确认、重复提交和关闭地图验证一次封存和恢复，期间冻结 50 正步。恢复后推进 25 步，保存原生活动档。对同一 Pipes 输入的 PipePhysics，逐段核对 pipe-physics.json。按两次冻结时长修正建造时刻以保持管龄，比较其余全部字段和病菌累计小数。
- PipeReload 验证活动档的管道和管内物，装上两箱矿物、一堆散料，另在第一个箱子底格叠加气管和液管。检查四层实物的独立位置和编号，封存 160 步再保存。
- [PipeMixed](T07/PipeMixedProbe.cs) 重读 10 段混合快照，继续注入箱体、箱内物和散料的编号冲突。恢复并运行 25 正步，核验同格箱体、矿堆、温度和病菌。在再次封存前先做 45 个暂停零步的[独立对照](../../docs/endless-galaxy/runtime-reference.md#t07-基础管道封存与重读)，核对母星产卵、时钟和当前地表。再次封存期间要求全局编号、其他世界及星图完整，核对所有载荷记录。

### T07 双星管网换址

~~~powershell
./tests/EndlessGalaxy/run.ps1 -Case PipeReuse -Save (Read-Host '通过 PipeReload 的 manual.sav 绝对路径')
./tests/EndlessGalaxy/run.ps1 -Case PipeMove -Save (Read-Host '通过 PipeReuse 的 manual.sav 绝对路径')
./tests/EndlessGalaxy/run.ps1 -Case PipeSwap -Save (Read-Host '通过 PipeMove 的 manual.sav 绝对路径')
./tests/EndlessGalaxy/run.ps1 -Case PipePairLoad -Save (Read-Host '通过 PipeSwap 的 manual.sav 绝对路径')
~~~

[双星实物交换](T07/BinExchangeProbe.cs)同时检查四层同格物体和[独立管网](T07/PipeExchangeProbe.cs)。任一星的管网发生变更时，按实物编号及单元格逐段核对其他世界的连接、管内物、病菌分配元素、分配质量和累计小数。

- PipeReuse 释放有 10 段管道的 A，在旧编号与旧区域生成 B。B 有一段独立气管、紧邻的气管环和十字液管，另在箱底同格叠加两种独立管。检查 12 段、两箱、一堆散料和已释放 A 的快照，手动保存。
- PipeMove 重读 A 释放和 B 冻结的手动档。交换快照，分别将箱体、箱内物、地面矿堆和管段改成另一星的四种编号并重算摘要。检查恢复与保存均拒绝。修复后把 A 恢复到 10 号世界，打开两星后核对所有物品归属与实际流表，再封存并保存。
- PipeSwap 读取换址后的冻结档，依次释放 A、B，再按原始位置恢复。分别保持另一星冻结并推进 25 正步，核对热交换、病菌、管龄和存量。再次同时恢复，手动保存活动档。
- PipePairLoad 从活动档重读。原生流表重新分配时，以实际管内物作为分配元素和质量，病菌小数归零。按此规则独立预测并核对两星的 22 份管段记录。先封存 B，再查 A 的管网和实物，最后封存 A。

## 测试写入隔离

[TestPaths](TestPaths.cs) 在加载前检查摘要和周期截图均以批次目录为根，日志应有 Isolated summary and timelapse paths。即使只推进模拟也可能生成 RetiredColonies 下的周期截图。脚本核对 Player.log 的截图路径。活动存档指针限制在本批目录，测试入口拦截未安排的保存请求并判为失败。

探针只在消费一次性标记后启用补丁，跳过 SteamAchievementService.Unlock 并记录请求。建舱时在 result.log 核对 Skipped Steam achievement SOFT_LAUNCH。脚本检查 Player.log 中的 SetAchievement 和 StoreStats，发生写入即失败。

## T01 只读布局探针

按[游戏内自动化测试](../../docs/agents/game-testing.md)准备 PowerShell 7、Steam 和启用《眼冒金星》的专用测试档。当前用已启用的本地 `camera-zoom` 加载独立 DLL。沿用现有模组组合，火箭相关模组可能改变舱尺寸。先查[上次结果](../../docs/endless-galaxy/progress.md#当前交接点)。

在仓库根目录执行，输入专用副本的绝对路径。

```powershell
./tests/EndlessGalaxy/run.ps1 -Save (Read-Host '测试存档副本的绝对路径')
```

脚本在 `%TEMP%/ovoni-endless-galaxy-<GUID>/` 备份配置并复制输入。所有批次读档后记录 `DLC runtime=… save=… aquatic=…`，分别取本机启用内容、存档列表和水生行星包在本档的实际开关。最后一项须与本档 `DLC5_ID` 相符。Layout 消费一次性标记，在读档完成后等待 45 帧，记录种子、世界分类、偏移与尺寸。逐格对照容器矩形及无主区域，拒绝重复编号、重叠与越界。用待拆舱列表的私有副本模拟放置 64 × 128 星球，按当前舱尺寸重复执行原生只读搜索，分别报告几何舱位、空闲编号及两者较小值。空间不足时记录原因也符合 T01。

同帧比较世界列表和每格的归属、元素、质量、温度、病菌类型、病菌数、属性。按[验收条件](../../docs/endless-galaxy/verification.md#世界生命周期)复核 `result.log` 末行 PASS、`Player.log` 的实际加载与异常、脚本退出及哈希。超时按[恢复步骤](../../docs/agents/game-testing.md#超时与恢复)处理，本项目临时文件为 `Local/camera-zoom/GalaxyProbe.dll` 和 `GalaxyProbe.run`。
