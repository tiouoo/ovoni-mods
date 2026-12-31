using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Klei;
using Ovoni.Mods.EndlessGalaxy;
using UnityEngine;
using ZoneType = ProcGen.SubWorld.ZoneType;
using static GalaxyProbe;
using static LayoutProbe;
using static Ovoni.Mods.EndlessGalaxy.AsteroidPlacement;

// Exercise the native removal event with a real last world, but keep the selected starmap root alive.
internal sealed class DetachProbe
{
    private const int Id = 9;
    private readonly ClusterManager manager = ClusterManager.Instance;
    private readonly PlanetCatalog catalog = PlanetCatalog.Current;
    private readonly ColonyDiagnosticUtility diagnostics = ColonyDiagnosticUtility.Instance;
    private readonly List<WorldDetailSave.OverworldCell> zones = SaveLoader.Instance.clusterDetailSave.overworldCells;
    private readonly MaterialSelectorSerializer materials = SaveGame.Instance.materialSelectorSerializer;
    private readonly UserNavigation navigation = SaveGame.Instance.GetComponent<UserNavigation>();
    private readonly WorldContainer world;
    private readonly PlanetRecord record;
    private readonly WorldDetailSave.OverworldCell region;
    private readonly Vector2I origin;
    private readonly AsteroidGridEntity asteroid;
    private readonly Dictionary<string, ColonyDiagnosticUtility.DisplaySetting> display;
    private readonly Dictionary<string, List<string>> disabled;
    private readonly string mute;
    private readonly MultiToggle row;
    private readonly WorldTracker[] trackers;
    private readonly Dictionary<NavTable, short[]> routes = Pathfinding.Instance.GetNavGrids()
        .ToDictionary(grid => grid.NavTable, grid => ValidCells(grid.NavTable).ToArray());
    private readonly Grid.VisFlags[] visibility = Grid.VisMasks.ToArray();
    private readonly object camera;
    private readonly object selection;

    private IDictionary Cameras => Traverse.Create(navigation).Field("worldCameraPositions").GetValue<IDictionary>();
    private IList Selections => Traverse.Create(materials).Field("previouslySelectedElementsPerWorld").GetValue<IList>();
    private Dictionary<int, PlanetRecord> ById => Traverse.Create(catalog).Field<Dictionary<int, PlanetRecord>>("byId").Value;
    private WorldTracker[] Trackers => Traverse.Create(TrackerTool.Instance).Field<List<WorldTracker>>("worldTrackers").Value
        .Where(t => t.WorldID == Id).ToArray();

    private static short[] ValidCells(NavTable table) => Traverse.Create(table).Field("ValidCells").GetValue<short[]>();

    internal DetachProbe(WorldContainer world, PlanetRecord record)
    {
        this.world = world;
        this.record = record;
        origin = world.WorldOffset;
        asteroid = world.GetComponent<AsteroidGridEntity>();
        region = zones.Last();
        Require(region.zoneType == ZoneType.Sandstone && world.worldInventory.enabled && world.worldInventory.WorldContainer == world,
            "Unexpected inventory or zone");
        for (int cell = 0; cell < Grid.CellCount; cell++)
        {
            Grid.CellToXY(cell, out int x, out int y);
            if (region.poly.Contains(new Vector2(x, y)) != (Grid.WorldIdx[cell] == Id && y < 126))
                throw new System.InvalidOperationException($"Unexpected polygon at {cell}");
        }
        display = diagnostics.diagnosticDisplaySettings[Id];
        disabled = diagnostics.diagnosticCriteriaDisabled[Id];
        display["StressDiagnostic"] = ColonyDiagnosticUtility.DisplaySetting.Never;
        mute = ObjectProbe.MuteLabel(world);
        row = WorldSelector.Instance.worldRows[Id];
        trackers = Trackers;
        navigation.SetWorldCameraStartPosition(Id, new Vector3(634, 42, 0));
        materials.SetSelectedElement(Id, 0, StorageLockerConfig.ID, SimHashes.Granite.CreateTag());
        camera = Cameras[Id];
        selection = Selections[Id];
        Require(camera != null && selection != null && trackers.Length > 0 && row != null, "Missing world settings");
        Log($"Detach original trackers={trackers.Length} display={display.Count} criteria={disabled.Count} mute={mute}");
    }

