using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Ovoni.Mods.DimensionalVault
{
    // Build Liquid & Gas replaces the material selector's inventory count with a
    // fresh scan of physical containers. The same scan drives placement and site status.
    internal static class VaultBuildLiquid
    {
        internal static void Install(Harmony harmony, IEnumerable<Assembly> assemblies)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
            foreach (var assembly in assemblies)
            {
                var stock = assembly.GetType("BuildLiquid.FreshStock");
                if (stock == null) continue;
                var total = stock.GetMethod("Total", flags, null, new[] { typeof(WorldInventory), typeof(Tag) }, null);
                var available = stock.GetMethod("Available", flags, null, new[] { typeof(WorldContainer), typeof(Tag) }, null);
                if (total?.ReturnType != typeof(float) || available?.ReturnType != typeof(float)) continue;

                harmony.Patch(total, postfix: new HarmonyMethod(typeof(VaultBuildLiquid), nameof(CountWorld)));
                harmony.Patch(available,
                    prefix: new HarmonyMethod(typeof(VaultBuildLiquid), nameof(BeginCount)),
                    postfix: new HarmonyMethod(typeof(VaultBuildLiquid), nameof(CountRelated)),
                    finalizer: new HarmonyMethod(typeof(VaultBuildLiquid), nameof(EndCount)));
                return;
            }
        }

        // Available sums max(0, Total - needs) per world. Track the unmet part of
        // those reservations and apply it once to the shared parent/rocket supply.
        [ThreadStatic] private static float? unmet;

        private static void BeginCount(out float? __state)
        {
            __state = unmet;
            unmet = 0f;
        }

        private static void CountWorld(WorldInventory __0, Tag __1, ref float __result)
        {
            var inventory = VaultInventory.ForAmounts;
            if (inventory == null) return;
            var world = __0.WorldContainer;
            if (unmet.HasValue)
            {
                if (world.materialNeeds.TryGetValue(__1, out float need))
                    unmet += Mathf.Max(0, need - __result);
                return;
            }
            __result += inventory.FluidAmount(world, __1, false);
        }

        private static void CountRelated(WorldContainer __0, Tag __1, ref float __result)
        {
            var inventory = VaultInventory.ForAmounts;
            if (inventory == null) return;
            __result += Mathf.Max(0, inventory.FluidAmount(__0, __1, true) - unmet.GetValueOrDefault());
        }

        private static void EndCount(float? __state) => unmet = __state;
    }
}
