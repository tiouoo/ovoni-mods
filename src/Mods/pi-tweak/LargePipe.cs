using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using static Ovoni.Mods.PiTweak.PiOptions;

namespace Ovoni.Mods.PiTweak
{
    internal sealed class LargePipe : IBuildingConfig
    {
        private static readonly Dictionary<string, LargePipe> Variants = new LargePipe[]
        {
            new("OvoniLargeLiquidPipe", ConduitType.Liquid, LiquidConduitConfig.ID, new LiquidConduitConfig()),
            new("OvoniLargeInsulatedLiquidPipe", ConduitType.Liquid, InsulatedLiquidConduitConfig.ID, new InsulatedLiquidConduitConfig()),
            new("OvoniLargeRadiantLiquidPipe", ConduitType.Liquid, LiquidConduitRadiantConfig.ID, new LiquidConduitRadiantConfig()),
            new("OvoniLargeGasPipe", ConduitType.Gas, GasConduitConfig.ID, new GasConduitConfig()),
            new("OvoniLargeInsulatedGasPipe", ConduitType.Gas, InsulatedGasConduitConfig.ID, new InsulatedGasConduitConfig()),
            new("OvoniLargeRadiantGasPipe", ConduitType.Gas, GasConduitRadiantConfig.ID, new GasConduitRadiantConfig())
        }.ToDictionary(config => config.id);

        private readonly string id;
        private readonly ConduitType type;
        private readonly string original;
        private readonly IBuildingConfig pipe;

        private LargePipe(string id, ConduitType type, string original, IBuildingConfig pipe)
        {
            this.id = id;
            this.type = type;
            this.original = original;
            this.pipe = pipe;
        }

        internal static ConduitType TypeOf(string id) =>
            Variants.TryGetValue(id, out var config) ? config.type : ConduitType.None;

        internal static void Register()
        {
            foreach (var config in Variants.Values)
            {
                bool liquid = config.type == ConduitType.Liquid;
                int capacity = liquid ? Active.LiquidPacket : Active.GasPacket;
                Construction.Declare(config.id, PiStrings.LargePipeName(config.original), PiStrings.LargePipeTip(capacity),
                    liquid ? "Plumbing" : "HVAC", config.original, Active.BigPipes);
                BuildingConfigManager.Instance.RegisterBuilding(config);
            }
        }

        internal static void RegisterResearch(Database.Techs techs)
        {
            foreach (var config in Variants.Values)
                techs.TryGetTechForTechItem(config.original)?.AddUnlockedItemIDs(config.id);
        }

        public override BuildingDef CreateBuildingDef()
        {
            // Each call builds a fresh definition. Keep the native layers, replacement tags and drag tool.
            var def = pipe.CreateBuildingDef();
            def.name = def.PrefabID = id;
            def.InitDef();
            GeneratedBuildings.RegisterWithOverlay(type == ConduitType.Liquid ? OverlayScreen.LiquidVentIDs : OverlayScreen.GasVentIDs, id);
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
            switch (LargePipe.TypeOf(conduit_go.PrefabID().Name))
            {
                case ConduitType.Liquid: LiquidCells.Add(cell); break;
                case ConduitType.Gas: GasCells.Add(cell); break;
            }
        }

        internal static bool IsLarge(ConduitType type, int cell) => type switch
        {
            ConduitType.Gas => GasCells.Contains(cell),
            ConduitType.Liquid => LiquidCells.Contains(cell),
            _ => false
        };

        internal static float Limit(float standard, ConduitFlow flow, int cell) =>
            LimitAt(standard, flow.conduitType, cell);

        internal static float LimitAt(float standard, ConduitType type, int cell)
        {
            if (!IsLarge(type, cell)) return standard;
            return type == ConduitType.Gas ? Active.GasPacket : Active.LiquidPacket;
        }
    }

    internal static class RonivanPipes
    {
        internal static void Install(Harmony harmony, IEnumerable<Assembly> assemblies)
        {
            const string root = "RonivansLegacy_ChemicalProcessing.";
            foreach (var assembly in assemblies)
            {
                var registration = assembly.GetType(root + "Content.Scripts.HighPressureConduitRegistration");
                var lookup = registration?.GetMethod("GetMaxConduitCapacityAt",
                    new[] { typeof(int), typeof(ConduitType), typeof(bool) });
                if (lookup == null || !lookup.IsStatic || lookup.ReturnType != typeof(float)) continue;
                harmony.Patch(lookup, postfix: new HarmonyMethod(typeof(RonivanPipes), nameof(ReceiverLimit)));

                var flow = assembly.GetType(root + "Patches.HPA.ConduitFlow_Patches");
                var damage = flow?.GetMethod("DoOverpressureDamageAtCell", BindingFlags.Static | BindingFlags.NonPublic,
                    null, new[] { typeof(ConduitFlow), typeof(ConduitFlow.GridNode), typeof(int) }, null);
                if (damage?.ReturnType == typeof(void))
                    harmony.Patch(damage, prefix: new HarmonyMethod(typeof(RonivanPipes), nameof(CheckPressure)));
                return;
            }
        }

        private static void ReceiverLimit(int cell, ConduitType type, bool isBridge, ref float __result)
        {
            if (!isBridge) __result = PipeCells.LimitAt(__result, type, cell);
        }

        // HPA checks the whole upstream packet after UpdateConduit has already metered the
        // transfer. A large pipe keeps the excess upstream, even at a standard pipe boundary.
        private static bool CheckPressure(ConduitFlow conduitFlow, ConduitFlow.GridNode sender) =>
            !PipeCells.IsLarge(conduitFlow.conduitType, conduitFlow.soaInfo.GetCell(sender.conduitIdx));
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
