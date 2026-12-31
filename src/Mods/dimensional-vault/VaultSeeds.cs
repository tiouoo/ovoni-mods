using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace Ovoni.Mods.DimensionalVault
{
    // The planter lists units, then independently checks that a matching seed exists.
    [HarmonyPatch(typeof(ReceptacleSideScreen), "GetAvailableAmount")]
    internal static class VaultReceptacleAmount
    {
        private static void Postfix(SingleEntityReceptacle ___targetReceptacle, bool ___ALLOW_ORDER_IGNORING_WOLRD_NEED,
            Tag tag, ref float __result)
        {
            // The other branch already calls WorldInventory.GetAmount.
            if (___ALLOW_ORDER_IGNORING_WOLRD_NEED && VaultInventory.Live != null)
                __result += VaultInventory.Live.SharedAmount(___targetReceptacle.GetMyWorld(), tag, true);
        }
    }

    [HarmonyPatch(typeof(WorldInventory), nameof(WorldInventory.GetCountWithAdditionalTag))]
    internal static class VaultSeedCount
    {
        private static void Postfix(WorldInventory __instance, Tag tag, Tag additionalTag, bool includeRelatedWorlds,
            ref int __result)
        {
            if (!Game.IsOnMainThread() || VaultInventory.Live == null ||
                VaultInventory.Live.Stacks(tag).Count == 0 || !Assets.GetPrefab(tag).TryGetComponent<PlantableSeed>(out _)) return;
            __result += Mathf.FloorToInt(VaultInventory.Live.SeedAmount(__instance.WorldContainer, tag,
                additionalTag, includeRelatedWorlds));
        }
    }

    [HarmonyPatch(typeof(PlanterSideScreen), "RefreshSubspeciesToggles")]
    internal static class VaultSeedVariants
    {
        private static float Available(SingleEntityReceptacle plot, Tag seed, Tag subspecies)
        {
            if (VaultInventory.Live == null) return 0;
            var world = plot.GetMyWorld();
            return VaultInventory.Live.SeedAmount(world, seed, subspecies, world.IsModuleInterior);
        }

        // Start each subspecies counter with the available vault units. Leave the
        // game's local pickup list, discovery checks and toggle states intact.
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var value = AccessTools.PropertyGetter(typeof(KeyValuePair<GameObject, Tag>), "Value");
            var matcher = new CodeMatcher(instructions).MatchStartForward(
                new CodeMatch(OpCodes.Ldc_R4, 0f), new CodeMatch(i => i.IsStloc()),
                new CodeMatch(OpCodes.Ldsfld), new CodeMatch(i => i.opcode == OpCodes.Ldloca_S || i.opcode == OpCodes.Ldloca),
                new CodeMatch(i => i.Calls(value)))
                .ThrowIfInvalid("Planter subspecies counter not found");
            var toggle = matcher.InstructionAt(3).Clone();
            return matcher.RemoveInstruction().Insert(
                new CodeInstruction(OpCodes.Ldarg_0), CodeInstruction.LoadField(typeof(ReceptacleSideScreen), "targetReceptacle"),
                new CodeInstruction(OpCodes.Ldarg_0), CodeInstruction.LoadField(typeof(ReceptacleSideScreen), "selectedDepositObjectTag"),
                toggle, new CodeInstruction(OpCodes.Call, value), CodeInstruction.Call(typeof(VaultSeedVariants), nameof(Available)))
                .InstructionEnumeration();
        }
    }
}
