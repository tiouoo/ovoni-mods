using System;
using Ovoni.Mods.SuitRestock;

namespace Ovoni.Common
{
    public sealed partial class OvoniMod
    {
        private const string ModId = "OvoniSuitRestock";
        private static Type LocalizationType => typeof(SuitRestockStrings.UI);
    }
}

namespace Ovoni.Mods.SuitRestock
{
    internal static class SuitRestockStrings
    {
        public static class UI
        {
            public static LocString OVONI_SUIT_DELIVERY = Ovoni.Common.OvoniLanguage.Current.Text(
                "Allow Duplicants to deliver gear to this dock. Auto-Sweepers and returning wearers can always supply it",
                ("zh", "允许复制人搬运装备到此柜. 关闭后仍可由自动清扫器补给或由穿戴者归还"));
        }
    }
}
