using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using static Ovoni.Mods.PiTweak.PiOptions;

namespace Ovoni.Mods.PiTweak
{
    [HarmonyPatch]
    internal static class Placement
    {
        [HarmonyPostfix, HarmonyPatch(typeof(BuildingDef), nameof(BuildingDef.PostProcess))]
        private static void Floors(BuildingDef __instance)
        {
            if (!Active.CleanFloor && !Active.NoInner && !Active.NoOuter && !Active.SortTrim) return;
            Trim(__instance.DecorBlockTileInfo);
            Trim(__instance.DecorPlaceBlockTileInfo);
        }

        private static void Trim(BlockTileDecorInfo info)
        {
            if (info == null || info.decor == null) return;
            for (int i = 0; i < info.decor.Length; i++)
            {
                ref var piece = ref info.decor[i];
                string name = piece.name ?? "";
                bool inner = name.StartsWith("inside_");
                if ((Active.NoInner && inner) || (Active.NoOuter && name.StartsWith("outside_")) ||
                    (Active.CleanFloor && (name == "tops" || name == "bottoms")))
                    piece.variants = null;
                if (Active.SortTrim)
                    piece.sortOrder = inner ? -2 : name.StartsWith("top") ? 1 : 0;
            }
        }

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

        [HarmonyPostfix, HarmonyPatch(typeof(CrownMouldingConfig), nameof(CrownMouldingConfig.CreateBuildingDef))]
        private static void Crown(BuildingDef __result) => Moulding(__result);

        [HarmonyPostfix, HarmonyPatch(typeof(CornerMouldingConfig), nameof(CornerMouldingConfig.CreateBuildingDef))]
        private static void Corner(BuildingDef __result) => Moulding(__result);

        private static void Moulding(BuildingDef def)
        {
            if (!Active.MouldingOverlap) return;
            def.ObjectLayer = ObjectLayer.Canvases;
            def.SceneLayer = Grid.SceneLayer.BuildingFront;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(CrownMouldingConfig), nameof(CrownMouldingConfig.ConfigureBuildingTemplate))]
        private static void CrownNeighbours(UnityEngine.GameObject __0)
        {
            // Adjacent trim must look for its neighbours on the same layer it occupies.
            if (Active.MouldingOverlap) __0.GetComponent<AnimTileable>().objectLayer = ObjectLayer.Canvases;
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

    [HarmonyPatch]
    internal static class MouldingRooms
    {
        private static bool Prepare() => Active.MouldingOverlap;

        // The game watches Building and Backwall. Changes to the separate trim layer must
        // also invalidate the room, including removal when the new grid value is null.
        [HarmonyPostfix, HarmonyPatch(typeof(RoomProber), MethodType.Constructor)]
        private static void WatchLayer(RoomProber __instance)
        {
            var partitioner = GameScenePartitioner.Instance;
            partitioner.AddGlobalLayerListener(partitioner.objectLayers[(int)ObjectLayer.Canvases],
                __instance.TriggerBuildingChangedEvent);
        }

        // Keep the normal occupant of each cell and include finished trim before room classification.
        [HarmonyPrefix, HarmonyPatch(typeof(RoomProber), "CreateRoom")]
        private static void IncludeMouldings(CavityInfo cavity)
        {
            foreach (int cell in cavity.cells)
            {
                var go = Grid.Objects[cell, (int)ObjectLayer.Canvases];
                if (go == null) continue;
                var id = go.GetComponent<KPrefabID>();
                if (id != null && (id.IsPrefabID(CrownMouldingConfig.ID) || id.IsPrefabID(CornerMouldingConfig.ID)) &&
                    id.HasTag(GameTags.RoomProberBuilding) && !cavity.buildings.Contains(id))
                    cavity.AddBuilding(id);
            }
        }
    }

    [HarmonyPatch]
    internal static class TubeEntrancePlacement
    {
        private const ObjectLayer Layer = ObjectLayer.TravelTubeConnection;

        private static bool Prepare() => Active.TubeEntranceOverlap;

        [HarmonyPostfix, HarmonyPatch(typeof(TravelTubeEntranceConfig), nameof(TravelTubeEntranceConfig.CreateBuildingDef))]
        private static void Entrance(BuildingDef __result)
        {
            __result.ObjectLayer = Layer;
            __result.SceneLayer = Grid.SceneLayer.BuildingFront;
        }

        [HarmonyTranspiler, HarmonyPatch(typeof(TubeTransitionLayer), "GetEntrance")]
        private static IEnumerable<CodeInstruction> Enter(IEnumerable<CodeInstruction> code) => Lookup(code);

        [HarmonyTranspiler, HarmonyPatch(typeof(TubeTraveller.Instance), "ReserveEntrances")]
        private static IEnumerable<CodeInstruction> Reserve(IEnumerable<CodeInstruction> code) => Lookup(code);

        // Both navigation paths read Grid.Objects[cell, Building] instead of the building definition.
        private static IEnumerable<CodeInstruction> Lookup(IEnumerable<CodeInstruction> code)
        {
            var getter = AccessTools.PropertyGetter(typeof(Grid.ObjectLayerIndexer), "Item");
            return new CodeMatcher(code)
                .MatchStartForward(new CodeMatch(i => i.LoadsConstant((int)ObjectLayer.Building)),
                    new CodeMatch(i => i.Calls(getter)))
                .ThrowIfInvalid("Transit Tube Access lookup not found")
                .SetAndAdvance(OpCodes.Ldc_I4, (int)Layer)
                .InstructionEnumeration();
        }
    }

    // Covered backwalls occupy InteriorWall. At equal depth the renderer breaks ties
    // by animation batch ID, which can change between loads and across wall cells.
    [HarmonyPatch]
    internal static class PaintingLayers
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(CanvasConfig), nameof(CanvasConfig.CreateBuildingDef));
            yield return AccessTools.Method(typeof(CanvasWideConfig), nameof(CanvasWideConfig.CreateBuildingDef));
            yield return AccessTools.Method(typeof(CanvasTallConfig), nameof(CanvasTallConfig.CreateBuildingDef));
        }

        private static void Postfix(BuildingDef __result)
        {
            if ((Active.DrywallCover || Active.PlateCover) && __result.SceneLayer == Grid.SceneLayer.InteriorWall)
                __result.SceneLayer = Grid.SceneLayer.BuildingBack;
        }
    }
}
