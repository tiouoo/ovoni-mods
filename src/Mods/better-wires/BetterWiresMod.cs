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
            var builder = new OvoniOptionsBuilder<WireOptions>()
                .Add(nameof(WireOptions.WireWatts), Text.WIRE, Text.LIMIT_TOOLTIP, Text.WIRES)
                .Add(nameof(WireOptions.ConductiveWatts), Text.CONDUCTIVE, Text.LIMIT_TOOLTIP, Text.WIRES)
                .Add(nameof(WireOptions.InsulatedWatts), Text.INSULATED, Text.LIMIT_TOOLTIP, Text.WIRES)
                .Add(nameof(WireOptions.HeavyWatts), Text.HEAVY, Text.LIMIT_TOOLTIP, Text.WIRES)
                .Add(nameof(WireOptions.HeavyConductiveWatts), Text.HEAVY_CONDUCTIVE, Text.LIMIT_TOOLTIP, Text.WIRES)
                .Add(nameof(WireOptions.WireBridgeWatts), Text.WIRE_BRIDGE, Text.LIMIT_TOOLTIP, Text.BRIDGES)
                .Add(nameof(WireOptions.ConductiveBridgeWatts), Text.CONDUCTIVE_BRIDGE, Text.LIMIT_TOOLTIP, Text.BRIDGES)
                .Add(nameof(WireOptions.InsulatedBridgeWatts), Text.INSULATED_BRIDGE, Text.LIMIT_TOOLTIP, Text.BRIDGES)
                .Add(nameof(WireOptions.HeavyPlateWatts), Text.HEAVY_PLATE, Text.LIMIT_TOOLTIP, Text.BRIDGES)
                .Add(nameof(WireOptions.HeavyConductivePlateWatts), Text.HEAVY_CONDUCTIVE_PLATE, Text.LIMIT_TOOLTIP, Text.BRIDGES);
            builder.Register(this, disabledMessage: () => disabledMessage);
        }

        private string disabledMessage;

        public override void OnAllModsLoaded(Harmony harmony, IReadOnlyList<Mod> mods)
        {
            foreach (Mod other in mods)
            {
                if (!other.IsEnabledForActiveDlc()) continue;
                if (other.staticID == "OvoniPiTweak")
                {
                    disabledMessage = Text.PITWEAK;
                    Log.Info("Wire limits managed by Ovoni PiTweak");
                    return;
                }
                if (other.staticID == "3505882053.Steam")
                    disabledMessage = Text.WORKSHOP;
            }
            if (disabledMessage == null)
                WirePatch.Install(harmony, (rating, bridge) => WireOptions.Instance.Capacity(rating, bridge));
        }
    }
}
