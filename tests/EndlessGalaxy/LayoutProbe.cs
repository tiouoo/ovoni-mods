using System;
using System.Collections.Generic;
using System.Linq;
using TUNING;
using static GalaxyProbe;

internal static class LayoutProbe
{
    private const byte Invalid = ClusterManager.INVALID_WORLD_IDX;

    internal static void Run()
    {
        SaveLoader save = SaveLoader.Instance;
        Log($"build={KleiVersion.ChangeList} branch={KleiVersion.BuildBranch} dlc={string.Join(",", save.GameInfo.dlcIds)} " +
            $"seed={save.clusterDetailSave.globalWorldSeed} grid={Grid.WidthInCells}x{Grid.HeightInCells}");
        Require(DlcManager.IsExpansion1Active() && save.GameInfo.dlcIds.Contains(DlcManager.EXPANSION1_ID),
            "T01 requires Spaced Out! in the running game and save");
        ClusterManager manager = ClusterManager.Instance;
        WorldContainer[] worlds = manager.WorldContainers.ToArray();
        var layout = worlds.Select(Describe).ToArray();
        var pending = manager.PendingRocketInteriorDestructions.ToArray();
        int active = manager.activeWorldId;
        int planets = worlds.Count(IsPlanet);
        int rockets = worlds.Count(world => world.IsModuleInterior);
        Log($"active={active} registered={worlds.Length} planets={planets} rockets={rockets} " +
            $"other={worlds.Length - planets - rockets} pending={pending.Length}");
        foreach (string line in layout) Log(line);
        foreach (var item in pending) Log($"pending offset={item.position} size={item.size}");
        Require(planets > 0 && manager.activeWorld != null, "Missing asteroid or active world");
        int freeIds = ValidateOwnership(worlds);
        var cells = Enumerable.Range(0, Grid.CellCount).Select(ReadCell).ToArray();

        MeasureSpace(manager, freeIds);

        Require(manager.activeWorldId == active && worlds.SequenceEqual(manager.WorldContainers) &&
            layout.SequenceEqual(manager.WorldContainers.Select(Describe)) &&
            pending.SequenceEqual(manager.PendingRocketInteriorDestructions), "World layout changed");
        Require(cells.Length == Grid.CellCount, "Grid resized");
        for (int i = 0; i < cells.Length; i++)
            if (!cells[i].Equals(ReadCell(i))) throw new InvalidOperationException($"Changed cell {i}");
        Log($"Unchanged layout and cells={cells.Length} (world, element, mass, temperature, disease, properties)");
    }

    private static bool IsPlanet(WorldContainer world) =>
        !world.IsModuleInterior && world.GetComponent<AsteroidGridEntity>() != null;

    internal static string Describe(WorldContainer world)
    {
        string kind = world.IsModuleInterior ? "rocket" : IsPlanet(world) ? "planet" : "other";
        return $"id={world.id} kind={kind} type={world.worldType} offset={world.WorldOffset} size={world.WorldSize} " +
            $"start={world.IsStartWorld} discovered={world.IsDiscovered} visited={world.IsDupeVisited}";
    }

    internal static (byte, ushort, float, float, byte, int, byte) ReadCell(int cell) =>
        (Grid.WorldIdx[cell], Grid.ElementIdx[cell], Grid.Mass[cell], Grid.Temperature[cell],
            Grid.DiseaseIdx[cell], Grid.DiseaseCount[cell], Grid.Properties[cell]);

    internal static int ValidateOwnership(WorldContainer[] worlds)
    {
        Require(Grid.WorldIdx.Length == Grid.CellCount && Grid.CellCount == Grid.WidthInCells * Grid.HeightInCells,
            "Grid dimensions disagree");
        var ids = new HashSet<int>();
        byte[] expected = Enumerable.Repeat(Invalid, Grid.CellCount).ToArray();
        foreach (WorldContainer world in worlds)
        {
            int id = world.id;
            Require(id >= 0 && id < Invalid && ids.Add(id) && ClusterManager.Instance.GetWorld(id) == world,
                $"Invalid or duplicate world {id}");
            Vector2I offset = world.WorldOffset;
            Vector2I size = world.WorldSize;
            Require(Fits(offset, size), $"Out of bounds world {id}");
            for (int y = offset.y; y < offset.y + size.y; y++)
            for (int x = offset.x; x < offset.x + size.x; x++)
            {
                int cell = Grid.XYToCell(x, y);
                if (expected[cell] != Invalid) throw new InvalidOperationException($"Overlap at {x},{y}");
                expected[cell] = (byte)id;
            }
        }
        for (int cell = 0; cell < expected.Length; cell++)
            if (Grid.WorldIdx[cell] != expected[cell])
                throw new InvalidOperationException($"Cell {cell} world={Grid.WorldIdx[cell]} expected={expected[cell]}");
        int next = 0;
        while (ids.Contains(next)) next++;
        Log($"ownership verified invalid={Invalid} next={next} freeIds={Invalid - ids.Count}");
        return Invalid - ids.Count;
    }

    private static bool Fits(Vector2I offset, Vector2I size) => size.x > 0 && size.y > 0 &&
        offset.x >= 0 && offset.y >= 0 && offset.x <= Grid.WidthInCells - size.x && offset.y <= Grid.HeightInCells - size.y;

    private static void MeasureSpace(ClusterManager manager, int freeIds)
    {
        var occupied = new List<PendingRocketInteriorDestruction>(manager.PendingRocketInteriorDestructions);
        Vector2I rocket = ROCKETRY.ROCKET_INTERIOR_SIZE;
        Log($"rocket size={rocket}");
        CountSlots("before", occupied, rocket, freeIds);
        Vector2I size = new Vector2I(64, 128);
        Vector2I required = BestFit.GetGridOffset(manager.WorldContainers, occupied, size, out Vector2I offset);
        Log($"64x128 offset={offset} requiredGrid={required}");
        if (!Fits(offset, size) || required.x > Grid.WidthInCells || required.y > Grid.HeightInCells)
        {
            Log("64x128 blocked: first fit exceeds current grid");
            return;
        }
        if (freeIds == 0)
        {
            Log("64x128 blocked: no free world ID");
            return;
        }
        // BestFit only reads the rectangles. Reserve a hypothetical world on a private list.
        occupied.Add(new PendingRocketInteriorDestruction { position = offset, size = size });
        CountSlots("after proposed 64x128", occupied, rocket, freeIds - 1);
    }

    private static void CountSlots(string stage, List<PendingRocketInteriorDestruction> occupied, Vector2I size, int ids)
    {
        var slots = new List<PendingRocketInteriorDestruction>(occupied);
        Require(size.x > 0 && size.y > 0, "Invalid rocket size");
        while (true)
        {
            BestFit.GetGridOffset(ClusterManager.Instance.WorldContainers, slots, size, out Vector2I offset);
            if (!Fits(offset, size)) break;
            slots.Add(new PendingRocketInteriorDestruction { position = offset, size = size });
            Require(slots.Count - occupied.Count <= Grid.CellCount / size.x / size.y, "Invalid packing");
        }
        int count = slots.Count - occupied.Count;
        Log($"{stage} rocketSlots={count} freeIds={ids} usable={Math.Min(count, ids)}");
    }

    internal static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
