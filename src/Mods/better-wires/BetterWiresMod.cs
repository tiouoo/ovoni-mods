using System;
using System.Collections.Generic;
using HarmonyLib;
using KMod;
using Ovoni.Mods.BetterWires;
using Ovoni.Options;
using Text = Ovoni.Mods.BetterWires.WireStrings.UI.OVONIBETTERWIRES;

namespace Ovoni.Common
{
    public sealed partial class OvoniMod
    {
        private const string ModId = "OvoniBetterWires";
        private static Type LocalizationType => typeof(WireStrings.UI);

        partial void Configure()
        {
            new OvoniOptionsBuilder<WireOptions>()
                .Add(nameof(WireOptions.MaxWatts), Text.LIMIT, Text.LIMIT_TOOLTIP)
                .Register(this);
        }

        public override void OnAllModsLoaded(Harmony harmony, IReadOnlyList<Mod> mods)
        {
            foreach (Mod other in mods)
            {
                if (other.staticID == "3505882053.Steam" && other.IsEnabledForActiveDlc())
                {
                    WirePatch.Disabled = true;
                    Log.Warning("Wire limit disabled, disable the Workshop version and restart");
                    break;
                }
            }
        }
    }
}
