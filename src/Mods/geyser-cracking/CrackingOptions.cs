using Ovoni.Options;
using PeterHan.PLib.Options;
using Text = Ovoni.Mods.GeyserCracking.CrackingStrings.UI.OVONIGEYSERCRACKING;

namespace Ovoni.Mods.GeyserCracking
{
    public sealed class CrackingOptions : OvoniOptions<CrackingOptions>
    {
        private const int PercentRangeMin = 100, PercentRangeMax = 1000;
        private const int BoostRangeMin = 0, BoostRangeMax = 100;
        private const int SulfurRangeMin = 1, SulfurRangeMax = 10000;

        private int maxPercent = 400;
        private int minBoost = 15;
        private int maxBoost = 30;
        private int sulfurKg = 100;

        [Option, Limit(PercentRangeMin, PercentRangeMax)]
        public int MaxPercent
        {
            get => maxPercent;
            set => maxPercent = Clamp(value, PercentRangeMin, PercentRangeMax);
        }

        [Option, Limit(BoostRangeMin, BoostRangeMax)]
        public int MinBoost
        {
            get => minBoost;
            set => minBoost = Clamp(value, BoostRangeMin, BoostRangeMax);
        }

        [Option, Limit(BoostRangeMin, BoostRangeMax)]
        public int MaxBoost
        {
            get => maxBoost;
            set => maxBoost = Clamp(value, BoostRangeMin, BoostRangeMax);
        }

        [Option, Limit(SulfurRangeMin, SulfurRangeMax)]
        public int SulfurKg
        {
            get => sulfurKg;
            set => sulfurKg = Clamp(value, SulfurRangeMin, SulfurRangeMax);
        }

        internal bool CanImprove => MinBoost > 0 || MaxBoost > 0;
        internal float LimitRatio => MaxPercent / 100f;

        internal static OvoniOptionsBuilder<CrackingOptions> BuildOptions() =>
            new OvoniOptionsBuilder<CrackingOptions>()
                .Add(nameof(MaxPercent), Text.LIMIT, Text.LIMIT_TOOLTIP)
                .Add(nameof(MinBoost), Text.MIN_BOOST, Text.MIN_TOOLTIP)
                .Add(nameof(MaxBoost), Text.MAX_BOOST, Text.MAX_TOOLTIP)
                .Add(nameof(SulfurKg), Text.SULFUR, Text.SULFUR_TOOLTIP);
    }
}
