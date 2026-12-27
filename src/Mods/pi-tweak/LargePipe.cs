using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using static Ovoni.Mods.PiTweak.PiOptions;

namespace Ovoni.Mods.PiTweak
{
    internal sealed class LargePipe : IBuildingConfig
    {
        internal const string Liquid = "OvoniLargeLiquidPipe", Gas = "OvoniLargeGasPipe";
        private readonly string id;
        private readonly IBuildingConfig pipe;

        private LargePipe(string id, IBuildingConfig pipe)
        {
            this.id = id;
            this.pipe = pipe;
        }

        internal static void Register()
        {
            Construction.Declare(Liquid, PiStrings.LargeLiquid, PiStrings.LargePipeTip(Active.LiquidPacket),
                "Plumbing", LiquidConduitConfig.ID, Active.BigPipes);
            Construction.Declare(Gas, PiStrings.LargeGas, PiStrings.LargePipeTip(Active.GasPacket),
                "HVAC", GasConduitConfig.ID, Active.BigPipes);
            BuildingConfigManager.Instance.RegisterBuilding(new LargePipe(Liquid, new LiquidConduitConfig()));
            BuildingConfigManager.Instance.RegisterBuilding(new LargePipe(Gas, new GasConduitConfig()));
        }

        public override BuildingDef CreateBuildingDef()
        {
            // Each call builds a fresh definition. Keep the native layers, replacement tags and drag tool.
            var def = pipe.CreateBuildingDef();
            def.name = def.PrefabID = id;
            def.InitDef();
            GeneratedBuildings.RegisterWithOverlay(id == Liquid ? OverlayScreen.LiquidVentIDs : OverlayScreen.GasVentIDs, id);
            return def;
        }

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag) =>
            pipe.ConfigureBuildingTemplate(go, prefab_tag);
        public override void DoPostConfigureUnderConstruction(GameObject go) => pipe.DoPostConfigureUnderConstruction(go);
        public override void DoPostConfigureComplete(GameObject go)
        {
            pipe.DoPostConfigureComplete(go);
            go.GetComponent<KPrefabID>().prefabSpawnFn += UtilityColors.Tint;
        }
    }

    [HarmonyPatch]
    internal static class PipeCells
    {
        // Network rebuilds run on the main thread. Flow jobs only read the resulting cell sets.
        private static readonly HashSet<int> LiquidCells = new(), GasCells = new();

        [HarmonyPostfix, HarmonyPatch(typeof(ConduitFlow.SOAInfo), nameof(ConduitFlow.SOAInfo.Clear))]
        private static void Clear(ConduitFlow manager) =>
            (manager.conduitType == ConduitType.Liquid ? LiquidCells : GasCells).Clear();

        [HarmonyPostfix, HarmonyPatch(typeof(ConduitFlow.SOAInfo), nameof(ConduitFlow.SOAInfo.AddConduit))]
        private static void Track(GameObject conduit_go, int cell)
        {
            switch (conduit_go.PrefabID().Name)
            {
                case LargePipe.Liquid: LiquidCells.Add(cell); break;
                case LargePipe.Gas: GasCells.Add(cell); break;
            }
        }

        internal static float Limit(float standard, ConduitFlow flow, int cell)
        {
            if (flow.conduitType == ConduitType.Liquid)
                return LiquidCells.Contains(cell) ? Active.LiquidPacket : standard;
            return GasCells.Contains(cell) ? Active.GasPacket : standard;
        }
    }

    [HarmonyPatch]
    internal static class PipeCapacity
    {
        // Save contents are read before buildings are spawned. Preserve legacy packets and let
        // overfilled segments drain, even when upgrading from the old global capacity option.
        private static float SavedLimit(float standard) => Math.Max(standard, MaxPacket);

        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(ConduitFlow), "UpdateConduit");
            yield return AccessTools.Method(typeof(ConduitFlow), nameof(ConduitFlow.AddElement));
            yield return AccessTools.Method(typeof(ConduitFlow), nameof(ConduitFlow.IsConduitFull));
            yield return AccessTools.Method(typeof(ConduitFlow), "OnDeserialized");
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            var max = AccessTools.Field(typeof(ConduitFlow), "MaxMass");
            var getCell = AccessTools.Method(typeof(ConduitFlow.SOAInfo), nameof(ConduitFlow.SOAInfo.GetCell));
            CodeInstruction cell = original.Name == "UpdateConduit" ? null : new CodeInstruction(OpCodes.Ldarg_1);
            bool nextCell = false, patched = false;
            foreach (var instruction in instructions)
            {
                // In UpdateConduit the last GetCell before GetEffectiveCapacity is the destination.
                if (nextCell && instruction.IsStloc()) cell = CodeInstruction.LoadLocal(instruction.LocalIndex());
                nextCell = instruction.Calls(getCell);
                yield return instruction;
                if (!instruction.LoadsField(max)) continue;
                if (original.Name == "OnDeserialized")
                    yield return CodeInstruction.Call(typeof(PipeCapacity), nameof(SavedLimit));
                else
                {
                    if (cell == null) throw new InvalidOperationException("Missing destination cell in " + original);
                    yield return new CodeInstruction(OpCodes.Ldarg_0);
                    yield return cell;
                    yield return CodeInstruction.Call(typeof(PipeCells), nameof(PipeCells.Limit));
                }
                patched = true;
            }
            if (!patched) throw new InvalidOperationException("Missing conduit capacity in " + original);
        }
    }
}
