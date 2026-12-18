using System;
using Ovoni.Mods.SweepPresets;
using static Ovoni.Common.OvoniLanguage;

namespace Ovoni.Common
{
    public sealed partial class OvoniMod
    {
        private const string ModId = "OvoniSweepPresets";
        private static Type LocalizationType => typeof(SweepStrings.UI);
    }
}

namespace Ovoni.Mods.SweepPresets
{
    internal static class SweepStrings
    {
        public static class UI
        {
            public static class OVONISWEEPPRESETS
            {
                public static LocString TITLE = Current.Text("Sweep presets", ("zh", "清扫预设"));
                public static LocString ALL = Current.Text("All items", ("zh", "全部选中"));
                public static LocString PRESET = Current.Text("Preset {0}", ("zh", "预设 {0}"));
                public static LocString ADD = Current.Text("+  Add preset", ("zh", "+  添加预设"));
                public static LocString NAME = Current.Text("Name", ("zh", "名称"));
                public static LocString DELETE = Current.Text("Delete", ("zh", "删除"));
                public static LocString CONFIRM = Current.Text("Confirm deletion", ("zh", "确认删除"));
                public static LocString CANCEL = Current.Text("Cancel", ("zh", "取消"));
                public static LocString SEARCH = Current.Text("Search items or categories", ("zh", "搜索物品或类别"));
                public static LocString EMPTY = Current.Text("No matching items", ("zh", "没有匹配的物品"));
                public static LocString SELECT = Current.Text("Select all", ("zh", "全选"));
                public static LocString CLEAR = Current.Text("Clear", ("zh", "清空"));
                public static LocString COUNT = Current.Text("{0} selected", ("zh", "已选 {0} 种"));
                public static LocString ICONS = Current.Text("Icons", ("zh", "图标"));
                public static LocString OTHER = Current.Text("Other", ("zh", "其他"));
            }
        }
    }
}
