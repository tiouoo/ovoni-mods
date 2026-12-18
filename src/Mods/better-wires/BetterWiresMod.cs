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
                .Add(nameof(WireOptions.WireWatts), Text.WIRE, Text.LIMIT_TOOLTIP, Text.WIRES)
                .Add(nameof(WireOptions.ConductiveWatts), Text.CONDUCTIVE, Text.LIMIT_TOOLTIP, Text.WIRES)
                .Add(nameof(WireOptions.InsulatedWatts), Text.INSULATED, Text.LIMIT_TOOLTIP, Text.WIRES)
                .Add(nameof(WireOptions.HeavyWatts), Text.HEAVY, Text.LIMIT_TOOLTIP, Text.WIRES)
                .Add(nameof(WireOptions.HeavyConductiveWatts), Text.HEAVY_CONDUCTIVE, Text.LIMIT_TOOLTIP, Text.WIRES)
                .Add(nameof(WireOptions.WireBridgeWatts), Text.WIRE_BRIDGE, Text.LIMIT_TOOLTIP, Text.BRIDGES)
                .Add(nameof(WireOptions.ConductiveBridgeWatts), Text.CONDUCTIVE_BRIDGE, Text.LIMIT_TOOLTIP, Text.BRIDGES)
                .Add(nameof(WireOptions.InsulatedBridgeWatts), Text.INSULATED_BRIDGE, Text.LIMIT_TOOLTIP, Text.BRIDGES)
                .Add(nameof(WireOptions.HeavyPlateWatts), Text.HEAVY_PLATE, Text.LIMIT_TOOLTIP, Text.BRIDGES)
                .Add(nameof(WireOptions.HeavyConductivePlateWatts), Text.HEAVY_CONDUCTIVE_PLATE, Text.LIMIT_TOOLTIP, Text.BRIDGES)
                .Register(this, requiresRestart: true);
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
