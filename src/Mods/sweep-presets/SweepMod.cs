using System;
using Ovoni.Mods.SweepPresets;
using PeterHan.PLib.Core;
using static Ovoni.Common.OvoniLanguage;

namespace Ovoni.Common
{
    public sealed partial class OvoniMod
    {
        private const string ModId = "OvoniSweepPresets";
        private static Type LocalizationType => typeof(SweepStrings.UI);

        partial void Configure() => PUtil.InitLibrary();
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
                public static LocString ALL = Current.Text("All items", ("zh", "全部选中"));
                public static LocString PRESET = Current.Text("Preset {0}", ("zh", "预设 {0}"));
                public static LocString NAME = Current.Text("Name", ("zh", "名称"));
                public static LocString CONFIRM = Current.Text("Confirm deletion", ("zh", "确认删除"));
                public static LocString CANCEL = Current.Text("Cancel", ("zh", "取消"));
                public static LocString SEARCH = Current.Text("Search", ("zh", "搜索"));
                public static LocString EMPTY = Current.Text("No matching items", ("zh", "没有匹配的物品"));
                public static LocString SELECT = Current.Text("All", ("zh", "全部"));
                public static LocString ICONS = Current.Text("Icons", ("zh", "图标"));
                public static LocString OTHER = Current.Text("Other", ("zh", "其他"));
            }
        }
    }
}
