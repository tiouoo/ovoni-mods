using System;
using KMod;
using Ovoni.Options;
using static Ovoni.Common.OvoniLanguage;

namespace Ovoni.Mods.PiTweak
{
    internal static partial class PiStrings
    {
        public static class UI
        {
            public static class TOOLS
            {
                public static class FILTERLAYERS
                {
                    public static class OVONINEUTRONIUM
                    {
                        public static LocString NAME = L("Neutronium", "中子质");
                        public static LocString TOOLTIP = L(
                            "Enable Allow digging neutronium in Ovoni Options. Digging neutronium yields no resources",
                            "需在 Ovoni 选项中开启「允许挖掘中子质」, 挖掘中子质不掉落任何物品");
                    }
                }
            }

            public static class OVONIPITWEAK
            {
                public static LocString ROLL = L("Reroll", "重抽");
                public static LocString PICK = L("Choose package", "挑选补给");
                public static LocString FIND = L("Search", "搜索");
                public static LocString AGAIN = L("Reroll all", "全部重抽");
                public static LocString PREVIOUS = L("Previous", "上一页");
                public static LocString NEXT = L("Next", "下一页");
                public static LocString EMPTY = L("No matching packages", "没有匹配的补给包");
                public static LocString ENABLED = L("{0} enabled", "{0} 功能已开启");
                public static LocString DISABLED = L("{0} disabled", "{0} 功能已关闭");
                public static LocString RESTART = L(" (restart required)", " (重启后生效)");
                public static LocString SAVE_FAILED = L("Could not save {0}", "无法保存 {0}");
                public static LocString BONUS = L("PiTweak bonus", "殖民地调校台加成");
                public static LocString PAUSE_ERUPTION = L("Pause Eruptions", "暂停喷发");
                public static LocString RESUME_ERUPTION = L("Resume Eruptions", "恢复喷发");
                public static LocString PAUSE_TIP = L("Stop this geyser and pause its cycle", "立即停止此处喷发, 暂停计时");
                public static LocString RESUME_TIP = L("Continue from the paused point in the cycle", "从暂停时的喷发或休眠进度继续");
            }
        }

        private static string L(string en, string zh) => Current.Text(en, ("zh", zh));

        internal static string LargePipeName(string original) => original switch
        {
            LiquidConduitConfig.ID => L("High-Capacity Liquid Pipe", "大容量液管"),
            InsulatedLiquidConduitConfig.ID => L("High-Capacity Insulated Liquid Pipe", "大容量隔热液管"),
            LiquidConduitRadiantConfig.ID => L("High-Capacity Radiant Liquid Pipe", "大容量导热液管"),
            GasConduitConfig.ID => L("High-Capacity Gas Pipe", "大容量气管"),
            InsulatedGasConduitConfig.ID => L("High-Capacity Insulated Gas Pipe", "大容量隔热气管"),
            GasConduitRadiantConfig.ID => L("High-Capacity Radiant Gas Pipe", "大容量导热气管"),
            _ => throw new ArgumentOutOfRangeException(nameof(original))
        };

        internal static string LargePipeTip(int kg) => string.Format(
            L("Carries up to {0} kg per cell. Standard pipes keep their own limits",
                "每格最多输送 {0} kg, 混接时普通管段仍按原容量输送"), kg);
        internal static string FuelPort => L("Fuel Rocket Port Loader", "火箭端口燃料装载器");
        internal static string FuelPortTip => L(
            "Spaced Out! Connect to a Rocket Platform, power and liquid fuel. Fills engine and external fuel tanks to their targets. Other liquids stay in the pipe",
            "需「眼冒金星!」. 连接火箭平台, 接入电力和液体燃料. 按引擎所需燃料补给内置油箱和大型液缸燃料舱, 达到设定值后停止. 不匹配的液体留在管内");

        internal static string Miserable => L("Miserable critters have reduced metabolism and will not lay eggs",
            "这只小动物的需求得不到满足, 新陈代谢降低且不会产蛋");

