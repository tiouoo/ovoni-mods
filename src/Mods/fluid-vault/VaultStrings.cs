namespace Ovoni.Mods.FluidVault
{
    internal static class VaultStrings
    {
        public static class BUILDINGS
        {
            public static LocString VAULT_TITLE = "异空间库存";
            public static LocString VAULT_ALL = "全部";
            public static LocString VAULT_GAS = "气体";
            public static LocString VAULT_LIQUID = "液体";
            public static LocString VAULT_HINT = "点击折叠或展开异空间库存。可在列表内滚动查看。";
            public static LocString VAULT_FILTER = "点击切换显示全部、气体或液体。";

            public static LocString VAULT_DISPLAY = "库存显示设置";
            public static LocString VAULT_ROWS = "显示行数";
            public static LocString VAULT_AUTO = "自动";
            public static LocString VAULT_VAULT_BG = "库存背景";
            public static LocString VAULT_RESOURCES_BG = "资源背景";
            public static LocString VAULT_OPACITY = "不透明度";
            public static LocString VAULT_ON = "开";
            public static LocString VAULT_OFF = "关";
            public static LocString VAULT_FIT = "根据屏幕剩余空间自动调整行数。";

            public static LocString VAULT_SELECT_LIQUID = "选择输出液体";
            public static LocString VAULT_SELECT_GAS = "选择输出气体";
            public static LocString VAULT_EMPTY = "暂无入库记录";
            public static LocString VAULT_CLEAR = "停止输出";
            public static LocString VAULT_IDLE = "未选择";
            public static LocString VAULT_CURRENT = "当前输出  {0}";
            public static LocString VAULT_WAIT = "库存已空，等待补充";
            public static LocString VAULT_DETAILS = "{0}\n库存  {1}\n平均温度  {2}\n病菌总数  {3:N0}";
            public static LocString VAULT_STATS = "均温 {0}     病菌 {1:N0}";

            public static class PREFABS
            {
                private const string Shared = "所有小行星共享同一片异空间，无需供电。";
                private const string Input = "自动存入管道送来的所有{0}，容量不限。拆除接口不会清空库存。";
                private const string Output = "选择一种{0}输出到管道。库存不足或管道堵塞时自动等待。";

                public static class OVONIVAULTGASIN
                {
                    public static LocString NAME = "异空间气体输入口";
                    public static LocString DESC = Shared;
                    public static LocString EFFECT = string.Format(Input, "气体");
                }

                public static class OVONIVAULTGASOUT
                {
                    public static LocString NAME = "异空间气体输出口";
                    public static LocString DESC = Shared;
                    public static LocString EFFECT = string.Format(Output, "气体");
                }

                public static class OVONIVAULTLIQUIDIN
                {
                    public static LocString NAME = "异空间液体输入口";
                    public static LocString DESC = Shared;
                    public static LocString EFFECT = string.Format(Input, "液体");
                }

                public static class OVONIVAULTLIQUIDOUT
                {
                    public static LocString NAME = "异空间液体输出口";
                    public static LocString DESC = Shared;
                    public static LocString EFFECT = string.Format(Output, "液体");
                }
            }
        }
    }
}
