using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace Ovoni.Mods.BetterWires
{
    [HarmonyPatch(typeof(Wire), nameof(Wire.GetMaxWattageAsFloat))]
    internal static class WirePatch
    {
        internal static System.Func<Wire.WattageRating, bool, int> Capacity;

        // Only the active owner rewrites the two network methods.
        internal static void Install(Harmony harmony, System.Func<Wire.WattageRating, bool, int> capacity)
        {
            Capacity = capacity;
            var transpiler = new HarmonyMethod(typeof(NetworkPatch), nameof(NetworkPatch.Transpiler));
            foreach (MethodBase target in NetworkPatch.TargetMethods())
                harmony.Patch(target, transpiler: transpiler);
        }

        private static bool Prefix(Wire.WattageRating rating, ref float __result)
        {
            if (Capacity == null)
                return true;

            int watts = Capacity(rating, false);
            if (watts == 0)
                return true;

            __result = watts;
            return false;
        }
    }

    internal static class NetworkPatch
    {
        internal static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(ElectricalUtilityNetwork), nameof(ElectricalUtilityNetwork.GetMaxSafeWattage));
            yield return AccessTools.Method(typeof(ElectricalUtilityNetwork), nameof(ElectricalUtilityNetwork.UpdateOverloadTime));
        }

        internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            // Both loops load the current wire and bridge groups before looking up their shared rating.
            // UpdateOverloadTime also has earlier locals for the final damage candidates.
            var locals = original.GetMethodBody().LocalVariables;
            int wires = locals.Last(local => local.LocalType == typeof(List<Wire>)).LocalIndex;
            int bridges = locals.Last(local => local.LocalType == typeof(List<WireUtilityNetworkLink>)).LocalIndex;
            MethodInfo lookup = AccessTools.Method(typeof(Wire), nameof(Wire.GetMaxWattageAsFloat));
            foreach (CodeInstruction instruction in instructions)
            {
                if (instruction.Calls(lookup))
                {
                    yield return CodeInstruction.LoadLocal(wires, true);
                    yield return CodeInstruction.LoadLocal(bridges, true);
                    yield return CodeInstruction.Call(typeof(NetworkPatch), nameof(GroupCapacity));
                }
                else
                    yield return instruction;
            }
        }

        private static float GroupCapacity(Wire.WattageRating rating, ref List<Wire> wires,
            ref List<WireUtilityNetworkLink> bridges)
        {
            if (WirePatch.Capacity == null)
                return Wire.GetMaxWattageAsFloat(rating);

            int wireWatts = WirePatch.Capacity(rating, false);
            if (wireWatts == 0)
                return Wire.GetMaxWattageAsFloat(rating);
            if (bridges == null || bridges.Count == 0)
                return wireWatts;

            int bridgeWatts = WirePatch.Capacity(rating, true);

            // Exclude the stronger type from damage selection without changing the network lists.
            if (wires == null || wires.Count == 0 || bridgeWatts < wireWatts)
            {
                wires = null;
                return bridgeWatts;
            }

            if (wireWatts < bridgeWatts)
                bridges = null;
            return wireWatts;
        }
    }
}
