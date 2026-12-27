using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using Controller = ModularConduitPortController.Instance;
using Distributor = LaunchPadMaterialDistributor.Instance;

namespace Ovoni.Mods.PiTweak
{
    internal sealed class FuelPortConfig : ModularLaunchpadPortLiquidConfig
    {
        internal const string PortId = "OvoniRocketFuelPort";

        public override BuildingDef CreateBuildingDef() =>
            BaseModularLaunchpadPortConfig.CreateBaseLaunchpadPort(PortId, "conduit_port_liquid_loader_kanim",
                ConduitType.Liquid, true, 2, 2);

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag)
        {
            base.ConfigureBuildingTemplate(go, prefab_tag);
            // Keep the native connection and power checks. Never buffer fuel in cargo storage.
            go.GetComponent<ConduitConsumer>().capacityKG = 0f;
            go.GetComponent<KPrefabID>().prefabSpawnFn += UtilityColors.Tint;
        }
    }

    [HarmonyPatch(typeof(Distributor), nameof(Distributor.FillRocket))]
    internal static class FuelPort
    {
        private static bool Prepare() => DlcManager.IsExpansion1Active();

        // Use the platform's own linked-port loop and landing state. Include fuel in both the
        // port animation and the platform's transfer-complete signal without changing cargo filters.
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
        {
            var code = new List<CodeInstruction>(instructions);
            var complete = AccessTools.Field(typeof(LaunchPadMaterialDistributor), "fillComplete");
            int index = code.FindIndex(i => i.LoadsField(complete));
            if (index < 0 || !code[index + 1].IsLdloc())
                throw new InvalidOperationException("Missing rocket transfer flag");
            int transferring = code[index + 1].LocalIndex();
            var getter = AccessTools.PropertyGetter(typeof(RocketModuleCluster), nameof(RocketModuleCluster.CraftInterface));
            var setLoading = AccessTools.Method(typeof(Controller), nameof(Controller.SetLoading));
            var craft = generator.DeclareLocal(typeof(CraftModuleInterface));
            bool captured = false, patched = false;
            foreach (var instruction in code)
            {
                if (instruction.Calls(setLoading) && captured)
                {
                    yield return new CodeInstruction(OpCodes.Ldloc, craft);
                    yield return CodeInstruction.LoadLocal(transferring, true);
                    yield return CodeInstruction.Call(typeof(FuelPort), nameof(SetLoading));
                    patched = true;
                    continue;
                }
                yield return instruction;
                if (instruction.Calls(getter))
                {
                    yield return new CodeInstruction(OpCodes.Dup);
                    yield return new CodeInstruction(OpCodes.Stloc, craft);
                    captured = true;
                }
            }
            if (!patched) throw new InvalidOperationException("Missing rocket port loading call");
        }

        private static void SetLoading(Controller port, bool loading, CraftModuleInterface craft, ref bool transferring)
        {
            if (port.GetComponent<KPrefabID>().IsPrefabID(FuelPortConfig.PortId))
            {
                loading = port.operational.IsOperational && Fill(port.GetComponent<Building>().GetUtilityInputCell(), craft);
                transferring |= loading;
            }
            port.SetLoading(loading);
        }

        private static bool Fill(int cell, CraftModuleInterface craft)
        {
            var flow = Game.Instance.liquidConduitFlow;
            if (!flow.HasConduit(cell)) return false;
            var contents = flow.GetContents(cell);
            if (contents.mass <= 0f) return false;
            var engine = craft.GetEngine();
            var fuel = ElementLoader.FindElementByHash(contents.element);
            if (engine == null || !fuel.IsLiquid || !fuel.HasTag(engine.fuelTag)) return false;

            // Small petroleum engines carry their own FuelTank. Larger engines use separate modules.
            foreach (var module in craft.ClusterModules)
            {
                var tank = module.Get().GetComponent<FuelTank>();
                if (tank == null || tank.GetComponent<Building>().Def.InputConduitType != ConduitType.Liquid ||
                    (tank.FuelType.IsValid && !fuel.HasTag(tank.FuelType))) continue;
                float space = Mathf.Min(tank.storage.RemainingCapacity(),
                    Mathf.Min(tank.UserMaxCapacity, tank.MaxCapacity) - tank.AmountStored);
                if (space <= 0f) continue;
                var packet = flow.RemoveElement(cell, space);
                if (packet.mass <= 0f) return false;
                tank.storage.AddLiquid(packet.element, packet.mass, packet.temperature, packet.diseaseIdx,
                    packet.diseaseCount, do_disease_transfer: false);
                return true;
            }
            return false;
        }
    }
}
