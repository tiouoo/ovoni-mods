using static Ovoni.Common.OvoniLanguage;

namespace Ovoni.Mods.UnlimitedMop
{
    internal static class MopStrings
    {
        public static class UI
        {
            public static class OVONIUNLIMITEDMOP
            {
                public static LocString AMOUNT = Current.Text("Amount per cell (kg, 0 = all)",
                    ("zh", "每次每格擦拭量 (kg, 0 = 整格)"));
                public static LocString AMOUNT_TOOLTIP = Current.Text(
                    "Applies separately to the target and each adjacent cell on the left and right\nSet to 0 to mop each eligible cell up to one full bottle per tick",
                    ("zh", "目标格和左右相邻格分别计算\n设为 0 时, 每次擦完整格, 超过单瓶容量时分次装瓶"));
                public static LocString LIMIT = Current.Text("Cell limit (kg, 0 = unlimited)",
                    ("zh", "单格质量上限 (kg, 0 = 无限)"));
                public static LocString LIMIT_TOOLTIP = Current.Text(
                    "Skip cells above this mass, including adjacent cells\nThe target still needs a solid floor",
                    ("zh", "跳过超过上限的格子, 包括左右相邻格\n目标格下方仍需有实体地面"));
            }
        }
    }
}
