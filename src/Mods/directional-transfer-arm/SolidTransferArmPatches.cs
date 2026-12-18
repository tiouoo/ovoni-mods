using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace Ovoni.Mods.DirectionalTransferArm
{
    [HarmonyPatch(typeof(SolidTransferArmConfig), nameof(SolidTransferArmConfig.DoPostConfigureComplete))]
    internal static class SolidTransferArmConfigPatch
    {
        private static void Postfix(GameObject go)
        {
            if (go.GetComponent<DirectionalTransferArmControl>() == null)
            {
                go.AddComponent<DirectionalTransferArmControl>();
            }
        }
    }

    [HarmonyPatch(typeof(SolidTransferArmConfig), "AddVisualizer")]
    internal static class SolidTransferArmPreviewPatch
    {
        private static void Postfix(GameObject prefab)
        {
            const int range = DirectionalTransferArmControl.DefaultRange;
            var visualizer = prefab.GetComponent<RangeVisualizer>();
            visualizer.RangeMin = new Vector2I(-range, -range);
            visualizer.RangeMax = new Vector2I(range, range);
        }
    }

    [HarmonyPatch(typeof(SolidTransferArm), "AsyncUpdate")]
    internal static class SolidTransferArmReachabilityPatch
    {
        // Both the change check and the cache rebuild must use the same predicate.
        // Keep the game's occupancy tracking, pickup search and IsCellReachable intact.
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
        {
            var settings = generator.DeclareLocal(typeof(DirectionalTransferArmControl));
            var original = AccessTools.Method(typeof(Grid), nameof(Grid.IsPhysicallyAccessible));
            yield return new CodeInstruction(OpCodes.Ldarg_0);
            yield return CodeInstruction.Call(typeof(DirectionalTransferArmControl), nameof(DirectionalTransferArmControl.Find));
            yield return new CodeInstruction(OpCodes.Stloc, settings);
            foreach (var instruction in instructions)
            {
                if (instruction.Calls(original))
                {
                    yield return new CodeInstruction(OpCodes.Ldloc, settings).MoveLabelsFrom(instruction);
                    yield return CodeInstruction.Call(typeof(SolidTransferArmReachabilityPatch), nameof(CanReach));
                }
                else
                {
                    yield return instruction;
                }
            }
        }

        private static bool CanReach(int x, int y, int targetX, int targetY, bool visible, DirectionalTransferArmControl settings)
        {
            return settings is null
                ? Grid.IsPhysicallyAccessible(x, y, targetX, targetY, visible)
                : settings.CanReach(x, y, targetX, targetY);
        }
    }
}
