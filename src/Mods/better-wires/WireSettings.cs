using Ovoni.Options;

namespace Ovoni.Mods.BetterWires
{
    public abstract class WireSettings<T> : OvoniOptions<T> where T : WireSettings<T>, new()
    {
        internal const int MinWatts = 500, MaxAllowedWatts = 1000000, DefaultWatts = 100000;

        private int wireWatts = DefaultWatts;
        private int conductiveWatts = DefaultWatts;
        private int insulatedWatts = DefaultWatts;
        private int heavyWatts = DefaultWatts;
        private int heavyConductiveWatts = DefaultWatts;
        private int wireBridgeWatts = DefaultWatts;
        private int conductiveBridgeWatts = DefaultWatts;
        private int insulatedBridgeWatts = DefaultWatts;
        private int heavyPlateWatts = DefaultWatts;
        private int heavyConductivePlateWatts = DefaultWatts;

        // Read the original shared limit without writing it back to new configs.
        public int MaxWatts
        {
            set
            {
                WireWatts = ConductiveWatts = InsulatedWatts = HeavyWatts = HeavyConductiveWatts = value;
                WireBridgeWatts = ConductiveBridgeWatts = InsulatedBridgeWatts = value;
                HeavyPlateWatts = HeavyConductivePlateWatts = value;
            }
        }

        [Option(MinWatts, MaxAllowedWatts)]
        public int WireWatts
        {
            get => wireWatts;
            set => wireWatts = Clamp(value, MinWatts, MaxAllowedWatts);
        }

        [Option(MinWatts, MaxAllowedWatts)]
        public int ConductiveWatts
        {
            get => conductiveWatts;
            set => conductiveWatts = Clamp(value, MinWatts, MaxAllowedWatts);
        }

        [Option(MinWatts, MaxAllowedWatts)]
        public int InsulatedWatts
        {
            get => insulatedWatts;
            set => insulatedWatts = Clamp(value, MinWatts, MaxAllowedWatts);
        }

        [Option(MinWatts, MaxAllowedWatts)]
        public int HeavyWatts
        {
            get => heavyWatts;
            set => heavyWatts = Clamp(value, MinWatts, MaxAllowedWatts);
        }

        [Option(MinWatts, MaxAllowedWatts)]
        public int HeavyConductiveWatts
        {
            get => heavyConductiveWatts;
            set => heavyConductiveWatts = Clamp(value, MinWatts, MaxAllowedWatts);
        }

        [Option(MinWatts, MaxAllowedWatts)]
        public int WireBridgeWatts
        {
            get => wireBridgeWatts;
            set => wireBridgeWatts = Clamp(value, MinWatts, MaxAllowedWatts);
        }

        [Option(MinWatts, MaxAllowedWatts)]
        public int ConductiveBridgeWatts
        {
            get => conductiveBridgeWatts;
            set => conductiveBridgeWatts = Clamp(value, MinWatts, MaxAllowedWatts);
        }

        [Option(MinWatts, MaxAllowedWatts)]
        public int InsulatedBridgeWatts
        {
            get => insulatedBridgeWatts;
            set => insulatedBridgeWatts = Clamp(value, MinWatts, MaxAllowedWatts);
        }

        [Option(MinWatts, MaxAllowedWatts)]
        public int HeavyPlateWatts
        {
            get => heavyPlateWatts;
            set => heavyPlateWatts = Clamp(value, MinWatts, MaxAllowedWatts);
        }

        [Option(MinWatts, MaxAllowedWatts)]
        public int HeavyConductivePlateWatts
        {
            get => heavyConductivePlateWatts;
            set => heavyConductivePlateWatts = Clamp(value, MinWatts, MaxAllowedWatts);
        }

        protected void RefreshDescriptions()
        {
            if (WirePatch.Capacity == null)
                return;

            RefreshDescription(WireConfig.ID, WireWatts);
            RefreshDescription(WireRefinedConfig.ID, ConductiveWatts);
            RefreshDescription(WireRubberConfig.ID, InsulatedWatts);
            RefreshDescription(WireHighWattageConfig.ID, HeavyWatts);
            RefreshDescription(WireRefinedHighWattageConfig.ID, HeavyConductiveWatts);
        }

        // BaseWireConfig formats this line once when the building prefabs are created.
        private static void RefreshDescription(string id, int watts)
        {
            var effects = Assets.GetBuildingDef(id)?.EffectDescription;
            if (effects == null)
                return;

            string tooltip = STRINGS.UI.BUILDINGEFFECTS.TOOLTIPS.MAX_WATTAGE;
            int index = effects.FindIndex(effect => effect.tooltipText == tooltip);
            if (index < 0)
                return;

            var effect = effects[index];
            effect.text = string.Format(STRINGS.UI.BUILDINGEFFECTS.MAX_WATTAGE, GameUtil.GetFormattedWattage(watts));
            effects[index] = effect;
        }

        internal int Capacity(Wire.WattageRating rating, bool bridge) => rating switch
        {
            Wire.WattageRating.Max1000 => bridge ? WireBridgeWatts : WireWatts,
            Wire.WattageRating.Max2000 => bridge ? ConductiveBridgeWatts : ConductiveWatts,
            Wire.WattageRating.Max4000 => bridge ? InsulatedBridgeWatts : InsulatedWatts,
            Wire.WattageRating.Max20000 => bridge ? HeavyPlateWatts : HeavyWatts,
            Wire.WattageRating.Max50000 => bridge ? HeavyConductivePlateWatts : HeavyConductiveWatts,
            _ => 0
        };
    }
}
