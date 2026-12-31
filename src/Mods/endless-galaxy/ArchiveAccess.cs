using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using Text = Ovoni.Mods.EndlessGalaxy.EndlessGalaxyStrings.UI.OVONIENDLESSGALAXY;

namespace Ovoni.Mods.EndlessGalaxy
{
    internal sealed partial class PlanetCatalog
    {
        internal bool IsFrozen(WorldContainer world) => world != null && frozen.Contains(world);

        private bool HasLocks => frozen.Count > 0 || Pending != null;
        private bool Locked(WorldContainer world) => world != null && (frozen.Contains(world) || Pending?.Target == world);

        internal static bool IsLocked(WorldContainer world) => Current?.Locked(world) == true;

        internal static bool IsLocked(int id)
        {
            var catalog = Current;
            if (catalog == null || !catalog.HasLocks) return false;
            return ClusterManager.Instance != null && catalog.Locked(ClusterManager.Instance.GetWorld(id));
        }

        internal static bool IsLocked(AxialI location)
        {
            var catalog = Current;
            if (catalog == null || !catalog.HasLocks) return false;
            if (catalog.byLocation.TryGetValue(location, out var world)) return catalog.Locked(world);
            if (catalog.LoadError == null || ClusterGrid.Instance == null) return false;
            var entity = ClusterGrid.Instance.GetAsteroidAtCell(location);
            return entity != null && catalog.Locked(entity.GetComponent<WorldContainer>());
        }
    }

    [HarmonyPatch]
    internal static class ArchiveAccess
    {
        private static readonly Action[] Shortcuts =
        {
            Action.SwitchActiveWorld1, Action.SwitchActiveWorld2, Action.SwitchActiveWorld3, Action.SwitchActiveWorld4,
            Action.SwitchActiveWorld5, Action.SwitchActiveWorld6, Action.SwitchActiveWorld7, Action.SwitchActiveWorld8,
            Action.SwitchActiveWorld9, Action.SwitchActiveWorld10
        };

        // ChangeWorldInput closes the starmap before starting the camera transition.
        [HarmonyPrefix, HarmonyPatch(typeof(CameraController), nameof(CameraController.ChangeWorldInput))]
        private static bool AllowShortcut(KButtonEvent e, ref bool __result)
        {
            if (e.Consumed || ClusterMapScreen.Instance == null || !ClusterMapScreen.Instance.IsScreenActive()) return true;
            for (int i = 0; i < Shortcuts.Length; i++)
            {
                if (!e.IsAction(Shortcuts[i])) continue;
                var ids = ClusterManager.Instance.GetDiscoveredAsteroidIDsSorted();
                if (i >= ids.Count || !PlanetCatalog.IsLocked(ids[i])) return true;
                __result = e.TryConsume(Shortcuts[i]);
                return false;
            }
            return true;
        }

        // Stop the camera before a fade, zoom or surface reveal can change the current view.
        [HarmonyPrefix, HarmonyPatch(typeof(CameraController), "ActiveWorldStarWipe",
            new[] { typeof(int), typeof(bool), typeof(Vector3), typeof(float), typeof(System.Action) })]
        private static bool AllowFade(int id) => !PlanetCatalog.IsLocked(id);

        [HarmonyPrefix, HarmonyPatch(typeof(CameraController), nameof(CameraController.SetTargetPos))]
        private static bool AllowTarget(Vector3 pos)
        {
            int cell = Grid.PosToCell(pos);
            return !Grid.IsValidCell(cell) || !PlanetCatalog.IsLocked(Grid.WorldIdx[cell]);
        }

        [HarmonyPrefix, HarmonyPatch(typeof(CameraController), nameof(CameraController.SetFollowTarget))]
        private static bool AllowFollow(Transform follow_target) => follow_target == null || AllowTarget(follow_target.position);

        [HarmonyPrefix, HarmonyPatch(typeof(CameraController), nameof(CameraController.UpdateFollowTarget))]
        private static void CheckFollow(CameraController __instance)
        {
            if (!AllowFollow(__instance.followTarget)) __instance.ClearFollowTarget();
        }

        [HarmonyPrefix, HarmonyPatch(typeof(ClusterManager), nameof(ClusterManager.SetActiveWorld))]
        private static bool AllowSwitch(ClusterManager __instance, int worldIdx) => !PlanetCatalog.IsLocked(__instance.GetWorld(worldIdx));

        [HarmonyPrefix, HarmonyPatch(typeof(WorldContainer), nameof(WorldContainer.LookAtSurface))]
        private static bool AllowSurface(WorldContainer __instance) => !PlanetCatalog.IsLocked(__instance);

        [HarmonyPrefix, HarmonyPatch(typeof(WorldContainer), nameof(WorldContainer.RevealSurface))]
        private static bool AllowReveal(WorldContainer __instance) => !PlanetCatalog.IsLocked(__instance);

