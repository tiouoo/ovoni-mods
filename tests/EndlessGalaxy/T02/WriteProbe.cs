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

    internal static void Run()
    {
        ClusterManager manager = ClusterManager.Instance;
        int seed = SaveLoader.Instance.clusterDetailSave.globalWorldSeed;
        Require(seed == 703825761 && Grid.WidthInCells == 736 && Grid.HeightInCells == 304 &&
            manager.WorldContainers.Count == 9 && manager.activeWorldId == 0 && !DebugHandler.RevealFogOfWar &&
            manager.PendingRocketInteriorDestructions.Count == 0, "T02 requires the T01 baseline");
        CheckSaving(0);
        ClusterGrid grid = ClusterGrid.Instance;
        AxialI location = grid.cellContents.First(pair => pair.Value.Count == 0 && !grid.IsCellVisible(pair.Key)).Key;
        Log($"T02 location=({location.r},{location.q}) id=9 offset={Offset} seed={seed}");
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
            using (var write = new AsteroidWrite(location))
            {
                CheckRejections(write, terrain);
                before.Verify();
                WriteTrace.CheckCounts(0, 0);
                CheckSaving(0);
                Log("Rejections verified. Committing asteroid");
                WorldContainer world = write.Commit(terrain);
                Log(Describe(world));
                Require(world.id == 9 && world.ParentWorldId == 9 && world.WorldOffset == Offset &&
                    world.WorldSize == Size && world.IsDiscovered && !world.IsDupeVisited && !world.IsStartWorld &&
                    !world.IsModuleInterior && world.worldInventory != null && world.GetSeasonIds().Count == 0 &&
                    world.GetComponent<AsteroidGridEntity>().Location == location, "Unexpected asteroid details");
                Reject<InvalidOperationException>(() => write.Commit(terrain), "Request already consumed");
                CheckSaving(1);
                WriteTrace.CheckCounts(1, 5999);
                before.Verify(world);
            }
        }
        finally
        {
            WriteTrace.End();
            CheckSaving(0);
        }
        Log("T02 Commit verified");
    }

    private static void CheckSaving(int expected)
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
