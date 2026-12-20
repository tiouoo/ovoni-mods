using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Damage = STRINGS.BUILDINGS.DAMAGESOURCES;
using static Ovoni.Mods.PiTweak.PiOptions;

namespace Ovoni.Mods.PiTweak
{
    [HarmonyPatch]
    internal static class Buildings
    {
        [HarmonyPrefix, HarmonyPatch(typeof(BuildingHP), "OnDoBuildingDamage")]
        private static bool AllowDamage(BuildingHP __instance, object data)
        {
            bool solar = (Active.SolarSafe || Active.SolarHeat || Active.SolarImpact) &&
                __instance.GetComponent<SolarPanel>() != null;
            if (solar && Active.SolarSafe) return false;
            if (!(data is Boxed<BuildingHP.DamageSourceInfo> hit)) return true;
            string source = hit.value.source;
            if (source == Damage.COMET || source == Damage.MICROMETEORITE) return !Active.NoImpact && !(solar && Active.SolarImpact);
            if (source == Damage.CORROSIVE_ELEMENT) return !Active.NoCorrosion;
            bool cold = source == Damage.CONDUIT_CONTENTS_FROZE;
            if (cold || source == Damage.CONDUIT_CONTENTS_BOILED || source == Damage.BUILDING_OVERHEATED)
            {
                if (cold ? Active.NoCold : Active.NoHeat || solar && Active.SolarHeat) return false;
                ConduitType? type = __instance.GetComponent<Conduit>()?.ConduitType;
                return !(type == ConduitType.Gas && Active.GasPipe ||
                         type == ConduitType.Liquid && Active.LiquidPipe ||
                         Active.RailSafe && __instance.GetComponent<SolidConduit>() != null);
            }
            return !Active.NoEnvironment || source == Damage.MINION_DESTRUCTION ||
                source == Damage.CIRCUIT_OVERLOADED || source == Damage.LOGIC_CIRCUIT_OVERLOADED ||
                source == Damage.BAD_INPUT_ELEMENT;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(BuildingHP), nameof(BuildingHP.DoDamage))]
        private static bool DirectDamage(BuildingHP __instance) =>
            !Active.SolarSafe || __instance.GetComponent<SolarPanel>() == null;

        [HarmonyPrefix, HarmonyPatch(typeof(Floodable), "OnElementChanged")]
        private static bool Flood(Floodable __instance) =>
            !Active.DryBuildings || __instance.Def.PrefabID == UnderwaterCritterCondoConfig.ID;

        [HarmonyPrefix, HarmonyPatch(typeof(Comet), "DamageTiles")]
        private static bool Impact(int cell) =>
            Grid.Objects[cell, (int)ObjectLayer.FoundationTile] == null ? !Active.Terrain : !Active.NoImpact;

        [HarmonyPrefix, HarmonyPatch(typeof(Klei.AI.MeteorShowerEvent.StatesInstance), "DoBombardment")]
        private static bool Bombard() => !Active.Storm;

        // Keep the floor solid. Replace only its opacity bits on placement and cleanup.
        [HarmonyPostfix, HarmonyPatch(typeof(MakeBaseSolid), "ConvertToSolid")]
        private static void Transparent(MakeBaseSolid.Instance smi) => PanelCells(smi, true);

        [HarmonyPostfix, HarmonyPatch(typeof(MakeBaseSolid), "ConvertToVacuum")]
        private static void Clear(MakeBaseSolid.Instance smi) => PanelCells(smi, false);

        private static void PanelCells(MakeBaseSolid.Instance smi, bool place)
        {
            if (!Active.SolarClear || smi.buildingComplete == null || smi.GetComponent<SolarPanel>() == null) return;
            var building = smi.GetComponent<Building>();
            int origin = Grid.PosToCell(smi.gameObject);
            foreach (var offset in smi.def.solidOffsets)
            {
                int cell = Grid.OffsetCell(origin, building.GetRotatedOffset(offset));
                SimMessages.ClearCellProperties(cell, (byte)(Sim.Cell.Properties.Transparent | Sim.Cell.Properties.Opaque));
                if (place) SimMessages.SetCellProperties(cell, (byte)Sim.Cell.Properties.Transparent);
            }
        }

        // Read the debug flag only in the matching tool. Never toggle global debug mode.
        [HarmonyTranspiler, HarmonyPatch(typeof(BuildTool), "TryBuild")]
        private static IEnumerable<CodeInstruction> Build(IEnumerable<CodeInstruction> instructions) =>
            Instant(instructions, Active.FastBuild);

        [HarmonyTranspiler, HarmonyPatch(typeof(Deconstructable), nameof(Deconstructable.QueueDeconstruction), typeof(bool))]
        private static IEnumerable<CodeInstruction> Remove(IEnumerable<CodeInstruction> instructions) =>
            Instant(instructions, Active.FastRemove);

        private static IEnumerable<CodeInstruction> Instant(IEnumerable<CodeInstruction> instructions, bool enabled)
        {
            FieldInfo flag = AccessTools.Field(typeof(DebugHandler), nameof(DebugHandler.InstantBuildMode));
            foreach (var instruction in instructions)
            {
                if (enabled && instruction.LoadsField(flag))
                {
                    instruction.opcode = OpCodes.Ldc_I4_1;
                    instruction.operand = null;
                }
                yield return instruction;
            }
        }
    }
}
