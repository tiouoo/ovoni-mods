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
                "Duplicants can also deliver gear", ("zh", "复制人也可搬运装备到此柜"));
            public static LocString OVONI_SUIT_AUTO = Ovoni.Common.OvoniLanguage.Current.Text(
                "Only Auto-Sweepers and returning wearers can supply this dock", ("zh", "仅由自动清扫器补给或由穿戴者归还"));
        }
    }
}
