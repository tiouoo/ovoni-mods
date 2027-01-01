using static Ovoni.Common.OvoniLanguage;

namespace Ovoni.Mods.AsteroidEditor
{
    internal static class EditorStrings
    {
        public static class UI
        {
            public static class OVONIASTEROIDEDITOR
            {
                public static LocString OPEN = Current.Text("Asteroids", ("zh", "小行星"));
                public static LocString TITLE = Current.Text("Edit asteroids", ("zh", "编辑小行星"));
                public static LocString TOTAL = Current.Text("Total incl. home", ("zh", "总数 (含母星)"));
                public static LocString HOME = Current.Text("Home", ("zh", "母星"));
                public static LocString NEARBY = Current.Text("Nearby", ("zh", "临近"));
                public static LocString DISTANT = Current.Text("Distant", ("zh", "遥远"));
                public static LocString FRAGMENT = Current.Text("DLC fragment", ("zh", "DLC 碎片"));
                public static LocString COPY = Current.Text("{0} ({1})", ("zh", "{0} ({1})"));
                public static LocString SEARCH = Current.Text("Search asteroids", ("zh", "搜索小行星"));
                public static LocString RESET = Current.Text("Reset", ("zh", "恢复默认"));
                public static LocString CANCEL = Current.Text("Cancel", ("zh", "取消"));
                public static LocString APPLY = Current.Text("Apply", ("zh", "应用"));
                public static LocString EMPTY = Current.Text("No matching asteroids", ("zh", "没有匹配的小行星"));
                public static LocString LIMIT = Current.Text("The game shares {0} world IDs between asteroids and rocket interiors",
                    ("zh", "游戏中小行星和火箭舱共用 {0} 个世界编号"));
                public static LocString HINT = Current.Text("DLC mixing adds asteroids and keeps the original worlds",
                    ("zh", "DLC 混搭会追加小行星, 保留原有星球"));
            }
        }
    }
}
