namespace Ovoni.Mods.BetterWires
{
    public sealed class WireOptions : WireSettings<WireOptions>
    {
        protected override void OnSaved(WireOptions previous) => RefreshDescriptions();
    }
}
