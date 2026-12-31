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
            Buildings = SaveLoader.Instance.saveManager.GetLists().SelectMany(group => group.Value)
                .Where(root => root.GetComponent<BuildingComplete>() != null)
                .Select(b => Identity(b.GetComponent<KPrefabID>())).OrderBy(s => s, StringComparer.Ordinal).ToArray(),
            People = Components.LiveMinionIdentities.Items.Select(p => Identity(p.GetComponent<KPrefabID>()))
                .OrderBy(s => s, StringComparer.Ordinal).ToArray(),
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

    private static string Identity(KPrefabID id) => $"{id.InstanceID} {id.PrefabTag} cell={Grid.PosToCell(id)}";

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
            if (Grid.WorldIdx[cell] != 9 || Grid.IsCellBiomeSpaceBiome(cell) != (y >= 99))
                throw new InvalidOperationException($"Wrong planet grid at ({x},{y})");
            if (element == SimHashes.Unobtanium) boundary++;
            if (y == 24 && x >= 10 && x <= 15 && element == SimHashes.Oxygen) gas += Mass[i];
            if (x == 30 && y >= 20 && y <= 25 && element == SimHashes.Water) water += Mass[i];
        }
        Log($"T04 planet gas={gas:R} water={water:R} boundary={boundary}");
        Require(boundary == 314 && Math.Abs(gas - 1.5f) <= 0.001f && Math.Abs(water - 500f) <= 0.001f,
            "Damaged planet samples");
        int site = Grid.XYToCell(640, 85);
        var box = Grid.Objects[site, (int)ObjectLayer.Building];
        var tags = box.GetComponent<TreeFilterable>().AcceptedTags;
        var storage = box.GetComponent<Storage>();
        var granite = SimHashes.Granite.CreateTag();
        float debris = Components.Pickupables.GetWorldItems(9).Where(p => p.storage == null && p.PrefabID() == granite)
            .Sum(p => p.GetComponent<PrimaryElement>().Mass);
        Require(!Grid.Solid[Grid.XYToCell(643, 84)] && box.PrefabID() == StorageLockerConfig.ID &&
            box.GetComponent<PrimaryElement>().Mass == 400f && box.GetComponent<StorageLocker>().UserMaxCapacity == 150f &&
            tags.Count == 1 && tags.Contains(granite) && storage.GetAmountAvailable(granite) == 150f &&
            storage.ExactMassStored() == 150f && Math.Abs(debris - 370f) < 0.01f, "Locker or debris mismatch");
    }
}
