using System;
using System.Collections.Generic;
using System.Linq;
using Klei;
using UnityEngine;
using static GalaxyProbe;
using static LayoutProbe;

internal sealed class ColonySnapshot
{
    private readonly ClusterManager manager = ClusterManager.Instance;
    private readonly WorldContainer[] worlds;
    private readonly string[] layout;
    private readonly PendingRocketInteriorDestruction[] pending;
    private readonly int active;
    private readonly WorldDetailSave.OverworldCell[] regions;
    private readonly ProcGen.SubWorld.ZoneType[] zones;
    private readonly (byte, ushort, float, float, byte, int, byte)[] cells;
    private readonly Dictionary<SaveLoadRoot, (Tag tag, int id, Vector3 position)> objects;
    private readonly Dictionary<AxialI, (ClusterGridEntity[] entities, float fraction)> map;

    internal ColonySnapshot(IEnumerable<SaveLoadRoot> inspected = null)
    {
        worlds = manager.WorldContainers.ToArray();
        layout = worlds.Select(Describe).ToArray();
        pending = manager.PendingRocketInteriorDestructions.ToArray();
        active = manager.activeWorldId;
        regions = SaveLoader.Instance.clusterDetailSave.overworldCells.ToArray();
        zones = World.Instance.zoneRenderData.worldZoneTypes.ToArray();
        cells = Enumerable.Range(0, Grid.CellCount).Select(ReadCell).ToArray();
        objects = ReadObjects(inspected);
        ClusterGrid grid = ClusterGrid.Instance;
        map = grid.cellContents.ToDictionary(pair => pair.Key, pair =>
            (pair.Value.ToArray(), grid.GetRevealCompleteFraction(pair.Key)));
        Log($"Baseline objects={objects.Count} mapCells={map.Count} entities={map.Values.Sum(v => v.entities.Length)}");
        var minions = objects.Keys.Where(root => root.GetComponent<MinionIdentity>() != null).ToArray();
        Log($"Live minions={Components.LiveMinionIdentities.Items.Count} identities={minions.Length} " +
            string.Join(", ", minions.GroupBy(root => objects[root].tag).Select(group => $"{group.Key}={group.Count()}")));
        foreach (WorldContainer world in worlds)
        {
            var roots = objects.Keys.Where(root => world.ContainsPoint(root.transform.position)).ToList();
            Log($"id={world.id} objects={roots.Count} buildings={roots.Count(root => root.GetComponent<BuildingComplete>() != null)} " +
                $"identities={roots.Count(root => root.GetComponent<MinionIdentity>() != null)}");
        }
    }

    private static Dictionary<SaveLoadRoot, (Tag, int, Vector3)> ReadObjects(IEnumerable<SaveLoadRoot> inspected)
    {
        var result = new Dictionary<SaveLoadRoot, (Tag, int, Vector3)>();
        foreach (var group in SaveLoader.Instance.saveManager.GetLists())
        foreach (SaveLoadRoot root in group.Value)
            result.Add(root, (group.Key, root.GetComponent<KPrefabID>()?.InstanceID ?? -1, root.transform.position));
        // A relocation trial verifies each rebuilt object separately, including its persistent ID.
        if (inspected != null)
            foreach (var root in inspected)
                Require(root != null && result.Remove(root), "Expected one registered object for separate inspection");
        return result;
    }

