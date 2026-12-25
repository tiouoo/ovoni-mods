using static Ovoni.Common.OvoniLanguage;

namespace Ovoni.Mods.RecipeStockControl
{
    internal static class StockText
    {
        public static LocString TITLE = Current.Text("Stock control", ("zh", "库存控制"));
        public static LocString PICK = Current.Text("Select a recipe", ("zh", "请先选择配方"));
        public static LocString MANUAL = Current.Text("Manual", ("zh", "手动"));
        public static LocString RUN = Current.Text("Auto", ("zh", "自动"));
        public static LocString FULL = Current.Text("Stopped", ("zh", "已停止"));
        public static LocString WAIT = Current.Text("Waiting", ("zh", "等待开始"));
        public static LocString LOW = Current.Text("Low input", ("zh", "缺料"));
        public static LocString LOCKED = Current.Text("Locked", ("zh", "未解锁"));
        public static LocString START = Current.Text("Start crafting", ("zh", "开始制作"));
        public static LocString STOP = Current.Text("Stop crafting", ("zh", "停止制作"));
        public static LocString ALL = Current.Text("Match all", ("zh", "全部满足"));
        public static LocString ANY = Current.Text("Match any", ("zh", "任一满足"));
        public static LocString PRODUCTS = Current.Text("Auto crafting", ("zh", "自动制作"));
        public static LocString MET = Current.Text("Met", ("zh", "已满足"));
        public static LocString UNMET = Current.Text("Not met", ("zh", "未满足"));
        public static LocString INCOMPLETE = Current.Text("Incomplete", ("zh", "待补全"));
        public static LocString GROUP = Current.Text("Group {0}", ("zh", "条件组 {0}"));
        public static LocString ADD = Current.Text("+ Condition", ("zh", "+ 条件"));
        public static LocString ADD_GROUP = Current.Text("+ Group", ("zh", "+ 条件组"));
        public static LocString REMOVE = Current.Text("Remove", ("zh", "删除"));
        public static LocString MATERIAL = Current.Text("Choose a product or ingredient", ("zh", "选择产物或原料"));
        public static LocString BELOW = Current.Text("< Below", ("zh", "< 低于"));
        public static LocString AT_LEAST = Current.Text("≥ At least", ("zh", "≥ 不低于"));
        public static LocString ABOVE = Current.Text("> Above", ("zh", "> 高于"));
        public static LocString AT_MOST = Current.Text("≤ At most", ("zh", "≤ 不高于"));
        public static LocString COMPARE = Current.Text("Change comparison", ("zh", "切换比较方式"));
        public static LocString TARGET = Current.Text("of {0} kg", ("zh", "目标 {0} kg"));
        public static LocString INPUTS = Current.Text("Reserves", ("zh", "原料保底"));
        public static LocString RESERVE = Current.Text("Stock above", ("zh", "库存高于"));
        public static LocString ON = Current.Text("On", ("zh", "开"));
        public static LocString OFF = Current.Text("Off", ("zh", "关"));
        public static LocString SAVE = Current.Text("Apply", ("zh", "应用"));
        public static LocString CANCEL = Current.Text("Cancel", ("zh", "取消"));
        public static LocString RESET = Current.Text("Defaults", ("zh", "默认"));
        public static LocString SCAN = Current.Text("Scan interval", ("zh", "全局扫描"));
        public static LocString SEC = Current.Text("s", ("zh", "秒"));
        public static LocString KG = Current.Text("kg", ("zh", "kg"));
        public static LocString TON = Current.Text("t", ("zh", "t"));
        public static LocString RATIO = Current.Text("%", ("zh", "%"));
        public static LocString ERROR = Current.Text("Complete every group and select a reserve if enabled", ("zh", "请补全所有启停条件组, 开启保底时需选择原料"));
        public static LocString WARNING = Current.Text("Stop takes priority. If neither matches, the current order stays unchanged", ("zh", "同时满足时优先停止, 都不满足时保持原状态"));
        public static LocString UNIT = Current.Text("Switch kg / t", ("zh", "切换 kg / t"));
        public static LocString RELATIVE = Current.Text("Switch kg / t / % of the matching stop threshold", ("zh", "切换 kg / t / 同种物品停止阈值的百分比"));

        internal static string Badge(StockState state)
        {
            switch (state)
            {
                case StockState.Running: return $"<color=#64DAB4>[{RUN}]</color>";
                case StockState.Low: return $"<color=#FF9089>[{LOW}]</color>";
                case StockState.Full: return $"<color=#FFBC6A>[{FULL}]</color>";
                case StockState.Waiting: return $"<color=#96CFFF>[{WAIT}]</color>";
                case StockState.Locked: return $"[{LOCKED}]";
                default: return MANUAL;
            }
        }
    }
}
