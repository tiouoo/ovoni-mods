using HarmonyLib;
using UnityEngine;

namespace Ovoni.Mods.SweepPresets
{
    [HarmonyPatch]
    internal static class SweepPatches
    {
        private static SweepPanel panel;

        [HarmonyPostfix, HarmonyPatch(typeof(SaveGame), "OnPrefabInit")]
        private static void Attach(SaveGame __instance) => __instance.gameObject.AddOrGet<SweepData>();

        [HarmonyPostfix, HarmonyPatch(typeof(ClearTool), "OnActivateTool")]
        private static void Open()
        {
            if (panel == null)
                panel = SweepPanel.Create(ToolMenu.Instance, SaveGame.Instance.GetComponent<SweepData>());
            panel.Open();
        }

        [HarmonyPostfix, HarmonyPatch(typeof(ClearTool), "OnDeactivateTool")]
        private static void Close()
        {
            if (panel != null)
                panel.Show(false);
        }

        [HarmonyPrefix, HarmonyPatch(typeof(ClearTool), "OnDragTool")]
        private static bool Filter(int cell)
        {
            var preset = panel == null ? null : panel.Active;
            if (preset == null)
                return true;

            var first = Grid.Objects[cell, (int)ObjectLayer.Pickupables];
            if (preset.items.Count == 0 || first == null || !first.TryGetComponent(out Pickupable pickup))
                return false;

            // Marking a pickup may change the linked list. Keep the next item first.
            var node = pickup.objectLayerListItem;
            while (node != null)
            {
                var item = node.pickupable;
                node = node.nextItem;
                if (item == null || item.KPrefabID.HasTag(GameTags.BaseMinion) ||
                    !preset.items.Contains(item.KPrefabID.PrefabTag) ||
                    item.Clearable == null || !item.Clearable.isClearable)
                    continue;

                item.Clearable.MarkForClear();
                if (item.TryGetComponent(out Prioritizable priority))
                    priority.SetMasterPriority(ToolMenu.Instance.PriorityScreen.GetLastSelectedPriority());
            }
            return false;
        }
    }
}
