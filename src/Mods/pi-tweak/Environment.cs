using HarmonyLib;
using Config = GeyserConfigurator.GeyserInstanceConfiguration;
using Shape = GeyserConfigurator.GeyserShape;
using static Ovoni.Mods.PiTweak.PiOptions;

namespace Ovoni.Mods.PiTweak
{
    [HarmonyPatch]
    internal static class WorldRules
    {
        [HarmonyPostfix, HarmonyPatch(typeof(ElementLoader), nameof(ElementLoader.Load))]
        private static void Phases()
        {
            // Targets are resolved after all DLC element tables are merged, before Sim.Element is built.
            foreach (Element element in ElementLoader.elements)
            {
                if (element.IsLiquid)
                {
                    if (Active.Freeze && element.lowTempTransition?.IsSolid == true) element.lowTemp = 0f;
                    if (Active.Boil && element.highTempTransition?.IsGas == true) element.highTemp = 10000f;
                    if (Active.Evaporate) element.offGasPercentage = 0f;
                }
                else if (element.IsGas && (Active.Liquefy && element.lowTempTransition?.IsLiquid == true ||
                                          Active.Condense && element.lowTempTransition?.IsSolid == true))
                    element.lowTemp = 0f;
            }
        }

        [HarmonyPrefix, HarmonyPatch(typeof(TimeOfDay), nameof(TimeOfDay.SetEclipse))]
        private static void Eclipse(ref bool eclipse)
        {
            if (Active.NoEclipse) eclipse = false;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(TimeOfDay), "UpdateSunlightIntensity")]
        private static void Daylight(ref float __result)
        {
            if (!Active.FixedSun) return;
            __result = Active.Sun / 100f;
            Game.Instance.currentFallbackSunlightIntensity = 80000f * __result;
            foreach (var world in ClusterManager.Instance.WorldContainers)
                world.currentSunlightIntensity = world.sunlight * __result;
        }

        private static (bool Awake, bool Flow) Rules(Config config)
        {
            var type = config.geyserType;
            if (type == null) return default;
            if (type.element == SimHashes.Steam) return (Active.SteamAwake, Active.SteamFlow);
            return type.shape switch
            {
                Shape.Molten => (Active.VolcanoAwake, Active.VolcanoFlow),
                Shape.Liquid => (Active.SpringAwake, Active.SpringFlow),
                Shape.Gas => (Active.VentAwake, Active.VentFlow),
                _ => default
            };
        }

        [HarmonyPostfix, HarmonyPatch(typeof(Config), nameof(Config.GetYearPercent))]
        private static void Season(Config __instance, ref float __result)
        {
            if (Rules(__instance).Awake) __result = 1f;
        }

        // Change phase durations, keeping the original eruption rate and pressure cutoff.
        [HarmonyPostfix, HarmonyPatch(typeof(Config), nameof(Config.GetOnDuration))]
        private static void Erupt(Config __instance, ref float __result)
        {
            if (Rules(__instance).Flow) __result = __instance.GetIterationLength();
        }

        [HarmonyPostfix, HarmonyPatch(typeof(Config), nameof(Config.GetOffDuration))]
        private static void Idle(Config __instance, ref float __result)
        {
            if (Rules(__instance).Flow) __result = 0f;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(Config), nameof(Config.GetEmitRate))]
        private static void Rate(Config __instance, ref float __result)
        {
            if (Rules(__instance).Flow && __instance.GetIterationPercent() > 0)
                __result /= __instance.GetIterationPercent();
        }

        [HarmonyPostfix, HarmonyPatch(typeof(Geyser), "OnSpawn")]
        private static void Refresh(Geyser __instance)
        {
            var control = __instance.GetComponent<EruptionControl>();
            if (control != null && control.Paused)
            {
                control.StopEruption();
                return;
            }
            var rules = Rules(__instance.configuration);
            if (rules.Awake || rules.Flow) __instance.AlterTime(__instance.timeShift);
        }
    }
}
