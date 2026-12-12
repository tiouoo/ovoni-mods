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
