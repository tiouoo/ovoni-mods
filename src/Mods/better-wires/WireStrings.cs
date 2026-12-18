using static Ovoni.Common.OvoniLanguage;
using static Ovoni.Mods.BetterWires.WireOptions;

namespace Ovoni.Mods.BetterWires
{
    internal static class WireStrings
    {
        public static class UI
        {
            public static class OVONIBETTERWIRES
            {
                public static LocString LIMIT = Current.Text("Wire capacity (W)", ("zh", "电线额定功率 (W)"));
                public static LocString LIMIT_TOOLTIP = Current.Text(
                    $"All wires and bridges share this limit\nDefault {DefaultWatts} W, range {MinWatts} to {MaxAllowedWatts} W\nRestart the game after saving",
                    ("zh", $"所有电线和电线桥共用此上限\n默认 {DefaultWatts} W, 范围 {MinWatts} 到 {MaxAllowedWatts} W\n保存后重启游戏"));
            }
        }
    }
}
