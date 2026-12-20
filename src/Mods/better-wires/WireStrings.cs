using static Ovoni.Common.OvoniLanguage;
using static Ovoni.Mods.BetterWires.WireSettings<Ovoni.Mods.BetterWires.WireOptions>;

namespace Ovoni.Mods.BetterWires
{
    internal static class WireStrings
    {
        public static class UI
        {
            public static class OVONIBETTERWIRES
            {
                public static LocString PITWEAK = Current.Text("Disabled by Ovoni PiTweak. Edit wire ratings in PiTweak",
                ("zh", "已被 Ovoni PiTweak 禁用, 请在殖民地调校台中设置线路功率"));
            public static LocString WORKSHOP = Current.Text("Disabled by Workshop Better Wires (3505882053)",
                ("zh", "已被工坊版 Better Wires (3505882053) 禁用"));
            public static LocString WIRES = Current.Text("Wires", ("zh", "导线类"));
                public static LocString BRIDGES = Current.Text("Bridges and joint plates", ("zh", "线桥和接合板"));
                public static LocString WIRE = Current.Text("Wire (W)", ("zh", "电线 (W)"));
                public static LocString CONDUCTIVE = Current.Text("Conductive Wire (W)", ("zh", "导线 (W)"));
                public static LocString INSULATED = Current.Text("Insulated Conductive Wire (W)", ("zh", "绝缘导线 (W)"));
                public static LocString HEAVY = Current.Text("Heavi-Watt Wire (W)", ("zh", "高负荷电线 (W)"));
                public static LocString HEAVY_CONDUCTIVE = Current.Text("Heavi-Watt Conductive Wire (W)", ("zh", "高负荷导线 (W)"));
                public static LocString WIRE_BRIDGE = Current.Text("Wire Bridge (W)", ("zh", "电线桥 (W)"));
                public static LocString CONDUCTIVE_BRIDGE = Current.Text("Conductive Wire Bridge (W)", ("zh", "导线桥 (W)"));
                public static LocString INSULATED_BRIDGE = Current.Text("Insulated Conductive Wire Bridge (W)", ("zh", "绝缘导线桥 (W)"));
                public static LocString HEAVY_PLATE = Current.Text("Heavi-Watt Joint Plate (W)", ("zh", "高负荷电线接合板 (W)"));
                public static LocString HEAVY_CONDUCTIVE_PLATE = Current.Text("Heavi-Watt Conductive Joint Plate (W)", ("zh", "高负荷导线接合板 (W)"));
                public static LocString LIMIT_TOOLTIP = Current.Text(
                    $"Set the capacity of this type only. The lowest limit on a circuit determines its safe load\nDefault {DefaultWatts} W, range {MinWatts} to {MaxAllowedWatts} W\nChanges take effect as soon as you save",
                    ("zh", $"可以支持所有导线, 包括绝缘导线和高负荷导线\n仅调整当前类型, 电路安全负载取其中最低值\n默认 {DefaultWatts} W, 范围 {MinWatts} 到 {MaxAllowedWatts} W\n保存后立即生效"));
            }
        }
    }
}
