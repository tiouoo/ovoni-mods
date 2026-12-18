using HarmonyLib;

namespace Ovoni.Mods.BetterWires
{
    [HarmonyPatch(typeof(Wire), nameof(Wire.GetMaxWattageAsFloat))]
    internal static class WirePatch
    {
        internal static bool Disabled;

        private static bool Prefix(ref float __result)
        {
            if (Disabled)
                return true;

            __result = WireOptions.Instance.MaxWatts;
            return false;
        }
    }
}
