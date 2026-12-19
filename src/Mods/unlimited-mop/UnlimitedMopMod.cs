using System;
using Ovoni.Mods.UnlimitedMop;
using Ovoni.Options;
using Text = Ovoni.Mods.UnlimitedMop.MopStrings.UI.OVONIUNLIMITEDMOP;

namespace Ovoni.Common
{
    public sealed partial class OvoniMod
    {
        private const string ModId = "OvoniUnlimitedMop";
        private static Type LocalizationType => typeof(MopStrings.UI);

        partial void Configure()
        {
            MopOptions.Instance.ApplyLimit();
            new OvoniOptionsBuilder<MopOptions>()
                .Add(nameof(MopOptions.AmountKg), Text.AMOUNT, Text.AMOUNT_TOOLTIP)
                .Add(nameof(MopOptions.LimitKg), Text.LIMIT, Text.LIMIT_TOOLTIP)
                .Register(this);
        }
    }
}