        internal static string BridgeName(string id, int span)
        {
            string type = id == LiquidConduitBridgeConfig.ID ? L("Liquid", "液管") :
                id == GasConduitBridgeConfig.ID ? L("Gas", "气管") :
                id == WireBridgeConfig.ID ? L("Wire", "电线") : L("Conductive wire", "导线");
            return string.Format(L("{0} bridge ({1}-cell span)", "{0}跨越架 (跨 {1} 格)"), type, span);
        }

        internal static string BridgeTip(int span) => string.Format(
            L("Connects two endpoints across {0} intervening cells", "连接两端, 跨过中间 {0} 格"), span);

        internal static void Register(UserMod2 mod)
        {
            var builder = new OvoniOptionsBuilder<PiOptions>();
            string flow = L("Removes idle intervals during active seasons. Pressure limits still apply",
                "只取消活跃期内的喷发间隔, 仍受超压限制");
            string phase = L("Global change. Check cooling loops and phase-based builds first",
                "全局生效, 请先检查依赖相变的冷却和生产设施");
            string external = L("Managed by the enabled Workshop printing mod", "已交给当前启用的工坊打印舱模组");
            string wire = L("Mixed circuits use the lowest rating",
                "混接时按最低额定功率计算");

            void Add(string name, string en, string zh, string tip = null, Func<PiOptions, bool> enabled = null)
            {
                string title = L(en, zh);
                builder.Add(name, title, tip ?? title, enabledWhen: enabled);
            }

            void Wire(string name, string en, string zh) =>
                Add(name, en, zh, wire);

            RegisterExtras(builder);
            builder.Section(L("Solar panels", "太阳能板"));
            Add(nameof(PiOptions.SolarSafe), "Protect solar panels from all HP damage", "太阳能板免除所有耐久损伤");
            Add(nameof(PiOptions.SolarHeat), "Solar panels resist overheating", "太阳能板免过热损伤");
            Add(nameof(PiOptions.SolarImpact), "Solar panels resist meteors", "太阳能板免陨石损伤");
            Add(nameof(PiOptions.SolarClear), "Transparent solar panel floors", "太阳能板底座透光");

            builder.Section(L("Buildings", "建筑"));
            Add(nameof(PiOptions.NoHeat), "Prevent overheating damage", "建筑免过热损伤");
            Add(nameof(PiOptions.NoCold), "Prevent freezing damage", "建筑免低温损伤",
                L("Includes frozen pipe contents, without preventing phase changes", "含管道内容物冻结, 不阻止相变"));
            Add(nameof(PiOptions.NoCorrosion), "Prevent corrosive damage", "建筑免腐蚀");
            Add(nameof(PiOptions.NoImpact), "Protect buildings from meteors", "建筑免陨石撞击损伤");
            Add(nameof(PiOptions.NoEnvironment), "Prevent other environmental damage", "建筑免其他环境损伤",
                L("Includes pressure and rockets, retains overload, bad inputs and vandalism", "包括液压和火箭, 保留过载、错误输入和复制人破坏"));
            Add(nameof(PiOptions.DryBuildings), "Prevent flooding", "建筑永不淹没",
                L("Excludes underwater critter condos", "水下小动物公寓除外"));

            builder.Section(L("Construction and deconstruction", "建造与拆除"));
            Add(nameof(PiOptions.FastBuild), "Build instantly", "放置时瞬间建造",
                L("Uses instant placement without consuming materials", "使用游戏即时建造路径, 不消耗建材"));
            Add(nameof(PiOptions.FastRemove), "Deconstruct instantly", "瞬间拆除");

            builder.Section(L("Liquid and gas pipes", "液管与气管"));
            string pipeDamage = L("Protects pipe HP only. Contents can still change phase and spill",
                "只保护管道耐久, 内容物仍可能相变并泄漏");
            string pipePhase = L("Contents exchange heat but keep their phase at any temperature. Global rules apply after exit",
                "管内正常换热, 任何温度下都保持原物态. 离开管道后按全局规则处理");
            Add(nameof(PiOptions.LiquidPipe), "Prevent phase change damage to liquid pipes", "液管免相变损伤", pipeDamage);
            Add(nameof(PiOptions.GasPipe), "Prevent phase change damage to gas pipes", "气管免相变损伤", pipeDamage);
            Add(nameof(PiOptions.PreventLiquidPipePhaseChange), "Prevent phase changes in liquid pipes", "液管内液体不相变", pipePhase);
            Add(nameof(PiOptions.PreventGasPipePhaseChange), "Prevent phase changes in gas pipes", "气管内气体不相变", pipePhase);
            Add(nameof(PiOptions.BigPipes), "Build high-capacity pipes", "可建造大容量液管和气管",
                L("Adds standard, insulated and radiant high-capacity pipes in Plumbing and Ventilation. Turning this off only hides their build buttons",
                    "在「水管」和「通风」中新增普通、隔热和导热三种大容量管道. 关闭只隐藏建造入口"));
            string packetTip = L("Applies to all three high-capacity variants, including existing pipes, after restarting. Pumps keep their flow rates",
                "重启后对新建和已建的三种大容量管道生效, 不改变泵的流量");
            Add(nameof(PiOptions.LiquidPacket), "High-capacity liquid pipe (kg/cell)", "大容量液管 (kg/格)",
                packetTip, o => o.BigPipes);
            Add(nameof(PiOptions.GasPacket), "High-capacity gas pipe (kg/cell)", "大容量气管 (kg/格)",
                packetTip, o => o.BigPipes);
            builder.Add(nameof(PiOptions.RocketFuelPort), FuelPort, FuelPortTip, enabledWhen: _ => DlcManager.IsExpansion1Active());

            builder.Section(L("Conveyor rails", "运输轨道"));
            Add(nameof(PiOptions.RailSafe), "Protect rails from temperature damage", "运输轨道免温度损伤",
                L("Protects HP, not melting", "保护耐久, 不阻止轨道材料熔化"));
            Add(nameof(PiOptions.BigRails), "Large conveyor packets", "运输轨道大容量",
                L("Up to 10000 kg per packet. Oversized packets may block receivers", "装载器每包最多 10000 kg, 过大包裹可能堵塞"));

            builder.Section(L("Food and storage", "食物与储存"));
            Add(nameof(PiOptions.Fresh), "Stop food spoilage", "食物保持新鲜");
            Add(nameof(PiOptions.BigStorage), "Large storage bins", "储物箱大容量",
                L("1000000 kg. Large inventories may slow the game. Keeps user limits", "1000000 kg, 大量物品可能影响性能, 保留手设上限"));
            Add(nameof(PiOptions.BigLiquids), "Large liquid reservoirs", "储液库大容量",
                L("1000000 kg. Drain before disabling", "1000000 kg, 停用前排空"));
            Add(nameof(PiOptions.BigGases), "Large gas reservoirs", "储气库大容量",
                L("1000000 kg. Drain before disabling", "1000000 kg, 停用前排空"));

            builder.Section(L("Wire limits", "线路负载"));
            Add(nameof(PiOptions.Unlimited), "Unlimited wire load", "线路不限功率",
                L("Overrides all wire, bridge and plate ratings without erasing them", "覆盖导线、线桥和接合板设置, 保留输入值"));
            Add(nameof(PiOptions.Custom), "Custom wire and bridge ratings", "自定义导线和线桥功率",
                L("Show wire ratings below. Turn off to use game ratings", "开启后在下方展开「线路功率」, 关闭时使用游戏原值"), o => !o.Unlimited);

            builder.Section(L("Wire and bridge ratings", "线路功率"), o => o.Custom && !o.Unlimited);
            Wire(nameof(PiOptions.WireWatts), "Wire (W)", "电线 (W)");
            Wire(nameof(PiOptions.ConductiveWatts), "Conductive wire (W)", "导线 (W)");
            Wire(nameof(PiOptions.InsulatedWatts), "Insulated wire (W)", "绝缘导线 (W)");
            Wire(nameof(PiOptions.HeavyWatts), "Heavi-Watt wire (W)", "高负荷电线 (W)");
            Wire(nameof(PiOptions.HeavyConductiveWatts), "Heavi-Watt conductive (W)", "高负荷导线 (W)");
            Wire(nameof(PiOptions.WireBridgeWatts), "Wire bridge (W)", "电线桥 (W)");
            Wire(nameof(PiOptions.ConductiveBridgeWatts), "Conductive bridge (W)", "导线桥 (W)");
            Wire(nameof(PiOptions.InsulatedBridgeWatts), "Insulated bridge (W)", "绝缘导线桥 (W)");
            Wire(nameof(PiOptions.HeavyPlateWatts), "Heavi-Watt plate (W)", "高负荷电线接合板 (W)");
            Wire(nameof(PiOptions.HeavyConductivePlateWatts), "Conductive plate (W)", "高负荷导线接合板 (W)");

            builder.Section(L("Batteries", "电池"));
            Add(nameof(PiOptions.BigBattery), "Large batteries", "电池大容量",
                L("100 MJ per battery. Check automation thresholds. Excludes transformers", "每块电池 100 MJ, 不含变压器, 注意自动化阈值"));
            Add(nameof(PiOptions.NoLeak), "Stop battery runoff", "电池无自然损耗");

            builder.Section(L("Power generation and consumption", "发电与用电"));
            Add(nameof(PiOptions.FreePower), "Zero building power draw", "用电建筑耗电为零",
                L("Still requires a powered circuit", "仍需连接可供电的线路"));
            Add(nameof(PiOptions.LullabyPowerSaving), "Incubator standby during lullabies", "摇篮曲生效时孵化器零耗电、零产热",
                L("While the egg is lullabied, its incubator draws 0 W and produces no heat. It resumes normal operation when the effect expires, even while waiting for a rancher",
                    "蛋有摇篮曲效果时, 孵化器待机, 停止耗电和产热. 效果消失即恢复正常运行, 无需等待复制人到场"));
            Add(nameof(PiOptions.FreeGenerator), "Fuel-free generators", "发电机免燃料与原料",
                L("Standard fuel generators only. Steam and sunlight are still required", "适用于常规燃料发电机, 不替代蒸汽、阳光等条件"));

            builder.Section(L("Steam vents", "蒸汽间歇泉"));
            Add(nameof(PiOptions.SteamAwake), "No steam vent dormancy", "蒸汽间歇泉不休眠");
            Add(nameof(PiOptions.SteamFlow), "Continuous steam vents", "蒸汽间歇泉持续喷发",
                flow);

            builder.Section(L("Liquid geysers", "液体喷泉"));
            Add(nameof(PiOptions.SpringAwake), "No liquid geyser dormancy", "液体喷泉不休眠");
            Add(nameof(PiOptions.SpringFlow), "Continuous liquid geysers", "液体喷泉持续喷发",
                flow);

            builder.Section(L("Other gas vents", "其他气泉"));
            Add(nameof(PiOptions.VentAwake), "Disable dormancy for other gas vents", "其他气泉不休眠");
            Add(nameof(PiOptions.VentFlow), "Continuous eruptions for other gas vents", "其他气泉持续喷发",
                flow);

            builder.Section(L("Volcanoes", "火山"));
            Add(nameof(PiOptions.VolcanoAwake), "No volcano dormancy", "火山不休眠");
            Add(nameof(PiOptions.VolcanoFlow), "Continuous volcanoes", "火山持续喷发",
                flow);

            builder.Section(L("Duplicant needs", "复制人需求"));
            Add(nameof(PiOptions.Fed), "No hunger", "无饥饿需求");
            Add(nameof(PiOptions.Air), "No oxygen use", "不消耗氧气",
                L("Stops gas use and exhalation. Enable suffocation protection separately", "停止吸氧和呼气, 缺氧环境另开防窒息"));
            Add(nameof(PiOptions.Charged), "No bionic battery drain", "仿生复制人无需充电",
                L("Bionic Duplicants from the Bionic Booster Pack", "仿生增幅包的仿生复制人"));
            Add(nameof(PiOptions.Rested), "No sleep requirement", "无需睡眠");
            Add(nameof(PiOptions.Calm), "No stress gain", "不积累压力");

            builder.Section(L("Duplicant health", "复制人健康"));
            Add(nameof(PiOptions.Healthy), "Prevent infections", "免感染");
            Add(nameof(PiOptions.Breath), "Prevent suffocation", "不会窒息");
            Add(nameof(PiOptions.HeatSafe), "Prevent scalding", "免烫伤");
            Add(nameof(PiOptions.ColdSafe), "Prevent cold injury", "免冻伤");
            Add(nameof(PiOptions.HarmSafe), "Prevent other environmental injury", "免其他环境伤害",
                L("Protects Duplicant HP. Temperature damage has separate controls", "保护复制人的生命值, 温度伤害另设"));

            builder.Section(L("Duplicant abilities", "复制人能力"));
            Add(nameof(PiOptions.Stats), "Attribute level bonus (%)", "可训练属性提升 (%)",
                L("100% doubles current trainable attribute levels", "按当前可训练属性等级加成, 100% 时翻倍"));
            Add(nameof(PiOptions.Work), "Work bonus (%)", "工作效率提升 (%)",
                L("100% doubles work efficiency", "100% 时工作效率翻倍, 不影响移动速度"));
            Add(nameof(PiOptions.Move), "Movement bonus (%)", "移动速度提升 (%)",
                L("100% doubles travel speed", "100% 时移动速度翻倍"));
            Add(nameof(PiOptions.Skills), "Unlimited skill points", "技能点不限");

            builder.Section(L("Recipe ingredients and fuel", "配方原料与燃料"));
            Add(nameof(PiOptions.Materials), "Preserve recipe ingredients", "配方生产免原料消耗",
                L("Supply the first batch. Items returned by the recipe are not duplicated", "首批原料仍需送达, 不复制需返还的物品"));
            Add(nameof(PiOptions.Fuel), "Fuel-free fabrication", "配方生产免燃料",
                L("Gas range and recipe coal, lumber, natural gas or petroleum", "适用于燃气灶和配方中的煤炭、木材、天然气及石油"));

            builder.Section(L("Industrial Revolution automation", "工业革命自动工作"));
            void Machine(string name, string en, string zh) => Add(name, en, zh,
                IndustrialAutomation.Available
                    ? L("Runs queued recipes without an operator. Requires normal supplies and operating conditions",
                        "按配方队列自动工作, 无需复制人操作. 仍需备料并满足设备运行条件")
                    : L("Requires Ronivan's Legacy - Industrial Revolution", "需启用 Ronivan's Legacy 工业革命"),
                _ => IndustrialAutomation.Available);
            Machine(nameof(PiOptions.AutoAdvancedRefinery), "Advanced Metal Refinery", "先进金属精炼器");
            Machine(nameof(PiOptions.AutoArcFurnace), "Selective Arc Furnace", "选择性电弧炉");
            Machine(nameof(PiOptions.AutoPlasmaFurnace), "Plasma Furnace", "等离子熔炉");
            Machine(nameof(PiOptions.AutoMixingUnit), "Chemical Mixing Unit", "化学混合装置");
            Machine(nameof(PiOptions.AutoAdvancedKiln), "Advanced Kiln", "先进窑炉");
            Machine(nameof(PiOptions.AutoCementMixer), "Cement Mixer", "水泥搅拌机");

            builder.Section(L("Production speed and yield", "生产速度与产量"));
            Add(nameof(PiOptions.Shorter), "Production time cut (%)", "生产时间缩短 (%)",
                L("50% halves the time spent working on each recipe", "50% 时每份配方的工作时间减半"), o => !o.Instant);
            Add(nameof(PiOptions.Instant), "Instant fabrication", "配方瞬间完成",
                L("Completes on first work tick. Operator and recipe conditions still apply", "生产开始后立即完成, 保留工人和配方条件"));
            Add(nameof(PiOptions.Output), "Recipe yield bonus (%)", "配方产出提升 (%)",
                L("100% doubles normal recipe products", "100% 时普通配方成品翻倍, 不增加返还物"));

            builder.Section(L("Liquid phase changes", "液体相变"));
            Add(nameof(PiOptions.Freeze), "Prevent liquid freezing", "液体不冻结",
                phase);
            Add(nameof(PiOptions.Evaporate), "Prevent liquid off-gassing", "液体不自然挥发",
                L("Stops emissions such as polluted oxygen from polluted water", "阻止如污染水释放污染氧, 沸腾另设"));
            Add(nameof(PiOptions.Boil), "Prevent boiling", "液体不沸腾",
                phase);

            builder.Section(L("Gas phase changes", "气体相变"));
            Add(nameof(PiOptions.Condense), "Prevent gas deposition", "阻止气体直接凝华",
                L("Blocks direct gas to solid transitions", "只阻止气体直接变为固体"));
            Add(nameof(PiOptions.Liquefy), "Prevent gas liquefaction", "气体不液化",
                L("Includes steam condensing into water", "包括蒸汽凝结成水"));

            builder.Section(L("Meteors", "陨石"));
            Add(nameof(PiOptions.Terrain), "Protect terrain from meteors", "陨石不破坏地形");
            Add(nameof(PiOptions.Storm), "Stop meteor shower bombardment", "关闭流星雨轰炸");

            builder.Section(L("Sunlight", "日光"));
            Add(nameof(PiOptions.NoEclipse), "Ignore scripted eclipses", "忽略脚本触发的日食遮光",
                L("Only affects EclipseEvent. No regular eclipse season is configured",
                    "仅作用于游戏内置的日食事件, 常规地图未配置日食季节, 不影响正常昼夜"));
            Add(nameof(PiOptions.FixedSun), "Constant sunlight", "固定日光");
            Add(nameof(PiOptions.Sun), "Daylight (%)", "日光强度 (%)",
                L("100% is local noon. Also applies at night", "100% 为当地正午的日光强度, 夜间也生效"), o => o.FixedSun);

            builder.Section(L("Research", "科研"));
            Add(nameof(PiOptions.ResearchNow), "Complete selected research instantly", "立即完成选定研究");
            Add(nameof(PiOptions.ResearchFree), "Material-free research stations", "研究站免耗材");
            Add(nameof(PiOptions.ResearchAuto), "Automate research stations", "研究站自动工作");

            builder.Section(L("Printing pod", "打印舱"));
            Add(nameof(PiOptions.KeepPackage), "Offer the last printed package", "打印舱保留上次补给包",
                Pod.External ? external : null, _ => !Pod.External);
            Add(nameof(PiOptions.PickPackage), "Choose care packages manually", "手动挑选补给包",
                Pod.External ? external : L("Includes packages whose unlock requirements have not been met", "允许选择完整列表, 包括未达解锁条件的补给"), _ => !Pod.External);
            Add(nameof(PiOptions.Reroll), "Reroll all offers", "打印舱全部重抽",
                Pod.External || Pod.ExternalRefresh ? external : null, _ => !Pod.External && !Pod.ExternalRefresh);
            Add(nameof(PiOptions.Shuffle), "Reroll individual offers", "单独重抽候选复制人和补给包",
                Pod.External || Pod.ExternalRefresh ? external : null, _ => !Pod.External && !Pod.ExternalRefresh);

            PiShortcuts.Register(builder.Entries);
            builder.Register(mod, requiresRestart: true, live: PiOptions.IsLive);
        }
    }
}
