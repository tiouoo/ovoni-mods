using Ovoni.Options;
using PeterHan.PLib.Options;

namespace Ovoni.Mods.BetterWires
{
    public sealed class WireOptions : OvoniOptions<WireOptions>
    {
        internal const int MinWatts = 500, MaxAllowedWatts = 1000000, DefaultWatts = 100000;
        private int maxWatts = DefaultWatts;

        [Option, Limit(MinWatts, MaxAllowedWatts)]
        public int MaxWatts
        {
            get => maxWatts;
            set => maxWatts = Clamp(value, MinWatts, MaxAllowedWatts);
        }
    }
}
