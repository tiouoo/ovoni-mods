using HarmonyLib;
using Klei.Input;
using UnityEngine;
using FilterState = ToolParameterMenu.ToggleState;
using static Ovoni.Mods.PiTweak.PiOptions;
using static ToolParameterMenu;

namespace Ovoni.Mods.PiTweak
{
    [HarmonyPatch]
    internal static class Excavation
    {
        private const string Neutronium = nameof(PiStrings.UI.TOOLS.FILTERLAYERS.OVONINEUTRONIUM);
        private static FilterState InitialState => Active.DigNeutronium ? FilterState.Off : FilterState.Disabled;
        private static bool External => Managed(nameof(PiOptions.DigNeutronium));

        [HarmonyPostfix, HarmonyPatch(typeof(DigTool), "GetDefaultFilters")]
        private static void AddFilter(ref ToggleData[] filters)
        {
            if (External) return;
            System.Array.Resize(ref filters, filters.Length + 1);
            filters[filters.Length - 1] = new ToggleData(Neutronium, InitialState, isToggleInclusive: true);
        }

        internal static void RefreshNeutronium()
        {
            var tool = DigTool.Instance;
            if (tool == null) return;
            var filters = Traverse.Create(tool).Field("currentFilters").GetValue<ToggleData[]>();
            var filter = System.Array.Find(filters, item => item.name == Neutronium);
            if (filter == null) return;
            filter.state = InitialState;
            if (PlayerController.Instance.ActiveTool == tool)
                ToolMenu.Instance.toolParameterMenu.PopulateMenu(filters);

            // Queued jobs already had their skill restriction removed.
            if (Active.DigNeutronium) return;
            foreach (var dig in Components.Diggables.Items)
                if (dig.WillDigTile() && Grid.Element[dig.GetCell()].id == SimHashes.Unobtanium)
                    dig.SetDigTypeFlags(dig.digTypeFlags & ~(int)Diggable.DiggableType.Tile, true);
        }

        private static bool Selected(int cell) => Grid.Element[cell].id == SimHashes.Unobtanium
            ? Active.DigNeutronium && DigTool.Instance.IsActiveLayer(Neutronium)
            : DigTool.Instance.IsActiveLayer(FILTERLAYERS.TILES);

        [HarmonyPrefix, HarmonyPatch(typeof(DigTool), nameof(DigTool.PlaceDig))]
        private static bool Place(int cell, ref GameObject __result)
        {
            if (!Grid.Solid[cell] || External) return true;
            if (Active.DigWalls && BackwallManager.HasBackwall(cell) &&
                DigTool.Instance.IsActiveLayer(FILTERLAYERS.NATURALBACKWALL))
            {
                __result = Mark(cell, Diggable.DiggableType.Backwall);
                return false;
            }
            if (Grid.Foundation[cell]) return true;
            if (!Selected(cell)) return false;
            if (DigTool.Instance.IsActiveLayer(FILTERLAYERS.TILES)) return true;
            __result = Mark(cell, Diggable.DiggableType.Tile);
            return false;
        }

        // Instant digging bypasses PlaceDig. Keep the back wall independently selectable.
        [HarmonyPrefix, HarmonyPatch(typeof(ImmediateDigAction), nameof(ImmediateDigAction.Dig))]
        private static bool Immediate(int cell)
        {
            if (External || !Grid.Solid[cell] || Grid.Foundation[cell] ||
                Grid.Element[cell].id != SimHashes.Unobtanium) return true;
            if (Selected(cell)) SimMessages.Dig(cell);
            else if (DigTool.Instance.IsActiveLayer(FILTERLAYERS.NATURALBACKWALL) && BackwallManager.HasBackwall(cell))
                SimMessages.Dig(cell, backwall: true);
            return false;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(ClearCellDigAction), nameof(ClearCellDigAction.Dig))]
        private static bool Clear(int cell) => External ||
            PlayerController.Instance.ActiveTool != DigTool.Instance || Selected(cell);

        [HarmonyPrefix, HarmonyPatch(typeof(WorldDamage), nameof(WorldDamage.OnDigComplete))]
        private static void NoNeutroniumDrop(ushort element_idx, ref float mass)
        {
            // The sim has already removed the tile. Keep the damage reset and break sound.
            if (ElementLoader.elements[element_idx].id == SimHashes.Unobtanium && !External)
                mass = 0f;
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
