using System;
using Ovoni.Options;

namespace Ovoni.Mods.PiTweak
{
    internal static partial class PiStrings
    {
        internal static string BackgroundLadder => L("Background Ladder", "背景梯子");
        internal static string BackgroundLadderTip => L(
            "Duplicants can climb behind buildings and in front of background panels. Cannot share a cell with a tile, door or another ladder.",
            "复制人可以在建筑后方攀爬。可与背景板共用一格，不能与地砖、门或其他梯子重叠。");

        internal static string SiteName(string id) => id == NaturalSite.Tile ? L("Natural Tile", "自然砖") :
            id == NaturalSite.Wall ? L("Natural Back Wall", "自然背景墙") : L("Wild Plant", "野生播种");

        internal static string SiteEffect(string id) => id == NaturalSite.Plant ?
            L("Plant one seed on natural terrain. Unsuitable sites return the seed",
                "在自然地形上种下一粒种子, 地点不合适时退回种子") :
            L("Becomes natural terrain when built. Use the dig tool to remove it",
                "建成后成为自然地形, 可用挖掘工具移除");

        internal static string InvalidSoil => L("Check terrain, hardness and space. Seed returned",
            "请检查地形、硬度和生长空间, 已退回种子");
        internal static string SeedFilter => L("Seed · ", "种子 · ");
        internal static string AnySeed => L("Any", "任意品种");
        internal static string OriginalSeed => L("Original", "原始品种");
        internal static string SeedTip => L("Cycle through any, original and identified variants",
            "点击切换任意、原始及已鉴定的变异品种");

