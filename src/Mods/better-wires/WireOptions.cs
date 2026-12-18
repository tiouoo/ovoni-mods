using Ovoni.Options;
using PeterHan.PLib.Options;

namespace Ovoni.Mods.BetterWires
{
    public sealed class WireOptions : OvoniOptions<WireOptions>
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

        [Option, Limit(MinWatts, MaxAllowedWatts)]
        public int WireWatts
        {
            get => wireWatts;
            set => wireWatts = Clamp(value, MinWatts, MaxAllowedWatts);
        }

        [Option, Limit(MinWatts, MaxAllowedWatts)]
        public int ConductiveWatts
        {
            get => conductiveWatts;
            set => conductiveWatts = Clamp(value, MinWatts, MaxAllowedWatts);
        }

        [Option, Limit(MinWatts, MaxAllowedWatts)]
        public int InsulatedWatts
        {
            get => insulatedWatts;
            set => insulatedWatts = Clamp(value, MinWatts, MaxAllowedWatts);
        }

        [Option, Limit(MinWatts, MaxAllowedWatts)]
        public int HeavyWatts
        {
            get => heavyWatts;
            set => heavyWatts = Clamp(value, MinWatts, MaxAllowedWatts);
        }

        [Option, Limit(MinWatts, MaxAllowedWatts)]
        public int HeavyConductiveWatts
        {
            get => heavyConductiveWatts;
            set => heavyConductiveWatts = Clamp(value, MinWatts, MaxAllowedWatts);
        }

        [Option, Limit(MinWatts, MaxAllowedWatts)]
        public int WireBridgeWatts
        {
            get => wireBridgeWatts;
            set => wireBridgeWatts = Clamp(value, MinWatts, MaxAllowedWatts);
        }

        [Option, Limit(MinWatts, MaxAllowedWatts)]
        public int ConductiveBridgeWatts
        {
            get => conductiveBridgeWatts;
            set => conductiveBridgeWatts = Clamp(value, MinWatts, MaxAllowedWatts);
        }

        [Option, Limit(MinWatts, MaxAllowedWatts)]
        public int InsulatedBridgeWatts
        {
            get => insulatedBridgeWatts;
            set => insulatedBridgeWatts = Clamp(value, MinWatts, MaxAllowedWatts);
        }

        [Option, Limit(MinWatts, MaxAllowedWatts)]
        public int HeavyPlateWatts
        {
            get => heavyPlateWatts;
            set => heavyPlateWatts = Clamp(value, MinWatts, MaxAllowedWatts);
        }

        [Option, Limit(MinWatts, MaxAllowedWatts)]
        public int HeavyConductivePlateWatts
        {
            get => heavyConductivePlateWatts;
            set => heavyConductivePlateWatts = Clamp(value, MinWatts, MaxAllowedWatts);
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
