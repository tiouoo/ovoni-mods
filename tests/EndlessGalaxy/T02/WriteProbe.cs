using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using Ovoni.Mods.EndlessGalaxy;
using static GalaxyProbe;
using static LayoutProbe;

internal static class WriteProbe
{
    private static readonly Vector2I GridSize = new Vector2I(736, 304);
    private static readonly Vector2I Offset = new Vector2I(602, 0);
    private static readonly Vector2I Size = new Vector2I(64, 128);

    internal static readonly AxialI Target = new AxialI(-11, 0);

    internal static void Run()
    {
        try
        {
            using (var write = Create())
            {
                Commit(write, out _);
                write.Complete();
            }
            var grid = ClusterGrid.Instance;
            AxialI other = grid.cellContents.First(pair => pair.Value.Count == 0 && !grid.IsCellVisible(pair.Key)).Key;
            using (var second = new AsteroidWrite(other))
                Reject<InvalidOperationException>(() => second.Commit(null), "Prototype already registered");
        }
        finally
        {
            CheckSaving(0);
        }
        Log("T02 Commit verified");
    }

    internal static AsteroidWrite Create()
    {
        ClusterGrid grid = ClusterGrid.Instance;
        Require(grid.IsValidCell(Target) && grid.cellContents[Target].Count == 0 && !grid.IsCellVisible(Target),
            "Expected an empty unrevealed target");
        return new AsteroidWrite(Target);
    }

    internal static TerrainCell[] Commit(AsteroidWrite write, out WorldContainer world)
    {
        ClusterManager manager = ClusterManager.Instance;
        int seed = SaveLoader.Instance.clusterDetailSave.globalWorldSeed;
        Require(seed == 703825761 && Grid.WidthInCells == 736 && Grid.HeightInCells == 304 &&
            manager.WorldContainers.Count == 9 && manager.activeWorldId == 0 && !DebugHandler.RevealFogOfWar &&
            manager.PendingRocketInteriorDestructions.Count == 0, "T02 requires the T01 baseline");
        CheckSaving(0);
        var catalog = PlanetCatalog.Current;
        catalog.CheckReady();
        Require(catalog.Count == 0 && !catalog.Migrated && catalog.Find(Target) == null,
            "Unexpected records before generation");
        Log($"T02 location=({Target.r},{Target.q}) id=9 offset={Offset} seed={seed}");
        var before = new ColonySnapshot();
        TerrainCell[] terrain = LocalTerrain.Generate(seed);
        LocalTerrain.Validate(terrain, ElementLoader.elementTable, ElementLoader.elements);
        foreach (SimHashes hash in terrain.Select(cell => cell.Element).Distinct())
        {
            Element element = ElementLoader.elementTable[(int)hash];
            Log($"{hash} index={element.idx} maxMass={element.maxMass} low={element.lowTemp} high={element.highTemp}");
        }
        WriteTrace.Begin((TerrainCell[])terrain.Clone());
        try
        {
            CheckRejections(write, terrain);
            before.Verify();
            WriteTrace.CheckCounts(0, 0);
            CheckSaving(0);
            Log("Rejections verified. Committing asteroid");
            world = write.Commit(terrain);
            CheckMarker(world);
            Log(Describe(world));
            Require(world.id == 9 && world.ParentWorldId == 9 && world.WorldOffset == Offset &&
                world.WorldSize == Size && world.IsDiscovered && !world.IsDupeVisited && !world.IsStartWorld &&
                !world.IsModuleInterior && world.worldInventory != null && world.GetSeasonIds().Count == 0 &&
                world.GetComponent<AsteroidGridEntity>().Location == Target, "Unexpected asteroid details");
            Reject<InvalidOperationException>(() => write.Commit(terrain), "Request already consumed");
            CheckSaving(1);
            WriteTrace.CheckCounts(1, 5999);
            before.Verify(world);
            return terrain;
        }
        finally
        {
            WriteTrace.End();
        }
    }

    internal static void CheckMigration(string folder)
    {
        bool expected = bool.Parse(File.ReadAllText(Path.Combine(folder, "expect-migration.txt")));
        Require(PlanetCatalog.Current.Migrated == expected, $"Unexpected migration, expected {expected}");
        Log($"Migration verified expected={expected}");
    }

