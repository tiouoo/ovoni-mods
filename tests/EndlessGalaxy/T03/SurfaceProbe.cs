using System;
using System.Collections;
using System.Linq;
using HarmonyLib;
using Ovoni.Mods.EndlessGalaxy;
using UnityEngine;
using static GalaxyProbe;
using static LayoutProbe;

internal static class SurfaceProbe
{
    internal static IEnumerator Run(string request)
    {
        var manager = ClusterManager.Instance;
        var original = request == "Store" ? new DepartureSnapshot() : null;
        WorldContainer home = manager.GetStartWorld();
        AxialI origin = home.GetComponent<AsteroidGridEntity>().Location;
        var grid = ClusterGrid.Instance;
        var candidates = AxialUtil.GetRing(origin, 2).Where(cell => grid.IsValidCell(cell) &&
            !grid.IsCellVisible(cell) && grid.cellContents[cell].Count == 0 &&
            AxialUtil.GetRing(cell, 1).Any(next => grid.IsInRange(next, origin, 1) &&
                grid.IsCellVisible(next) && grid.GetAsteroidAtCell(next) == null)).ToArray();
        Log($"T03 origin=({origin.r},{origin.q}) candidates={candidates.Length}");
        Require(candidates.Length > 0 && manager.WorldContainers.Count == 9 && manager.activeWorld == home,
            "Missing two-hex target or unexpected home");
        AxialI target = candidates[0];
        Log($"Target=({target.r},{target.q})");
        WriteProbe.CheckSaving(0);
        try
        {
            using (var write = new AsteroidWrite(target))
            {
                var terrain = LocalTerrain.Generate(SaveLoader.Instance.clusterDetailSave.globalWorldSeed, openSky: true);
                WorldContainer world = write.Commit(terrain, openSky: true);
                Log(Describe(world));
                WriteProbe.CheckSaving(1);
                Require(world.id == 9 && world.WorldOffset == new Vector2I(602, 0) && world.WorldSize == new Vector2I(64, 128),
                    "Unexpected landing site");
                var rocket = new RocketTrial(home, world);
                ArchiveProbe.Check(home, "home", ArchiveBlock.Home);
                ArchiveProbe.Check(manager.GetWorld(1), "original", ArchiveBlock.Original);
                if (ArchiveProbe.Enabled)
                    for (int frame = 0; frame < 5; frame++) yield return null;
                ArchiveProbe.Check(world, "new");
                if (request != "Surface" && request != "Rocket")
                {
                    var provision = rocket.Provision();
                    while (provision.MoveNext()) yield return null;
                }
                Resume();
                var wait = Advance(1);
                while (wait.MoveNext()) yield return null;
                CheckSurface(world, terrain);
                world.LookAtSurface();
                var entity = world.GetComponent<AsteroidGridEntity>();
                Require(grid.GetAsteroidAtCell(target) == entity && grid.IsCellVisible(target) &&
                    grid.cellContents[target].Count == 1 && manager.GetDiscoveredAsteroidIDsSorted().Contains(world.id),
                    "Missing asteroid or discovery");
                ManagementMenu.Instance.ToggleClusterMap();
                for (int i = 0; i < 10; i++) yield return null;
                var map = ClusterMapScreen.Instance;
                Require(map.IsScreenActive() && map.GetEntityVisAnim(entity) != null, "Missing asteroid visual");
                map.SelectHex(map.GetClusterMapHexAtLocation(target));
                yield return null;
                Require(Traverse.Create(map).Field("m_selectedEntity").GetValue<ClusterGridEntity>() == entity,
                    "Starmap selected the wrong entity");
                Log("Starmap selected the new asteroid");
                ManagementMenu.Instance.CloseAll();
                yield return null;
                foreach (WorldContainer destination in new[] { world, home })
                {
                    var change = Switch(destination);
                    while (change.MoveNext()) yield return null;
                    if (destination == world)
                    {
                        ArchiveProbe.Check(world, "view", ArchiveBlock.Current);
                        for (int x = 16; x <= 47; x++)
                            Require(Grid.Visible[Grid.XYToCell(602 + x, 85)] > 0, $"Unrevealed surface x={x}");
                    }
                }
                CheckSurface(world, terrain);
                Require(!world.IsDupeVisited && manager.activeWorld == home, "Unexpected visit or active world");
                if (request != "Surface")
                {
                    var trial = rocket.Run(request);
                    while (trial.MoveNext()) yield return null;
                }
                original?.CheckReturn(world);
                WriteProbe.CheckMarker(world);
                WriteProbe.CheckSaving(1);
                write.Complete();
            }
        }
        finally
        {
            WriteProbe.CheckSaving(0);
        }
        Log($"T03 {request} verified");
    }

    private static void CheckSurface(WorldContainer world, TerrainCell[] terrain)
    {
        ValidateOwnership(ClusterManager.Instance.WorldContainers.ToArray());
        int boundary = 0;
        for (int i = 0; i < terrain.Length; i++)
        {
            int x = i % 64;
            int y = i / 64;
            int cell = Grid.XYToCell(602 + x, y);
            if (Grid.WorldIdx[cell] != world.id || Grid.IsCellBiomeSpaceBiome(cell) != (y >= 99))
                throw new InvalidOperationException($"Wrong ownership or zone at ({x},{y})");
            if (terrain[i].Element == SimHashes.Unobtanium) boundary++;
            if (y < 78 && terrain[i].Element != SimHashes.Unobtanium) continue;
            if (Grid.Element[cell].id != terrain[i].Element || Grid.Mass[cell] != terrain[i].Mass ||
                Grid.Solid[cell] != (terrain[i].Element != SimHashes.Vacuum))
                throw new InvalidOperationException($"Surface ({x},{y}) {Grid.Element[cell].id} mass={Grid.Mass[cell]} solid={Grid.Solid[cell]}");
        }
        Require(boundary == 314 && world.maximumBounds.y >= 100, "Landing clearance missing");
        Log($"Surface checked boundary={boundary} ceiling={world.maximumBounds.y} flat=32");
    }

    internal static void Resume()
    {
        var speed = SpeedControlScreen.Instance;
        speed.SetSpeed(1);
        for (int i = 0; i < 8 && speed.IsPaused; i++) speed.Unpause(false);
        Require(!speed.IsPaused, "Simulation still paused");
    }

    internal static IEnumerator Advance(double seconds)
    {
        double goal = GameClock.Instance.GetTimeAsDouble() + seconds;
        float timeout = Time.realtimeSinceStartup + 15;
        while (GameClock.Instance.GetTimeAsDouble() < goal)
        {
            Require(Time.realtimeSinceStartup < timeout, "Simulation stalled");
            yield return null;
        }
    }

    internal static IEnumerator Switch(WorldContainer destination)
    {
        var selector = WorldSelector.Instance;
        Require(selector.worldRows.TryGetValue(destination.id, out var row) && row.gameObject.activeSelf,
            $"Missing world row {destination.id}");
        selector.OnWorldRowClicked(destination.id);
        float start = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - start < 1f || ClusterManager.Instance.activeWorld != destination)
        {
            Require(Time.realtimeSinceStartup - start < 10f, $"World switch stalled {destination.id}");
            yield return null;
        }
        int cameraCell = Grid.PosToCell(CameraController.Instance.transform.position);
        Require(Grid.IsValidCell(cameraCell) && Grid.WorldIdx[cameraCell] == destination.id,
            $"Wrong camera cell {cameraCell} for world {destination.id}");
        Log($"World row active={destination.id} camera={Grid.CellToXY(cameraCell)}");
    }
}