        private static void RegisterExtras(OvoniOptionsBuilder<PiOptions> builder)
        {
            void Add(string name, string en, string zh, string tip = null, Func<PiOptions, bool> enabled = null)
            {
                bool external = PiOptions.Managed(name);
                string title = L(en, zh);
                builder.Add(name, title, external
                    ? L("Disable the corresponding Workshop mod and restart to use this option",
                        "对应工坊模组已启用, 停用它并重启后可使用本项") : tip ?? title,
                    enabledWhen: external ? _ => false : enabled);
            }

            builder.Section(L("Screen edges", "屏幕边缘"));
            Add(nameof(PiOptions.NoVignette), "Remove dark vignette", "去除屏幕四周的黑色暗角",
                L("Preserves alert colors", "仍然显示红色和黄色警报"));

            builder.Section(L("Colony facilities", "殖民地设施"));
            Add(nameof(PiOptions.AutoGene), "Automatically finish neural vacillation", "神经振荡器完成后自动放人");
            Add(nameof(PiOptions.AutoWarp), "Start occupied teleporters automatically (Spaced Out!)", "传送器就绪后自动传送 (眼冒金星)");
            Add(nameof(PiOptions.MiniPod), "Allow deconstructing mini-pods", "允许拆除迷你打印舱",
                L("Spaced Out! Reactivate after moving", "眼冒金星中重建后需重新激活"));
            Add(nameof(PiOptions.LargeDrainer), "Bottle drainer capacity 1600 kg", "液桶抽出器容量提升至 1600 kg");
            Add(nameof(PiOptions.DreckoScales), "Miserable Dreckos grow scales", "痛苦的壁虎仍能生长鳞片",
                L("Keeps metabolism and fertility penalties", "不改变代谢和繁殖惩罚"));
            builder.Section(L("Sandbox", "沙盒模式"));
            Add(nameof(PiOptions.SandboxToggle), "Allow turning off sandbox in game options", "允许在游戏选项中关闭沙盒模式");
            Add(nameof(PiOptions.CleanSave), "Clear sandbox and debug flags when saving", "存档时清除沙盒和调试标记",
                L("Also affects autosaves. Reload to take effect. Does not grant achievements", "也影响自动存档, 重新读档生效, 不直接授予成就"));

            builder.Section(L("Automation sensors", "自动化传感器"));
            Add(nameof(PiOptions.WideSensors), "Raise numeric sensor limits", "传感器数值输入上限提高至 999999",
                L("Preserves the original slider ranges. Temperature limits stay unchanged", "保留原滑块范围, 不修改温度传感器"));
            Add(nameof(PiOptions.LongTimers), "Timer sensor up to 100 cycles", "计时传感器最长 100 周期");
            Add(nameof(PiOptions.MoreCritters), "Increase critter and fish limits", "提高小动物和鱼类放置上限");
            builder.Section(L("Conveyor loaders", "运输装载器"));
            Add(nameof(PiOptions.LoaderGate), "Stop loading on red", "红信号停止接收物品");
            Add(nameof(PiOptions.LoaderFlush), "Drain existing contents on red", "红信号继续送出库存",
                L("Requires power and an unblocked rail", "仍需供电和畅通的轨道"));

            builder.Section(L("Excavation", "挖掘"));
            Add(nameof(PiOptions.DigWalls), "Dig natural back walls through solids", "隔砖挖掘自然背景墙",
                L("Select natural back walls in the dig tool", "使用挖掘工具的自然背景墙筛选, 前景保留"));
            Add(nameof(PiOptions.DigNeutronium), "Allow digging neutronium", "允许挖掘中子质",
                L("Select Neutronium in the dig tool. No drops. Can breach world boundaries, back up first",
                    "还需在挖掘工具中勾选「中子质」, 挖掘无掉落. 可能破坏世界边界, 请先备份"));
            Add(nameof(PiOptions.DigFallen), "Mark fallen sand and snow for digging", "自动标记挖掘落地的沙子和雪",
                L("Applies to newly fallen material in explored cells", "仅标记已探索区域内新落下的沙子和雪"));

            builder.Section(L("Natural terrain", "自然地形"));
            bool Terrain(PiOptions o) => !PiOptions.Managed(nameof(PiOptions.NaturalTile)) && (o.NaturalTile || o.NaturalWall);
            Add(nameof(PiOptions.NaturalTile), "Build natural tiles", "可建造自然砖");
            Add(nameof(PiOptions.NaturalWall), "Build natural back walls (Aquatic)", "可建造自然背景墙 (水世界扩展包)",
                enabled: _ => DlcManager.IsContentSubscribed("DLC5_ID"));
            Add(nameof(PiOptions.NaturalMass), "Material per cell (kg)", "每格材料用量 (千克)",
                L("Applies to natural tiles and walls", "自然砖和自然背景墙共用此用量"), Terrain);
            Add(nameof(PiOptions.NaturalTime), "Terrain build time (s)", "每格地形建造时间 (秒)",
                L("Before construction speed bonuses", "不计建造速度加成的基础时间"), Terrain);
            Add(nameof(PiOptions.DoubleMass), "Double finished terrain mass", "完工后地形质量翻倍",
                L("Digging returns the full cost. Melting returns twice that amount", "挖掘可返还全部用料, 熔化可得到双倍质量"), Terrain);
            builder.Section(L("Wild planting", "野生种植"));
            bool Plant(PiOptions o) => o.WildPlant && !PiOptions.Managed(nameof(PiOptions.WildPlant));
            Add(nameof(PiOptions.WildPlant), "Plant seeds on natural terrain", "在自然地形上播种");
            Add(nameof(PiOptions.PlantTime), "Planting time (s)", "播种时间 (秒)",
                L("Work per seed before speed bonuses", "每粒种子需要的基础工作时间"), Plant);
            Add(nameof(PiOptions.Hardness), "Maximum ground hardness", "可播种地形的最大硬度",
                L("149 follows Pip rules. 255 removes the limit", "149 沿用树鼠的硬度限制, 255 不限硬度"), Plant);

            builder.Section(L("Building placement", "建筑占地与放置"));
            Add(nameof(PiOptions.BackgroundLadder), "Build Background Ladders", "可建造背景梯子",
                L("Adds a ladder next to the standard Ladder in Base. It can share space with buildings.",
                    "在「基地」的普通梯子旁新增「背景梯子」，可与建筑重叠，适合火箭舱内使用。"));
            Add(nameof(PiOptions.SmallJuicer), "Juicer footprint 3 × 3", "榨汁机占地改为 3 × 3");
            Add(nameof(PiOptions.TubeLayers), "Allow transit tubes inside tiles and over drywall", "运输管可穿砖并与背景墙重叠");
            Add(nameof(PiOptions.TubeEntranceOverlap), "Allow Transit Tube Access to overlap background panels", "运载管道入口可与背景板重叠",
                L("Shares space with buildings but still needs a floor", "可与建筑共用空间, 仍需地面支撑"));
            Add(nameof(PiOptions.TubeTurns), "Allow tight transit tube turns and adjacent crossings", "允许运输管急弯与紧邻桥接");
            Add(nameof(PiOptions.MouldingOverlap), "Allow crown and corner mouldings over background panels", "天花板饰件和边角饰件可与背景板重叠",
                L("Counts as room decor and still needs a ceiling or corner", "仍计入房间的装饰建筑，需安装在天花板或墙角"));
            builder.Section(L("Screen layers", "显示层级"));
            Add(nameof(PiOptions.DrywallCover), "Drywall covers utilities", "干板遮挡管线与轨道");
            Add(nameof(PiOptions.PlateCover), "Tempshift plates cover utilities", "变温板遮挡管线与轨道");

            builder.Section(L("Long bridges", "跨越架"));
            Add(nameof(PiOptions.LiquidFrames), "Liquid bridges over 2 or 3 cells", "液管跨越架 (跨 2 格或 3 格)");
            Add(nameof(PiOptions.GasFrames), "Gas bridges over 2 or 3 cells", "气管跨越架 (跨 2 格或 3 格)");
            Add(nameof(PiOptions.WireFrames), "Wire bridges over 2 or 3 cells", "电线跨越架 (跨 2 格或 3 格)");
            Add(nameof(PiOptions.RefinedFrames), "Conductive bridges over 2 or 3 cells", "导线跨越架 (跨 2 格或 3 格)");

            builder.Section(L("Floor trim", "地砖装饰"));
            Add(nameof(PiOptions.CleanFloor), "Hide middle floor trim", "隐藏地板中间的装饰");
            Add(nameof(PiOptions.NoInner), "Hide inside corners", "隐藏内角装饰");
            Add(nameof(PiOptions.NoOuter), "Hide outside corners", "隐藏外角装饰");
            Add(nameof(PiOptions.SortTrim), "Draw inside corners below floor trim", "内角装饰显示在顶部装饰下方");

            builder.Section(L("Construction menu", "建造菜单"));
            Add(nameof(PiOptions.AlignBuildCategories), "Keep build category buttons aligned", "保持建造分类按钮对齐",
                L("Stops buttons from bouncing when buildings become available. Keeps sounds and research badges",
                    "有新建筑可建造时, 分类按钮保持原位, 保留提示音和研究标记"));
            Add(nameof(PiOptions.BuildColumns), "Building grid columns", "建造菜单列数",
                L("Fill each row before growing upward. Scroll only when the grid reaches its height limit. Limited by screen width",
                    "网格先横向排满, 再向上增加行数, 超出高度上限才滚动. 列数受屏幕宽度限制"));
            Add(nameof(PiOptions.TallMenu), "Show more building rows", "增加建造菜单行数");
            Add(nameof(PiOptions.BuildRows), "Maximum rows", "建造菜单最大行数",
                L("Limited by screen height. Subcategory mode uses twice as many rows", "受屏幕高度限制, 子分类布局的行数为此值的两倍"),
                o => o.TallMenu && !PiOptions.Managed(nameof(PiOptions.TallMenu)));
            Add(nameof(PiOptions.SplitPanel), "Split overflowing building details into two columns", "建筑详情超出屏幕时分成两栏");
            builder.Section(L("Duplicant screens", "复制人面板"));
            Add(nameof(PiOptions.TallVitals), "Expand vitals", "扩大生命体征面板");
            Add(nameof(PiOptions.TallFood), "Expand consumables", "扩大消耗品面板");
            Add(nameof(PiOptions.TallSchedule), "Expand schedules", "扩大日程面板");
            Add(nameof(PiOptions.TallJobs), "Expand priorities", "扩大优先级面板");
            Add(nameof(PiOptions.TableHeight), "Panel height (%)", "面板高度 (%)",
                L("Percentage of available screen height", "占可用屏幕高度的百分比, 重新打开面板生效"),
                o => !PiOptions.Managed(nameof(PiOptions.TallJobs)) && (o.TallJobs || o.TallFood || o.TallSchedule || o.TallVitals));

            builder.Section(L("Game speed", "游戏速度"));
            Add(nameof(PiOptions.CustomSpeed), "Customize the three speeds", "自定义三档游戏速度",
                L("Very high speeds may disrupt simulation", "过高的速度可能导致模拟异常, 建议不超过 15 倍"));
            bool Speed(PiOptions o) => o.CustomSpeed && !PiOptions.Managed(nameof(PiOptions.CustomSpeed));
            Add(nameof(PiOptions.Speed1), "Slow speed (×)", "第一档倍速", enabled: Speed);
            Add(nameof(PiOptions.Speed2), "Medium speed (×)", "第二档倍速", enabled: Speed);
            Add(nameof(PiOptions.Speed3), "Fast speed (×)", "第三档倍速", enabled: Speed);
        }
    }
}
