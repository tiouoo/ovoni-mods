using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using static Ovoni.Mods.PiTweak.PiOptions;

namespace Ovoni.Mods.PiTweak
{
    [HarmonyPatch]
    internal static class Infrastructure
    {
        private const float Packet = 10000f, Capacity = 1000000f;

        // Temperature exchange runs before these callbacks. Their events damage the pipe
        // and empty its contents into the world, even when HP damage alone is disabled.
        [HarmonyPrefix, HarmonyPatch(typeof(ConduitFlow), nameof(ConduitFlow.FreezeConduitContents))]
        private static bool AllowCoolingTransition(ConduitFlow __instance) => AllowPhaseChange(__instance.conduitType);

        [HarmonyPrefix, HarmonyPatch(typeof(ConduitFlow), nameof(ConduitFlow.MeltConduitContents))]
        private static bool AllowHeatingTransition(ConduitFlow __instance) => AllowPhaseChange(__instance.conduitType);

        private static bool AllowPhaseChange(ConduitType type) =>
            !(type == ConduitType.Liquid && Active.PreventLiquidPipePhaseChange ||
              type == ConduitType.Gas && Active.PreventGasPipePhaseChange);

        [HarmonyTranspiler, HarmonyPatch(typeof(SolidConduitDispenser), "ConduitUpdate")]
        private static IEnumerable<CodeInstruction> Rails(IEnumerable<CodeInstruction> instructions)
        {
            foreach (var instruction in instructions)
            {
                if (Active.BigRails && instruction.opcode == OpCodes.Ldc_R4 &&
                    (float)instruction.operand == SolidConduitFlow.MAX_SOLID_MASS)
                    instruction.operand = Packet;
                yield return instruction;
            }
        }

        [HarmonyPrefix, HarmonyPatch(typeof(Storage), "OnSpawn")]
        private static void StorageSize(Storage __instance)
        {
            if (Active.BigStorage && __instance.fetchCategory != Storage.FetchCategory.Building &&
                __instance.GetComponent<CopyBuildingSettings>()?.copyGroupTag == GameTags.StorageLocker)
                __instance.capacityKg = System.Math.Max(Capacity, __instance.capacityKg);
            if (!Active.BigLiquids && !Active.BigGases) return;
            string id = __instance.PrefabID().Name;
            if ((id == LiquidReservoirConfig.ID && Active.BigLiquids) ||
                (id == GasReservoirConfig.ID && Active.BigGases))
            {
                __instance.capacityKg = System.Math.Max(Capacity, __instance.capacityKg);
                var consumer = __instance.GetComponent<ConduitConsumer>();
                if (consumer != null) consumer.capacityKG = __instance.capacityKg;
            }
        }

        [HarmonyPrefix, HarmonyPatch(typeof(Battery), "OnSpawn")]
        private static void Batteries(Battery __instance)
        {
            if (__instance.GetComponent<PowerTransformer>() != null) return;
            if (Active.BigBattery) __instance.capacity = System.Math.Max(100000000f, __instance.capacity);
            if (Active.NoLeak) __instance.joulesLostPerSecond = 0;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(ElectricalUtilityNetwork), nameof(ElectricalUtilityNetwork.UpdateOverloadTime))]
        private static void NoOverload(ref float watts_used)
        {
            if (Active.Unlimited) watts_used = 0;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(EnergyConsumer), nameof(EnergyConsumer.WattsUsed), MethodType.Getter)]
        private static void Draw(Building ___building, ref float __result)
        {
            if (Active.FreePower) __result = 0;
            if (__result <= 0f || !Active.LullabyPowerSaving || ___building?.Def?.PrefabID != EggIncubatorConfig.ID) return;

            // Use the same egg state as the singing chore, including after loading or swapping eggs.
            var egg = ___building.GetComponent<EggIncubator>()?.Occupant;
            if (egg != null && egg.GetSMI<IncubationMonitor.Instance>()?.HasSongBuff() == true)
                __result = 0f;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(EnergyGenerator), "OnSpawn")]
        private static void Fuel(EnergyGenerator __instance)
        {
            var inputs = __instance.formula.inputs;
            if (!Active.FreeGenerator || inputs == null) return;
            // The meter reads inputs[0]. Keep tags and capacities, change only this instance's rates.
            var copy = (EnergyGenerator.InputItem[])inputs.Clone();
            for (int i = 0; i < copy.Length; i++) copy[i].consumptionRate = 0f;
            __instance.formula.inputs = copy;
        }
    }
}