        [HarmonyPrefix, HarmonyPatch(typeof(ClusterGridWorldSideScreen), "OnClickView")]
        private static bool AllowView(AsteroidGridEntity ___targetEntity) =>
            ___targetEntity != null && !PlanetCatalog.IsLocked(___targetEntity.GetComponent<WorldContainer>());

        [HarmonyPostfix, HarmonyPatch(typeof(ClusterGridWorldSideScreen), nameof(ClusterGridWorldSideScreen.SetTarget))]
        private static void ShowLocked(ClusterGridWorldSideScreen __instance, GameObject target)
        {
            if (!PlanetCatalog.IsLocked(target.GetComponent<WorldContainer>())) return;
            __instance.viewButton.isInteractable = false;
            __instance.viewButton.GetComponent<ToolTip>().SetSimpleTooltip(Text.RESTORE_FIRST);
        }

        [HarmonyPostfix, HarmonyPatch(typeof(WorldContainer), nameof(WorldContainer.GetStatus))]
        private static void Status(WorldContainer __instance, ref string __result)
        {
            if (PlanetCatalog.Current?.IsFrozen(__instance) == true) __result = Text.ARCHIVED;
        }

        // The compact world list hides the diagnostic text. Keep the state visible even while paused.
        [HarmonyPostfix, HarmonyPatch(typeof(WorldSelector), "RefreshToggles")]
        internal static void RefreshRows()
        {
            var selector = WorldSelector.Instance;
            var catalog = PlanetCatalog.Current;
            if (selector == null || selector.worldRows == null || catalog == null || ClusterManager.Instance == null) return;
            foreach (var world in ClusterManager.Instance.WorldContainers)
            {
                if (!world.HasTag(GeneratedAsteroid.Marker) || !selector.worldRows.TryGetValue(world.id, out var row)) continue;
                var label = row.GetComponent<HierarchyReferences>().GetReference<LocText>("Label");
                string name = world.GetComponent<AsteroidGridEntity>().Name;
                label.SetText(catalog.IsFrozen(world) ? $"[{Text.ARCHIVED}] {name}" : name);
            }
        }

        // The timelapser temporarily overrides the active ID and moves the camera independently of player input.
        [HarmonyPrefix, HarmonyPatch(typeof(Timelapser), "Update")]
        private static void SkipTimelapse(List<int> ___worldsToScreenshot, bool ___screenshotPending, ref bool ___screenshotToday)
        {
            if (___screenshotPending || ___worldsToScreenshot.Count == 0) return;
            if (___worldsToScreenshot.RemoveAll(PlanetCatalog.IsLocked) != 0 && ___worldsToScreenshot.Count == 0)
                ___screenshotToday = false;
        }

        // Only player destinations are restricted. Moving entities such as meteor showers use the same pathfinder.
        private static bool CanTarget(ClusterDestinationSelector selector, AxialI end) =>
            !PlanetCatalog.IsLocked(end) || selector == null || !(selector is RocketClusterDestinationSelector || selector.assignable);

        [HarmonyPrefix, HarmonyPatch(typeof(ClusterGrid), nameof(ClusterGrid.GetPath),
            new[] { typeof(AxialI), typeof(AxialI), typeof(ClusterDestinationSelector), typeof(string), typeof(bool) },
            new[] { ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Out, ArgumentType.Normal })]
        private static bool AllowPath(AxialI end, ClusterDestinationSelector destination_selector, ref string fail_reason,
            ref List<AxialI> __result)
        {
            if (CanTarget(destination_selector, end)) return true;
            fail_reason = Text.RESTORE_FIRST;
            __result = null;
            return false;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(ClusterDestinationSelector), nameof(ClusterDestinationSelector.SetDestination))]
        private static bool AllowDestination(ClusterDestinationSelector __instance, AxialI location) => CanTarget(__instance, location);

        [HarmonyPrefix, HarmonyPatch(typeof(RocketClusterDestinationSelector), nameof(RocketClusterDestinationSelector.SetDestinationPad))]
        private static bool AllowPad(LaunchPad pad) => pad == null || !PlanetCatalog.IsLocked(pad.GetMyWorld());

        // Escape pods and debris need a live landing site even if the nearest asteroid is archived.
        [HarmonyPostfix, HarmonyPatch(typeof(ClusterUtil), nameof(ClusterUtil.ClosestVisibleAsteroidToLocation))]
        private static void LandingSite(AxialI location, ref ClusterGridEntity __result)
        {
            if (__result == null || !PlanetCatalog.IsLocked(__result.GetComponent<WorldContainer>())) return;
            var grid = ClusterGrid.Instance;
            foreach (var cell in AxialUtil.SpiralOut(location, grid.numRings))
            {
                if (!grid.IsValidCell(cell) || !grid.IsCellVisible(cell)) continue;
                var entity = grid.GetAsteroidAtCell(cell);
                if (entity == null || PlanetCatalog.IsLocked(entity.GetComponent<WorldContainer>())) continue;
                __result = entity;
                return;
            }
            __result = ClusterManager.Instance.GetStartWorld().GetComponent<AsteroidGridEntity>();
        }
    }
}