    internal void Unbind()
    {
        manager.UnregisterWorldContainer(world);
        Require(!diagnostics.diagnosticDisplaySettings.ContainsKey(Id) && diagnostics.diagnosticCriteriaDisabled.Remove(Id) &&
            ById.Remove(Id) && !WorldSelector.Instance.worldRows.ContainsKey(Id) && Trackers.Length == 0,
            "Incomplete native removal");
        Cameras.Remove(Id);
        materials.WipeWorldSelectionData(Id);
        world.worldInventory.enabled = false;
        world.SetID(-1);
        Traverse.Create(world).Field<Vector2I>("worldOffset").Value = Vector2I.zero;
        Traverse.Create(world).Field<Vector2I>("worldSize").Value = Vector2I.zero;
        zones.RemoveAt(zones.Count - 1);
        for (int i = 0; i < Size.x * Size.y; i++)
        {
            int cell = GameCell(origin, i);
            Grid.WorldIdx[cell] = byte.MaxValue;
            Grid.Visible[cell] = 0;
            Grid.Spawnable[cell] = 0;
            Grid.Damage[cell] = 0;
            Grid.Revealed[cell] = false;
            Require(Grid.LightCount[cell] == 0, "Unexpected light source");
            World.Instance.zoneRenderData.worldZoneTypes[cell] = ZoneType.Space;
            SimMessages.ModifyCellWorldZone(cell, byte.MaxValue);
        }
        RefreshAlert();
        Log("Detach unregistered world, zone, navigation and settings");
    }

    private void RefreshAlert()
    {
        var icon = ClusterMapScreen.Instance.GetEntityVisAnim(asteroid);
        if (icon != null) icon.alertVignette.worldID = world.id;
    }

    private void CheckNavigation(bool restored)
    {
        Pathfinding.Instance.UpdateNavGrids();
        int changes = 0;
        int touched = 0;
        foreach (var pair in routes)
        {
            short[] actual = ValidCells(pair.Key);
            int count = 0;
            for (int cell = 0; cell < actual.Length; cell++)
            {
                if (pair.Value[cell] == actual[cell]) continue;
                Grid.CellToXY(cell, out int x, out int y);
                if (restored || Grid.WorldIdx[cell] != byte.MaxValue)
                    throw new System.InvalidOperationException($"Changed {pair.Key.NavGridId} navigation at ({x},{y}) " +
                        $"{pair.Value[cell]} -> {actual[cell]}");
                count++;
            }
            if (count > 0) touched++;
            changes += count;
        }
        Log($"Detach navigation restored={restored} touched={touched}/{routes.Count} changes={changes}");
        Require(routes.Count > 0 && (restored || changes > 0), "Navigation did not update on release");
    }

