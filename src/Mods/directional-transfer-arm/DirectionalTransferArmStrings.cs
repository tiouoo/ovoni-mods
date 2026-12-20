using static Ovoni.Common.OvoniLanguage;

namespace Ovoni.Mods.DirectionalTransferArm
{
    internal static class DirectionalTransferArmStrings
    {
        public static class UI
        {
            public static class UISIDESCREENS
            {
                public static class DIRECTIONALTRANSFERARM
                {
                    public static LocString TITLE = Current.Text("Auto-Sweeper Range", ("zh", "自动清扫器范围设置"));
                    public static LocString LEFT = Current.Text("Left", ("zh", "向左范围"));
                    public static LocString UP = Current.Text("Up", ("zh", "向上范围"));
                    public static LocString RIGHT = Current.Text("Right", ("zh", "向右范围"));
                    public static LocString DOWN = Current.Text("Down", ("zh", "向下范围"));
                    public static LocString CROSS_WALLS = Current.Text("Reach through walls", ("zh", "允许范围穿过墙壁"));
                    public static LocString WALL_TOOLTIP = Current.Text(
                        "Reach through walls and other solid tiles", ("zh", "可以隔墙取放物品"));
                    public static LocString BLOCKED_TOOLTIP = Current.Text(
                        "Walls and other solid tiles block access", ("zh", "墙壁和其他固体格会挡住工作范围"));
                    public static LocString UNITS = Current.Text("tiles", ("zh", "格"));
                    public static LocString RANGE_TOOLTIP = Current.Text("Set the range in this direction from 0 to {0} tiles", ("zh", "设置该方向的工作范围, 可选 0 到 {0} 格"));
                }
            }
        }
    }
}
