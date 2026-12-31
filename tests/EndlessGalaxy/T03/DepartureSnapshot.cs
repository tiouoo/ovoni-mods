using System.Linq;
using static GalaxyProbe;
using static LayoutProbe;

internal sealed class DepartureSnapshot
{
    private readonly WorldContainer[] worlds = ClusterManager.Instance.WorldContainers.ToArray();
    private readonly string[] layout;
    private readonly MinionIdentity[] people = Components.LiveMinionIdentities.Items.ToArray();
    private readonly (BuildingComplete building, int cell, int id)[] buildings;
    private readonly (int cell, float mass)[] boundaries;

    internal DepartureSnapshot()
    {
        layout = worlds.Select(Describe).ToArray();
        buildings = SaveLoader.Instance.saveManager.GetLists().SelectMany(group => group.Value)
            .Select(root => root.GetComponent<BuildingComplete>()).Where(building => building != null)
            .Select(b => (b, Grid.PosToCell(b), b.GetComponent<KPrefabID>().InstanceID)).ToArray();
        boundaries = Enumerable.Range(0, Grid.CellCount).Where(c => Grid.WorldIdx[c] < worlds.Length &&
            Grid.Element[c].id == SimHashes.Unobtanium).Select(c => (c, Grid.Mass[c])).ToArray();
        Require(buildings.Length > 0 && boundaries.Length > 0 && people.Length == 2, "Missing departure baseline");
    }

    internal void CheckReturn(WorldContainer added)
    {
        var manager = ClusterManager.Instance;
        Require(manager.activeWorld == manager.GetStartWorld() && manager.WorldContainers.Count == worlds.Length + 2 &&
            worlds.SequenceEqual(manager.WorldContainers.Take(worlds.Length)) && layout.SequenceEqual(worlds.Select(Describe)) &&
            manager.PendingRocketInteriorDestructions.Count == 0, "Original layout changed");
        foreach (var world in worlds.Append(added))
        {
            var entity = world.GetComponent<AsteroidGridEntity>();
            var grid = ClusterGrid.Instance;
            Require(grid.GetAsteroidAtCell(entity.Location) == entity &&
                grid.cellContents[entity.Location].Count(e => e is AsteroidGridEntity) == 1,
                $"Missing or duplicate asteroid {world.id}");
        }
        Require(people.All(person => Components.LiveMinionIdentities.Items.Contains(person) &&
            person.GetMyWorld() == manager.activeWorld), "Original people missing");
        foreach (var (building, cell, id) in buildings)
            Require(building != null && Grid.PosToCell(building) == cell && building.GetComponent<KPrefabID>().InstanceID == id,
                $"Lost or moved original building id={id} cell={cell}");
        foreach (var (cell, mass) in boundaries)
            Require(Grid.Solid[cell] && Grid.Element[cell].id == SimHashes.Unobtanium && Grid.Mass[cell] == mass,
                $"Original boundary changed at {cell}");
        Log($"Returned worlds={worlds.Length} buildings={buildings.Length} boundaries={boundaries.Length} people={people.Length}");
    }
}
