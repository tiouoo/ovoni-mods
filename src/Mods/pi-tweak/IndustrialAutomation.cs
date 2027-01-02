using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using static Ovoni.Mods.PiTweak.PiOptions;

namespace Ovoni.Mods.PiTweak
{
    [HarmonyPatch]
    internal static class IndustrialAutomation
    {
        internal static bool Available;
        private static readonly ConditionalWeakTable<ComplexFabricator, Func<float, float>> CoolantModifiers = new();

        // Match completed prefabs after Ronivan has configured its specialized fabricators.
        [HarmonyPostfix, HarmonyPatch(typeof(Assets), nameof(Assets.AddBuildingDef))]
        private static void Configure(BuildingDef def)
        {
            if (!Available) return;
            bool automate = def.PrefabID switch
            {
                "Chemical_AdvancedMetalRefinery" => Active.AutoAdvancedRefinery,
                "Chemical_SelectiveArcFurnace" => Active.AutoArcFurnace,
                "Metallurgy_PlasmaFurnace" => Active.AutoPlasmaFurnace,
                "Chemical_MixingUnit" => Active.AutoMixingUnit,
                "Chemical_AdvancedKiln" => Active.AutoAdvancedKiln,
                "CementMixer" => Active.AutoCementMixer,
                _ => false
            };
            if (!automate) return;
            var machine = def.BuildingComplete.GetComponent<ComplexFabricator>();
            if (machine == null) return;
            machine.duplicantOperated = false;
            machine.GetComponent<BuildingComplete>().isManuallyOperated = false;
        }

        // Automatic fabrication bypasses the operator's efficiency calculation. Reuse
        // the refinery's own coolant modifier, which it updates at the start of each order.
        [HarmonyPostfix, HarmonyPatch(typeof(LiquidCooledRefinery), "OnSpawn")]
        private static void BindCoolant(LiquidCooledRefinery __instance)
        {
            if (!Available || !Active.AutoAdvancedRefinery || __instance.duplicantOperated) return;
            var coolant = __instance.GetComponent("AdvRefinerySuperCoolantRequirement");
            if (coolant == null) return;
            var method = coolant.GetType().GetMethod("ApplyEfficiencyModifierChanges", new[] { typeof(float) });
            if (method?.ReturnType == typeof(float))
                CoolantModifiers.Add(__instance, (Func<float, float>)method.CreateDelegate(typeof(Func<float, float>), coolant));
        }

        [HarmonyPostfix, HarmonyPatch(typeof(ComplexFabricator), "ComputeWorkProgress")]
        private static void ApplyCoolant(ComplexFabricator __instance, ref float __result)
        {
            if (__instance is LiquidCooledRefinery && CoolantModifiers.TryGetValue(__instance, out var modifier))
                __result = modifier(__result);
        }
    }
}
