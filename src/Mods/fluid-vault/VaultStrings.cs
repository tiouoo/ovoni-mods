using static Ovoni.Common.OvoniLanguage;

namespace Ovoni.Mods.FluidVault
{
    internal static class VaultStrings
    {
        public static class BUILDINGS
        {
            public static LocString VAULT_TITLE = Current.Text("Fluid Vault", ("zh", "异空间库存"));
            public static LocString VAULT_ALL = Current.Text("All", ("zh", "全部"));
            public static LocString VAULT_GAS = Current.Text("Gas", ("zh", "气体"));
            public static LocString VAULT_LIQUID = Current.Text("Liquid", ("zh", "液体"));
            public static LocString VAULT_HINT = Current.Text("Click to collapse or expand the vault\nScroll inside the list to see more", ("zh", "点击折叠或展开异空间库存\n可在列表内滚动查看"));
            public static LocString VAULT_FILTER = Current.Text("Click to cycle through all fluids, gases and liquids", ("zh", "点击切换显示全部, 气体或液体"));

            public static LocString VAULT_DISPLAY = Current.Text("Vault Display Settings", ("zh", "库存显示设置"));
            public static LocString VAULT_ROWS = Current.Text("Rows", ("zh", "显示行数"));
            public static LocString VAULT_AUTO = Current.Text("Auto", ("zh", "自动"));
            public static LocString VAULT_LAYOUT = Current.Text("Compatibility", ("zh", "布局兼容"));
            public static LocString VAULT_VANILLA = Current.Text("Auto (vanilla)", ("zh", "自动 (原版)"));
            public static LocString VAULT_FAVORITE = Current.Text("Auto (Favorite Resources)", ("zh", "自动 (Favorite Resources)"));
            public static LocString VAULT_MEASURE = Current.Text("Measure rows", ("zh", "按行测量"));
            public static LocString VAULT_LAYOUT_HINT = Current.Text(
                "Auto detects the resource layout. Try measuring rows if another mod changes the list height",
                ("zh", "自动识别资源列表布局. 其他模组改变列表高度时, 可切换到按行测量"));
            public static LocString VAULT_RED = Current.Text("Red", ("zh", "红色"));
            public static LocString VAULT_GREEN = Current.Text("Green", ("zh", "绿色"));
            public static LocString VAULT_BLUE = Current.Text("Blue", ("zh", "蓝色"));
            public static LocString VAULT_GRAY = Current.Text("Grayscale", ("zh", "灰度"));
            public static LocString VAULT_GRAY_HINT = Current.Text("Set all three channels together, from black to white", ("zh", "同步调整红绿蓝三色, 从纯黑到纯白"));
            public static LocString VAULT_RESET = Current.Text("Reset shade", ("zh", "恢复默认遮罩"));
            public static LocString VAULT_VAULT_BG = Current.Text("Vault BG", ("zh", "库存背景"));
            public static LocString VAULT_RESOURCES_BG = Current.Text("Resource BG", ("zh", "资源背景"));
            public static LocString VAULT_OPACITY = Current.Text("Opacity", ("zh", "不透明度"));
            public static LocString VAULT_ON = Current.Text("On", ("zh", "开"));
            public static LocString VAULT_OFF = Current.Text("Off", ("zh", "关"));
            public static LocString VAULT_FIT = Current.Text("Fit rows to the available screen space", ("zh", "根据屏幕剩余空间自动调整行数"));

            public static LocString VAULT_SELECT_LIQUID = Current.Text("Select Output Liquid", ("zh", "选择输出液体"));
            public static LocString VAULT_SELECT_GAS = Current.Text("Select Output Gas", ("zh", "选择输出气体"));
            public static LocString VAULT_EMPTY = Current.Text("No fluids stored yet", ("zh", "暂无入库记录"));
            public static LocString VAULT_CLEAR = Current.Text("Stop Output", ("zh", "停止输出"));
            public static LocString VAULT_IDLE = Current.Text("None selected", ("zh", "未选择"));
            public static LocString VAULT_CURRENT = Current.Text("Output: {0}", ("zh", "当前输出  {0}"));
            public static LocString VAULT_WAIT = Current.Text("Empty, waiting for more", ("zh", "库存已空, 等待补充"));
            public static LocString VAULT_DETAILS = Current.Text("{0}\nStored: {1}\nAverage temperature: {2}\nTotal germs: {3:N0}", ("zh", "{0}\n库存  {1}\n平均温度  {2}\n病菌总数  {3:N0}"));
            public static LocString VAULT_STATS = Current.Text("Avg {0}     Germs {1:N0}", ("zh", "均温 {0}     病菌 {1:N0}"));

            public static class PREFABS
            {
                private static readonly string Shared = Current.Text(
                    "All asteroids share one vault, no power required", ("zh", "所有小行星共享同一片异空间, 无需供电"));
                private static readonly string Input = Current.Text(
                    "Stores unlimited {0} from the pipe\nRemoving the port leaves the contents in the vault",
                    ("zh", "自动存入管道送来的所有{0}, 容量不限\n拆除接口不会清空库存"));
                private static readonly string Output = Current.Text(
                    "Choose a {0} to send into the pipe\nWaits when stock runs out or the pipe is blocked",
                    ("zh", "选择一种{0}输出到管道\n库存不足或管道堵塞时自动等待"));

                public static class OVONIVAULTGASIN
                {
                    public static LocString NAME = Current.Text("Vault Gas Inlet", ("zh", "异空间气体输入口"));
                    public static LocString DESC = Shared;
                    public static LocString EFFECT = string.Format(Input, Current.Text("gas", ("zh", "气体")));
                }

                public static class OVONIVAULTGASOUT
                {
                    public static LocString NAME = Current.Text("Vault Gas Outlet", ("zh", "异空间气体输出口"));
                    public static LocString DESC = Shared;
                    public static LocString EFFECT = string.Format(Output, Current.Text("gas", ("zh", "气体")));
                }

                public static class OVONIVAULTLIQUIDIN
                {
                    public static LocString NAME = Current.Text("Vault Liquid Inlet", ("zh", "异空间液体输入口"));
                    public static LocString DESC = Shared;
                    public static LocString EFFECT = string.Format(Input, Current.Text("liquid", ("zh", "液体")));
                }

                public static class OVONIVAULTLIQUIDOUT
                {
                    public static LocString NAME = Current.Text("Vault Liquid Outlet", ("zh", "异空间液体输出口"));
                    public static LocString DESC = Shared;
                    public static LocString EFFECT = string.Format(Output, Current.Text("liquid", ("zh", "液体")));
                }
            }
        }
    }
}
