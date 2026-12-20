using HarmonyLib;
using static Ovoni.Mods.PiTweak.PiOptions;

namespace Ovoni.Mods.PiTweak
{
    [HarmonyPatch]
    internal static class Placement
    {
        [HarmonyPostfix, HarmonyPatch(typeof(JuicerConfig), nameof(JuicerConfig.CreateBuildingDef))]
        private static void Juicer(BuildingDef __result)
        {
            if (!Active.SmallJuicer) return;
            __result.HeightInCells = 3;
            __result.GenerateOffsets();
        }

        [HarmonyPostfix, HarmonyPatch(typeof(TravelTubeConfig), nameof(TravelTubeConfig.CreateBuildingDef))]
        private static void Tubes(BuildingDef __result)
        {
            if (!Active.TubeLayers) return;
            __result.BuildLocationRule = BuildLocationRule.Anywhere;
            __result.ObjectLayer = ObjectLayer.TravelTube;
            __result.SceneLayer = Grid.SceneLayer.TileFront;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(UtilityNetworkTubesManager), nameof(UtilityNetworkTubesManager.CanAddConnection))]
        private static bool Turns(ref bool __result, ref string fail_reason)
        {
            if (!Active.TubeTurns) return true;
            fail_reason = "";
            __result = true;
            return false;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(ExteriorWallConfig), nameof(ExteriorWallConfig.CreateBuildingDef))]
        private static void Walls(BuildingDef __result)
        {
            if (Active.DrywallCover) __result.SceneLayer = Grid.SceneLayer.InteriorWall;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(ThermalBlockConfig), nameof(ThermalBlockConfig.CreateBuildingDef))]
        private static void Plates(BuildingDef __result)
        {
            if (Active.PlateCover) __result.SceneLayer = Grid.SceneLayer.InteriorWall;
        }
    }
}
