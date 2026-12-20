using static Ovoni.Common.OvoniLanguage;

namespace Ovoni.Mods.SweepBox
{
    internal static class SweepBoxStrings
    {
        public static class BUILDINGS
        {
            public static LocString OVONISWEEPBOX_FREE = Current.Text("No materials required", ("zh", "无需建造材料"));
            public static LocString OVONISWEEPBOX_REMINDER = Current.Text("Remember to remove sweep boxes", ("zh", "别忘了拆除清扫纸箱"));
            public static LocString OVONISWEEPBOX_ALERTS = Current.Text("Reminder", ("zh", "提醒"));
            public static LocString OVONISWEEPBOX_SHOW = Current.Text("Show removal reminder", ("zh", "显示拆除提醒"));
            public static LocString OVONISWEEPBOX_TOGGLE = Current.Text(
                "Count this box and include it in the click rotation", ("zh", "此纸箱计入提醒并参与点击轮换"));
            public static LocString OVONISWEEPBOX_MUTED = Current.Text(
                "Skip this box in the reminder", ("zh", "提醒不再计入或定位此纸箱"));
            public static LocString OVONISWEEPBOX_HINT = Current.Text("Click to cycle through sweep boxes on all worlds",
                ("zh", "点击依次定位各星球上的清扫纸箱"));
            public static LocString OVONISWEEPBOX_CAPACITY = Current.Text("Box capacity", ("zh", "纸箱容量"));
            public static LocString OVONISWEEPBOX_UNIT = Current.Text(" t", ("zh", " 吨"));
            public static LocString OVONISWEEPBOX_LIMIT = Current.Text("Lowering the limit leaves the contents in the box",
                ("zh", "调低上限不会丢出已存物品"));
            public static LocString OVONISWEEPBOX_REMOVE = Current.Text("Remove box", ("zh", "拆除纸箱"));
            public static LocString OVONISWEEPBOX_DROP = Current.Text("Immediately drop the contents here, keeping bottles and canisters intact",
                ("zh", "立即在原地放下所有物品, 液体和气体保留瓶罐包装"));

            public static class PREFABS
            {
                public static class OVONISWEEPBOX
                {
                    public static LocString NAME = Current.Text("Sweep Box", ("zh", "清扫纸箱"));
                    public static LocString DESC = Current.Text("A temporary home for the clutter in a room under construction",
                        ("zh", "腾出房间施工时, 先把杂物放在这里"));
                    public static LocString EFFECT = Current.Text(
                        "Place and remove instantly for free. Starts with Sweep Only and all items selected, including bottled liquids and canistered gases",
                        ("zh", "免费即建即拆. 默认仅限清扫并全选可搬运物品, 包括瓶装液体和罐装气体"));
                }
            }
        }
    }
}
