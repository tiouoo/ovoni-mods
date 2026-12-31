using System;
using System.Linq;
using static GalaxyProbe;
using static LayoutProbe;

internal sealed class SaveSnapshot
{
    public double Time;
    public float Visited;
    public string[] Worlds;
    public string[] Buildings;
    public string[] People;
    public string[] Items;
    public int[] Boundaries;
    public int[] Elements = new int[8192];
    public float[] Mass = new float[8192];
    public float[] Temperature = new float[8192];

    internal static SaveSnapshot Capture()
    {
        var manager = ClusterManager.Instance;
        var worlds = manager.WorldContainers.OrderBy(w => w.id).ToArray();
        Require(worlds.Length == 11 && manager.activeWorldId == 0 && manager.PendingRocketInteriorDestructions.Count == 0,
            "Unexpected save layout");
        ValidateOwnership(worlds);
        var asteroid = manager.GetWorld(9);
        var cabin = manager.GetWorld(10);
        var entity = asteroid.GetComponent<AsteroidGridEntity>();
        var grid = ClusterGrid.Instance;
        Require(asteroid.IsDiscovered && asteroid.IsDupeVisited && asteroid.WorldSize == new Vector2I(64, 128) &&
            asteroid.WorldOffset == new Vector2I(602, 0) && entity.Location == new AxialI(0, -2) &&
            grid.GetAsteroidAtCell(entity.Location) == entity && grid.cellContents[entity.Location].Count(e => e is AsteroidGridEntity) == 1 &&
            cabin.IsModuleInterior && cabin.ParentWorldId == 0, "Lost asteroid or rocket");
        WriteProbe.CheckMarker(asteroid);
        var result = new SaveSnapshot
        {
            Time = GameClock.Instance.GetTimeAsDouble(),
            Visited = asteroid.DupeVisitedTimestamp,
            Worlds = worlds.Select(w => $"{Describe(w)} parent={w.ParentWorldId}").ToArray(),
            Buildings = BuildingIdentities(),
            People = PersonIdentities(),
            Items = Components.Pickupables.GetWorldItems(9).Select(p => Identity(p.GetComponent<KPrefabID>()) +
                $" stored={p.storage != null}").OrderBy(s => s, StringComparer.Ordinal).ToArray(),
            Boundaries = Enumerable.Range(0, Grid.CellCount).Where(c => Grid.WorldIdx[c] < 9 &&
                Grid.Element[c].id == SimHashes.Unobtanium && Grid.Solid[c]).ToArray()
        };
        Require(result.People.Length == 2 && result.Boundaries.Length == 8165 && result.Buildings.Length > 4046,
            "Missing original objects or boundaries");
        Log($"T04 snapshot time={result.Time:R} buildings={result.Buildings.Length} items={string.Join(", ", result.Items)}");
        result.CapturePlanet();
        return result;
    }

    internal void CompareObjects(SaveSnapshot actual)
    {
        Require(Math.Abs(Time - actual.Time) <= 0.01 && Visited == actual.Visited,
            $"Clock {Time:R} -> {actual.Time:R}, visit {Visited:R} -> {actual.Visited:R}");
        Match("world", Worlds, actual.Worlds);
        Match("building", Buildings, actual.Buildings);
        Match("person", People, actual.People);
        Match("item", Items, actual.Items);
        Require(Boundaries.SequenceEqual(actual.Boundaries), "Boundary positions differ");
    }

    internal void Compare(SaveSnapshot actual)
    {
        CompareObjects(actual);
        for (int i = 0; i < actual.Elements.Length; i++)
        {
            int x = i % 64;
            int y = i / 64;
            bool emptySpace = y >= 99 && Mass[i] == 0 && actual.Mass[i] == 0;
            if (emptySpace && Temperature[i] != actual.Temperature[i])
                Log($"Zero mass in space ({x},{y}) {(SimHashes)Elements[i]} {Temperature[i]:R} -> {actual.Temperature[i]:R} K");
            if (Elements[i] != actual.Elements[i] || !(Math.Abs(Mass[i] - actual.Mass[i]) <= 0.01f) ||
                (!emptySpace && !(Math.Abs(Temperature[i] - actual.Temperature[i]) <= 0.01f)))
                throw new InvalidOperationException($"Planet ({x},{y}) {(SimHashes)Elements[i]}/{Mass[i]:R}/{Temperature[i]:R} " +
                    $"-> {(SimHashes)actual.Elements[i]}/{actual.Mass[i]:R}/{actual.Temperature[i]:R}");
        }
        Log($"Matched {Worlds.Length} worlds, {Buildings.Length} buildings, {People.Length} people, {Items.Length} items, " +
            $"{Boundaries.Length} boundary cells and {Elements.Length} planet cells");
    }

    private static void Match(string kind, string[] expected, string[] actual)
    {
        for (int i = 0; i < Math.Min(expected.Length, actual.Length); i++)
            if (expected[i] != actual[i]) throw new InvalidOperationException($"{kind} {i}: {expected[i]} -> {actual[i]}");
        Require(expected.Length == actual.Length, $"{kind} count {expected.Length} -> {actual.Length}");
    }

    internal static string[] BuildingIdentities() => SaveLoader.Instance.saveManager.GetLists()
        .SelectMany(group => group.Value).Where(root => root.GetComponent<BuildingComplete>() != null)
        .Select(b => Identity(b.GetComponent<KPrefabID>())).OrderBy(s => s, StringComparer.Ordinal).ToArray();

    internal static string[] PersonIdentities() => Components.LiveMinionIdentities.Items
        .Select(p => Identity(p.GetComponent<KPrefabID>())).OrderBy(s => s, StringComparer.Ordinal).ToArray();

    internal static string Identity(KPrefabID id) => $"{id.InstanceID} {id.PrefabTag} cell={Grid.PosToCell(id)}";

    private void CapturePlanet()
    {
        float gas = 0;
        float water = 0;
        int boundary = 0;
        for (int i = 0; i < Elements.Length; i++)
        {
            int x = i % 64;
            int y = i / 64;
            int cell = Grid.XYToCell(602 + x, y);
            var element = Grid.Element[cell].id;
            Elements[i] = (int)element;
            Mass[i] = Grid.Mass[cell];
            Temperature[i] = Grid.Temperature[cell];
            if (!(Mass[i] >= 0 && Mass[i] < float.PositiveInfinity && Temperature[i] >= 0 && Temperature[i] <= 10000) ||
                (Mass[i] > 0 && Temperature[i] == 0))
                throw new InvalidOperationException($"Invalid mass or temperature at ({x},{y})");
            if (Grid.WorldIdx[cell] != 9 || Grid.IsCellBiomeSpaceBiome(cell) != (y >= 99))
                throw new InvalidOperationException($"Wrong planet grid at ({x},{y})");
            if (element == SimHashes.Unobtanium) boundary++;
            if (y == 24 && x >= 10 && x <= 15 && element == SimHashes.Oxygen) gas += Mass[i];
            if (x == 30 && y >= 20 && y <= 25 && element == SimHashes.Water) water += Mass[i];
        }
        Log($"T04 planet gas={gas:R} water={water:R} boundary={boundary}");
        Require(boundary == 314 && Math.Abs(gas - 1.5f) <= 0.001f && Math.Abs(water - 500f) <= 0.001f,
            "Damaged planet samples");
        RocketTrial.CheckStock(ClusterManager.Instance.GetWorld(9), Grid.XYToCell(634, 85));
    }
}
