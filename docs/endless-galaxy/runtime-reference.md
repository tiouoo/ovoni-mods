# 游戏数据与接口速查

[当前交接点](progress.md#当前交接点) · [容量边界](capacity.md) · [存档设计](persistence.md) · [探针与复现](../../tests/EndlessGalaxy/README.md)

复用相同构建和条件下的结论。版本、程序集或存档变化时复核相应接口。动态编号、余量、引用和 DLC 以本次游戏为准。

## 版本与查找入口

- 实测 U60-766861-SCRPA，release，含 Unity Mono 和 OniMoono。`Player.log` 确认实际构建和加载。`./scripts/game-dir.ps1` 返回游戏根目录。程序集在 `OxygenNotIncluded_Data/Managed`，资源在同级 `StreamingAssets`。
- [运行脚本](../../tests/EndlessGalaxy/run.ps1)校验 `Assembly-CSharp.dll` 和 `Assembly-CSharp-firstpass.dll` 的完整 SHA-256。安装水生行星包前后的 766861 指纹相同。本机已查类型缓存在 `%TEMP%/ovoni-eg-ref-46b10c0/`，缺项用 ilspycmd 按类型查。
- Steam 4310080 对应 `DLC5_ID`。`DlcManager.GetActiveDLCIds` 读本机内容，`Game.IsDlcActiveForCurrentSave` 判断本档开关，另查 `SaveLoader.Instance.GameInfo.dlcIds`。[模板依赖](gameplay.md#星球池)按存档判定。

## T01 实测基线

专用档 `%TEMP%/ovoni-harvest-ed96600f-0ba7-431f-9409-2a027a2c9967/input.sav`，SHA-256 `0AA1FF30E9F82B82CB03F933E84EDA5548CAE30C4634033F2288D0BE6C3C86D0`。每批使用新副本。

ForestStartCluster，第 6 周期，2 名复制人，四种种子均为 703825761。本机启用 EXPANSION1、DLC2～5，本档启用 EXPANSION1、DLC2～4，`aquatic=False`。本地 camera-zoom 加载探针，Layout 加载 56 个 DLL，写入批 57 个。

网格 736×304，原版行星 9 颗，母星 0，舱室及待拆均为 0。下表按左下角和宽高描述，右上界不含在内。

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

首个可用编号 9，余 246 个。64×128 星球依次可放 (602,0)、(668,0)。按原生顺序估算加一颗星前后的舱位，CustomRocketInterior 当前 40×40 为 36 → 29，原 28×22 为 95 → 85。

## 写入、模拟与航行

| 用途 | 入口与实测边界 |
| --- | --- |
| 加载 | [探针](../../tests/EndlessGalaxy/GalaxyProbe.cs)在 MainMenu.OnSpawn 后调用 LoadScreen.DoLoad，订阅 OnSpawnComplete 并等待稳定。种子取 clusterDetailSave.globalWorldSeed。 |
| 编号 | GetNextWorldId 在 0～254 找空位，Grid.WorldIdx 的 255 表示无主。GetWorld 按 id 查找，StepTheSim 还按编号直接索引 WorldContainers。 |
| 空位 | BestFit.GetGridOffset 返回所需网格尺寸，偏移在 out 参数。模拟占用用待拆舱列表副本，额外计算编号与两格间距。Grid.GetFreeGridSpace 会改物理状态。 |
| 注册 | WorldContainer.OnPrefabInit 追加容器。AsteroidGridEntity.Init 后激活并显式 Spawn，再 SetDiscovered(false)。揭示至少一圈，新揭示格向外两圈窥视。WorldAdded 刷新世界列表。 |
| 分区 | 同步 ModifyCellWorldZone、worldZoneTypes 和 overworldCells 多边形。空位原为 Space，仅改元素会损失气液。ReplaceElement 传质量、温度，内部 ModifyCell 交换两者顺序。 |
| 模拟 | UnsafeSim200ms 会发零时长帧。NewGameFrame 的活动矩形决定覆盖范围。第 50 正步起采样，150 步后氧气 1.5000001 kg、水 500 kg、铜 299.6875 / 300.3125 K。 |
| 星图 | ClusterManager.m_numRings、ClusterGrid、ClusterFogOfWarManager 与 ClusterMapScreen 分别控制范围、格子、迷雾和显示。AxialI 顺序为 r、q，哈希只取异或，键保留两个有符号分量。 |
| 往返 | 开放星 (0,−2)，平台 (12,233) 和 (634,85)。CO₂ 发动机 100 kg，小舱 10 在 (668,0)。RequestCrewBoard、TriggerLaunch、控制站工作和过门均走原生路径。 |
| 到访 | [AsteroidVisit](../../src/Mods/endless-galaxy/AsteroidVisit.cs)按存活人员自身世界判定落地。停靠后出舱才触发一次 NewWorldVisited。返航保留访问时间。 |

## 保存与封存

| 用途 | 入口与实测边界 |
| --- | --- |
| 保存 | SaveScreen.DoSaveWhenSafe 等待 CanSave，GameClock.AddTime 每 600 秒跨日并按设置触发自动保存。SaveLoader.Save 先保存模拟和对象，再保存游戏数据。测试时约束活动路径。 |
| 识别 | SaveGame 挂目录。KPrefabID 持久标签识别模组星体。读取标记后重建访问组件。colonyGuid 可跨另存分支，分支数据随各自存档。 |
| 冻结 | 从发帧矩形中排除目标。保留根、星图和发现状态。读档待日照就绪后复核辐射。静态格子和时钟分别核验。 |
| 释放 | 贴底 64×128 世界的 SimDataFreeCells 涉及 8514 格，含外沿 322 格。回收还需处理托管固体、房间、日照、库存订阅、追踪器及设置。 |
| 重读 | 交换后容器可能按 0～8、10、9 注册。InitializeWorldGrid 之前剔除已释放根并校验连续编号次序，DefineWorldOffsets 的矩形也按此顺序排列。 |
| 追踪器 | 水生包安装后每星实测 890 → 966 个，即使旧档未启用。按同进程母星的类型、标签和工作组核对。 |
| 散料 | 关闭自动分号后按原持久编号注册并激活。Fallers 含静置物，Gravities 表示下落。Pickupable.OnSpawn 后恢复运动，另存拾取次数和原尺寸。 |
| 储存箱 | 容量条默认编号 0 且未登记，销毁前只处理该显示节点。Operational.OnNewDay 结算使用率，封存时退订。建造时刻为 float，4096～8192 秒间距为 1/2048 秒。 |
| 管网 | 暂停时也会 RebuildConnections，跨世界重建流表与句柄。按格、层和对象复核，沿用新温度句柄回填病菌分配值和小数。活动档按当前质量重分配并清零小数。 |
| 双星 | 两星共 22 段 9 组网络、4 箱 6 件 351 kg。第 6 → 7 周期 A 快照 320738 字节不变，B 两箱各结算一次。恢复管龄误差 ≤ 1/4096 秒，再封存无累积偏差。 |
| 植物与喷泉 | 米虱木占 2 格，按 AmountInstance.OnDelta 复算成长，150 物理步可有 149 次回调。热水喷泉占 8 格，本例预喷后 150 步发 1 条启用消息，19 次共 146.50145 kg。 |

## 测试断点

可复用的上游输入在 `%TEMP%/ovoni-endless-galaxy-<标识>/manual.sav`。脚本核验清单和指纹。失效时按[用例依赖](../../tests/EndlessGalaxy/README.md#用例与上游输入)重建。

| 上游 | 标识 |
| --- | --- |
| Retry | `d111a922-a6a3-43b8-90ca-7c805d1eb866` |
| Menu | `e5bb8765-0404-4d6d-8fed-33b276d78f69` |
| BinMove | `d50f1c21-8e72-456e-9397-a95ddebd1b68` |
| BinClock | `dc7a0e95-4487-452a-ab9d-ef448b725c83` |
| PipeMove | `667418ec-3dbb-45e0-8a61-53e1db8ab4b0` |
| PipeClock | `8be4b413-eb56-4c82-9d98-7c9a99268e7c` |
| Nature | `7dc44e3d-f6e0-4517-be23-b08bc82056a9` |

## 现场排查

- 看本批日志时间和首个差异。已见启动前 ActionToBinding 空引用、季节和布局警告、返航档管网端点 15402/1417、Klei 服务重试。母星暂停渲染时也可能产卵，用 FertilityMonitor.LayEgg 核对实例和时点。
- Steam 清单检查可能延迟超过两分钟。核对进程、AppID 457140、标记和最新 GameAction，避免重复启动。AppError_16 时查 Steam 的 gameprocess_log.txt。超时按[恢复步骤](../agents/game-testing.md#超时与恢复)处理。