    internal static void CheckMarker(WorldContainer generated)
    {
        var catalog = PlanetCatalog.Current;
        catalog.CheckReady();
        var record = catalog.Find(generated);
        var entity = generated.GetComponent<AsteroidGridEntity>();
        var location = entity.Location;
        Require(catalog.Count == 1 && catalog.Colony == SaveLoader.Instance.GameInfo.colonyGuid.ToString("N") &&
            record != null && record.location == location && catalog.Find(location) == generated &&
            catalog.Find(new AxialI(location.q, location.r)) == null && record.name == entity.Name &&
            record.width == 64 && record.height == 128 && record.seed == 703825761 &&
            record.template == AsteroidWrite.Template && record.traits.SequenceEqual(generated.WorldTraitIds) &&
            record.openSky == (location != Target) && record.discovered && record.visited == generated.IsDupeVisited &&
            record.visitTime == generated.DupeVisitedTimestamp, "Planet catalog mismatch");
        Log($"Catalog migrated={catalog.Migrated} r={location.r} q={location.q} template={record.template} " +
            $"open={record.openSky} visited={record.visited} time={record.visitTime:R}");
        foreach (var world in ClusterManager.Instance.WorldContainers)
        {
            bool marked = world.HasTag(GeneratedAsteroid.Marker);
            int monitors = world.GetComponents<AsteroidVisit>().Length;
            Require(marked == (world == generated) && monitors == (marked ? 1 : 0) && (catalog.Find(world) != null) == marked,
                $"Marker mismatch world={world.id} marked={marked} monitors={monitors}");
        }
        Log($"Generated marker and visit monitor unique on world {generated.id}");
    }

    internal static void CheckSaving(int expected)
    {
        ClusterManager manager = ClusterManager.Instance;
        int count = Traverse.Create(manager).Field("saveBlockerCount").GetValue<int>();
        Log($"saveBlockers={count} canSave={manager.CanSave}");
        Require(count == expected && manager.CanSave == (expected == 0), "Save state mismatch");
    }

    private static void CheckRejections(AsteroidWrite write, TerrainCell[] terrain)
    {
        ClusterManager manager = ClusterManager.Instance;
        var worlds = manager.WorldContainers;
        var pending = new List<PendingRocketInteriorDestruction>(manager.PendingRocketInteriorDestructions)
        {
            new PendingRocketInteriorDestruction { position = Vector2I.zero, size = GridSize }
        };
        Vector2I required = BestFit.GetGridOffset(worlds, pending, Size, out Vector2I offset);
        Require(offset == new Vector2I(0, 306) && required == new Vector2I(736, 434),
            $"Unexpected full layout {offset}, required={required}");
        Reject<InvalidDataException>(() => AsteroidPlacement.Find(worlds, pending), "No space");
        pending.Clear();
        var full = Enumerable.Repeat(worlds[0], 255).ToList();
        Reject<InvalidDataException>(() => AsteroidPlacement.Find(full, pending), "No world ID");
        Reject<InvalidDataException>(() => AsteroidPlacement.Find(worlds.Skip(1).ToList(), pending), "Invalid world");
        foreach (Vector2I invalid in new[] { new Vector2I(-1, 0), new Vector2I(0, -1), new Vector2I(673, 0), new Vector2I(0, 177) })
            Reject<InvalidDataException>(() => AsteroidPlacement.ValidateBounds(invalid, GridSize), "No space");
        Reject<InvalidDataException>(() => AsteroidPlacement.CheckGap(Offset, new Vector2I(667, 0), Size), "Insufficient gap");
        AsteroidPlacement.CheckGap(Offset, new Vector2I(668, 0), Size);
        var damaged = (TerrainCell[])terrain.Clone();
        damaged[65] = new TerrainCell((SimHashes)int.MaxValue, 1f);
        Reject<InvalidDataException>(() => write.Commit(damaged), "Unresolved element");
        damaged[65] = new TerrainCell(SimHashes.Granite, float.NaN);
        Reject<InvalidDataException>(() => write.Commit(damaged), "Invalid Granite");
        damaged[65] = new TerrainCell(SimHashes.Granite, 1f, float.PositiveInfinity);
        Reject<InvalidDataException>(() => write.Commit(damaged), "Invalid Granite");
        int blocker = manager.AddSaveBlocker("T02 busy");
        try
        {
            Reject<InvalidOperationException>(() => write.Commit(terrain), "Colony unavailable");
        }
        finally
        {
            manager.RemoveSaveBlocker(blocker);
        }
        Require(AsteroidPlacement.Find(worlds, pending) == Offset, "Retry did not recover the original space");
    }

    private static void Reject<T>(System.Action action, string reason) where T : Exception
    {
        try
        {
            action();
        }
        catch (T error) when (error.Message.StartsWith(reason, StringComparison.Ordinal))
        {
            Log($"Rejected: {error.Message}");
            return;
        }
        throw new InvalidOperationException($"Expected rejection: {reason}");
    }
}
