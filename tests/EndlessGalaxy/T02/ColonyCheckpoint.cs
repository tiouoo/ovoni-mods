using System;
using System.IO;
using System.Linq;
using static GalaxyProbe;
using static LayoutProbe;

internal sealed class ColonyCheckpoint
{
    private readonly string folder;
    private readonly WorldContainer[] original;
    private readonly string[] layout;
    private readonly int[] live;

    internal ColonyCheckpoint(string folder)
    {
        this.folder = folder;
        original = ClusterManager.Instance.WorldContainers.ToArray();
        layout = original.Select(Describe).ToArray();
        live = LiveIds();
        Require(original.Length == 9 && live.Length == 2 && Grid.WidthInCells == 736 && Grid.HeightInCells == 304,
            "Unexpected T01 colony");
        File.WriteAllLines(Path.Combine(folder, "layout.txt"), layout);
    }

    private static int[] LiveIds() => Components.LiveMinionIdentities.Items
        .Select(identity => identity.GetComponent<KPrefabID>().InstanceID).OrderBy(id => id).ToArray();

    internal void Capture(int elapsed, WorldContainer added, bool allocationOnly = false)
    {
        var manager = ClusterManager.Instance;
        Require(manager.WorldContainers.Count == original.Length + (added == null ? 0 : 1) && manager.activeWorldId == 0 &&
            manager.PendingRocketInteriorDestructions.Count == 0 && layout.SequenceEqual(original.Select(Describe)) &&
            original.SequenceEqual(manager.WorldContainers.Take(original.Length)) && live.SequenceEqual(LiveIds()),
            "Original worlds or live minions changed");
        ValidateOwnership(manager.WorldContainers.ToArray());
        CheckPerimeter(added != null || allocationOnly);
        if (added != null)
        {
            var entity = added.GetComponent<AsteroidGridEntity>();
            var entries = ClusterGrid.Instance.cellContents[WriteProbe.Target];
            Require(manager.GetWorld(9) == added && added.IsDiscovered && !added.IsDupeVisited &&
                entity.Location == WriteProbe.Target && entries.Count == 1 && entries[0] == entity,
                "Lost or duplicated asteroid");
        }
        string prefix = Path.Combine(folder, $"step-{elapsed}");
        using (var writer = new BinaryWriter(File.Create(prefix + ".bin")))
        {
            for (int cell = 0; cell < Grid.CellCount; cell++)
            {
                var (owner, element, mass, temperature, disease, count, properties) = ReadCell(cell);
                writer.Write(owner);
                writer.Write(element);
                writer.Write(mass);
                writer.Write(temperature);
                writer.Write(disease);
                writer.Write(count);
                writer.Write(properties);
            }
        }
        int objects = 0;
        using (var writer = new StreamWriter(prefix + ".tsv"))
        {
            foreach (var group in SaveLoader.Instance.saveManager.GetLists())
            foreach (SaveLoadRoot root in group.Value)
            {
                if (added != null && root.gameObject == added.gameObject) continue;
                var prefab = root.GetComponent<KPrefabID>();
                int id = prefab == null ? -1 : prefab.InstanceID;
                int cell = Grid.PosToCell(root.gameObject);
                int world = Grid.IsValidCell(cell) ? Grid.WorldIdx[cell] : ClusterManager.INVALID_WORLD_IDX;
                string kind = root.GetComponent<BuildingComplete>() != null ? "building" : "object";
                if (root.GetComponent<MinionIdentity>() != null && live.Contains(id)) kind = "live";
                writer.WriteLine($"{id}\t{group.Key}\t{kind}\t{world}\t{cell}");
                objects++;
            }
        }
        Log($"Snapshot objects={objects} live={string.Join(",", live)} cells={Grid.CellCount}");
    }

    private static void CheckPerimeter(bool allocated)
    {
        int barriers = 0;
        int checkedCells = 0;
        for (int y = 0; y < 130; y++)
        for (int x = 600; x < 668; x++)
        {
            if (x >= 602 && x < 666 && y < 128) continue;
            bool barrier = allocated && x >= 601 && x <= 666 && y <= 128;
            bool originalBarrier = x == 600 && y < 80;
            bool solid = barrier || originalBarrier;
            var element = solid ? SimHashes.Unobtanium : SimHashes.Vacuum;
            var actual = ReadCell(Grid.XYToCell(x, y));
            if (!actual.Equals((byte.MaxValue, ElementLoader.GetElementIndex(element), solid ? 9999f : 0f,
                originalBarrier ? 293f : 0f, byte.MaxValue, 0, (byte)0)))
                throw new InvalidOperationException($"Unexpected perimeter ({x},{y}) {actual}");
            if (barrier) barriers++;
            checkedCells++;
        }
        Require(checkedCells == 648 && barriers == (allocated ? 322 : 0), "Wrong perimeter size");
        Log($"Perimeter cells={checkedCells} native barriers={barriers}");
    }
}
