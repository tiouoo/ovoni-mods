using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using Ovoni.Mods.EndlessGalaxy;
using UnityEngine;
using static GalaxyProbe;
using static LayoutProbe;
using Text = Ovoni.Mods.EndlessGalaxy.EndlessGalaxyStrings.UI.OVONIENDLESSGALAXY;

internal sealed class CameraTargetProbe : KMonoBehaviour { }

internal static class AccessProbe
{
    internal static IEnumerator Run(WorldContainer world, string folder)
    {
        DismissLoadNotice();
        yield return null;
        var manager = ClusterManager.Instance;
        var home = manager.GetStartWorld();
        var entity = world.GetComponent<AsteroidGridEntity>();
        var original = new ColonySnapshot();
        var catalog = PlanetCatalog.Current;
        var record = catalog.Find(world);
        var snapshot = PlanetSnapshot.Read(record.snapshot, catalog.Colony, record);
        var homeStatus = home.GetStatus();
        Require(PlanetCatalog.IsLocked(world) && world.GetStatus() == Text.ARCHIVED && !PlanetCatalog.IsLocked(home),
            "Bad archive status");
        CheckRow(world, true);
        CheckTimelapse(world, home);
        CheckSwitches(world, home);
        var select = Select(world);
        while (select.MoveNext()) yield return null;
        var map = ClusterMapScreen.Instance;
        CheckShortcut(world, home);
        var side = Object.FindFirstObjectByType<ClusterGridWorldSideScreen>();
        Require(side != null && !side.viewButton.isInteractable, "View still enabled");
        side.viewButton.SignalClick(KKeyCode.Mouse0);
        Traverse.Create(side).Method("OnClickView").GetValue();
        var hex = map.GetClusterMapHexAtLocation(entity.Location);
        Require(Traverse.Create(hex).Method("TryGoTo").GetValue<bool>(), "No double-click target");
        for (int i = 0; i < 10; i++) yield return null;
        Require(manager.activeWorld == home && CameraController.Instance.activeFadeRoutine == null && map.IsScreenActive(),
            "Left starmap or started transition");
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "locked.png"));
        yield return null;
        yield return null;
        map.SelectHex(map.GetClusterMapHexAtLocation(home.GetComponent<AsteroidGridEntity>().Location));
        for (int i = 0; i < 3; i++) yield return null;
        Require(RootMenu.Instance.selectedGO == home.gameObject && side.viewButton.isInteractable && home.GetStatus() == homeStatus,
            "Home button or status changed");
        ManagementMenu.Instance.CloseAll();
        for (int i = 0; i < 3; i++) yield return null;
        Log("Locked side panel, double-click and home selection verified");
        original.Verify();
        snapshot.Verify(world);
        Require(catalog.SaveError() == null, "Lock trial compromised archive");

        var gun = RocketTrial.Place(RailGunConfig.ID, Grid.XYToCell(12, 240)).GetComponent<ClusterDestinationSelector>();
        for (int i = 0; i < 5; i++) yield return null;
        gun.canNavigateFogOfWar = true;
        gun.SetDestination(home.GetComponent<AsteroidGridEntity>().Location);
        Require(gun.IsAtDestination(), "Missing origin");
        var baseline = new ColonySnapshot();
        var route = TrySelect(gun, world);
        while (route.MoveNext()) yield return null;
        baseline.Verify();
        snapshot.Verify(world);
        Require(catalog.SaveError() == null, "Route trial compromised archive");
        var rocket = new RocketTrial(home, world);
        var build = rocket.PrepareRouteProbe();
        while (build.MoveNext()) yield return null;
        var selector = rocket.RouteSelector;
        selector.canNavigateFogOfWar = true;
        selector.SetDestination(home.GetComponent<AsteroidGridEntity>().Location);
        route = TrySelect(selector, world);
        while (route.MoveNext()) yield return null;
        snapshot.Verify(world);
        Require(catalog.SaveError() == null, "Rocket compromised archive");
        var thaw = FreezeProbe.Change(world, false);
        while (thaw.MoveNext()) yield return null;
        CheckRow(world, false);
        CheckRoutes(gun, world, false);
        var noPad = ClusterGrid.Instance.GetPath(home.GetComponent<AsteroidGridEntity>().Location, entity.Location, selector, out string reason);
        Require(noPad == null && reason == STRINGS.UI.CLUSTERMAP.TOOLTIP_INVALID_DESTINATION_NO_LAUNCH_PAD,
            "Lost native pad restriction");
        var pad = RocketTrial.Place(LaunchPadConfig.ID, Grid.XYToCell(634, 105)).GetComponent<LaunchPad>();
        for (int i = 0; i < 5; i++) yield return null;
        Require(pad.GetMyWorld() == world, "Landing pad on wrong world");
        CheckRoutes(selector, world, false);
        selector.SetDestination(entity.Location);
        selector.SetDestinationPad(pad);
        Require(selector.GetDestinationPad() == pad, "Restored pad unavailable");
        Log("Restored native platform restriction and pad selection verified");
        Require(world.GetStatus() != Text.ARCHIVED && !PlanetCatalog.IsLocked(world), "Restored world still locked");
        select = Select(world);
        while (select.MoveNext()) yield return null;
        Require(side.viewButton.isInteractable, "Restored world button still disabled");
        side.viewButton.SignalClick(KKeyCode.Mouse0);
        for (int i = 0; i < 5; i++) yield return null;
        Require(!map.IsScreenActive() && manager.activeWorld == world && Grid.WorldIdx[Grid.PosToCell(CameraController.Instance.transform.position)] == world.id,
            "View failed after restore");
        var change = SurfaceProbe.Switch(home);
        while (change.MoveNext()) yield return null;
        WriteProbe.CheckMarker(world);
        WriteProbe.CheckSaving(0);
        Log("Restored target accepts routes and view");
    }

    internal static void DismissLoadNotice()
    {
        foreach (var dialog in Object.FindObjectsByType<ConfirmDialogScreen>(FindObjectsSortMode.None))
        {
            var ui = Traverse.Create(dialog);
            string title = ui.Field<LocText>("titleText").Value.text;
            Log($"Load dialog {title}");
            Require(!ui.Field<GameObject>("cancelButton").Value.activeSelf && !ui.Field<GameObject>("configurableButton").Value.activeSelf &&
                (title == STRINGS.UI.FRONTEND.MOD_DIALOGS.SAVE_GAME_MODS_DIFFER.TITLE.ToString() ||
                    title == STRINGS.UI.FRONTEND.MOD_DIALOGS.MOD_EVENTS.TITLE.ToString()), "Unexpected dialog");
            dialog.Deactivate();
        }
        if (!SpeedControlScreen.Instance.IsPaused) SpeedControlScreen.Instance.Pause(false);
    }

    internal static IEnumerator Select(WorldContainer world)
    {
        if (!ClusterMapScreen.Instance.IsScreenActive()) ManagementMenu.Instance.ToggleClusterMap();
        for (int i = 0; i < 10; i++) yield return null;
        var map = ClusterMapScreen.Instance;
        var entity = world.GetComponent<AsteroidGridEntity>();
        Require(map.IsScreenActive() && map.GetEntityVisAnim(entity) != null, "Missing map visual");
        map.SelectHex(map.GetClusterMapHexAtLocation(entity.Location));
        for (int i = 0; i < 5; i++) yield return null;
        Require(RootMenu.Instance.selectedGO == world.gameObject && ClusterMapSelectTool.Instance.GetSelected() == world.GetComponent<KSelectable>(),
            "Starmap selection failed");
        var menu = Object.FindFirstObjectByType<UserMenuScreen>();
        var names = menu?.buttonObjects?.Select(b => b.name).ToArray();
        Log($"Selected world={world.id} menu=" + (names == null ? "none" : string.Join(", ", names)));
    }

    private static void CheckSwitches(WorldContainer world, WorldContainer home)
    {
        var manager = ClusterManager.Instance;
        var camera = CameraController.Instance;
        float zoom = camera.targetOrthographicSize;
        var previous = camera.transform.position;
        var position = Grid.CellToPosCBC(Grid.XYToCell(633, 110), Grid.SceneLayer.Move);
        bool called = false;
        bool revealed = Traverse.Create(world).Field<bool>("isSurfaceRevealed").Value;
        WorldSelector.Instance.OnWorldRowClicked(world.id);
        camera.ActiveWorldStarWipe(world.id, position, 4f, () => called = true);
        camera.SetTargetPos(position, 4f, false);
        var target = new GameObject("Moving camera target").AddComponent<CameraTargetProbe>().transform;
        try
        {
            target.position = position;
            Require(camera.followTarget == null, "Unexpected initial follow target");
            camera.SetFollowTarget(target);
            Require(camera.followTarget == null, "Follow started in archived world");
            camera.followTarget = target;
            camera.UpdateFollowTarget();
            Require(camera.followTarget == null, "Follow continued into archived world");
        }
        finally
        {
            Object.Destroy(target.gameObject);
        }
        manager.SetActiveWorld(world.id);
        world.LookAtSurface();
        world.RevealSurface();
        Require(manager.activeWorld == home && camera.activeFadeRoutine == null && !called && camera.transform.position == previous &&
            camera.targetOrthographicSize == zoom && Traverse.Create(world).Field<bool>("isSurfaceRevealed").Value == revealed,
            "Locked view moved camera or revealed surface");
        Log("Locked world row, forced camera, follow, view, zoom and fog verified");
    }

    internal static void CheckRow(WorldContainer world, bool archived)
    {
        var label = WorldSelector.Instance.worldRows[world.id].GetComponent<HierarchyReferences>().GetReference<LocText>("Label");
        string name = world.GetComponent<AsteroidGridEntity>().Name;
        Log($"Row {world.id} label={label.text}");
        Require(label.text == (archived ? $"[{Text.ARCHIVED}] {name}" : name), "Incorrect world row label");
    }

    private static void CheckShortcut(WorldContainer world, WorldContainer home)
    {
        var manager = ClusterManager.Instance;
        int index = manager.GetDiscoveredAsteroidIDsSorted().IndexOf(world.id);
        Require(index >= 0 && index < 10, "Target lacks shortcut");
        var action = Traverse.Create(WorldSelector.Instance).Method("IdxToHotkeyAction", index).GetValue<Action>();
        var input = new KButtonEvent(null, InputEventType.KeyDown, action);
        Require(CameraController.Instance.ChangeWorldInput(input) && input.Consumed && ClusterMapScreen.Instance.IsScreenActive() &&
            RootMenu.Instance.selectedGO == world.gameObject && manager.activeWorld == home && CameraController.Instance.activeFadeRoutine == null,
            "Locked shortcut changed selection or began transition");
        Log($"Shortcut {action} verified");
    }

    private static void CheckTimelapse(WorldContainer world, WorldContainer home)
    {
        var timer = Traverse.Create(Object.FindFirstObjectByType<Timelapser>());
        var queue = timer.Field<List<int>>("worldsToScreenshot");
        var previous = queue.Value;
        var today = timer.Field<bool>("screenshotToday");
        bool original = today.Value;
        Require(!timer.Field<bool>("screenshotPending").Value, "Active screenshot");
        try
        {
            queue.Value = new List<int> { world.id, home.id };
            today.Value = false;
            timer.Method("Update").GetValue();
            Require(queue.Value.SequenceEqual(new[] { home.id }) && today.Value, "Lost home screenshot or kept frozen entry");
            queue.Value = new List<int> { world.id };
            timer.Method("Update").GetValue();
            Require(queue.Value.Count == 0 && !today.Value && !timer.Field<bool>("screenshotPending").Value,
                "Empty queue still scheduled");
        }
        finally
        {
            queue.Value = previous;
            today.Value = original;
        }
        Log("Mixed and archive-only timelapse queues verified");
    }

    private static IEnumerator TrySelect(ClusterDestinationSelector selector, WorldContainer world)
    {
        CheckRoutes(selector, world, true);
        var map = ClusterMapScreen.Instance;
        var hex = map.GetClusterMapHexAtLocation(world.GetComponent<AsteroidGridEntity>().Location);
        map.ShowInSelectDestinationMode(selector);
        for (int i = 0; i < 5; i++) yield return null;
        map.OnHoverHex(hex);
        map.SelectHex(hex);
        Require(map.GetMode() == ClusterMapScreen.Mode.SelectDestination && selector.IsAtDestination(),
            $"{selector.GetType().Name} targeted frozen star");
        map.OnUnhoverHex(hex);
        ManagementMenu.Instance.CloseAll();
        for (int i = 0; i < 5; i++) yield return null;
    }

    private static void CheckRoutes(ClusterDestinationSelector selector, WorldContainer world, bool locked)
    {
        var target = world.GetComponent<AsteroidGridEntity>();
        var grid = ClusterGrid.Instance;
        var launch = AxialUtil.GetRing(target.Location, 1).First(cell => grid.IsValidCell(cell) &&
            grid.GetAsteroidAtCell(cell) == null && AxialUtil.GetRing(cell, 1).Count(c =>
                grid.IsValidCell(c) && grid.IsCellVisible(c) && grid.GetAsteroidAtCell(c) != null) == 1);
        var nearest = ClusterUtil.ClosestVisibleAsteroidToLocation(launch);
        Log($"Escape from ({launch.r},{launch.q}) locked={locked} destination={nearest?.GetComponent<WorldContainer>()?.id}");
        Require(nearest != null && (nearest == target) != locked && !PlanetCatalog.IsLocked(nearest.GetComponent<WorldContainer>()),
            "Incorrect emergency landing site");
        var origin = selector is RocketClusterDestinationSelector ? selector.GetComponent<Clustercraft>().Location : selector.GetMyWorldLocation();
        var path = ClusterGrid.Instance.GetPath(origin, target.Location, selector, out string reason);
        selector.SetDestination(target.Location);
        Log($"Routes {selector.GetType().Name} locked={locked} length={path?.Count} reason={reason} selected=({selector.GetDestination().r},{selector.GetDestination().q})");
        if (locked) Require(path == null && reason == Text.RESTORE_FIRST && selector.GetDestination() == origin,
            "Frozen target accepted route");
        else Require(path != null && path.Last() == target.Location && selector.GetDestination() == target.Location,
            "Released target remains blocked");
        selector.SetDestination(origin);
    }
}
