using static Ovoni.Common.OvoniLanguage;

namespace Ovoni.Mods.RecipeStockControl
{
    internal static class StockText
    {
        public static LocString TITLE = Current.Text("Stock control", ("zh", "库存控制"));
        public static LocString PICK = Current.Text("Select a recipe", ("zh", "请先选择配方"));
        public static LocString MANUAL = Current.Text("Manual", ("zh", "手动"));
        public static LocString RUN = Current.Text("Auto", ("zh", "自动"));
        public static LocString FULL = Current.Text("Full", ("zh", "满停"));
        public static LocString WAIT = Current.Text("Waiting", ("zh", "待补"));
        public static LocString LOW = Current.Text("Low input", ("zh", "缺料"));
        public static LocString LOCKED = Current.Text("Locked", ("zh", "未解锁"));
        public static LocString START = Current.Text("Start below", ("zh", "低于时启动"));
        public static LocString STOP = Current.Text("Stop at", ("zh", "达到时停止"));
        public static LocString ALL = Current.Text("AND", ("zh", "且"));
        public static LocString ANY = Current.Text("OR", ("zh", "或"));
        public static LocString PRODUCTS = Current.Text("Products", ("zh", "产物控制"));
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
        public static LocString ERROR = Current.Text("Select start and stop thresholds or an ingredient reserve", ("zh", "请选齐启停条件或保底原料"));
        public static LocString ADD = Current.Text("Another condition for this product", ("zh", "为此产物再加一行"));
        public static LocString WARNING = Current.Text("Stop takes priority if both conditions match", ("zh", "启停条件重叠时优先停止"));
        public static LocString UNIT = Current.Text("Switch kg / t", ("zh", "切换 kg / t"));
        public static LocString RELATIVE = Current.Text("Restart as a percentage of this row’s stop target", ("zh", "按本行停止量的百分比启动"));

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
