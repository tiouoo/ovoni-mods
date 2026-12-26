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
            var code = new List<CodeInstruction>(instructions);
            // Skip only the two reach loops. Still visit both pickup layers every tick.
            // If the game's layout changes, keep the ordinary change check.
            var coordinate = typeof(int).MakeByRefType();
            var cellToXY = AccessTools.Method(typeof(Grid), nameof(Grid.CellToXY),
                new[] { typeof(int), coordinate, coordinate });
            int init = code.FindIndex(i => i.Calls(cellToXY));
            var pickups = AccessTools.Field(typeof(SolidTransferArm), "pickupables");
            int scan = code.FindIndex(i => i.LoadsField(pickups)) - 1;
            bool reusable = init >= 0 && scan > init + 3 && scan + 2 < code.Count &&
                code[init + 1].opcode == OpCodes.Ldc_I4_0 && code[init + 2].opcode == OpCodes.Stloc_2 &&
                code[scan].opcode == OpCodes.Ldarg_0 &&
                code[scan + 2].Calls(AccessTools.Method(typeof(List<Pickupable>), nameof(List<Pickupable>.Clear)));
            var scanLabel = generator.DefineLabel();
            if (reusable)
                code[scan].labels.Add(scanLabel);
            yield return new CodeInstruction(OpCodes.Ldarg_0);
            yield return CodeInstruction.Call(typeof(DirectionalTransferArmControl), nameof(DirectionalTransferArmControl.Find));
            yield return new CodeInstruction(OpCodes.Stloc, settings);
            for (int i = 0; i < code.Count; i++)
            {
                var instruction = code[i];
                if (reusable && i == init + 3)
                {
                    yield return new CodeInstruction(OpCodes.Ldloc, settings);
                    yield return new CodeInstruction(OpCodes.Ldarg_0);
                    yield return CodeInstruction.LoadField(typeof(SolidTransferArm), "gameCell");
                    yield return CodeInstruction.Call(typeof(SolidTransferArmReachabilityPatch), nameof(Reuse));
                    yield return new CodeInstruction(OpCodes.Brtrue, scanLabel);
                }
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

        private static bool Reuse(DirectionalTransferArmControl settings, int cell) =>
            settings is not null && settings.CanReuseReach(cell);

        private static bool CanReach(int x, int y, int targetX, int targetY, bool visible, DirectionalTransferArmControl settings)
        {
            return settings is null
                ? Grid.IsPhysicallyAccessible(x, y, targetX, targetY, visible)
                : settings.CanReach(x, y, targetX, targetY);
        }
    }
}
