using Ovoni.Options;

namespace Ovoni.Mods.UnlimitedMop
{
    public sealed class MopOptions : OvoniOptions<MopOptions>
    {
        private const int MinKg = 0, MaxKg = 10000;
        private int amountKg = 20;
        private int limitKg;

        [Option(MinKg, MaxKg)]
        public int AmountKg
        {
            get => amountKg;
            set => amountKg = Clamp(value, MinKg, MaxKg);
        }

        [Option(MinKg, MaxKg)]
        public int LimitKg
        {
            get => limitKg;
            set => limitKg = Clamp(value, MinKg, MaxKg);
        }

        // Both the drag tool and existing errands check this field.
        internal void ApplyLimit() => MopTool.maxMopAmt = LimitKg == 0 ? float.MaxValue : LimitKg;

        protected override void OnSaved(MopOptions previous) => ApplyLimit();
    }
}