    internal void Verify(WorldContainer added = null, bool reattached = false, IEnumerable<SaveLoadRoot> inspected = null)
    {
        int expected = worlds.Length + (added == null ? 0 : 1);
        Require(manager == ClusterManager.Instance && manager.activeWorldId == active &&
            manager.WorldContainers.Count == expected && worlds.SequenceEqual(manager.WorldContainers.Take(worlds.Length)) &&
            layout.SequenceEqual(worlds.Select(Describe)) && pending.SequenceEqual(manager.PendingRocketInteriorDestructions),
            "Original layout changed");
        Require(Grid.WidthInCells == 736 && Grid.HeightInCells == 304 && Grid.CellCount == cells.Length, "Grid resized");
        ValidateOwnership(manager.WorldContainers.ToArray());
        var currentRegions = SaveLoader.Instance.clusterDetailSave.overworldCells;
        Require(currentRegions.Count == regions.Length + (added == null ? 0 : 1) &&
            regions.SequenceEqual(currentRegions.Take(regions.Length)), "Unexpected region change");
        var region = added == null ? null : currentRegions.Last();
        if (added != null) Require(region.zoneType == ProcGen.SubWorld.ZoneType.Sandstone, "Wrong region type");
        int compared = 0;
        for (int i = 0; i < cells.Length; i++)
        {
            int x = i % 736;
            int y = i / 736;
            bool interior = added != null && x >= added.WorldOffset.x && x < added.WorldOffset.x + 64 &&
                y >= added.WorldOffset.y && y < added.WorldOffset.y + 126;
            if ((region != null && region.poly.Contains(new Vector2(x, y)) != interior) ||
                World.Instance.zoneRenderData.worldZoneTypes[i] != (interior ? region.zoneType : zones[i]))
                throw new InvalidOperationException($"Wrong zone at ({x},{y})");
            if (added != null && Grid.WorldIdx[i] == added.id) continue;
            if (reattached && y <= 128 && x >= added.WorldOffset.x - 1 && x <= added.WorldOffset.x + 64)
            {
                var (owner, element, mass, _, _, _, _) = cells[i];
                Require(owner == byte.MaxValue && ElementLoader.elements[element].IsVacuum && mass == 0 &&
                    Grid.WorldIdx[i] == owner && Grid.Element[i].id == SimHashes.Unobtanium && Grid.Mass[i] == 9999 &&
                    Grid.Solid[i] && Grid.DiseaseCount[i] == 0 && Grid.Properties[i] == 0, "Bad reattached barrier");
                continue;
            }
            if (!cells[i].Equals(ReadCell(i)))
                throw new InvalidOperationException($"Cell {i} was {cells[i]}, now {ReadCell(i)}");
            compared++;
        }
        var current = ReadObjects(inspected);
        foreach (var pair in objects)
            if (pair.Key == null || !current.TryGetValue(pair.Key, out var value) || !value.Equals(pair.Value))
                throw new InvalidOperationException($"Lost or changed object {pair.Value}");
        foreach (SaveLoadRoot root in current.Keys.Except(objects.Keys))
            Require(!reattached && added != null && root.gameObject == added.gameObject, $"Unexpected object {current[root]}");

        ClusterGrid grid = ClusterGrid.Instance;
        Require(grid.cellContents.Count == map.Count, "Map size changed");
        AsteroidGridEntity asteroid = reattached ? null : added?.GetComponent<AsteroidGridEntity>();
        var revealed = new List<AxialI>();
        if (asteroid != null)
            revealed.AddRange(map.Keys.Where(cell => grid.IsInRange(asteroid.Location, cell, 1) && map[cell].fraction < 1f));
        int peeked = 0;
        foreach (var pair in map)
        {
            AxialI location = pair.Key;
            var entries = grid.cellContents[location];
            if (asteroid != null && location == asteroid.Location)
                Require(pair.Value.entities.Length == 0 && entries.Count == 1 && entries[0] == asteroid,
                    $"Expected one new asteroid at {location}, found {entries.Count}");
            else
                Require(pair.Value.entities.SequenceEqual(entries), $"Map contents changed at {location}");
            float fraction = pair.Value.fraction;
            if (revealed.Contains(location)) fraction = 1f;
            else if (revealed.Any(cell => grid.IsInRange(cell, location, 2)))
            {
                fraction = Mathf.Max(fraction, 0.01f / TUNING.ROCKETRY.CLUSTER_FOW.POINTS_TO_REVEAL);
                if (fraction > pair.Value.fraction) peeked++;
            }
            float actual = grid.GetRevealCompleteFraction(location);
            Require(actual == fraction, $"Fog ({location.r},{location.q}) was {pair.Value.fraction}, expected={fraction} actual={actual}");
        }
        Log($"Unchanged cells={compared} objects={objects.Count} active={active} mapChecked={map.Count} revealed={revealed.Count} peeked={peeked}");
    }
}