    internal IEnumerator CheckAndAllocate()
    {
        CheckNavigation(false);
        int next = Traverse.Create(manager).Method("GetNextWorldId").GetValue<int>();
        Require(next == Id && manager.WorldContainers.Count == 9 && manager.GetWorld(Id) == null &&
            !manager.GetWorldIDsSorted().Contains(Id) && ValidateOwnership(manager.WorldContainers.ToArray()) == 246 &&
            world.id == -1 && world.ParentWorldId == -1 && world.WorldSize == Vector2I.zero && !world.worldInventory.enabled,
            "World slot still in use");
        Require(!Cameras.Contains(Id) && Selections[Id] == null && row == null && !ById.ContainsKey(Id) &&
            catalog.SaveError() != null && !PlanetCatalog.IsLocked(Id) && PlanetCatalog.IsLocked(record.location) &&
            catalog.Find(record.location) == world && ClusterGrid.Instance.GetAsteroidAtCell(record.location) == asteroid &&
            ObjectProbe.MuteLabel(world) == mute, "Stale binding, setting, or lost map entity");
        Require(Find(manager.WorldContainers, manager.PendingRocketInteriorDestructions) == origin, "Old area unavailable");
        Log($"Detach free id={next} offset={origin} trackers={Trackers.Length} mute={mute}");
        var select = AccessProbe.Select(world);
        while (select.MoveNext()) yield return null;
        var side = Object.FindFirstObjectByType<ClusterGridWorldSideScreen>();
        Require(ClusterMapScreen.Instance.GetEntityVisAnim(asteroid).alertVignette.worldID == -1, "Stale starmap alert");
        Require(side != null && !side.viewButton.isInteractable && manager.activeWorldId == 0, "Detached surface accessible");
        ManagementMenu.Instance.CloseAll();
        var wait = ReclaimProbe.WaitForReadback();
        while (wait.MoveNext()) yield return null;
        WriteProbe.CheckSaving(1);
        Require(Grid.GetFreeGridSpace(Size, out var actual) && actual == origin, "Native allocator chose another area");
    }

    internal void Bind(PlanetSnapshot snapshot)
    {
        world.SetID(Id);
        Traverse.Create(world).Field<Vector2I>("worldOffset").Value = origin;
        Traverse.Create(world).Field<Vector2I>("worldSize").Value = Size;
        manager.RegisterWorldContainer(world);
        ById.Add(Id, record);
        zones.Add(region);
        for (int i = 0; i < snapshot.Cells.Length; i++)
        {
            int cell = GameCell(origin, i);
            var saved = snapshot.Cells[i];
            Grid.WorldIdx[cell] = Id;
            Grid.Visible[cell] = saved.Visible;
            Grid.Spawnable[cell] = saved.Spawnable;
            Grid.Damage[cell] = saved.Damage;
            Grid.Revealed[cell] = (visibility[cell] & Grid.VisFlags.Revealed) != 0;
            World.Instance.zoneRenderData.worldZoneTypes[cell] = saved.Zone;
            Pathfinding.Instance.AddDirtyNavGridCell(cell);
        }
        world.worldInventory.enabled = true;
        Cameras.Add(Id, camera);
        Selections[Id] = selection;
        diagnostics.diagnosticDisplaySettings.Add(Id, display);
        diagnostics.diagnosticCriteriaDisabled.Add(Id, disabled);
        manager.BoxingTrigger((int)GameHashes.WorldAdded, Id);
        RefreshAlert();
        Game.Instance.roomProber.Refresh();
    }

    internal void CheckBindings()
    {
        CheckNavigation(true);
        Require(ClusterMapScreen.Instance.GetEntityVisAnim(asteroid).alertVignette.worldID == Id, "Missing starmap alert");
        for (int cell = 0; cell < Grid.CellCount; cell++)
            if (Grid.VisMasks[cell] != visibility[cell])
                throw new System.InvalidOperationException($"Visibility at {cell} {visibility[cell]} -> {Grid.VisMasks[cell]}");
        var current = Trackers;
        Require(current.Length == trackers.Length && !current.Intersect(trackers).Any() &&
            manager.GetWorld(Id) == world && manager.WorldContainers[Id] == world && world.ParentWorldId == Id &&
            world.worldInventory.enabled && world.worldInventory.WorldContainer == world &&
            catalog.Find(world) == record && catalog.Find(record.location) == world && ObjectProbe.MuteLabel(world) == mute,
            "Wrong world or trackers after registration");
        Require(diagnostics.diagnosticDisplaySettings[Id]["StressDiagnostic"] == ColonyDiagnosticUtility.DisplaySetting.Never &&
            diagnostics.diagnosticCriteriaDisabled[Id] == disabled && camera.Equals(Cameras[Id]) &&
            materials.GetPreviousElement(Id, 0, StorageLockerConfig.ID) == SimHashes.Granite.CreateTag(), "World settings lost");
        AccessProbe.CheckRow(world, true);
        Log($"Detach restored trackers={current.Length} inventory, settings, row and root verified");
    }
}
