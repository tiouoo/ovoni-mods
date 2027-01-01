# 游戏数据与接口速查

[当前交接点](progress.md#当前交接点) · [容量边界](capacity.md) · [存档设计](persistence.md) · [探针与复现](../../tests/EndlessGalaxy/README.md)

**先查本页和对应设计，再查游戏。** 复用已核对的签名、常量与实测记录。遇到新问题，先查本页指向的源码或上次日志。只有版本或程序集变化、已有证据冲突、缺少目标接口细节、用例要求复测时，才针对缺口查询。把新增结论、版本、来源和适用条件写回，测试结果同步入台账。

当前进程、启用的模组、输入文件和空闲位置随时会变。启动前由脚本核对现场，写入前在主线程按当前存档重新检查编号、待拆舱、网格与 DLC。历史 PID、空位和编号仅供复现。

## 版本与查找入口

2026-12-31 的 T01 使用 OniMoono，Player.log 报告 U60-766861-SCRP (release)。KleiVersion.ChangeList 和 BuildBranch 是编译期常量，游戏更新时以本次 Player.log 和实际引用的 DLL 为准。仓库根 .env 的 ONI_GAME_DIR 指向游戏目录，Managed 相对路径为 `OxygenNotIncluded_Data/Managed/`。测试项目从 [Directory.Build.props](../../tests/Directory.Build.props) 继承 net48、ManagedDir。游戏资源在 `OxygenNotIncluded_Data/StreamingAssets/`，混合模板路径见[星球池](gameplay.md#星球池)。

| 目标 | 本次文件 SHA-256 | 已查类型 |
| --- | --- | --- |
| Assembly-CSharp.dll | `CBA727D58FBF6DEB267BAE45FA79F00F1138C24B594902308DA1EE90794EF9E5` | KleiVersion、ClusterManager、BestFit、Grid、WorldContainer、PendingRocketInteriorDestruction、TUNING.ROCKETRY、SaveLoader、Game |
| Assembly-CSharp-firstpass.dll | `1D90137AFE1B61BA2C195FF53B0FB622AD6DBBF5615D24BCC775A3D2A7772154` | DlcManager |

2027-01-01 安装水生行星包后，构建为 U60-766861-SCRPA (release)，上表两份 DLL 指纹相同。DlcManager 将 Steam 4310080 对应为 DLC5_ID。游戏报告已载入资源。DlcManager.GetActiveDLCIds 根据本机订阅及设置返回可用内容。Game.IsDlcActiveForCurrentSave 读取本档启用项，纯内容包才按订阅判断。SaveLoader.IsDLCActiveForCurrentSave 在此版标为过时。混合模板和依赖见[星球池](gameplay.md#星球池)。

同机临时缓存为 `%TEMP%/ovoni-eg-ref-46b10c0/<类型>.cs`，可直接读目标方法。缓存可能被清理。本次使用 ilspycmd 9.1，位于 `%TEMP%/ovoni-geyser-*/tools/ilspycmd.exe`。只在需要新类型或复核变动时使用 `ilspycmd -t <类型全名> <目标程序集>`。本机绝对路径、反编译代码、DLL、完整日志和存档留在本地。

release 766861 的 `KMod.Mod` 读取 `mod_info.yaml` 时，在 `requiredDlcIds`、`forbiddenDlcIds` 均为空时解析旧字段 `supportedContent`。按仓库清单使用 `EXPANSION1_ID` 会要求《眼冒金星》。该路径有弃用提示。2026-12-31 用 `ilspycmd -t KMod.Mod` 在上述 Assembly-CSharp.dll 核对。

## 已核对的调用路径

| 需要的数据 | 读取方法及边界 |
| --- | --- |
| 读档时机 | [GalaxyProbe.cs](../../tests/EndlessGalaxy/GalaxyProbe.cs) 消费一次性标记。MainMenu.OnSpawn 后通过 LoadScreen.DoLoad 读副本，Game.OnSpawn 后订阅 OnSpawnComplete 委托，回调再等 45 帧。 |
| 种子与内容 | `SaveLoader.Instance.clusterDetailSave.globalWorldSeed`、`SaveLoader.Instance.GameInfo.dlcIds`。本次用 `DlcManager.IsExpansion1Active()` 和存档包含 `DlcManager.EXPANSION1_ID` 双重检查，模板还要按存档判断额外 DLC。 |
| 容器 | `ClusterManager.Instance.WorldContainers` 是 `List<WorldContainer>`。读取 id、WorldOffset、WorldSize、worldType、IsStartWorld、IsDiscovered、IsDupeVisited。先按 IsModuleInterior 计舱，其余有 AsteroidGridEntity 计行星，剩余单列。`activeWorldId` 指当前世界。 |
| 编号 | `GetWorld(int id)` 按 id 搜索。私有 GetNextWorldId 只从已注册容器取占用，在 0～254 找首个空位，耗尽返回 255。`INVALID_WORLD_IDX` 为 byte.MaxValue。容器 id 是 int，InitializeWorldGrid 和 OnWorldGenComplete 写 `Grid.WorldIdx` 时转 byte。Game.cs 中还有 `WorldContainers[num]` 按格子编号索引，M2 需验证稀疏编号。 |
| 归属 | [LayoutProbe.cs](../../tests/EndlessGalaxy/LayoutProbe.cs) 按左下角和宽高构建半开矩形，用 `Grid.XYToCell(x,y)` 对照全图。每个格子只归一个容器，稳定档其余格应为 255。对照 WorldIdx、ElementIdx、Mass、Temperature、DiseaseIdx、DiseaseCount、Properties。 |
| 只读找空位 | `BestFit.GetGridOffset(worlds, pending, size, out offset)` 返回**所需网格尺寸**，偏移在 out 参数。existing 和 pending 分别取 WorldContainers 与 PendingRocketInteriorDestructions。以两格间距从左到右、再向上找位，首个结果可能超出高度。检查正尺寸、非负偏移、右上界和返回尺寸。 |
| 舱位预算 | `TUNING.ROCKETRY.ROCKET_INTERIOR_SIZE` 默认 32×32，读取运行值。BestFit.CountRocketInteriors 忽略待拆舱。复制 pending，在副本上用 position 和 size 追加假想矩形，逐次 GetGridOffset，直到超界。可用数取能装下的舱位数和剩余编号数较小者，另计待处理预留。 |
| 写入副作用 | CreateRocketInteriorWorld 先取空间，再取共用编号。`Grid.GetFreeGridSpace` 成功调用 SimMessages.SimDataResizeGridAndInitializeVacuumCells 并刷新 roomProber。`Grid.FreeGridSpace` 调用 SimDataFreeCells，还改写左右及上方相邻元素。两者都不用于只读测量。 |
| 开局与读档 | BestFitWorlds 在启用星团时给结果宽度加 136，高度至少 136。CreateAsteroidWorldContainer 绑定 Asteroid 预制体和星图实体。SaveLoader 读档会调用 SimMessages.DefineWorldOffsets。运行中新增世界是否需要同步原生偏移仍待 T02。 |

## T02 局部写入接口

以下为 release 766861 的托管调用路径，原生模拟的实效待按[隔离流程](persistence.md#t02-隔离验证)验证。2026-12-31 用 Get-FileHash 复核上表两个程序集，另用 ilspycmd 在 Assembly-CSharp.dll 核对 ProcGenGame.Cluster、ProcGenGame.WorldGen、ProcGenGame.WorldGenSimUtil 和 SimMessages，缓存与上节同目录，文件名采用完整类型名。

- **开局重置**。Cluster.Generate 先按原列表下标给四种种子加偏移并 Initialise，再启动 ThreadMain → BeginGeneration → GenerateClusterWorlds。子世界混合后按与起始星的距离排序。每颗参与生成的星球在 GenerateOffline 前调用 GridSettings.Reset 和 BackwallManager.Clear。RenderOffline 内 doSettle 为真时进入 WorldGenSimUtil.DoSettleSim，调用 Sim.SIM_Initialize、创建元素与病菌表、SimDataInitializeFromCells、Sim.Start，正常结束时 Sim.Shutdown。初始化消息携带整幅格子、病菌和背景墙数据，没有局部偏移参数。关闭沉降或只选一颗星仍会经过前两处重置。
- **预留与注册**。Grid.GetFreeGridSpace 成功时发送当前网格宽高、目标宽高和偏移，随后刷新房间。WorldContainer.OnPrefabInit 会把自身追加到 WorldContainers。SetWorldDetails(null) 会取整图尺寸并标为已访问母星。传入有效 WorldGen 时依赖 Settings、生成子世界和 data.biomes 等，初始发现状态取 isStartingWorld。SetDiscovered(false) 会发事件。ClusterManager.CanSave 取决于已生成状态和阻止计数，AddSaveBlocker 返回的非零 ID 需恰好释放一次。
- **元素**。本次用 ilspycmd -t SimHashes 确认 Vacuum、Unobtanium、Granite、IronOre、Oxygen、Water、Copper 枚举。元素索引与物性在加载后取运行时表。
- **单格消息**。SimMessages.ReplaceElement(gameCell, new_element, ev, mass, temperature, diseaseIdx, diseaseCount, callbackIdx) 查表后调用 ModifyCell(gameCell, elementIdx, temperature, mass, disease_idx, disease_count, ReplaceType.Replace, false, callbackIdx)。注意温度和质量顺序互换。查表返回 ushort.MaxValue 时跳过，Grid.IsValidCell 只看一维编号范围。ModifyCell 对零容量元素的正质量及部分异常温度会修正，调用方先核对坐标、归属、元素和有限值。背景墙 SetBackwallData 与分区 ModifyCellWorldZone 各有独立消息。
- **模拟回读**。Game.SimEveryTick 可调用 UnsafeSim200ms(0.2f) 或 UnsafeSim200ms(0f)。后者同样会发帧。UnsafeSim200ms 仅把 IsDiscovered 的容器加入活动区域，携带矩形、日照与宇宙辐射。调试揭雾也能令 IsDiscovered 返回真。SimMessages.NewGameFrame 会裁剪坐标，右界最大为网格宽，上界最大为网格高减一。Game.StepTheSim 通过 PrepareGameData 更新 Grid 指针，numFramesProcessed 大于零时 UnsafeSim200ms 才调用 world.UpdateCellInfo 和 UpdateNavGrids。取样复制数值，禁止跨帧持有原生指针。
- **顶部与编号**。StepTheSim 收到变为固体的有效世界格时，在编号小于列表长度的条件下用 WorldContainers[编号] 取容器。非舱格若 y > offset.y + size.y − Grid.TopBorderHeight 则发送 Dig。TopBorderHeight 初值 2。读档 SaveLoader 在 InitializeWorldGrid 后按容器顺序发送 DefineWorldOffsets，内容为数量及逐项偏移和尺寸，没有 id 字段。CreateRocketInteriorWorld 内未直接发这条消息。运行中新增行星是否需要重发全表待测。

### T02 动态容器

2026-12-31 复核 release 766861。用 ilspycmd 核对 AsteroidConfig、AsteroidGridEntity、ClusterGridEntity、ClusterGrid、WorldInventory、SaveManager、Klei.Data 及 firstpass 的 ProcGen.WorldGenSettings、ProcGen.MutatedWorldData、ProcGen.World。仍可按上文临时缓存读取。

- Game.IsOnMainThread() 对照主线程。Game.IsLoading()、Game.IsQuitting() 和 ClusterManager.CanSave 用于检查切换与保存状态。Game.DelayedSave 在调用 SaveLoader.Save 前等待 CanSave。SaveLoader.Instance.saveManager.GetLists() 按 Tag 取 SaveLoadRoot 列表，配合 Grid.ObjectLayers 检查目标区。
- 原生 Asteroid 预制体包含 WorldInventory、WorldContainer、AsteroidGridEntity、OrbitalMechanics、季节和警报组件。SetID 同步 ParentWorldId。WorldGen 的字符串构造函数会加载设置，WorldGenSettings 通过 MutatedWorldData 复制模板。expansion1::worlds/TundraMoonlet 在 ForestStartCluster.yaml 和对应世界 YAML 中为 64×128。仅借用模板元数据，独立设置尺寸和偏移，清空副本季节，初始化 generatedSubworlds 空列表，Klei.Data 构造函数初始化 biomes。SetWorldDetails 使用上述数据，生成局部地形仍由 LocalTerrain 负责。
- AsteroidGridEntity.Init 在激活前传名称、坐标和图标。OnSpawn 在已揭示位置会引发揭雾，基类向 cellContents[Location] 追加实体。隔离测试只用现有星图内未揭示的空格。SetDiscovered(false) 中 false 控制是否揭示地表，世界本身会设为已发现。

release 766861 首批同帧提交观察到 SetActive(true) 后容器已登记，目标格实体仍为 0。用 ilspycmd 在 firstpass 核对 KMonoBehaviour.Start 调用 Spawn，后者按 isSpawned 去重，MyAttributes.OnStart 后调用 OnSpawn，异常会写日志。正式入口激活后显式调用 AsteroidGridEntity.Spawn，在发现事件前检查目标格恰有本实体，后续模拟再查重复。AxialI 用 r、q 字段记录位置，默认 ToString 只给类型名。

同版本 ClusterFogOfWarManager.Instance 监听 DiscoveredWorldsChanged。SetDiscovered(false) 触发 UpdateRevealedCellsFromDiscoveredWorlds，已注册的行星使 RevealLocation 最小半径为 1。每个此前未完整揭示、此次有效揭示的格再向外两圈 PeekLocation，将点数至少提高到 0.01。进度为点数除以运行时 ROCKETRY.CLUSTER_FOW.POINTS_TO_REVEAL，最大为 1。星图可见性取决于此进度。

### T02 元素约束

release 766861 的 `StreamingAssets/elements/` 下 special、solid、gas、liquid 四份 YAML 及 `ilspycmd -t ElementLoader`、`-t Element` 核对如下。FindElementByHash 和 GetElementIndex 读 elementTable[(int)hash]，ModifyCell 按 idx 取 elements 列表，检查两个位置指向同一有效对象。IsState 按低两位取相态。加载器默认低温 0 K、高温 10000 K，气体 maxMass 设为 1.8 kg。下表为原始值，游戏内预检以加载后的表为准。对本模板按 maxMass 限制初始质量，温度严格位于相变点之间，真空为零质量零温度。ModifyCell 对温度高于 10000 K、负温和正质量零温会使用默认温度。

| 元素 | 相态 | maxMass (kg) | 低温 / 高温 (K) |
| --- | --- | --- | --- |
| Vacuum | Vacuum | 0 | 0 / 0 |
| Unobtanium | Solid | 20000 | 0 / 10000 |
| Granite | Solid | 1840 | 0 / 942 |
| IronOre | Solid | 1840 | 0 / 1808 |
| Copper | Solid | 3870 | 0 / 1357 |
| Oxygen | Gas | 1.8 | 90.19 / 10000 |
| Water | Liquid | 1000 | 272.5 / 372.5 |

### T02 同帧结果

2026-12-31 release 766861，[Commit](../../tests/EndlessGalaxy/README.md#t02-同帧提交) 第四批 %TEMP%/ovoni-endless-galaxy-734288a2-6782-451e-aee0-93f18aa6bca9/。与下方 T01 相同输入和模组组合，另载入 EndlessGalaxy.dll。7 个元素运行时索引为 Unobtanium 119、Granite 64、Vacuum 211、Copper 14、Oxygen 183、Water 172、IronOre 112，容量和温度阈值符合上表。每次仍按运行时表解析。

原 9 个世界、5127 个保存对象、397 格星图和 67 个实体。存活复制人用 Components.LiveMinionIdentities 计为 2，保存列表中带 MinionIdentity 的有 22 个。未揭示空格 (r,q) = (-11,0)，发现后新增揭示 4 格，窥视 12 格。新世界 id 9、偏移 (602,0)、64×128、已发现未访问。8192 格归属和 5999 次 ModifyCell 参数逐一符合，目标外 215552 格的七项值、原对象、世界与星图实体完整。仅覆盖同帧，消息生效与物理回读另测。

### T02 模拟采样接口

release 766861 的 Game.SimEveryTick 将单次 dt 限制到 0.2 秒，每 12 个子步发一个 0.2 秒正步。NewGameFrame 的 activeRegions 在 UnsafeSim200ms 里按已发现容器顺序加入，region.first 是偏移，second 是偏移加尺寸。用两处 Postfix 核对消息数与返回数，回读时复制格值。Game.StepTheSim 把掉落液体转交 FallingWater.instance，GetInfo(cell) 按粒子当前格返回元素索引到总质量的字典，落地后 AddRemoveSubstance 异步回写。ilspycmd 核对 SpeedControlScreen、FallingWater，缓存同上。SpeedControlScreen.IsPaused 取决于 pauseCount，Unpause(false) 每次只减一，归零才恢复速度。

### T02 分区与物质流失

release 766861，ilspycmd 核对 SubworldZoneRenderData、Klei.WorldDetailSave 和 firstpass 中 ProcGen.SubWorld、Delaunay.Geo.Polygon。GenerateTexture 默认所有格为 Space，模拟使用 255，其他分区用 ZoneType 转 byte。读档和切换按 clusterDetailSave.overworldCells 的多边形覆盖整数坐标。PlaceInteriorTemplate 用 ModifyCellWorldZone、worldZoneTypes 和多边形同步三处状态。

实测空位原为 Space。仅写封闭岩层时，第 5 正步氧气 1.2794906 kg、水 420 kg，重发 10 项 DefineWorldOffsets 结果相同。单改地层为 Sandstone 后总量恢复。原型对局部 0～125 行设置地层，保留顶部两行太空，用半格边界矩形描述整数格。偏移表在本轮实测中未解决漏气问题，后续登陆、存读档仍要单独验证。

### T02 原生分配外沿

release 766861，上述专用档仅调用 Grid.GetFreeGridSpace 的对照批 %TEMP%/ovoni-endless-galaxy-abcc5db6-e462-4af5-91b1-dee6f44840cc/。第 50 正步分配，第 55 正步检查。目标两侧 x=601、666 的 y=0～128，加上 y=128 的 x=602～665，共 322 格从真空变为 9999 kg、0 K 的 Unobtanium，归属仍为 255。其他全部无主格七项一致。与 Grid.FreeGridSpace 中清理侧面、上方的范围吻合。不得用 FreeGridSpace 试图恢复。正式预检保护目标和裁剪到全图的一格外沿。该批贴底，底部有余量的布局另测。

### T02 物理与原世界对照结果

release 766861、提交 1910f01，输入与 T01 相同。Control A、B、C 和 Physics 使用同一正式 DLL（SHA-256 前 12 位 A9A44EE68A2E）、探针（2507AF37EBAD）和 57 条加载。批次目录在 %TEMP% 下，依次为 `ovoni-endless-galaxy-6169b629-d6ef-4abf-ada1-36fee57b62ed`、`ovoni-endless-galaxy-b24eff41-7f8b-4082-8f55-b9e804f6b46c`、`ovoni-endless-galaxy-c24f8d56-09b4-429a-9c5e-0005dbb90e41`、`ovoni-endless-galaxy-0a50cc2b-ff46-48be-a675-01a9be4c937a`。见[对照脚本](../../tests/EndlessGalaxy/README.md#t02-原世界对照)。

每批主线程从 OnSpawnComplete 记录正步 200、零时长帧 46。第 50 正步保存起点，Physics 在该步提交，后 150 正步均覆盖 [602,666) × [0,128)。第 1 步角格仍真空，第 2 步读到 20000 kg 中子物质。每次采样 8192 格归属、376 格封闭边界、214 格铁矿和 648 格外围检查通过。

| 相对秒 | 氧气总量 / 源 / 末格 (kg) | 水总量 / 底格 / 在途 (kg) | 铜冷端 / 热端 (K) |
| --- | --- | --- | --- |
| 1 | 1.5000001 / 0.94578433 / 0 | 500 / 0 / 0 | 298.75 / 301.25 |
| 10 | 1.5 / 0.30199865 / 0.18968225 | 500 / 500 / 0 | 299.6875 / 300.3125 |
| 30 | 1.5000001 / 0.2501195 / 0.24985576 | 500 / 500 / 0 | 299.6875 / 300.3125 |

每步复核目标外 215552 格，其中原世界 140448 格。世界归属、原中子边界、格属性、外围与其他无主格满足预期。4046 个 BuildingComplete 与两名存活复制人一致。Physics 与 A 起点对象持久编号、类型和世界相同，B 起点多一粒种子。10 秒时 Pacu 6976082 消失、出现 FishMeat，30 秒时 SlimeMold 7037651 消失，各批一致。新增鱼肉编号因星球与自然掉落顺序不同，按类型、世界和数量比对。

同模拟时刻的动态值有差异。A/B 在 0、1、10、30 秒分别有 1281、1290、1407、1611 个原世界格不同，A/Physics 分别为 1260、1291、1424、1627。30 秒时母星格子总质量 B−A 为 −0.001733 kg，C−A 为 +0.004612 kg，Physics−A 为 +0.001712 kg。原有世界 1、2、4 中可见真空与少量物质的差异，两组纯对照也复现。10 秒时世界 1 的 Physics−A 为 −1.783334 kg，其中格 37868 约 −1.087 kg，写入前 Physics 的 Puft 6976520 已位于该格且停留至 10 秒，三组对照该格都没有这只生物。PuftConfig 以污染氧为食。该处与生物位置差异相符，未逐条追踪消费消息。动态计数用于本次对照，不能作为其他输入的固定容差。

**保存保护后回归**　a2bfbec，Control A、B、C 与 Physics A、B 见[台账](progress.md)。Physics A 起点世界 2 已多掉落种子，保留单批物理证据。Physics B 和纯对照 A、C 的 5134 个起点对象一致，compare.py 分别运行 A/C/Physics B 和 A/B/Physics B，四次采样全部通过。原世界 A 与 Physics B 有 1271、1304、1443、1616 格动态值不同，两个纯对照 A、C 有 1289、1310、1439、1641 格不同。30 秒母星相对 A 的格子总质量，Physics B +0.002209 kg，Control B +0.002667 kg，C +4.738347 kg。差异最大的格 48659 正好位于原盐泥泉 6975557 上一格，仅 C 有 4.737 kg，其余批均为真空。此前的鱼、鱼肉和黏菌变化各批相同。

## T03 航行与登陆接口

2026-12-31，release 766861。沿用上述缓存的 ClusterManager、WorldContainer、ClusterGrid，ilspycmd -t 核对下列类型。运行时配置以启用 CustomRocketInterior、BetterRocketryMerged 的实测为准。

- **地表**　WorldContainer.maximumBounds.y 为偏移加高度减 hiddenYOffset 再减 1。RevealSurface 从顶部逐列向下，遇固体或液体即停，且有一次性标志。须等模拟回读岩层后再揭地表。ConditionFlightPathIsClear.HasModuleAccessToSpace 逐列查至该上界。降落的 CheckFlightPathClear 用 PadTopEdgeDistanceToCeilingEdge，按各模块宽、高、相对位置查净空和 WorldIdx。T02 的 y=125 封顶会挡住火箭。
- **平台和舱室**　复用 [PiTweak 夹具](../../tests/PiTweak/Utilities.cs) 的 BuildingDef.Build 和 LaunchPad.AddBaseModule。原生 LaunchPadConfig 为 7×2，RocketBottomPosition 在中心上方两格。CO2EngineConfig 为 3×2，FuelTank 使用二氧化碳，无氧化剂。HabitatModuleSmallConfig 为 3×3，带鼻锥、乘员和外门。RocketModuleCluster.OnSpawn 从附着建筑查找 CraftInterface。ClustercraftExteriorDoor.OnSpawn 用该接口创建世界，ClusterManager.CreateRocketInteriorWorld 分配、标记归属和导航、放模板后配对内外门，触发 RocketInteriorComplete。HasTargetWorld、GetTargetWorld 和 GetInteriorDoor 可查配对结果。
- **星图**　ClusterDestinationSideScreen 使用 ClusterMapScreen.ShowInSelectDestinationMode。用 GetClusterMapHexAtLocation 取真实格，SelectHex 在目的地模式下检查 ClusterGrid.GetPath，成功才调用选择器 SetDestination。路径列表含终点、不含起点，按选择器检查迷雾和平台。指定落点用 RocketClusterDestinationSelector.SetDestinationPad。Clustercraft.CanLandAtPad 校验平台占用、净空、启用状态及实际模块占位。到达后根据目标平台 Land 和 CraftModuleInterface.DoLand，移动模块并触发事件。
- **驾驶**　AssignmentGroupController.SetMember 管理 MinionAssignablesProxy。PassengerRocketModule.GetDupePilot 检查 CanUseRocketControlStation，CheckPilotBoarded 核对飞行员所在世界与内门目标。ConditionHasControlStation 按舱世界查控制台。LaunchButtonSideScreen.TriggerLaunch 经 CraftModuleInterface.TriggerLaunch 调用 Clustercraft.RequestLaunch。准备阶段检查 RocketPrep、RocketStorage、RocketFlight，发射还需 RocketBoard。载人火箭由 RocketControlStation 的发射工作触发 Launch，检查后耗油并推进航线。InstantBuildMode 可绕过部分条件，正常航行验收应关闭。

### T03 地表与切换

WorldContainer.OnPrefabInit 的 RegisterWorldContainer 只追加列表。release 766861 的 WorldSelector 在 ClusterManager 上监听 GameHashes.WorldAdded，创建行并绑定 OnWorldRowClicked。按原生动态建舱方式在注册和初始化完成后调用 manager.BoxingTrigger((int)GameHashes.WorldAdded, id)。原生行回调走 CameraController.ActiveWorldStarWipe，经淡入淡出切换并由 UserNavigation 定位。以上类型缓存同前。

首批[地表](../../tests/EndlessGalaxy/README.md#t03-地表)实测输入同 T01，%TEMP%/ovoni-endless-galaxy-c4bc6f6a-1a5c-441e-95d7-452423b2e60a/。母星 (0,0)，二圈 12 个未揭示空格，首个 (0,-2)。openSky=true，局部 x=16～47、y=84 平整，y=85～127 净空，分区 y=99 开始为太空。314 格边界、32 格台地。提交后推进至少 1 模拟秒，再 LookAtSurface。ManagementMenu.ToggleClusterMap、真实目标格 SelectHex 和选中实体核验通过。世界行切到 9 再返回 0，相机分别 (634,106) 和 (71,45)，星球仍未标记复制人到访。仅地表与切换验收。

### T03 建舱实测

release 766861，首批 [Rocket](../../tests/EndlessGalaxy/README.md#t03-火箭准备与选点) 目录 %TEMP%/ovoni-endless-galaxy-318e6eb7-89c8-4020-905a-8d70a0918939/。输入与加载沿用 T03 地表。母星最高 y=273，选 (12,233) 平台，新星平台 (634,85)。母星引擎 (12,235)、小舱 (12,237)，二氧化碳 100 kg、航程 6 格、总高 5。新舱 id 10、偏移 (668,0)，28×22，内门 (670,2)，1 个控制站。全图归属通过，切舱相机 (682,11)，可切回母星。原生星图选择 (0,-2) 航线 2 格，CanLandImmediately，CheckPreppedForLaunch 为真。此批尚未上客或发射。

### T03 驾驶员与登舱

release 766861。MinionResume.ApplyAdditionalSkillPerks 可补 CanUseRocketControlStation。用 SuitTank.storage.AddGasChunk 充氧，按 SuitLocker.EquipTo 的顺序调用 Equippable.Assign、EquippableWorkable.CancelChore 和 Equipment.Equip。AssignmentGroupController.SetMember 使用 pilot.assignableProxy.Get()，按 PassengerRocketModule.GetDupePilot 复核实际驾驶员。

PassengerRocketModule.RequestCrewBoard(Request) 经 RefreshOrders 给乘员的 RocketPassengerMonitor 设置目标，生成 RocketEnterExit 移动工作。外门 NavTeleporter.GetCell 与 ClustercraftExteriorDoor.TargetCell 对应，Request 收紧内门权限，Release 在无发射请求时解除限制。ClusterManager.MigrateMinion(MinionIdentity, int targetID, int prevID) 更新到访和分配。GetCrewBoardedFraction 返回 firstpass 的 Tuple，可解构为已登舱和已分配人数。Navigator.CanReach 可查单格和控制台 Workable。

本版 Assembly-CSharp 中调用 MigrateMinion 的入口为 WarpPortal 和 ClustercraftExteriorDoor.FerryMinion。正常过门由 NavTeleportTransitionLayer.BeginTransition 按 NavType.Teleport 从导航表查目标格并填入位移。Harmony 后置读取起格与位移，配合当前任务、最终世界和人员列表核验。

专用输入两人在 (99,180)、(100,180) 真空，呼吸 37.27 和 0，HP 100。无写入对照 75 秒两人呼吸均为 0。SuffocationMonitor 在呼吸耗尽失能后有 120 秒倒计时，短时存活不足以证明可工作。载人测试要在第一次解暂停前供氧。

**测试隔离**　release 766861 建舱可触发 SOFT_LAUNCH。原 Rocket 与前两批 Board 的 Player.log 有 SetAchievement SOFT_LAUNCH True、StoreStats True，无法从日志确认此前是否已有该成就。从第三批 Board 起，测试 DLL 在一次性入口拦截 SteamAchievementService.Unlock，并由脚本复核。正式模组无此补丁。

**兼容记录**　CustomRocketInterior 将 habitat_small 从 8×8 改为 26×20。建舱时 Player.log 有 No rocket conduit receiver、No warp conduit sender 和 Cell 15402、1417 已有管网端点警告。两格坐标 (682,20)、(681,1) 均在新舱，与地表世界 9 无重叠。EntryContainer 重复 VerticalLayoutGroup 提示在建舱前已出现。管道通断另需专门测试，当前载人飞行自带氧气。

[Board](../../tests/EndlessGalaxy/README.md#t03-驾驶员登舱) 通过批次 %TEMP%/ovoni-endless-galaxy-0bb1da1b-6395-46ce-a73c-50c8bc94374e/。各配 75 kg 氧气，驾驶员 (11,237) 起步，RocketEnterExit 过门 (12,237)→(670,2)，舱内世界 10、乘员 1/1、控制台可达、发射就绪。正常过门后舱的 IsDupeVisited 仍为假。180 模拟秒内两人存活、呼吸为正，驾驶员剩氧 70.691→52.512 kg，仍可发射。

### T03 载人飞行

release 766861。TriggerLaunch() 默认 automated=false。关闭 InstantBuildMode 时 RequestLaunch 置位 LaunchRequested，控制台的 RocketControlStationLaunchWorkable.OnStartWork 经 LaunchRocket 触发 Clustercraft.Launch。SetCraftStatus 顺序为 Launching、InFlight、Landing、Grounded。第一格由 Launch 直接耗油并 AdvancePathOneStep。ClusterTraveler.Sim200ms 在仅剩相邻星最后一格且 quickTravelToAsteroidIfInOrbit 时直接推进，Clustercraft.Land 扣最后一格油。两格航线的 InFlight 可能只持续一个模拟步，测试用 Harmony 记录状态变化。

单个二氧化碳引擎的实际余量读 FuelTank.storage.GetAmountAvailable(engine.fuelTag)。CraftModuleInterface.FuelRemaining 对各储罐合计向上取整。每格理论耗量为 FuelPerHex，等于 FuelKilogramPerDistance × 600。起飞后舱室父编号变为自身，落地时 ClustercraftExteriorDoor.OnLand 恢复过门连接并设置所在世界为父编号。

[Flight](../../tests/EndlessGalaxy/README.md#t03-载人去程) 复测 %TEMP%/ovoni-endless-galaxy-f75276e4-7a6a-413b-8750-529c91d15038/。驾驶员在 (682,2) 执行 RocketControl，(0,0)→(0,-1)→(0,-2)，燃料 100→83.333336→66.66667 kg，航程余 4。请求至停靠约 35 模拟秒，InFlight 约 0.2 秒。世界 9 引擎 (634,87)、外门 (634,89)，世界 10 内门 (670,2)，驾驶员仍在舱内。

### T03 出舱与返航

MoveToLocationTool.CanMoveTo 检查 MoveToLocationMonitor 和 Navigator.CanReach。原生菜单还检查 HasInvalidTagsToMove。乘员 Release 后由 MoveToLocationMonitor.Instance.MoveToLocation(cell) 创建 MoveChore，工作类型 MoveTo。对照[过门取证](#t03-驾驶员与登舱)校验内门到外门的方向与最终落脚格。

[Return](../../tests/EndlessGalaxy/README.md#t03-驾驶员往返) 首批 %TEMP%/ovoni-endless-galaxy-667c24ca-8465-48fb-a609-10076ec5df4b/。同一人从内门 (670,2) 走到外门 (634,89)，沿平台下到 (641,85)，可原路返回，无需梯子。此时世界 9 人员列表含驾驶员，IsDupeVisited 仍为假。原生再次登舱，返航经 (0,-1) 余油 50.000008 kg，抵达 (0,0) 余油 33.333344 kg。出舱到母星平台 (10,235)，氧气 56.232 kg，母星两人，舱内无人。

**访问标记**　[AsteroidVisit](../../src/Mods/endless-galaxy/AsteroidVisit.cs) 加在动态创建的星球上。ISim200ms 正步按存活人员自身世界编号判断，停靠舱室的父编号不参与。WorldContainer.SetDupeVisited() 记录首次 GameUtil.GetCurrentTimeInCycles()，触发 GameHashes.NewWorldVisited，参数为该世界。修复后 %TEMP%/ovoni-endless-galaxy-bd270790-7787-4609-a948-4e5a41d65fa4/ Return 实测，停靠时未访问，出舱后一次事件，时间 7.6545167 周期，返航后保持。覆盖本次运行内的人物登陆，载荷和跨进程恢复待后续验证。

### T03 地表任务

release 766861。DigTool.PlaceDig 依据挖掘工具的当前图层创建 Diggable。OnSolidChanged 为硬度 50～149 的格子要求 CanDigVeryFirm。Workable.OnWorkableEventCB 的 WorkStarted 可通过 GetWorker() 核对实际人员。Diggable.OnWorkTick 经 WorldDamage.ApplyDamage 逐步破坏，WorldDamage.OnDigComplete 对本次花岗岩按 50% 质量生成资源。

[Mine](../../tests/EndlessGalaxy/README.md#t03-地表开采) 复测 %TEMP%/ovoni-endless-galaxy-5876c427-4721-4d37-b8f4-2d3d167e4ebb/。驾驶员在 (641,85) 执行 Dig，目标 (643,84) 硬度 80，原生顺序 WorkStarted、WorldDamage.OnDigComplete、WorkStopped。OnDigComplete 仅一次，Granite 1840 kg，破坏后格子有二氧化碳，碎料 920 kg。检验完成用该格回调和实测结果，WorkCompleted 可能缺席。

**施工**　BuildTool.TryBuild 在常规建造模式下调用 BuildingDef.TryPlace。MaterialsAvailable 用 includeRelatedWorlds=true，另以 WorldInventory.GetAmount(tag, false) 只查本星可用库存。Constructable 用 BuildFetch 取料，完成后创建 Build 工作。OnCompleteWork 从工地 Storage 读取材料，再经 FinishConstruction 创建成品。

[Build](../../tests/EndlessGalaxy/README.md#t03-地表施工) 首批 %TEMP%/ovoni-endless-galaxy-ca085cbd-d524-46af-8862-6b528264a8eb/。StorageLocker 在 (640,85)，工地 0→200→400 kg。驾驶员在 (641,85) 执行 Build，WorkStarted、WorkCompleted、WorkStopped，成品 400 kg 花岗岩，空箱，余料 520 kg。

**取放**　StorageLocker.UserMaxCapacity 修改后通知 FilteredStorage。TreeFilterable.AddTagToFilter 经 UpdateFilters 触发 OnFilterChanged，默认 StorageFetch 工作由 FetchAreaChore 处理。Storage.GetAmountAvailable(tag) 对持有该标签的实物求和，ExactMassStored 读取容器总质量。OnStorageChange 可订阅到驾驶员身上的 Storage 和建筑 Storage。

**T03 通过**　[Store](../../tests/EndlessGalaxy/README.md#t03-地表取放与往返验收) 两批 %TEMP%/ovoni-endless-galaxy-e7d4b817-7148-4aea-be21-23ad45c47de4/、%TEMP%/ovoni-endless-galaxy-6b72225c-9f76-4252-b383-11a4c077b186/。驾驶员执行 StorageFetch，先背包 150 kg 再入箱 150 kg，箱容量 150 kg，仅花岗岩。返航后散料 370 kg、空格 (643,84)、箱及设置通过，原 9 世界、4046 座建筑、8165 格中子物质边界与两人通过。第二批额外断言取放时任务类型和星图行星唯一。沿用 T01 输入、57 DLL、预建双平台和供氧准备。本阶段只验证内存中的单星往返。

## T04 保存与重读接口

release 766861，沿用上方缓存。补查 SaveScreen、GameClock、SaveActive、SaveGame、SaveLoadRoot、RetireColonyUtility、Timelapser 和 firstpass 的 KPrefabID。

- 手动保存从 SaveScreen.DoSaveWhenSafe 等待 Game.CanSave()，TrySave 调用 SaveLoader.Instance.Save(filename)，默认 isAutoSave=false、updateSavePointer=true。已有 [HarvestProbe](../../tests/PlantAutoHarvest/HarvestProbe.cs) 使用同一写盘入口并保留活动指针。SaveLoader.Save 本身不等待保存阻止，I/O 失败可能返回旧路径，须检查返回值、文件和头。
- GameClock.AddTime 自然跨 600 秒周期且 AutoSaveCycleInterval 命中时调用 DoAutoSave。GenericGameSettings.disableAutosave 可阻止自动保存。原生文件名含 Cycle，目录 SaveLoader.GetActiveAutoSavePath() 取自活动路径所在目录的 auto_save。Game.StartDelayedSave 经指示器、拖动检查和 CanSave 后调用 Save(filename, true, false)。轮换也查该目录，同殖民地按 GUID 筛选，旧档及预览有删除逻辑。
- SaveLoader.Load 开始写入活动指针；自动档含 originalSaveName 时可能按玩家本地或云目录重设指针。测试重读必须将活动路径约束在批次目录。RetireColonyUtility.SaveColonySummaryData 和 Timelapser.BuildScreenshotPath 还使用 Path.Combine(Util.RootFolder(), Util.GetRetiredColoniesFolderName())，预览图取存档同名 png。测试要隔离这些路径。
- 二进制写入顺序为 PrepSaveFile、Game.SaveSettings、Sim.Save、SaveManager.Save、Game.Save。GameSaveData.worldDetail 来自 clusterDetailSave。读取为 Sim.LoadWorld、SaveManager.Load、Game.Load、ClusterManager.InitializeWorldGrid 填 WorldIdx、标记导航脏格、DefineWorldOffsets。WorldContainer 序列化编号、矩形、发现、访问和时间，AsteroidGridEntity 序列化名字和图标。
- SaveLoadRoot.LoadInternal 按预制体已有组件或登记的可选组件匹配，缺失时跳过该段。临时挂上的 AsteroidVisit 要在读档时重新接入。KPrefabID.AddTag(tag, true) 写入 serializedTags，适合识别本模组创建的星球。SkipSaveFileSerialization 可排除无持久字段的运行组件。

**单星标记**　KPrefabID.OnDeserializedMethod 强制按 serializedTags 初始化。生成时在实体激活前加入 OvoniEndlessGalaxy.Asteroid，AsteroidGridEntity.OnSpawn 后置只为带标记者 AddOrGet 到访组件。单星阶段重复请求按标签拒绝，标记用于判别来源，永久身份和多星绑定由 M2 接入。

**周期截图**　Timelapser.CycleTimeToScreenshot 在周期内第 300 秒附近到期。测试进程用 [TestPaths](../../tests/EndlessGalaxy/TestPaths.cs) 将 BuildScreenshotPath 和 SaveColonySummaryData 内的 Util.RootFolder 调用替换成本批根目录。加载副本前复核两个方法，结束后展开 Player.log 路径内的环境变量再核对。本次 Physics 实测截图位于批次目录的 RetiredColonies 子目录。

**手动写入**　[Manual](../../tests/EndlessGalaxy/README.md#t04-手动保存) 首批 %TEMP%/ovoni-endless-galaxy-ef0d7e8a-3982-4372-a49e-5364ed2d6391/。复用 Store，解除阻止后暂停，等 5 帧。时刻 4115.779968261719 秒、游戏内部周期 6。11 世界、4153 建筑，地面和箱内花岗岩格号 62467、63200。manual.sav 为 1304116 字节，压缩，isAutoSave=false，SHA-256 88BC2AAE864FF0DA1A23D1F5E37A99996A2B13BDFADD01D063F0BD25F19A1D6E。expected.json 只用于验收，指纹见 output.json。

**重读技能**　首批手动档重读 %TEMP%/ovoni-endless-galaxy-05ae6f2a-3dd7-48c9-9558-1bf1dfedec7a/，数据和储物、航线、门可达通过，但 GetDupePilot 为空。MinionResume.ApplyAdditionalSkillPerks 仅写未序列化的 AdditionalGrantedSkillPerkIDs。测试准备改用 GrantSkill 写入 MasteryBySkillID 和 GrantedSkillIDs。Database.Skills 中 RocketPiloting1、Mining1 分别提供 CanUseRocketControlStation 和 CanDigVeryFirm。重读后要求能直接再次登舱。

**手动重读通过**　带持久技能的 Manual %TEMP%/ovoni-endless-galaxy-617df051-ff37-4297-92e7-9410933d8561/manual.sav，SHA-256 9848916734CBEE129EC5C6843CBD8AC89D046BD6D6FFB567990C1C673462EF97。[Reload](../../tests/EndlessGalaxy/README.md#t04-手动档重读) %TEMP%/ovoni-endless-galaxy-91364c25-7a28-4430-8e65-b0408aaa4e00/。时刻 4109.081573486328 秒，expected.json 与 actual.json 均为 5E6CA634CE86F2E05ACC780D07D04B7AC672B4D6B38A32CA61A384169AA660DA。11 世界、4153 建筑、2 人、2 件行星物品、8165 边界格与 8192 星球格通过。唯一标记和监测组件在世界 9。解暂停后释放 150 kg，散料达 520 kg，原驾驶员重新登舱、就绪。读档的三条原星流星季节警告与 T02 输入相同。

**自动写入**　[Auto](../../tests/EndlessGalaxy/README.md#t04-自动保存) %TEMP%/ovoni-endless-galaxy-8e537487-b61c-4df2-80ed-a720bcd9b0c0/。从 4108.482 秒自然推进，在 4200.026 秒触发内部周期 7 的请求，4216.993 秒写入 auto_save/input Cycle 8.sav，1304842 字节，SHA-256 3600C432026B168A36BD985646FC3C8DF5065A47775B491130A7B3307A9F184C。头 isAutoSave=true，活动文件仍为本批 input.sav。

同种子独立手动批有 4153 座建筑，自动批 4139 座。两批与 T02 的 step-0.tsv 按编号、类型和格号对照，原 4046 座均在。按类型和格号比较，差别仅世界 1 的 14 个 StaterpillarGenerator。ConduitSleepMonitor 在周期内第 500 秒起寻找睡眠位，找到后由 Staterpillar.SpawnGenerator 动态建造，醒来清理。手动批在周期内 509 秒，自动批在新周期 17 秒。各自重读以各自保存时刻为准。

**自动重读时序**　上批自动档在 %TEMP%/ovoni-endless-galaxy-527352fb-0008-4d43-87e2-ca0bac8d3525/ 重读时，入口快照与读档差 11 格元素、647 格质量和 651 格温度。Sim.Save 经 SIM_BeginSave 取原生数据。Game.UnsafeSim200ms 在 NewGameFrame 后由 StepTheSim 发送 PrepareGameData 更新 Grid 指针，运行中保存入口可见的 Grid 有滞后。

**自动重读通过**　%TEMP%/ovoni-endless-galaxy-ba3bfdf2-7a2d-43f6-bdcb-26cb30db343d/ 运行中写入，SaveLoader.Save 返回才暂停。入口到第一帧 dt=0 的回读均为 4216.592821121216 秒，世界、对象和原边界相同，局部 y=99 有 8 格真空与 CO₂ 互换，645 格质量、640 格温度不同。自动档 SHA-256 E9903A8A2E735D4B51C135EDE0B66EE5EDF2FF2037AB138E12F48AE973F0C04A。[Reload](../../tests/EndlessGalaxy/README.md#t04-自动档重读) %TEMP%/ovoni-endless-galaxy-b1d98e02-f9dc-499f-8c00-5545ba452f6a/，首次零步快照与重读结果均为 3F151CD9480F2F111A5ED37FF549BBBF35E886C1CAD56FF318DFFFAD67805A2E。11 世界、4139 建筑、2 人、2 物品、8165 原边界和 8192 格全部相同，释放库存和再次登舱通过。

**保存保护后回归**　2ae4012，沿用 T03 的预建平台与技能供氧准备。两批均经真实往返、开挖、建箱与入库。下表后缀接在 %TEMP%/ovoni-endless-galaxy- 后。独立进程重读均匹配 11 世界、4139 建筑、2 人、2 物品、8165 原边界和全部 8192 格元素、质量与温度，且恢复交互、释放库存并再次登舱。

| 类型 | 写入 | 重读 | 时刻 (秒) | 读写对照 SHA-256 |
| --- | --- | --- | --- | --- |
| Manual | 7e8d2e8c-2cc9-431f-bbdd-9d577cf287e6 | 5d4d25a5-aae6-4a99-8a92-c57d931cf212 | 4094.6517639160156 | 16806C629D08B3BEEE7DE91BD5102BF40AE407C479FD22DEDC085CF18FB125AB |
| Auto | 9cafe18e-8e0f-49c2-ac19-aac270c8f699 | 4fd0506e-73b8-4223-8e24-b2f293010bae | 4216.559488296509 | 247FF1312591EE4EA762AE4E13E14AC62D104C31C1D134E472E3AD9595F49D55 |

## T05 故障隔离接口

release 766861，复核缓存 Grid、WorldContainer、SaveLoader、SaveScreen 和 ClusterManager。GetFreeGridSpace(Vector2I, out Vector2I) 返回 true 时已经提交原生分配。新星完成星图登记与网格归属后调用 SetDiscovered(bool)，再分层写格。AddSaveBlocker 按次递增计数和非零编号，RemoveSaveBlocker 只递减计数，重复移除会误伤其他持有者。

SaveScreen.DoSaveWhenSafe 在 CanSave 为假时会无限等待且禁用退出操作。TrySave 只在 SaveLoader.Save 抛 IOException 时进入原生失败提示并返回 false，忽略 Save 返回路径。Game.DelayedSave 不捕获该异常。SaveLoader.Save 在写二进制之前已经更新摘要并可能轮换旧档，必须在整个三参数方法的前置阶段保护。自动保存拒绝时沿用原生失败返回活动路径的约定。

**重试夹具**　Substance.SpawnResource 通过 GameUtil.KInstantiate 建立散料，传入 Grid.CellToPosCCC 的矿石层坐标。按 T02 封闭地形，(632,110) 和 (634,110) 是真空。Allocate 批次 %TEMP%/ovoni-endless-galaxy-070a1ee4-e66b-41f1-b6b6-0f87cd9af7b4/ 注入后原生标记归零，同局直接保存与重试被阻止。Retry 批次 %TEMP%/ovoni-endless-galaxy-950f81a9-2531-4106-a40c-7974ff0069b4/ 在完整输入新副本恢复，17 kg 花岗岩和 23 kg 铜持久编号 7112977、7112978。Reopen 批次 %TEMP%/ovoni-endless-galaxy-9be2cb11-e6f4-44eb-9ce1-d6674a092de1/，10 世界、4046 建筑、2 人、2 物品及时间的序列化对照均为 362A4DDA772AEAC75D4619CA2C7C0955E7C4A3F2823CEAF5E453BE1BF603ABEA，8192 格逐项检查通过。

**五阶段恢复**　d77fda3 的保存保护与 db234e8 的[重试流程](../../tests/EndlessGalaxy/README.md#t05-重试与读回)。每行是 %TEMP%/ovoni-endless-galaxy- 下的批次后缀，详见[台账](progress.md)。失败时原生阻止计数 1→0，隔离实例拒绝手动、自动保存和同局重试。五次从完整档重试后，均有唯一世界 9、编号空余 245、物品各一件。再次重读的对照哈希均与 Allocate 相同。

| 故障点 | 已写格 / 已放物品 | Fault | Retry | Reopen |
| --- | --- | --- | --- | --- |
| Allocate | 0 / 0 | 070a1ee4-e66b-41f1-b6b6-0f87cd9af7b4 | 950f81a9-2531-4106-a40c-7974ff0069b4 | 9be2cb11-e6f4-44eb-9ce1-d6674a092de1 |
| Bind | 0 / 0 | 12bfca5d-927b-496d-a936-928be8094e75 | 736b22de-8782-4f18-b9aa-2504ca4fa6f9 | 2516d795-067a-4520-b19e-1633d2cd6150 |
| Cells | 3000 / 0 | f1c6bd47-7b90-4594-979d-17c5155bf213 | 04b29283-7bad-43fc-9568-c54238e62862 | 51db9ca4-3051-4622-8557-42668500b36a |
| Objects | 5999 / 1 | 216e04cf-7cd8-4e65-a7a0-693cf0e9447b | 9894c4b1-d1cb-4b79-8238-19667be19a11 | c848fbd6-b286-46ef-88e3-776c9d359a07 |
| Save | 5999 / 2 | 5d3d6031-15a3-4a70-a8ed-c0e314fda1a5 | 6203633c-6821-4b0a-a12e-d60439ea53cc | 9e03408b-7d7d-47d5-935a-962d6750b1ab |

## T06 目录与绑定接口

release 766861。复用 [SweepData](../../src/Mods/sweep-presets/SweepData.cs) 和 [SweepPatches](../../src/Mods/sweep-presets/SweepPatches.cs) 的 SaveGame.OnPrefabInit 后置 AddOrGet、ISaveLoadable 和 OptIn 字段模式。SaveLoadRoot.LoadInternal 按类型名和顺序匹配现存组件。Game.LateUpdate 首次调用 OnSpawnComplete 后清空委托。使用前也应检查绑定，避免依赖多个委托的先后次序。

- SaveLoader 初始化新游戏时设置 GameInfo.colonyGuid，存档头保留它。手动和自动分支共用同一殖民地身份，目录必须随各自 .sav 保存。老档可能为 Guid.Empty。当前专用输入与 T04 自动重读的 colonyGuid 相同。
- AxialI 的构造参数顺序是 r、q，两个字段都序列化，Equals 比较两者，GetHashCode 只取异或。永久键必须保留两个有符号分量。T02、T05 目标为 r=−11、q=0，T03、T04 为 r=0、q=−2。WorldContainer.worldName 取模板 filePath，worldType 是名称键，WorldTraitIds 来自设置。AsteroidGridEntity.Name 是保存的实体名，ClusterGridEntity.Location 为星图位置。
- WorldContainer.OnPrefabInit 向 ClusterManager 追加容器，OnCleanUp 清除材料选择、取消订阅。UnregisterWorldContainer 另行移除。ClusterGridEntity.OnSpawn 注册星图，OnCleanUp 注销。GetWorld 按 id 查找，Game.StepTheSim 对固体变化另以 WorldIdx 直接索引 WorldContainers 决定是否清除顶部格子，编号空洞有错位风险。
- Components 提供 LiveMinionIdentities、MinionIdentities、StoredMinionIdentities、MinionStorages、NavTeleporters、Teleporters、WarpReceivers、Clustercrafts、LaunchPads。Clustercraft.Destination 转到模块目标选择器，另查 Location、Status、GetDestinationPad 和 ParentWorldId。后续按具体引用源逐类验证。

**第一版目录**　[PlanetCatalog](../../src/Mods/endless-galaxy/PlanetCatalog.cs) 附加在 SaveGame，保存殖民地身份、世界种子、版本和行星记录。运行时按位置找容器，按容器身份与编号反查记录，读取时从实际世界重建。M1 档缺少目录时只迁移带标记的单颗已生成星。开放与封闭版首个太空行分别为 99 和 126。以实际分区判断并验证全星归属。

- 旧封闭档 Reopen 批 ovoni-endless-galaxy-af983b55-8af3-4f54-a5f9-7a48ebc858a8，migrated=True、r=−11 q=0、未到访、时间 −1。
- 旧开放自动档 Reload 批 ovoni-endless-galaxy-05b15c2d-5ac5-4b0b-9438-e7b20f4979fe，migrated=True、r=0 q=−2、已到访、时间 7.6435194，11 世界仅一条记录，库存和登舱验证通过。
- 无标记专用输入 Retry 批 ovoni-endless-galaxy-2c736232-2030-44a1-b4d9-fe40f31eba90，原 9 世界目录为空，新建后唯一目标。Reopen 批 ovoni-endless-galaxy-9dd8268c-7424-45f8-84a6-e7c3526cecf9，migrated=False，实际从存档读取目录，8192 格与两件散料通过。

**新格式首次到访**　Manual 批 ovoni-endless-galaxy-adb05941-af33-4dee-8dc8-28f617d5f501，r=0 q=−2，访问时间 7.64052。独立读回 ovoni-endless-galaxy-139a2521-b738-4bce-bee7-f2a14150200d 和 ovoni-endless-galaxy-7b7b915c-0825-4369-82d5-ca8da184d661，均直读目录，操作恢复。原始网格唯一温差在局部 (33,101)，CO₂ 0 kg、0→293 K，元素和质量未变。该格属于太空。Sim 的 SetValues 允许零质量零温，LoadWorld 直接交给原生层，gas.yaml 的 CO₂ 默认温度为 300 K，尚未定位实际归一化位置。两批全部正质量格和非太空格温度逐格一致。M1 自动档对照 ovoni-endless-galaxy-d1d96938-066c-4afc-9bc7-57a407cee5bd 通过迁移断言。

**异常目录**　[CatalogProbe](../../tests/EndlessGalaxy/T06/CatalogProbe.cs) 批 ovoni-endless-galaxy-2cb98920-6e91-4a49-9e68-1c2b4f09c3c5。在加载成功后暂停，逐项改变内存字段并调用 RebuildBindings。10 个异常均拒绝新建、手动和自动保存，原有 223744 格、5130 个持久对象和 397 个星图位置匹配，恢复字段再重建成功。未模拟反序列化器本身拒绝加载的情况。

**世界与火箭引用**　[Eligibility](../../tests/EndlessGalaxy/README.md#t06-世界与火箭引用) 批 ovoni-endless-galaxy-fb2bed7f-dd01-4f27-819e-f64b5c3a7020。世界 9 从无引用到当前视角、被选为目标、航行第一个中间格、停靠、人员落地、人员撤离逐项检查。停靠时舱 10 的 ParentWorldId 为 9，驾驶员在舱内时未被计入地表人员。落地检测到 Minion#7108544。10 次检查前后各 223744 格、星图与存档对象相同。Components.GetWorldItems 默认按直接占用的世界编号筛选。StoredMinionIdentities 与 MinionStorages.GetStoredMinionInfo 已接入，尚未单独构造冷冻人员。

RocketClusterDestinationSelector 按世界编号保留 m_launchPad。GetDestinationPad(AxialI) 按坐标查该编号的 Ref。实测返航后，Clustercraft#7113007 依旧指向 LaunchPad#7112996，其他已命中的世界与火箭限制均解除。仅按当前航线判断会漏掉该关联。

**待投递和传送**　[Transport](../../tests/EndlessGalaxy/README.md#t06-投递与传送) 批 ovoni-endless-galaxy-cbb125c2-acf0-41a9-867b-178521aae4e0，7 次前后检查，223744 格、5130 个已登记存档对象、397 个星图格通过。NavTeleporter.SetLink 写标准导航网格 teleportTransitions，测试直接添加并撤销 176652 与 81593 两个方向的链接。WarpPortal.GetTargetWorldID 会调用 WorldGenSpawner.SpawnTag，查询应避免触发。WarpConduitReceiver 同样可能创建配对设备。

RailGunPayload 和 TravellingCargoLander 用 destinationWorld 保留临时编号，另以 ClusterDestinationSelector 保存坐标。ClusterTraveler.Destination 会根据缓存路径重算，读取目标应检查选择器。实测暂停调用 RailGunPayload#7113309 的 StartSM、Launch，然后改选母星，状态机仍保留 9。两种状态均命中，移除后通过。新货箱在暂停同帧尚未增加 SaveManager 列表项，Components.ClusterTravelers 已可找到。

**移动与搬运**　WorldContainer.CancelChores 会对各层对象发事件并取消任务，预检只读 GlobalChoreProvider.choreWorldMap、fetchMap 及人员状态。任务按目标的父世界编号登记，物品引用可能来自另一世界。MoveToLocationMonitor 在 moving 状态通过回调读取 targetCell。测试[Tasks](../../tests/EndlessGalaxy/README.md#t06-移动与搬运) 批 ovoni-endless-galaxy-2cc71c9b-77d3-4f15-af5c-6a7054e5b52c，Minion#7108544 的移动目标 81593 以及登记在母星的 StorageFetch#3443 指向的世界 9 花岗岩分别命中。取消两项后引用解除，targetCell 仍保留 81593。7 次全图、对象和星图验证通过。

**封闭星组件**　[Survey](../../tests/EndlessGalaxy/README.md#t06-封闭星盘点) 创建批 ovoni-endless-galaxy-85410618-ba3d-4470-9e22-62af72169c54，Reopen 读档批 ovoni-endless-galaxy-094dacea-289d-4b6c-8dbc-44c6a8e851d7。带散料时 15 行盘点相同。Asteroid#7112976 的格号为 -1，按世界根引用查找。空星有 1 个存档根，包含 Transform、KPrefabID、KSelectable、SaveLoadRoot、WorldInventory、WorldContainer、AsteroidGridEntity、OrbitalMechanics、StateMachineController、InfoDescription、AsteroidVisit。另有本组模组的 [AlertRules](../../src/Mods/notification-control/AlertRules.cs)，含可保存的 muted 字典。状态机为 GameplaySeasonManager.Instance、AlertStateManager.Instance。

Granite#7112977 和 Copper#7112978 分别在格 81592、81594，均同时存在于 SaveManager、Grid.ObjectLayers 第 3 层和 Pickupables，不能重复计数。两者各有 ReachabilityMonitor.Instance 和 FetchableMonitor.Instance。逐次检查前后 223744 格、397 个星图位置、空星批 5128 和散料批 5130 个存档对象相同。

**对象准入**　[Survey](../../tests/EndlessGalaxy/README.md#t06-对象准入) 批 ovoni-endless-galaxy-e7e4a623-f5bb-4d5a-91e0-8e4c992553e7 计 13 个时点，Reopen 批 ovoni-endless-galaxy-e0c6b443-2335-49fe-8867-73305f6af6ce。创建散料同帧 SaveManager 仍为 5128 根，5 帧后 5130，三次均各命中两件。只挂在 Grid.ObjectLayers 的对象按记录的格号报告。FindObjectsByType 包含停用节点，按 WorldContainer.ContainsPoint 半开矩形排查未注册脚本。额外组件、子节点、状态机、缺失注册、黄警报、非空静音规则和季节各命中，移除后恢复。

**综合预检**　[ArchiveEligibility.Check](../../src/Mods/endless-galaxy/ArchiveEligibility.cs) 先确认目标及目录与双向索引，按 World、Transport、Task 和 Object 四组收集阻塞。Catalog 批 ovoni-endless-galaxy-bb1b9e96-0ee1-4e0c-b404-3b1c75955844 覆盖 11 组重建前后异常、错指与缺失索引、空目标。Eligibility 批 ovoni-endless-galaxy-6c57d01d-db18-4cef-86c5-da5f9e5e0082 复用 Store 全流程。停靠和人员落地时舱 10 的双向门链接为 2142 ↔ 66138。返航后仍有平台关联、地表物体及 62467 失效的层引用。已在 [T07 满箱原生往返](#t07-满箱原生往返)核到原挖掘标志。

查看空星时相机、选择框等随视角进入同一矩形。当前世界已有 Current 限制，只对非当前世界附加场景补查，其他各组照常查。调整后空星视角仅 Current，Survey 批 ovoni-endless-galaxy-dd3d5e68-bb00-4b15-b443-75058bf6490a 的 13 个时点仍通过。

### T06 活动区域冻结

release 766861，[Region](../../tests/EndlessGalaxy/README.md#t06-活动区域冻结) 批 ovoni-endless-galaxy-1df5fa3d-76f8-46da-b377-de9affb1f8d4。Game.UnsafeSim200ms 根据 WorldContainers 的 IsDiscovered、WorldOffset 和 WorldSize 收集活动区域，SimMessages.NewGameFrame 在 StepTheSim 之前发送。探针以替代列表保留母星 [0,160) × [0,274)，排除 [602,666) × [0,128) 150 个正步。星图、世界根、发现状态、编号和归属一直保留。

- 游戏时钟推进 30.026 秒，5、50、150 步时 8192 格均相同。物理项为归属、元素索引、质量、温度、病菌索引与数量、属性。环境项为 Visible、Spawnable、Damage、Radiation、LightCount、ExposedToSunlight、StrengthInfo、Insulation、背墙有无和太空分区。容器 currentSunlightIntensity 仍随时钟从 9790.098 变到 9268.261，不能用作地表是否推进的判据。
- 原铜格在第 50 步就达到 T02 记录的稳定温差，首批 ovoni-endless-galaxy-73d7a994-9cb1-49c0-b448-bb2abb3cb87b 恢复后的铜温断言失败。预热后重设 280/320 K 梯度，排除期间保持，恢复 50 步后收敛到 299.6875/300.3125 K。氧气源从 0.28250748 降到 0.25117347 kg，水总量 500 kg。此试验只验证原生模拟区域，其他脚本和计时器仍需逐项适配。

**局部地表快照**　[PlanetSnapshot](../../src/Mods/endless-galaxy/PlanetSnapshot.cs) 与 [ArchivedCell](../../src/Mods/endless-galaxy/ArchivedCell.cs) 的 Region 批 ovoni-endless-galaxy-76f0d410-84c6-436e-9be9-10f2958c6f1c。初版封闭星 319814 字节，主线程一次捕获、解码、逐格回读约 11 ms。暂停时三次内容一致。校验和覆盖版本、身份、尺寸、名称、模板、访问与特质、DLC、冻结时间、光照、世界设置和格子。未记录全局格号或临时世界编号。SaveLoader 默认整档压缩。FallingWater.GetInfo 会遍历物理粒子，首版检测到目标格有粒子即拒绝，后续测大档开销。

**目录版本 2 与原地冻结**　[Freeze](../../tests/EndlessGalaxy/README.md#t06-封存与解冻) 批 ovoni-endless-galaxy-d7752a8e-3ec8-4423-9841-5245f754e52b，时刻 3896.8334045410156 取得快照，时刻 3926.926055908203 手动保存。档 1279947 字节，SHA-256 A05FA5529E1D565F0B93A727044529C56404322D90E42804F8AF1EF80F75E01D。相同记录和区域保留，重读与写档的对照 JSON 均为 1E80933334AC417B2525D34CD00C469EA924D7DE685A75C2D93CB83D28EFD58D。

- 首次两批 Thaw 触发保护。OnSpawnComplete 首差位于 (0,125)，日照暴露 255 → 0，45 帧后暴露恢复，但最上两行 128 个太空格的辐射仍为 0，期望 250。批 ovoni-endless-galaxy-5c7239c3-60b6-42ae-b12a-66d0538fd1c8 在隔离副本用 SimMessages.ModifyRadiationOnCell 补差，首帧仍为 0，第二帧恢复，50 个正步后稳定。
- 正式修复后批 ovoni-endless-galaxy-c28380e0-16bf-4994-a967-b4b49be74dff。重建后保持暂停和保存阻止，3 次 UnsafeSim200ms(0f) 后先验证全部快照和地表，仅当原生辐射读数为零且快照值为正时安排补差。发送 128 次消息后再等 3 次零步，全量比对才解除阻止。额外冻结 150 正步、恢复 50 步后氧气 1.5000001 kg，水 500 kg，铜温 299.6875/300.3125 K。
- 第二轮 Freeze 批 ovoni-endless-galaxy-1d3d2d55-73f6-45f9-9a6f-93398616f991，Thaw 批 ovoni-endless-galaxy-69d0c623-ac7d-47ae-ac3a-f40aeb5f080a。冻结时刻 3896.9000549316406，保存和重读时刻 3926.8260803222656。两批对照 JSON 的 SHA-256 均为 B992984EFC108F7B15161313516CDE4FC8DB0FC9A23B736DC10128C880E8E29E。重读前后各连续冻结 150 正步。写入批另在解冻 50 步后正常运行中再次封存，自动恢复速度并维持 10 步。

**正式封存请求与中断**　release 766861。ClusterManager.AddSaveBlocker 递增计数和最后编号，RemoveSaveBlocker 只减计数。SpeedControlScreen.Pause 每次递增 pauseCount，Unpause 减到零才恢复速度。请求由目录的 LateUpdate 推进，外部尝试解除最后一层暂停时先取消请求，交给原入口扣除该层。加载快照期间最后一层暂停保持到逐格回读完成。

- [Freeze](../../tests/EndlessGalaxy/README.md#t06-封存与解冻) 批 ovoni-endless-galaxy-2a707d93-f358-4b31-84f6-a969c657434f，Thaw 批 ovoni-endless-galaxy-268d125d-fcc7-4dc4-8d85-a216d7316cdb。重复取消、第二个保存阻止、外部恢复后再暂停、快照缺失、位翻转、版本 99、封存后未知组件均通过。重读与还原后 JSON 与原样本一致，手动与自动保存各拒绝四次。
- [Catalog](../../tests/EndlessGalaxy/T06/CatalogProbe.cs) 批 ovoni-endless-galaxy-33ac89f0-c3ad-4a83-82c8-0d725301c46f。13 组，含 archived 为真却无快照、常驻星有快照。重建前后共拒绝 26 次手动与 26 次自动保存。
- [ArchiveProbe.Reject](../../tests/EndlessGalaxy/T06/ArchiveProbe.cs) 实际请求并与预检逐项比对。Eligibility 批 ovoni-endless-galaxy-4a821c3a-db15-4914-b30b-1fbe44548355，Survey 批 ovoni-endless-galaxy-b5613fd7-d9ae-44a1-9dcf-4c3e4b61eace，Tasks 批 ovoni-endless-galaxy-47e31369-bbca-4ded-95e1-17ba7d126d76，Transport 批 ovoni-endless-galaxy-becb0ac5-6dda-4c62-aa8a-3171de31bf86，分别为 10、13、6、7 个时点。拒绝未改变暂停计数、最后保存阻止编号、目标和原星数据。

**乘员和休眠舱**　[Passengers](../../tests/EndlessGalaxy/README.md#t06-乘员与设备) 批 ovoni-endless-galaxy-d0098ac8-b6e2-4bb4-8580-2658d6b96df8。MinionStorage.SerializeMinion 创建位于 Vector3.zero 的 StoredMinion，沿用复制人实例编号。按持有者位置检查才识别目标星上的逃生舱。TravellingCargoLander.Travel 调用 BallisticClusterGridEntity.Configure 并写入 destinationWorld，移动到太空后改选仍保留 9。未开封的 CryoTank.HasDefrostedFriend() 返回真，DropContents 时才生成复制人，不经过 MinionStorage。检测到时报告 StoredResident 并保留地表对象阻止。另通过母星 RailGun 改选与清空、远星 WarpReceiver 不查询配对端的检查，8 个时点 223744 格与已有对象一致。

**原地通知设置**　ovoni-endless-galaxy-3f9dad28-707d-42c8-bd94-64ef5415e63e 复现封存后调用 MuteAll 导致保存、解冻都拒绝 AlertRules。ovoni-endless-galaxy-a2170716-9a78-46b2-bd56-ab591ed647db 修复后以真实 MuteAll 写入 * 与本地化标签，ovoni-endless-galaxy-db564e97-7fb3-4063-b348-50f15e7c466a 新进程独立读回，JSON 与 8192 格校验匹配，解冻后保留原标签且 Restore 可正常清除。该结果依赖原生星体根仍驻留。检查具体类型、字段和字典完整性，异常静音表及未知组件继续拒绝。

### T06 封存时的访问

- [Access](../../tests/EndlessGalaxy/README.md#t06-封存期间的查看与航线) 批 ovoni-endless-galaxy-f2118530-da4c-4190-8823-81829a16b96c。真实读回的世界 9 在紧凑列表显示 [已封存]，原生 StatusLabel 在此视图隐藏。数键 SwitchActiveWorld2 按 GetDiscoveredAsteroidIDsSorted 匹配，ChangeWorldInput 在调用 ActiveWorldStarWipe 前就会关闭星图。锁定时提前消费事件。世界行、镜头跟随和直接定位、查看与揭示、星图双击、混合截图队列和仅封存队列均通过。母星保持可查看，解冻后世界行返回母星相机 (71,45)。
- [ArchiveAccess](../../src/Mods/endless-galaxy/ArchiveAccess.cs) 在五参数 ClusterGrid.GetPath 处理玩家目标，直接设置目的地和平台另查锁定。火箭与 RailGun 都在选航模式保持原目标 (0,0)。解冻后火箭原生拒绝缺少平台，放置平台后两种寻路都到 (−11,0)，各 11 格，使用 canNavigateFogOfWar，未验证该距离的燃料。ClosestVisibleAsteroidToLocation 按 AxialUtil.SpiralOut 查找，排除起点。从邻格 (−10,−1) 出发，封存时最近落点 0，解冻后为 9。
- [Eligibility](../../tests/EndlessGalaxy/README.md#t06-世界与火箭引用) 批 ovoni-endless-galaxy-174c8061-d476-4deb-9476-5b699c8932d8 载人返航后第 11 个检查点。RocketClusterDestinationSelector.OnLaunch 记住起点，SetUpReturnTrip 直接改目的地。上一站为目标且重复航行或仍在飞行时报告 ReturnRoute。原平台仍能由 GetDestinationPad(位置) 查询，单独报告 LinkedPad。

### T06 原生星图操作

[Menu](../../tests/EndlessGalaxy/README.md#t06-星图封存与恢复) 批 ovoni-endless-galaxy-e5bb8765-0404-4d6d-8fed-33b276d78f69，游戏 766861 中文 1920×1080，使用游戏 API、按钮事件与 Esc。通过已标记星体的 RefreshUserMenu 事件添加原生动作。ClusterMapSelectTool.Select 先记录选择再触发 RootMenu.OnSelectObject。RootMenu.Refresh 同时刷新 DetailsScreen 和 UserMenuScreen，后者按排序重建按钮。单独刷新 UserMenu 会遗漏监管按钮。ConfirmDialogScreen 会在调用确认或取消回调前关闭，KModalScreen 持有自己的暂停层。

- 控件宽 110，英文和中文标签最大所需宽 48.01。原生弹窗的英文恢复与封存样本分别为 375×82.91 和 369.16×82.91，完整换行。英文仅测布局，截图在批次目录。已验证取消、Esc、改选、重复点击、等待中关闭、拒绝当前世界、额外组件 4+1 分页、损坏快照、恢复和封存。暂停计数操作前后分别为 1→1、0→0。继续冻结 150 正步保存，手动档 1277784 字节，SHA-256 0E4F830AEB9061EA4DBB9492ED18126A5B4D8800D11DDD9E1911053E8276732C。
- Thaw 批 ovoni-endless-galaxy-4cbfd4cd-3b40-4d28-a26a-7967a12761d2 和 Access 批 ovoni-endless-galaxy-9ae03002-7091-47a2-937a-d05c9080ca03 的读回 JSON 与写档前一致，均为 E833599C5DDA75E09C13299B4272883EE7DA5F2200382D40F7143AD370537807。解冻的 50 个正步仍能测到气体和热传导，手动菜单和访问保护共存。
- 边界位置 (−11,0) 的星图横坐标为 −11√3，原生内容宽度为 4 × maxR，视口宽 2133.33。SetTargetFocusPosition 以距离小于 10 判定结束，在该位置实测等待 10 秒仍未结束。探针将原生 KScrollRect 滚动至最左并验证格子中心 (−995.61,0) 在视口内。M3 扩图需验证居中边界和玩家拖动。

## T07 原生格子回收

release 766861，[Reclaim](../../tests/EndlessGalaxy/README.md#t07-格子回收) 以 T06 封存手动档为输入。保持末项世界 9 和星图绑定，暂停并持有保存阻止，向原生模拟分别发送以下消息，每段等 5 次 Game.UnsafeSim200ms 零步。

- SimDataFreeCells(64,128,602,0) 清掉 [602,666) × [0,128) 以及左右和顶边共 8514 格。元素索引为真空、质量为零，Grid.Element 仍有 6326 格指向旧元素，Grid.Solid 仍有 6319 格为真。Game.StepTheSim 更新原生指针，仅在收到变化列表时更新托管缓存。Grid.FreeGridSpace 直接遍历侧边和顶边写入 Vacuum 并刷新房间，未处理固体缓存，也未检查邻格所有权。
- 以 736×304 为全图尺寸调用 SimDataResizeGridAndInitializeVacuumCells，在原址重建 [322 格无主外沿](#t02-原生分配外沿)。清空时已更新托管缓存，此时这 322 格仍显示真空。仅在已验证范围内按原生回读校正 Grid.Element 和 Grid.SetSolid，再刷新房间。外沿重配为 9999 kg、0 K 的 Unobtanium，读档外沿为 293 K，按原值经 ReplaceElement 回填。
- 清空后 Grid.ExposedToSunlight 仍有 192 格非零，重配后为 8192。内区逐格 ReplaceElement、ModifyCellWorldZone，确认辐射为零后用 ModifyRadiationOnCell 补顶部两行。回填后 128 格有辐射，192 格有日照暴露。批次 %TEMP%/ovoni-endless-galaxy-702e7239-fae6-4f8a-9d9a-317fa7b2796c/ 恢复后 8192 格快照、223744 格七项与托管缓存、5135 对象和 397 星图格一致。后续先冻 50 正步再解冻 50 正步，氧气 1.4999999 kg、水 500 kg，铜 299.6875/300.3125 K。该试验沿用原归属、分区与容器，底部贴边。

**世界解绑入口**　ClusterManager.UnregisterWorldContainer 在移除前发 WorldRemoved。WorldSelector.RemoveWorld 移除对应行和 previousWorldDiagnosticStatus，刷新选择。WorldContainer.OnPrefabInit 调 RegisterWorldContainer 追加，OnCleanUp 清理事件等，注销由调用者负责。原生拆舱还会返还物资并销毁库存和容器，星球释放不可走该路径。Game.StepTheSim 对固体变化按 Grid.WorldIdx 直接索引 WorldContainers 来判断顶部挖除。ClusterMapScreen.SetupVisGameObjects 和 ClusterGrid.GetLocationDescription 对小行星层直接取 WorldContainer。

### T07 末项解绑

release 766861，[Detach](../../tests/EndlessGalaxy/README.md#t07-末项解绑) 批 %TEMP%/ovoni-endless-galaxy-43884fae-937c-44be-aec7-d6904b168ed3/。测试期间保留原生星体根、位置与永久标记。先用 UnregisterWorldContainer 注销，再清运行索引、禁用 WorldInventory、SetID(-1) 并将 worldOffset、worldSize 置零。删除原分区多边形，清空归属和可见性，太空分区托管值为 Space、模拟值为 255。星图可选中并保留静音，查看受锁，AlertVignette.worldID 需随重新绑定更新。确认未占用的原编号和 8192 格后，由 GetNextWorldId、AsteroidPlacement.Find 与 Grid.GetFreeGridSpace 实测得到 9 和 (602,0)。

- ChoreProvider 和 GlobalChoreProvider 在 WorldRemoved 通知里按原 ID 反查父世界。TrackerTool 移除对应 890 个追踪对象。ColonyDiagnosticUtility 移除 17 项显示和诊断对象，但保留 diagnosticCriteriaDisabled。UserNavigation.worldCameraPositions 和 MaterialSelectorSerializer 的选择缓存独立存在。绑定时先接回原设置，再通知 WorldAdded。原地回挂后验证追踪对象与旧集合无交集、诊断选择、世界行、材料和镜头一致。
- 释放、重配时仿照 Grid.InitializeCells 和 World.UpdateCellInfo 纠正 RenderedByWorld、标脏地表和寻路格。Pathfinding.UpdateNavGrids 后 19 个 NavTable 的 ValidCells 共变更 18047 项，其他已注册世界未变。回填后全图 19 张表、VisMasks、原世界和 T07 格子检查完全一致。只在暂停中解绑，未对解绑状态保存。同编号跨星、活跃库存物品和换址另验。
- WorldContainer.OnCleanUp 会用 id 索引 MaterialSelectorSerializer 的 255 槽数组，失效 id 须处理。SaveLoader 读档的 saveManager.Load 完成后，调用 InitializeWorldGrid，再据 WorldContainers 传 DefineWorldOffsets。脱离模拟的星体须在写入网格前排除。

[正式释放与原位回填](../../src/Mods/endless-galaxy/SurfaceTransfer.cs)批 %TEMP%/ovoni-endless-galaxy-972b88d1-aac7-42be-b6e9-a0dc7177c3a8/。目录 2 冻结档加载后，13 项拒绝、直接保存保护及全部原位核对通过。UserNavigation 的两个私有集合均保存 NavPoint 值类型，pos 为 Vector3，orthoSize 为 0 表示无效。[设置转移](../../src/Mods/endless-galaxy/SurfaceSettings.cs)将镜头与有效定位键的位置相对化，移除原键，恢复时只填空位。绑定到 (634,42) 的两个键在释放后均无效，重新设置到母星的第二键保留新值，第一键与原镜头恢复。UI 操作后物理时钟未推进，全图、5135 个对象和 397 个星图格核对通过。

[目录托管的撤销](../../tests/EndlessGalaxy/README.md#t07-释放撤销与隔离)批 %TEMP%/ovoni-endless-galaxy-43c4352c-023e-4cf1-ad36-fb491c7914cf/。ClusterManager 的阻止标记是非零序号，RemoveSaveBlocker 实际只按计数移除。SpeedControlScreen.Pause 每次累加 pauseCount。外部锁插入时计数 2，保持 5 个零步再移除，之后本请求完成复原降至 0。即刻撤销、截止时间已过、锁内记录的视角变更、拦截最后一次 Unpause 均通过。5 次循环的时钟未推进，全部 19 张寻路表一致。

故障批 %TEMP%/ovoni-endless-galaxy-649482e2-dd87-4b4e-8884-a72a990f426a/ 在 Writing 阶段按原快照发完消息后人为截断持久快照。原始绑定和 223744 格均完整，但最终复核报告 Missing planet snapshot。隔离后手动、自动保存与两条 Find 路径拒绝，退出后同一源档新副本可重试。

### T07 双星目录

目录版本 3 继续读取版本 1、2。[PlanetSeed](../../src/Mods/endless-galaxy/PlanetSeed.cs) 的规则 0 直接使用殖民地种子并保留原快照身份字节。规则 1 由 BinaryWriter 写入四个小端有符号 Int32，顺序为全局种子、q、r、规则号，再写入带长度前缀的 UTF-8 字符串 terrain。SHA-256 的前四字节按小端 Int32 读取。输入 703825761、−2、0、1 得 −1619280120。新星在创建和读回时按相同规则核对。未识别的规则会阻止写入。

release 766861，[Dual 和 Rebind](../../tests/EndlessGalaxy/README.md#t07-双星与独立恢复) 批 %TEMP%/ovoni-endless-galaxy-35fb1181-1e41-436b-bd3f-2280bd6d216a/ 与 %TEMP%/ovoni-endless-galaxy-28fcc523-d3ef-4b4f-96fc-6c929db0b88f/。A 保留原地冻结，B 由 AsteroidWrite.Generate 动态创建。B 的编号 10，偏移 (668,0)，8064 分区，5394 写格，铁矿 225 格。A 和 B 在不同时刻各封存一次，快照为 319814 和 319810 字节。两星均冻结时母星继续 50 正步。双星档 SHA-256 为 20CFC4D7486073F240DAEEA8EAAB643F73DE607955AC92B74174FFBA224ABBAD，另启进程自动恢复辐射 256 格，读写对照均为 3D0356349B41804A4DADBB180C7A472BB00ED6529005FEA2170759EE31E4FB80。互换快照的拒绝、单独恢复并保持另一星冻结均通过。

### T07 跨址交换与加载顺序

release 766861，[Exchange 和 Reswap](../../tests/EndlessGalaxy/README.md#t07-空星跨址交换)。A 释放 9 号 (602,0)，B 复用并单独模拟 50 正步。A 使用 10 号 (668,0) 恢复，旧镜头 (634,42) 变为 (700,42)，B 的 (638,48) 对应另一定位键。A 保留花岗岩、从不显示压力诊断和全部静音，B 保留砂岩、始终显示及空静音列表。每颗星的 890 个追踪器各自唯一。恢复后 A 局部可见性与 19 张 NavTable 的全部 8192 项与原位置一致。

安装水生行星包后从同一旧档重读，即使本档未启用 DLC5，TrackerTool.AddNewWorldTrackers 仍枚举本机预制件、食物和元素。原环境每星 890 个追踪器，新环境每星 966 个，含 920 个互异资源标签、17 组各 2 个工作追踪器及 12 个其他追踪器。后者包含本档启用 DLC3 对应的 ElectrobankJoulesTracker。以同一进程中未迁移的 0 号母星为基准，逐项对照类型、标签和工作组。重读旧双星档换回 A9、B10，1932 个旧实例均已退出，五件物品合计 94.5 kg。见 [TrackerProbe](../../tests/EndlessGalaxy/T07/TrackerProbe.cs)。

从 19885a6 起，提交释放时已独立解码地表设置。原位回滚继续核对同一诊断字典。提交后跨址则要求新建字典及各列表，所有键、值和顺序与原设置对应，且不复用另一星的列表。测试通过原生 SetCriteriaEnabled 关闭 A 的 StressDiagnostic.CheckStressed，B 保持开启。实测 17 组设置完全匹配，A 禁用 1 条压力条件，B 为 0 条。

- 原生 saveManager.Load 按存档根的顺序执行 OnPrefabInit 注册。交换档 866BEA1985B70851EBAF39A1EF91EC35264EE12ADF7316F26D98EF28F6F17323 重读时容器次序为 0～8、10、9。Game.StepTheSim 按 Grid.WorldIdx 直接索引列表，SaveLoader 在 InitializeWorldGrid 之后给 SimMessages.DefineWorldOffsets 的每个矩形也只有位置和尺寸。首次重读先核对出 Worlds、Planets 各末两项逆序，其余字段一致。对于包含模组标记且编号正好组成连续排列的列表，在 InitializeWorldGrid 前恢复编号次序。%TEMP%/ovoni-endless-galaxy-6ca4e6ba-e2b4-46dc-97a4-4552a67c5079/ 复测，同档发往原生的全部 11 项偏移正确，实际与保存前数据 SHA-256 均为 37317512A6C409077EF780772132D9448731DF4A80CE7C45DCA36306463D96A7。
- WorldInventory 的 OnPrefabInit 在 Game 上订阅 AddedFetchable、RemovedFetchable，在自身订阅 NewDay。禁用组件仍会接收这些事件。直接补丁会让本地运行环境的 direct-rail-bridges 报告 steps aside，改用组件的三个句柄逐项退订和原回调重新订阅。按 EventSystem.entryMap 的 context 分别实测 1 → 0 → 1。WorldContainer.OnCleanUp 在原生事件清理前按编号擦除材料选择，对带模组标记且编号为 −1 的根跳过这一处数组访问。

### T07 释放状态持久化

release 766861，[Offload、Reattach、Vacate 和 Refill](../../tests/EndlessGalaxy/README.md#t07-释放态存读档)。目录 4 沿用地表快照版本 1。释放态附加数据版本 1 按星体根 InstanceID 和地表快照摘要绑定。WorldContainer 的 OnPrefabInit 先将所有根按实例化顺序登记，OnDeserialized 恢复 ParentWorldId。InitializeWorldGrid 前从列表摘出带标记的 −1 号根并退订其库存，原生列表只保留物理世界。OnSpawnComplete 后检查所有记录、原生星体和快照，只对有物理矩形的冻结星做辐射回填。

- A 释放、B 占用 9 号，%TEMP%/ovoni-endless-galaxy-c24b7a97-9324-46fc-913e-77d79e38a0e0/manual.sav SHA-256 为 5D94A7E006F58F1B1839D34A3C0F2F5C080335B49A9951DD3B1F4943A2B02768。10 个物理世界，补 B 的 128 格辐射，A 的库存订阅为零。重读后 A 换至 10 号，二次手动档 %TEMP%/ovoni-endless-galaxy-f07dc159-988c-402c-b076-91f4aab5dec3/manual.sav，独立重读 %TEMP%/ovoni-endless-galaxy-7a1f068e-24db-47fa-b526-2492b648b581/ 完成反向交换，最初与二次对照分别为 1CF9B796…63828 与 683D25ED…728EE。
- 继续释放 B，%TEMP%/ovoni-endless-galaxy-53234e3b-df30-45a0-9c82-c7bb4d8e9a03/manual.sav SHA-256 为 77EDAABE43322336ED217A65DBCDE1A0B3C1473200E0FF97275B096017D374FE。原 9 个世界，两个 −1 号根分别保留 319814、319810 字节地表快照和 9190、9172 字节附加数据。%TEMP%/ovoni-endless-galaxy-80d5ae66-2bad-4311-939c-d011c66cf893/ 读回对照 BCCCF356666A59EAC788B9E001E332B51078007BEFEBC7832AF82F23502AD102，零辐射补写。保持母星推进 50 步，A 先恢复到 9 号，B 再到 10 号。每次回填独立核对其他 215230 格和 5138 个对象。解冻 B 后 50 步 225 铁矿、两种流体与铜温通过，A 仍与原快照相同。

### T07 散料原生往返

[Stacks](../../tests/EndlessGalaxy/README.md#t07-散料原生往返) 批 ovoni-endless-galaxy-0ce3d659-2e11-48c3-95ad-9b6db951e1fd，输入 Retry 8307AC60…83EDE。两件均为 295 K、无病菌，局部坐标为 (30.5,110.5,−23.5) 和 (32.5,110.5,−23.5)，对应 Granite#7112977 17 kg、Copper#7112978 23 kg。由 9 号的 81592、81594 移到 10 号的 81658、81660 后移回。每次 223744 格、其余 5129 根、397 星图格一致。

- `SaveLoadRoot.SaveWithoutTransform` 每件 384 字节。取 `KPrefabID.GetSaveLoadTag()` 对应的 SaveManager 预制体，传目标位置、原旋转、缩放、FastReader 调用 `SaveLoadRoot.Load`。两次加载都消费全部字节，重新序列化逐字节相同。SaveLoader 保存前清空 KSerialization.Manager 的类型和读档映射，跨存档恢复还需独立验证。
- `Util.KDestroyGameObject` 之后要等待清理。验证 KPrefabIDTracker、SaveManager、Components.Pickupables、拾取层链表、WorldInventory 和 SimTemperatureTransfer.handleInstanceMap。两件原生热交换句柄 1645 / 1646 → 16778862 / 16778861 → 33556077 / 33556078，注销后旧句柄都已移除。
- FetchableMonitor 根据可达性注册。两星均无人，实测 GetPickupables 未收录两件物品。探针显式触发 GameHashes.AddedFetchable 和 RemovedFetchable 验证库存归属和移除，另核对 NewDay 及这两个事件的每个库存回调各一个。

### T07 独立散料读写

[Materials](../../tests/EndlessGalaxy/README.md#t07-独立散料读写) 批 ovoni-endless-galaxy-10953b5a-6e4d-4aad-a25e-dc09494d615c。两次卸载后清空 KSerialization.Manager 映射，三件原生组件各 384 字节完全一致。Granite 17 kg 的显式字段 46 字节。Copper 23 kg 改为优先级 8、病菌 0 号 123 个、速度 (0.125,−2) 和已下落 0.25 秒，59 字节。IronOre#7113310 12.5 kg、311 K，局部 (11.5,24.01) 处静止，34 字节。49 次拒绝通过。

- Game.SaveSettings 和 LoadSettings 随档保存、恢复 KPrefabID.NextUniqueID。预制体由 Util.KInstantiate 关闭自动分配编号后创建，核查目标编号空闲，赋原号并注册，再激活。GameComps.Fallers 也包含静置散料，只有下落中才有 Gravities 记录，待 Pickupable.OnSpawn 后再写回速度与 elapsedTime。
- [StackSupport](../../src/Mods/endless-galaxy/StackSupport.cs) 校验预制体和实例组件及运行状态。三件相对预制体只新增 Pickupable 和 HasChores 标签。Pickupable 工时 1.5 / 1.5，Movable 0 / 0。Clearable 未调用 Workable.OnPrefabInit，初始剩余正无穷，标称 0，不能按普通工时比较。

### T07 正式散料封存

[Cargo、Unpack、Quarantine](../../tests/EndlessGalaxy/README.md#t07-散料封存与重读) 使用版本 2 地表。Cargo 批 ovoni-endless-galaxy-2cd0f43d-092c-47ef-a6a3-a9ec69453cd4 的 manual.sav 为 FA6EA4DC75586A9FDA8D2778CE476160AE71AA11CA389EC7FA3BD55130CE64C0，输入 Retry。两次独立启动的 actual.json 与 expected.json 的 SHA-256 均为 E974C1AE84D3FE314D6E64154A77BEFBA2D302F7CE33F6BFDC68DEAF25FBD927。

- 9 号地表 319957 字节，含 7112977 / 7112978 / 7113309，散料 46 / 59 / 34 字节。最初 50 正步及重读再封存 50 正步，三件散料在冻结期间只存于快照。每次切换核对永久编号、原生登记、223744 格、其余对象、星图、事件和时钟。首批 Unpack 恢复后 10 正步，花岗岩、铜从 110.5 落至 92.16、94.16，铁矿仍在 24.01，总质量 52.5 kg。
- Quarantine 批 ovoni-endless-galaxy-b3ba6279-b0d3-4f3e-86c0-9b62ed59583a 在恢复期间更换快照，实测 Incomplete planet transfer objects on world 9，撤掉注入后仍保持暂停，拒绝保存和重新绑定。
- 在 Unpack 复测时增加完整摘要下的超量、重号、同格、占用根编号和非数质量，以及冻结期间出现实物。每次拒绝手动及自动保存并拦截还原。修复输入后可继续解冻。

### T07 双星散料交换

[Freight → Relocate → Reverse](../../tests/EndlessGalaxy/README.md#t07-双星散料交换) 首轮使用 Cargo 0BAF30B2…5940DB。批次 ovoni-endless-galaxy-015abdde-89b4-4e74-9e32-c15986a997ff 与 ovoni-endless-galaxy-16c97f57-e12f-4057-a06b-d45040d60bf3 输出的手动档分别为 7E938D02…75CB7、94D60F8D…E60C8。批次 ovoni-endless-galaxy-1524166b-f1f1-4df4-b80e-b380c4c2460e 读第二档再交换。

- A 三件 52.5 kg、快照 319957 字节。B 在旧 9 号局部 (30,110)、(32,110) 放入 Copper#7113655 29 kg、Granite#7113656 13 kg，均 305 K，快照 319906 字节。A 释放、B 冻结和 A 换址回填后的两次重读都只补 B 顶部 128 格辐射。A 从初始未推进的地表封存，需补 0 格。
- 让 B 复用 A 的 7112977 号并重算摘要，实测 Duplicate archived stack 7112977，写入及恢复前被拒绝。还原后，在 A10、B9 和 A9、B10 各解冻一次，5 个不同永久编号和热交换句柄，共 94.5 kg。对每件物品触发 AddedFetchable、RemovedFetchable，只有所属库存记录该件，各事件只订阅一次。A 单独冻结时 B 推进 10 正步，两件均落到 y < 110，仍为 42 kg，A 铜的下落时间仍为 0.25 秒。
- 改用 Cargo FA6EA4DC…64C0 复跑，B 新生成的两件为 7113654、7113655。各轮以本轮创建的身份为准。两种编号均在对应的两次交换中保持一致。

### T07 满箱原生往返

[Locker](../../tests/EndlessGalaxy/README.md#t07-满箱原生往返) 批 ovoni-endless-galaxy-3b8ef5b6-12cf-4a0a-8828-b23f98b45acc 从 T04 自动档 85F98005…1ABE1 读入，批 ovoni-endless-galaxy-11de4d50-1c15-4171-90f3-b9f40fe3b115 从手动档 C9D1B97C…9E07B 读入。建筑本体 400 kg，箱内 150 kg，地面余料 370 kg，每轮移除和重建各等五个零步。

- 自动档 StorageLocker#7113126、箱内 Granite#7113128，热交换句柄 2445/1662 → 16779661/16778878 → 33556877/33556094，温度 300.1466/300.01492 K。手动档 7113127/7113129，温度 300.25504/300.00137 K。原地两次复原各自全部字节相同，3720 和 3716 字节。223744 格与 397 个星图格、其余 5240 和 5238 个保存根通过。两档改过滤后散料都是 520 kg。
- Storage.Serialize 以内嵌 SaveLoadRoot.Save 记录物品的绝对位置。Storage.Deserialize 关闭物品的独立登记，再 Store 并恢复父子关系。Storage 的销毁队列会调用 DropAll。本次在捕获后对库存逐件 ConsumeIgnoringDisease，再 KDestroyGameObject 移除空箱，实际没有散落副本。BuildingComplete 占据 63200 和 63936 两格，注销时清理 BuildingInventory、StructureTemperatures 和两格占用。重建后 TreeFilterable 仅有一处对应的 FilteredStorage 订阅，满箱无 FetchList2。
- 此组合的箱子包含通知管理 AlertRules、ImprovedFilteredStorage 的 ImprovedTreeFilterable 和 ImprovedTreeFilterableActivateToggleButton、NoManualDelivery.Automatable2。状态机为 StorageController、BuildingHP、Repairable。RocketClusterDestinationSelector.SetDestinationPad(null) 发出更改事件后仍有原平台、上一次目的地和 LinkedPad 阻止项。
- [Eligibility](../../tests/EndlessGalaxy/T06/ArchiveProbe.cs) 批 ovoni-endless-galaxy-430111ea-2797-4b25-97d5-89c452ef723b。挖掘完成后 (643,84) 的第 7 层 DigPlacer 仍是 DigTool.PlaceDig 返回的对象，ReferenceEquals 为真，Unity 的相等判断视为 null。重读后该键自然消失。原地 370 kg 花岗岩和箱内物是两个独立编号。地面余料 Pickupable 工时 1.5/1.5、无占用和工人，Workable.numberOfUses 保存了 3 次实际搬运使用记录。

- 取储存箱的原生两格复现顺序差异，批 ovoni-endless-galaxy-f0abfe7b-bee4-44fa-9267-4ee8982228d6 三次往返时刻均为 4216.9928150177 秒，原生数据 3720 字节相同。先前报告格号取层字典最后一个命中项，同一箱在 63936 和 63200 之间交替。按登记点和占用格取最小值后，批 ovoni-endless-galaxy-d9f2c600-16c7-45b8-be7c-fd9a449b54e7 在三次往返都报告 63200。Survey 批 ovoni-endless-galaxy-c256460a-b97a-4a4c-9791-e3d6053f8aa3 用仅在层中占两格的同一对象移除重插，只报告一次 81593。

### T07 拾取次数与落地状态

[Locker](../../tests/EndlessGalaxy/README.md#t07-拾取次数) 批 ovoni-endless-galaxy-bf37ac50-d32f-49e1-ab4c-83e56a3fbf3f 从原生自动存档重读后，同一堆 370 kg 花岗岩初始仍有重力，3 次拾取，原生组件 384 字节、显式字段 50 字节。清除原生读档目录后重建通过。Workable 开工时累加 numberOfUses，工人离开后可以恢复满工时而留存使用次数。仅允许 Pickupable 保留非零次数，仍检查活动工人、保留量和剩余工时。

- 在首次返航局直接重建已落地堆叠时，批 ovoni-endless-galaxy-21cf0f21-7fea-4615-b85d-b5cfae75e662 首次发现 Changed stack support。批 ovoni-endless-galaxy-2626b6d1-fc3e-45b9-ac18-099e7ff082de 记录实际 920→520→370 kg 均为 y=84.26、idle3、半径与 Faller 偏移 0.25。重建按 370 kg 选 idle2、0.2，重力开启且失去地面监听。Grid.PosToCell 的纵向坐标先加 0.05 再取整，FallerComponents 会向下探测 groundOffset + 0.07，此时仍在 84 行。
- [OreSize](../../src/Mods/endless-galaxy/OreSize.cs) 核对原生 Ores 三个尺寸，50 kg 以内 0.15，600 kg 以内 0.2，以上 0.25。复原动画、半径、下落偏移，再按原始状态调用 Faller 的落地回调或 AddGravity。批 ovoni-endless-galaxy-2f0c1ae5-2d41-4397-86e4-10e0eff4e9aa 恢复 idle3、0.25 及支撑监听，原生 384 字节相同。移除下方支撑后，2 秒后在 61731 停稳，y=83.26，余料 370 kg，满箱 150 kg。
- History 批 ovoni-endless-galaxy-01370c2c-043a-4b7a-a37c-efd8274d1aad，手动档 09B0D8C3…8ECC1。A 版本 3 快照 319965 字节，三件为 46、63、38 字节，分别用过 0、7、3 次。铜保留下落状态，铁矿保留 0.25 和 idle3。Unpack 批 ovoni-endless-galaxy-726aed16-d660-45e0-8a8a-9a672da29d9e 拦截 13 处带正确摘要的损坏，重新封存、读回后岩石和铜下落，铁矿保持 y=24.26。
- 另存两颗星的批次 ovoni-endless-galaxy-2aa857ef-7941-422e-81cd-e40cd67293cf 和 ovoni-endless-galaxy-76c8b044-6788-4813-b3f4-737a5a642b18。A10 B9 再 A9 B10，原来两颗星上共五件、94.5 kg、五个不同热交换句柄，各自的显式字段逐字节相同。批 ovoni-endless-galaxy-00e8130d-24a8-436a-b112-95c72fe4fc41 单独恢复 B 的十步物理，再解冻 A 核对使用次数、运动和原尺寸。

### T07 已结束的挖掘

- DigTool.PlaceDig 和 Diggable.OnSpawn 都会写 Grid.Objects[cell, (int)ObjectLayer.DigPlacer]。原生 OnCleanUp 在 KMonoBehaviour.OnDestroy 中释放监听、触发 digDestroyedLayer 并移除 Components.Diggables 登记，未删 Grid.ObjectLayers[7] 的键。格子索引器的 setter 会再发一次对象变化事件。[PlanetCatalog](../../src/Mods/endless-galaxy/PlanetArchive.cs) 对已登记的远征星记录原标志，在 Unity 已销毁、任务已结束或失效且字典仍指向同一对象时，直接移除这一个键。
- [Dig](../../tests/EndlessGalaxy/README.md#t07-挖掘标记) 批 ovoni-endless-galaxy-e249f534-2c70-4cde-8922-33b95ddc8b19 在五次暂停回读时撤销仍未完成。CancellableDig 收到 GameHashes.Cancel 后，先等 0.1 秒再播放 ScaleDown，播放完才 DeleteObject。批 ovoni-endless-galaxy-d29e0943-3a67-4edd-b3e7-45ffd61acecc 在 17541 拦截 Dig#3442 和 DigPlacer#7113309，动画期间仍阻止。销毁后任务 isComplete=False、isNull=True。母星 6628 同样取消后保留原键。重复放入的失效引用、真正的 null、其他层和同格替换均拒绝。复核 223744 格、5130 个对象和 397 星图格后，B 复用 9 号，A 以 10 号、(668,0) 恢复两件散料。
- 真实开采批 ovoni-endless-galaxy-3db958ac-19a0-4d93-af03-d3fff4e1887d 的 (643,84) 挖掘完成后确认标志已销毁且原键消失。返航后仍有平台、储存箱、箱内物和火箭关联。

### T07 满箱显式读写

- 批 ovoni-endless-galaxy-b2d80292-09a3-4122-871c-c3e8c7b0d4db 对本档原生组件逐项盘点。储存箱 3720 字节，StateMachineController 2255，Storage 450，内含花岗岩 384。完整状态为 StorageController 的 root.on、BuildingHP 的 root.healthy.perfect 和 Repairable 的 root.repaired。Operational.IsActive 为假。Storage 工时 1.5 秒、使用 1 次，Repairable 保持正无穷。过滤仅收花岗岩，容量 150 kg。箱体还带一个由 FilteredStorage.meter 创建的显示节点，含 Transform、KPrefabID、KBatchedAnimController、KBatchedAnimTracker。
- 批 ovoni-endless-galaxy-cd8660f6-e199-4b60-b589-9e19c2383974 发现 Operational.OnPrefabInit 直接向 GameClock 订阅 NewDay，销毁五个零步后，三轮被移除箱体均仍有一处订阅。检查 EventSystem.entryMap 对应项的 handler.Target，按托管引用判定。用 GameClock.Instance.Unsubscribe_obsolete 传原实例 OnNewDay 后，旧实例回调清零。原生 Operational.OnSerializing 写入已用时间并重置起点。捕获时在副本补计空闲间隔，保留既有活动和空闲累计、最近至多五个周期的使用率。重建时按当前时刻减箱龄还原 creationTime，并重设两个运行起点。
- 批 ovoni-endless-galaxy-273b993e-913a-48c6-8d59-66b4f0db873d 在第三轮清空原生读档目录后用 [ArchivedLocker](../../src/Mods/endless-galaxy/ArchivedLocker.cs) 从 123 字节还原两件物品和关系。箱子以建材标签和 400 kg 单位初始化，物品在箱内的局部格中心。原编号激活后关闭物品动画、撤独立登记，按 Storage.Store 的 is_deserializing 路径放回并调用 Pickupable.OnStore。物品保留热交换和世界拾取物列表登记，移除掉落组件、重力和独立物品层节点。用五个零步复核，全部原生字节、温度和时钟相同。

- 本局建成后交货与直接读档存在差异。批 ovoni-endless-galaxy-1a3f0219-58c8-4550-8efb-37d8b9f654af 在原生交货后首次捕获报 Disabled stack component KSelectable。Storage.MakeItemInvisible 在交货时关闭动画与选择组件，读档时跳过初始化，Storage.Deserialize 单独关闭动画。两者的 Pickupable.OnStore 都撤销可选标记，放出时 MakeWorldActive 恢复。自 ovoni-endless-galaxy-81dd56a4-2ac0-43c4-957a-7c86122c2bdf 起，在内嵌物之后另记一字节标明选择组件是否关闭，0 和 1 分别对应重读和实际交货。本批 3716 字节还原自 120 字节，退订及重新登记后各有 0 和 1 个新周期回调。
- 自动档批 ovoni-endless-galaxy-ec59f0d4-08f4-4ec9-a983-7e8293fa7f9a 的 124 字节比手动档多一条周期使用率。原生 3720 字节，热交换句柄 2445/1662 经三轮变为 50334093/50333310。共 39 项拒绝，其中包含独立登记内嵌物、预约、三个模组的自定义状态、已改名的旧记录和未知可见性字节。按原生过滤入口放出后仍为 Granite#7113128，恢复动画、选择、独立登记，合计 520 kg。
- 现场造箱批 ovoni-endless-galaxy-2e9ba3dc-70eb-4f1c-892b-ef573b104072 的 7113131 和 7113133 在 4091.152618408203 秒保留 300.03473/300.00394 K。热交换原句柄 2445/33554432 释放后改为 16779661/50331648，选择组件隐藏。恢复物理两秒后，移除过滤条件立即放出 7113133，可选、动画和保存根复位，合计 520 kg。
- 原生 MeterController.Initialize 直接复制显示节点，KPrefabID.InstanceID 默认为 0，未登记。KPrefabID.OnCleanUp 仍按编号调用 KPrefabIDTracker.Unregister。批 ovoni-endless-galaxy-b3331ed6-e906-4044-984c-b06cce2a3c96 第一轮移除后，事先登记的 0 号对照消失。正式移除前核对 FilteredStorage.meter、显示控制器、父子关系、标签和编号，仅将未注册的该显示节点置为 InvalidInstanceID，跳过误注销。自动档复测 ovoni-endless-galaxy-44425cd0-f03c-49fa-b343-9e7084d4756c，三轮每次都保持原 0 号登记，旧实例时钟回调均为 0，重建后为 1，放出同一件 7113128。
- 同一构建 T07 Locker。自动档 40 项拒绝，包括修改容量条编号。手动档 ovoni-endless-galaxy-c494376e-2d5d-42a8-ad01-b63c55f5aabb 与 M1 旧手动档 ovoni-endless-galaxy-b4a6c406-27e9-4242-a97b-fb85878faabf 各 39 项，均无周期历史，跨 11 个世界分别核验 4139、4153 建筑。重建后箱内物编号分别为 7113129、7113132，显式记录 120 字节，原生 3716 字节。本局交货 ovoni-endless-galaxy-1a4704a2-7614-4e4a-8f4f-2faf1b3f9665 重建后 7113128 和 7113130 保留 299.98917 和 299.9969 K，放出后可选。四批共 10 次移除均保持 0 号对照对象。

### T07 满箱封存与重读

- [Bins 与 Rebuild](../../tests/EndlessGalaxy/README.md#t07-满箱封存与重读) 使用无平台的 Menu 存档副本。Constructable 在完工时向 BuildingDef.Build 传 GameClock.Instance.GetTime()。省略时 timeBuilt 取 −1，BuildingComplete.SetCreationTime 原样接收，此类无创建时间的储存箱会拒绝封存。
- Storage.Store 直接填入物品后，StorageController 进入 root.working，手动生成的 FetchChore.StatesInstance 仍在等待。零步时 IsRunning 为假，GetCurrentState 为空。FilteredStorage.OnStorageChanged 只在没有 fetchList 时刷新筛选。修改 StorageLocker.UserMaxCapacity 进入 FilterChanged，会取消旧的 FetchList2，按余量再分配。调整到实际存量后等 25 正步，储存状态变为 root.on，配送和临时状态机消失。
- 批 ovoni-endless-galaxy-7adf92bc-b72d-4876-9404-868a67f6d29d，版本 1 的旧快照读回后解冻。在局部 (47,22) 建花岗岩箱，(50,22) 建砂岩箱，优先级 6 和 8，各一堆 150 kg 花岗岩、55 kg 铜。初始箱温 296 K，内物各从 308、312 K 经 25 正步至 307.92883、311.41403 K。单箱封存无散料，319915 字节。两箱各 93 字节，在首箱底格另有 23 kg 铁矿，地表共 320042 字节。首箱 7113648/7113649、次箱 7113651/7113652。两个规模都拒绝内物独立登记、第三格重复占用、锁定后改容量。
- 批 ovoni-endless-galaxy-62299b1a-8858-445d-9eda-1c660c7db372 读回四版输入 DB2C1D18…8E34。重算摘要的 19 项损坏均在改动对象前拒绝，手动及自动保存受阻。恢复锁定后在第二箱上格注入占用，原物和快照均保留。冻结 160 正步 31.925537109375 秒后两箱的有效年龄分别 9.897705、5.0322266 秒。用星图再封存、恢复，各点两次确认回调并关图，暂停数 1→1。中间冻结 50 正步后仍保持全部数据。放出 7113652 后运行 20 正步，铜落地，三堆合计 228 kg。

### T07 双星满箱换址

[BinReuse、BinMove、BinSwap、BinLoad](../../tests/EndlessGalaxy/README.md#t07-双星满箱换址) 使用已安装 DLC5 的 release 766861 和未启用 DLC5 的专用档。以下目录位于 %TEMP%。

- ovoni-endless-galaxy-cc7c4cc7-8b55-4ccf-a9ac-9f25bffe24b2 释放 A9，B 复用 (602,0)。局部 (47,22) 的砂岩箱 7113991，71 kg 铁矿 7113992，另有 13 kg 铜 7113996。(50,22) 的花岗岩箱 7113993，39 kg 花岗岩 7113994。A、B 快照各 320042 和 320038 字节，A 释放设置 9190 字节。两星冻结后运行 50 正步并保存。
- ovoni-endless-galaxy-d50f1c21-8e72-456e-9397-a95ddebd1b68 重读，错挂快照和 9 种跨星编号冲突均阻止手动与自动保存及分配。4028.5679016 秒恢复 A10 (668,0)，A 的偏好、快捷键和静音与 B9 分开。两星同时恢复后，4 箱与 6 件的编号各自对应唯一原生对象，每颗星有 2 个建筑根与 1 个散料根。两星重新冻结保存。
- ovoni-endless-galaxy-af6863fd-7915-4383-897d-de0119e84f4f 再次重读，依次释放 A10、B9，再恢复 A9、B10。各星独立运行 25 正步，A 的花岗岩和铜分别从 307.85834、311.41403 K 降到 307.78854、310.85715 K，B 的铁矿和花岗岩分别从 283.15744、288.4058 K 升到 283.70734、288.79752 K。另一星的 8192 格、计时和库存保持一致。容量条销毁后 0 号对照仍存在。
- ovoni-endless-galaxy-a4133991-3cd5-4f2d-9a8b-633141c26e5f 重读两星活动档。4050 座建筑、2 名复制人、16384 格及 4 箱、6 件库存合计 351 kg 与保存前预期一致。ovoni-endless-galaxy-ea30627b-0ef4-4ab2-92d6-ed12e99246e3 的原始差异仅为四份 93 字节箱体记录末尾的选择组件标记 1 → 0，详见[满箱显式读写](#t07-满箱显式读写)。新对照先要求四件交货的标记为 1，保存前按原生读取规则写入 0，直接比较读取后的实际标记。再次封存 B 和 A 后回调归零。

### T07 满箱跨周期

[BinClock 和 BinWake](../../tests/EndlessGalaxy/README.md#t07-满箱跨周期) 从 BinMove 的 4028.567901611328 秒双冻结档开始。以下批次目录位于 %TEMP%。

- ovoni-endless-galaxy-a8cea853-6d96-467a-8582-ff39661444bb 运行第 3 段时母星两人因 Suffocation 死亡，人员检查拒绝保存。ovoni-endless-galaxy-946b778b-1ee6-44a0-baef-0183f648ca8c 的起始记录确认两人均处于真空 (99,180)、(100,180)，呼吸为 0。在副本中沿用 T03 满氧服后，两人 900 正步后呼吸各 100，氧气各 57.008347 kg。母星保留原有布局。
- GameClock.AddTime 在 timeSinceStartOfCycle 满 600 秒时先递增周期，发给全局再发给各已登记世界 NewDay。Operational.OnNewDay 会结算本段、追加使用率历史并清空当前累计。ovoni-endless-galaxy-946b778b-1ee6-44a0-baef-0183f648ca8c 在 4200.026062 秒对 B 的 7113991 和 7113993 各调用 1 次，4208.492729 秒各有 8.466797 秒空闲，历史各 1 项。B 由 320038 增至 320046 字节，A 的 320042 字节完整保持。
- ovoni-endless-galaxy-139f0865-f2c5-4d45-9018-e27d9e5f4676 复现摘要正确但时钟超前，或箱龄、空闲值早于殖民地起点仍通过预检。ovoni-endless-galaxy-012f8a51-8dc7-4a84-9473-8ee9be7cfd1c 同档重读，超前时刻、NaN、两项超过捕获时钟的值和 601 秒活动时长共 5 项均阻止保存和恢复。
- GetTimeAsDouble 保存双精度总时刻，GetTime 和 BuildingComplete.creationTime 为单精度。4096～8192 秒之间相邻可表示值间隔 1/2048 秒。冻结的 A 箱龄 9.897705078125 和 5.0322265625 秒，解冻后按当前单精度时刻减箱龄再舍入，实测 9.89794921875 和 5.0322265625 秒，最大误差半个间隔。再次封存恢复相同，空闲累计和历史逐字节一致。
- ovoni-endless-galaxy-963ccc0f-a66c-456e-b8aa-d2c61da847a0 在 B 再封存的暂停窗口观察到全局 NextUniqueID 变化，计数断言在保存前中止。该批缺少对象名称，来源未确定。ovoni-endless-galaxy-e7e41c4a-856e-451d-98ad-cf32a154acba 使用临时取证钩子复测同一时刻，ovoni-endless-galaxy-99ba65c8-e7e5-4d62-a2a2-677d0395906d 分 90 处另取 900 个暂停帧。两次移除的编号计数均为 7114723 → 7114723，暂停期只登记了测试用的 0 号对照。已移除临时钩子，继续要求转移全程编号计数不变，遇到差异报告首个新增实例。

### T07 基础管道原生往返

[Pipes 与 PipeLoad](../../tests/EndlessGalaxy/README.md#t07-基础管道原生往返) 使用 release 766861 的 A9。在局部 (30,108)、(31,108)、(31,109)、(32,109) 放置两层折线。每层的连接依次为右、左上、右下、左，优先级 3～6。每段花岗岩初温 296 K，液管 100 kg、气管 25 kg。水 317 K，依次装 4.75、0、1.5、10 kg。氧 282 K，依次装 0.625、0.75、0、1 kg。两个末段各带索引 0 的病菌 20000 个。

- `BuildingDef.Build` 后，`KAnimGraphTileVisualizer` 的连接掩码随存档保存。`Conduit` 收到结构温度登记事件才加入网络。两种实物层另有各自的 TileLayer。`GetConnections(cell, true)` 返回物理连接，传 false 返回可见与物理的并集。两网的 conduitCount 均为 4，sources、sinks 为空，允许流向为 None。`ConduitFlow.soaInfo` 的邻居必须指向同一网络对应方向的管段，空方向为 −1。
- `Game.Update` 暂停时仍会处理网络改动。`ConduitFlow.RebuildConnections` 会跨世界清表、重建流表索引和温度、病菌句柄。比对其他星球需按种类和格号核对实物编号、两种连接和内容。正步还会更新管内温度和病菌，只暂停地表区域不足以冻结管道。
- `GetContents` 按当前温度和病菌表读取。原生档按格号记录元素、质量、温度、病菌哈希和数量，重读按单段上限截断过量质量。病菌模拟的累计小数不在原生档内。`EmptyConduitWorkable.MarkForEmptying` 会创建 EmptyStorage 任务。`Conduit.OnCleanUp` 会经 EmptyConduit、AddRemoveSubstance 向所在格排放。先用 RemoveElement 取出整包，再销毁并等待异步回读。

首组通过批次位于 %TEMP%/ovoni-endless-galaxy-0caa0e0c-e505-4033-94f5-0f6c5fc018f5 和 ovoni-endless-galaxy-d55c113c-8b74-416c-bf1e-495e11fdb302。25 正步过 4.9654541015625 秒，满液管 316.75372 K、19913 个病菌，满气管 286.66113 K、19771 个病菌。原生重读后 4054 座建筑、2 人、星体和管段指纹 FAC0EBEE…0B78 完全一致。移除 8 段期间目标星 ModifyCell 为 0，外部 11 段比对一致。

### T07 基础管道显式读写

[PipeCopy 与 PipePhysics](../../tests/EndlessGalaxy/README.md#t07-基础管道显式读写) 都从 %TEMP%/ovoni-endless-galaxy-25fc7004-b62b-495e-89c2-05858cd8dd04/manual.sav 读入。液管和气管的实物标签集都只比预制体多 HasChores，建材各 1 单位。物理层和对应的 TileLayer 指向同一实物。`UtilityConnections` 的左、右、上、下为 1、2、4、8，`ConduitFlow.FlowDirections` 对应为 2、4、8、1。只核对总掩码会漏掉方向错位。每段还需复核物理与显示连接、双向邻居、流表实际索引、无端点与无允许流向，按网络统计段数。

`ConduitDiseaseManager.Data` 的温度句柄跟随本次分配，不能跨重建复用。`SetData(handle, ref contents)` 只跟进数量，在病菌种类变化时更新种类与增长规则。录入时的元素索引、质量和每步积存的小数仍在原来的 Data 上。直接装填后的分配元素和质量可以是 Vacuum/0，原生重读后则对应实际内容。增长规则由当前物质和病菌决定，`CalculateDiseaseCountDelta` 使用分配质量。先恢复实物、待流表重建后写入内容，再通过 `KCompactedVector.SetData` 还原分配信息与累计小数。其他世界的同类管段按格匹配原对象、连接和内容后，沿用新温度句柄，恢复其病菌模拟数据。

- %TEMP%/ovoni-endless-galaxy-1b09abb7-d1dd-4860-83d5-8547f2df3677 和 ovoni-endless-galaxy-67ffcaf0-6530-4445-b7d0-9d8cecc02b0a。前者在推进前和推进后分别移除、原址重建，后者保留原管。25 正步后两份 pipe-physics.json 指纹均为 688E371E…18B2。水 316.518 K、19844 个病菌、余数 −0.442307，氧 289.3755 K、19544 个病菌、余数 −0.097169876。8 段原生保存根合计 24288 字节，显式记录 538 字节，分别逐字节比较。37 项负例通过。
- 另用砂岩管直接装入二氧化碳和污染水，不经过原生重读。1 段气管紧贴 4 段气管环而互不相连，液管交叉口四向贯通。重建 3 张网络、10 段，原生 30380 字节、显式 770 字节比对一致。两种往返都核对其他世界的 11 段、异步删除、地表零排放、实物与格值。

### T07 基础管道封存与重读

release 766861。[PipeArchive、PipeWake、PipeReload 和 PipeMixed](../../tests/EndlessGalaxy/README.md#t07-基础管道封存与重读) 按顺序使用每个上游的手动档副本。版本 5 在散料和箱体后增加管段记录，三个列表的计数都为 Int32。

- %TEMP%/ovoni-endless-galaxy-7bb52ae2-5277-4793-ad48-c4f0f627add9/。在液管临时接入源、气管接入汇，分别拒绝对应网络的 4 段。错误登记层、锁定后排空工单同样拒绝。清理后封存 8 段，散料和箱体空列表，地表 320364 字节。活动档读回后立即封存，捕获的 8192 格辐射均为 0。冻结 160 正步后保存。
- %TEMP%/ovoni-endless-galaxy-aeebbcf1-6619-40aa-92b4-0ac547d25019/。读档时确认辐射补写 0 格。20 项重算摘要损坏逐项尝试手动保存、轮换前自动保存和恢复。锁定后在最后一段的目标格注入物质，阻止恢复，清除后成功。再经星图封存、关图、冻结 50 正步、恢复，管龄仍为 4.798828125 秒。推进 25 正步后，与同上游原生 PipePhysics 逐段比较。8 个建造时刻按冻结前后的单精度时钟分别计算，预期后移 41.789794921875 秒，其余字段及病菌小数完全一致。
- %TEMP%/ovoni-endless-galaxy-ccb7250a-7d2c-4d92-96d6-358c6f0918ee/ 和 ovoni-endless-galaxy-74c66304-b557-45d9-9ca8-3ee668e79915/。重读活动档的原生分配质量与管内质量相同，病菌余数归零。两箱矿物共 205 kg、散料 23 kg，底格 (47,22) 同时有储存箱、铁矿堆、二氧化碳气管和污染水液管。混合地表 320738 字节，冻结时 10 段、2 箱、2 件内嵌物和 1 堆散料全部移除。建箱后共推进 50 正步才封存，读档补齐顶部两行 128 格辐射。23 项损坏包含散料、箱内物、箱体分别与管段编号冲突。恢复后按四层复核归属，25 正步后气管内二氧化碳 305 → 297.38098 K，菌数 4500 → 4449。全程检查其他世界 11 段管道。

混合档的独立暂停对照。%TEMP%/ovoni-endless-galaxy-8241af10-7f6a-44b6-8f70-f2cdc27e7270/ 在恢复并运行 25 正步后立即再次封存，暂停窗口内母星新增 CrabEgg#7114993，命中编号断言。ovoni-endless-galaxy-de3e3d34-ab13-414d-a9a7-accd4e24ac00/ 使用同一输入，在请求前先等 45 个零步。第 234 帧时钟 4055.294708251953，母星 (87.50,4.01) 登记 CrabEgg#7114994。Harmony 调用栈为 Game.LateUpdate → BrainScheduler.RenderEveryTick → Brain.UpdateChores → LayEggStates.LayEgg → FertilityMonitor.Instance.LayEgg → Util.KInstantiate → KPrefabIDTracker.Register。该帧没有正在处理的请求，暂停时原生任务仍会完成。另一混合档在母星第 3014 格产卵，实例 7114992。位置随母体而变。探针核对原生 LayEgg 的实际母体、同格新卵和登记对象，单独比较此窗口的时钟、格值及载荷，进入转移后仍严格检查全局编号、原世界对象和七项格值。

### T07 双星管网换址

release 766861。[PipeReuse、PipeMove、PipeSwap 和 PipePairLoad](../../tests/EndlessGalaxy/README.md#t07-双星管网换址) 共用双星满箱的释放、恢复、身份、原世界和库存检查。另按气液分层、局部格、永久编号检查连接、温度、管内物和病菌。两星共 22 段、4 箱、6 件物品。实物编号 32 个、建筑热交换句柄 26 个，物品热交换句柄 6 个，各自唯一。箱内和地面矿物 351 kg，管内质量另计。

- %TEMP%/ovoni-endless-galaxy-4234c159-4398-4fb3-9051-a79ba617651e/ 和 ovoni-endless-galaxy-667418ec-3dbb-45e0-8a61-53e1db8ab4b0/。A 从 9 号 (602,0) 释放，地表 320738 字节，附加设置 9190 字节。B 复用旧位，地表 320966 字节。A 的四组网络规模为 1、1、4、4，管内液体 18.25 kg、气体 2.625 kg。B 五组网络为 1、1、1、4、5，管内液体 9 kg、气体 2.375 kg。互换地表和 4 × 4 个跨星物件编号冲突均在写入前拒绝。A 回填到 10 号 (668,0)，箱、散料、气管与液管从 16841 映射到 16907。星体与编号设置、可见性和订阅按原流程验证。
- %TEMP%/ovoni-endless-galaxy-dbde81e6-f539-400e-abf7-dee83e281b77/。重读 A10/B9 双冻结档后逆换，B 的四层移至 16907，A 回到 16841。先后各运行 25 正步，其间另一星保持冻结。B 气管二氧化碳 285 → 291.19376 K，病菌 5500 → 5437，余数 −0.17882276。A 气管 305 → 297.38098 K，病菌 4500 → 4449，余数 −0.69222593。转移时检查外部 11、21 或 23 段。恢复 B 后 A 仍与恢复前一致。
- %TEMP%/ovoni-endless-galaxy-edd0a689-aced-487e-a332-1245f8da3238/。原生重读活动档，实际与预期指纹均为 900C64CB…E940。先封存 B，再检查 A 的管网并封存。离线另从三个检查点取样，两星原始物件段含计数分别为 924 和 1156 字节，换址前后逐字节一致。按单精度时钟独立预测管龄，22 段与读档后的实际值一致，编号、局部位置、层、连接、建材、优先级、流体种类及质量相同。

## T01 实测基线

测试提交 `2f87748`，输入为 ForestStartCluster，第 6 周期、2 名复制人。种子、布局、地形和噪声种子均为 703825761。存档启用 EXPANSION1_ID、DLC2_ID、DLC3_ID、DLC4_ID。输入 SHA-256 为 `0AA1FF30E9F82B82CB03F933E84EDA5548CAE30C4634033F2288D0BE6C3C86D0`。

- 同机优先使用 `%TEMP%/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav`。也可复用下列批次中哈希相同的 input.sav。脚本每次都会再制副本。两份均失效时按[测试说明](../../tests/EndlessGalaxy/README.md)选新专用档并单独建立基线。
- 批次目录 `%TEMP%/ovoni-endless-galaxy-6ac366f5-76e9-47a7-8d8b-0bf8aae44ac7/`。result.log 末行 PASS，Player.log 共 56 条 Loading MOD dll，含 GalaxyProbe、OvoniCameraZoom、CustomRocketInterior、BetterRocketryMerged。探针加载前有 GameUtil.ActionToBinding 空引用警告。游戏退出 0，源副本和配置哈希核验通过。
- 网格 736×304，共 223744 格。同帧探测前后布局和七项格子属性一致。登记 9 颗原版星、0 舱、0 其他、0 待拆。仅 0 为母星、当前世界、已发现且已访问。模组星图记录数、可恢复登陆数和并发模拟峰值均待独立验收。

| id | 类型（worldType 末段名称） | 左下角 | 宽×高 |
| --- | --- | --- | --- |
| 0 | ForestMoonlet | 0,0 | 160×274 |
| 1 | SwampyLandingSite | 244,0 | 128×153 |
| 2 | OilRichWarpTarget | 374,0 | 128×153 |
| 3 | TundraMoonlet | 162,176 | 64×128 |
| 4 | MarshyMoonlet | 228,176 | 64×96 |
| 5 | MooMoonlet | 504,0 | 96×80 |
| 6 | WaterMoonlet | 162,0 | 80×174 |
| 7 | NiobiumMoonlet | 294,155 | 64×96 |
| 8 | RegolithMoonlet | 360,155 | 160×96 |

首个空编号 9，空闲 246 个。64×128 首选 (602,0)，所需网格 736×304。假设占用一块，剩 245 个编号。当前舱尺寸 **28×22**，按原版查找顺序重复估算，舱位从 95 降至 85。实际建舱由 T03 验证。

水生行星包安装后用以上专用档新副本回归。Layout 批 ovoni-endless-galaxy-d402dd42-2428-4802-8dfd-88373aa52785 和 Commit 批 ovoni-endless-galaxy-9a6be993-74e8-4c87-ba6c-e1dececfd3b8 均报告本机启用 EXPANSION1、DLC2～5，本档为 EXPANSION1、DLC2～4，aquatic=False。56 和 57 个 DLL 名单分别与历史批相同。世界布局、舱位预算和 7 个元素的索引、物性相同。Commit 分配 9 号，写入 5999 格，检查 8064 项分区、215552 个目标外格子、5127 个原对象和 397 个星图格。

## Steam 启动停在清单检查

T05 最后读回有两批启动超时，Steam 的 logs/console_log.txt 仅见 CheckShaderDepotManifest。Running=0，无游戏进程，Player.log 仍为上一批，应以本次目录和结果为准。确认脚本恢复、无其他游戏或更新、云同步已完成后正常重启 Steam。第一次正常登录后仍停住，再次启动带临时 -silent -tcp，登录后沿用 -applaunch 457140 成功。连接日志的 PingWebSocketCM 超时在正常批也有，尚不能确定原因。

T07 的一次 Locker 回归停在同一检查 137 秒，随后 Steam 自行启动了游戏。脚本的 5 分钟超时仍在计时。若已观察到启动延迟，处理前再次检查最新 GameAction、进程、批次标记与结果文件，避免重复启动。

## Steam 提示游戏已在运行

先看本批 result.log 与 Player.log 的更新时间。无新日志时，检查 `OniMoono`、`OxygenNotIncluded` 进程和 Steam 安装目录 `logs/console_log.txt` 的最新 AppID 457140 记录。出现 `WaitingPrevProcess` 和 `AppError_16` 时，查 `logs/gameprocess_log.txt` 中同一 AppID 尚在追踪的 PID。用 `Get-Process -Id <PID> -Module` 核实游戏目录下的 steam_api64.dll，核对进程用途与子进程。

本次是 VS Code PowerShell 编辑器服务加载游戏 Steam API 后被追踪。经用户要求结束该次占用进程，Steam 记录 `Remove 457140 from running list`，`HKCU:/Software/Valve/Steam/Apps/457140` 的 Running 回到 0。原脚本仍在等待且一次性标记完整，因此只重新发起一次 Steam 启动。下次遇到同一提示应重新判定当前占用者。脚本已退出时先按[恢复步骤](../agents/game-testing.md#超时与恢复)核对清理，再运行新批次。
