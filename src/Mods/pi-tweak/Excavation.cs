using HarmonyLib;
using UnityEngine;
using static Ovoni.Mods.PiTweak.PiOptions;

namespace Ovoni.Mods.PiTweak
{
    [HarmonyPatch]
    internal static class Excavation
    {
        [HarmonyPrefix, HarmonyPatch(typeof(DigTool), nameof(DigTool.PlaceDig))]
        private static bool Behind(int cell, ref GameObject __result)
        {
            if (!Active.DigWalls || !Grid.Solid[cell] || !BackwallManager.HasBackwall(cell) ||
                !DigTool.Instance.IsActiveLayer(ToolParameterMenu.FILTERLAYERS.NATURALBACKWALL)) return true;
            __result = Mark(cell, Diggable.DiggableType.Backwall);
            return false;
        }

        private static GameObject Mark(int cell, Diggable.DiggableType type)
        {
            var existing = Diggable.GetDiggable(cell);
            if (existing != null)
            {
                existing.SetDigTypeFlags((int)type, true);
                return existing.gameObject;
            }
            for (int layer = 0; layer < (int)ObjectLayer.NumLayers; layer++)
            {
                var obj = Grid.Objects[cell, layer];
                if (obj != null && obj.GetComponent<Constructable>() != null) return null;
            }
            var marker = Util.KInstantiate(Assets.GetPrefab("DigPlacer"));
            marker.GetComponent<Diggable>().digTypeFlags = (int)type;
            marker.transform.SetPosition(Grid.CellToPosCBC(cell, Grid.SceneLayer.FXFront));
            Grid.Objects[cell, (int)ObjectLayer.DigPlacer] = marker;
            marker.SetActive(true);
            return marker;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(UnstableGroundManager), "RemoveFromPending")]
        private static void Land(int cell)
        {
            if (!Active.DigFallen || !Grid.IsValidBuildingCell(cell) || Grid.Visible[cell] == 0 ||
                Grid.Foundation[cell] || Diggable.GetDiggable(cell) != null) return;
            SimHashes id = Grid.Element[cell].id;
            if (id == SimHashes.Sand || id == SimHashes.Snow) Mark(cell, Diggable.DiggableType.Tile);
        }

        [HarmonyPostfix, HarmonyPatch(typeof(Diggable), nameof(Diggable.AllowImpenetrableCells))]
        private static void Permit(Diggable __instance, ref bool __result)
        {
            if (Active.DigNeutronium && __instance.GetTargetElement().id == SimHashes.Unobtanium)
                __result = true;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(Diggable), "OnSolidChanged")]
        private static void Perk(Diggable __instance)
        {
            if (!Active.DigNeutronium || __instance.chore == null ||
                __instance.GetTargetElement().id != SimHashes.Unobtanium) return;
            var perk = Db.Get().SkillPerks.CanDigUnobtanium;
            __instance.chore.GetPreconditions().RemoveAll(p => ReferenceEquals(p.data, perk));
        }

        [HarmonyPostfix, HarmonyPatch(typeof(Diggable), nameof(Diggable.Undiggable))]
        private static void Color(Element e, ref bool __result)
        {
            if (Active.DigNeutronium && e.id == SimHashes.Unobtanium) __result = false;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(Diggable), "GetApproximateDigTime", typeof(Diggable.DigTargetInfo))]
        private static void Time(Diggable.DigTargetInfo digTargetInfo, ref float __result)
        {
            if (Active.DigNeutronium && digTargetInfo.element.id == SimHashes.Unobtanium)
                __result = 40f;
        }
    }
}
