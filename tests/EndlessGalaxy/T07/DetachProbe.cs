using System.Collections;
using System.IO;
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
    private readonly object hotkey;
    private object reassigned;

    private IList Hotkeys => Traverse.Create(navigation).Field("hotkeyNavPoints").GetValue<IList>();

    private IDictionary Cameras => Traverse.Create(navigation).Field("worldCameraPositions").GetValue<IDictionary>();
    private IList Selections => Traverse.Create(materials).Field("previouslySelectedElementsPerWorld").GetValue<IList>();
    private Dictionary<int, PlanetRecord> ById => Traverse.Create(catalog).Field<Dictionary<int, PlanetRecord>>("byId").Value;
    private WorldTracker[] Trackers => TrackerProbe.ForWorld(Id);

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
        trackers = TrackerProbe.Check(Id);
        navigation.SetWorldCameraStartPosition(Id, new Vector3(634, 42, 0));
        materials.SetSelectedElement(Id, 0, StorageLockerConfig.ID, SimHashes.Granite.CreateTag());
        camera = Cameras[Id];
        hotkey = camera;
        reassigned = camera;
        Hotkeys[0] = hotkey;
        Hotkeys[1] = hotkey;
        Require(camera != null && Selections[Id] != null && trackers.Length > 0 && row != null, "Missing world settings");
        Log($"Detach original trackers={trackers.Length} display={display.Count} criteria={disabled.Count} mute={mute}");
    }

    internal void CheckRejections()
    {
        int cell = Grid.XYToCell(601, 0);
        Require(Grid.Damage[cell] == 0, "Damaged perimeter");
        Grid.Damage[cell] = 1;
        WriteProbe.Reject<InvalidDataException>(() => catalog.BeginRelease(world), "Occupied or altered planet perimeter");
        Grid.Damage[cell] = 0;
        region.zoneType = ZoneType.Space;
        WriteProbe.Reject<InvalidDataException>(() => catalog.BeginRelease(world), "Overlapping or altered planet zone");
        region.zoneType = ZoneType.Sandstone;
        Require(catalog.Moving == null && catalog.Find(world) == record && manager.GetWorld(Id) == world &&
            world.worldInventory.enabled && camera.Equals(Cameras[Id]) && hotkey.Equals(Hotkeys[0]) &&
            WorldSelector.Instance.worldRows[Id] == row && Trackers.SequenceEqual(trackers), "Rejection changed bindings");
    }

    private void CheckNavigation(bool restored)
    {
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

    internal IEnumerator CheckFree()
    {
        CheckNavigation(false);
        ExchangeProbe.CheckSubscriptions(world, false);
        int next = Traverse.Create(manager).Method("GetNextWorldId").GetValue<int>();
        Require(next == Id && manager.WorldContainers.Count == 9 && manager.GetWorld(Id) == null &&
            !manager.GetWorldIDsSorted().Contains(Id) && ValidateOwnership(manager.WorldContainers.ToArray()) == 246 &&
            world.id == -1 && world.ParentWorldId == -1 && world.WorldSize == Vector2I.zero && !world.worldInventory.enabled,
            "World slot still in use");
        Require(!diagnostics.diagnosticDisplaySettings.ContainsKey(Id) && !diagnostics.diagnosticCriteriaDisabled.ContainsKey(Id) &&
            !WorldSelector.Instance.worldRows.ContainsKey(Id) && Trackers.Length == 0 && !zones.Contains(region),
            "Incomplete removal");
        Require(!Cameras.Contains(Id) && Selections[Id] == null && row == null && !ById.ContainsKey(Id) &&
            catalog.SaveError() != null && !PlanetCatalog.IsLocked(Id) && PlanetCatalog.IsLocked(record.location) &&
            catalog.Find(record.location) == world && ClusterGrid.Instance.GetAsteroidAtCell(record.location) == asteroid &&
            ObjectProbe.MuteLabel(world) == mute, "Stale binding, setting, or lost map entity");
        Require(Find(manager.WorldContainers, manager.PendingRocketInteriorDestructions) == origin, "Old area unavailable");
        var invalid = System.Activator.CreateInstance(hotkey.GetType());
        Require(invalid.Equals(Hotkeys[0]) && invalid.Equals(Hotkeys[1]), "Hotkeys still refer to old area");
        var active = manager.activeWorld;
        Vector2I center = active.WorldOffset + new Vector2I(active.Width / 2, active.Height / 2);
        Traverse.Create(navigation).Method("SetHotkeyNavPoint", Action.SetUserNav2, new Vector3(center.x, center.y), 17f).GetValue();
        reassigned = Hotkeys[1];
        Require(!invalid.Equals(reassigned) && !hotkey.Equals(reassigned), "Hotkey not reassigned");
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
    }

    internal void CheckRelocated()
    {
        Require(world.id == 10 && world.WorldOffset == new Vector2I(668, 0) && catalog.Find(world) == record &&
            manager.WorldContainers[10] == world && world.worldInventory.enabled && world.worldInventory.WorldContainer == world &&
            reassigned.Equals(Hotkeys[1]) && ObjectProbe.MuteLabel(world) == mute && !zones.Contains(region),
            "Relocated settings or world mismatch");
        // A committed release reconstructs settings from the serialized payload. A rollback keeps the original.
        var restored = diagnostics.diagnosticCriteriaDisabled[10];
        var other = diagnostics.diagnosticCriteriaDisabled[Id];
        Log($"Exchange criteria={restored.Count}/{disabled.Count} same={restored == disabled} " +
            $"stress={restored["StressDiagnostic"].Count}/{other["StressDiagnostic"].Count}");
        Require(restored != disabled && restored != other && restored.Count == disabled.Count &&
            disabled.All(pair => restored.TryGetValue(pair.Key, out var values) && values.SequenceEqual(pair.Value) &&
                values != pair.Value && !other.ContainsValue(values)) &&
            !diagnostics.IsCriteriaEnabled(10, "StressDiagnostic", "CheckStressed") &&
            diagnostics.IsCriteriaEnabled(Id, "StressDiagnostic", "CheckStressed"), "Lost or shared relocated criteria");
        var icon = ClusterMapScreen.Instance.GetEntityVisAnim(asteroid);
        Require(icon.alertVignette.worldID == 10 && camera.GetType() == Cameras[10].GetType(), "Stale map binding");
        var current = routes.Keys.ToDictionary(table => table, ValidCells);
        for (int i = 0; i < Size.x * Size.y; i++)
        {
            int before = GameCell(origin, i);
            int after = GameCell(world.WorldOffset, i);
            Require(Grid.VisMasks[after] == visibility[before], $"Changed visibility at {i}");
            foreach (var pair in routes)
                if (pair.Value[before] != current[pair.Key][after])
                    throw new System.InvalidOperationException($"Changed local {pair.Key.NavGridId} at {i}");
        }
        AccessProbe.CheckRow(world, true);
        Log($"Exchange relocated visibility and {routes.Count} navigation tables verified");
    }

    internal void CheckBindings()
    {
        CheckNavigation(true);
        ExchangeProbe.CheckSubscriptions(world, true);
        Require(ClusterMapScreen.Instance.GetEntityVisAnim(asteroid).alertVignette.worldID == Id, "Missing starmap alert");
        for (int cell = 0; cell < Grid.CellCount; cell++)
            if (Grid.VisMasks[cell] != visibility[cell])
                throw new System.InvalidOperationException($"Visibility at {cell} {visibility[cell]} -> {Grid.VisMasks[cell]}");
        var locations = Traverse.Create(catalog).Field<Dictionary<AxialI, WorldContainer>>("byLocation").Value;
        if (catalog.RecoveryRequired)
        {
            WriteProbe.Reject<InvalidDataException>(() => catalog.Find(world), catalog.LoadError);
            WriteProbe.Reject<InvalidDataException>(() => catalog.Find(record.location), catalog.LoadError);
        }
        else Require(catalog.Find(world) == record && catalog.Find(record.location) == world, "Lookup mismatch");
        var current = TrackerProbe.Check(Id);
        Require(current.Length == trackers.Length && !current.Intersect(trackers).Any() &&
            manager.GetWorld(Id) == world && manager.WorldContainers[Id] == world && world.ParentWorldId == Id &&
            world.worldInventory.enabled && world.worldInventory.WorldContainer == world &&
            ById[Id] == record && locations[record.location] == world && ObjectProbe.MuteLabel(world) == mute,
            "Wrong world or trackers after registration");
        Require(zones.Last() == region && hotkey.Equals(Hotkeys[0]) && reassigned.Equals(Hotkeys[1]), "Zone or hotkey lost");
        Require(diagnostics.diagnosticDisplaySettings[Id]["StressDiagnostic"] == ColonyDiagnosticUtility.DisplaySetting.Never &&
            diagnostics.diagnosticCriteriaDisabled[Id] == disabled && camera.Equals(Cameras[Id]) &&
            materials.GetPreviousElement(Id, 0, StorageLockerConfig.ID) == SimHashes.Granite.CreateTag(), "World settings lost");
        AccessProbe.CheckRow(world, true);
        Log($"Detach restored trackers={current.Length} inventory, settings, row and root verified");
    }
}
