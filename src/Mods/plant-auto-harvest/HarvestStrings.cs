using static Ovoni.Common.OvoniLanguage;

namespace Ovoni.Mods.PlantAutoHarvest
{
    internal static class HarvestStrings
    {
        public static class UI
        {
            public static class OVONIPLANTAUTOHARVEST
            {
                public static LocString GENERAL = Current.Text("Auto harvest and drops", ("zh", "自动收获与掉落"));
                public static LocString ENABLED = Current.Text("Enable auto harvest", ("zh", "启用自动收获"));
                public static LocString GLOBAL_HINT = Current.Text(
                    "Uncheck to pause all auto harvesting, including individual overrides. Your choices are kept",
                    ("zh", "取消勾选可暂停全部自动收获, 包括单独启用的植物. 已有设置会保留"));
                public static LocString FRUIT = Current.Text("Multiply crop drops", ("zh", "调整作物掉落倍率"));
                public static LocString FRUIT_AMOUNT = Current.Text("Crop multiplier", ("zh", "作物倍率"));
                public static LocString FRUIT_HINT = Current.Text(
                    "Multiply stackable crops from automatic harvests only",
                    ("zh", "只增加自动收获的可堆叠作物数量"));
                public static LocString SEEDS = Current.Text("Multiply bonus seeds", ("zh", "调整额外种子掉落倍率"));
                public static LocString SEED_AMOUNT = Current.Text("Seed multiplier", ("zh", "种子倍率"));
                public static LocString SEED_HINT = Current.Text(
                    "Multiply bonus seeds when they drop. The chance stays the same",
                    ("zh", "自动收获时若掉落额外种子, 按倍率增加数量. 掉落概率不变"));
                public static LocString SPECIES = Current.Text("Defaults by plant", ("zh", "各类植物的默认设置"));
                public static LocString ALL = Current.Text("Select all", ("zh", "全选"));
                public static LocString ALL_HINT = Current.Text(
                    "Check to select all plants below, uncheck to clear them. Individual overrides are kept",
                    ("zh", "勾选可选中下方全部种类, 取消勾选可全部清空. 单株设置不变"));
                public static LocString FORAGE_HINT = Current.Text(
                    "One harvest consumes the entire plant. Off by default",
                    ("zh", "收获后整株消失, 默认不勾选"));
                public static LocString DEFAULT_HINT = Current.Text(
                    "Applies to wild and cultivated plants that follow the default",
                    ("zh", "适用于跟随默认设置的野生和种植植物"));
                public static LocString ENABLE = Current.Text("Enable Auto Drop", ("zh", "启用自动收获 (免人工)"));
                public static LocString DISABLE = Current.Text("Disable Auto Drop", ("zh", "禁用自动收获 (免人工)"));
                public static LocString INHERIT = Current.Text("Use Harvest Default", ("zh", "恢复默认收获设置"));
                public static LocString INHERIT_HINT = Current.Text("Follow the species setting again",
                    ("zh", "清除单株设置, 重新跟随该类植物的默认设置"));
                public static LocString PAUSED = Current.Text("Auto harvest is paused globally. This choice is saved for later",
                    ("zh", "全局自动收获已暂停, 此选择将在重新开启后生效"));
                public static LocString ON_HINT = Current.Text("Harvest this plant as soon as it is ripe",
                    ("zh", "这株植物成熟后自动收获, 无需复制人"));
                public static LocString OFF_HINT = Current.Text("Leave harvesting to the game's normal rules",
                    ("zh", "这株植物按游戏原有规则收获"));
            }
        }
    }
}
