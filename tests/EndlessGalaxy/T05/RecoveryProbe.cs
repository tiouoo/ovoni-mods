using System;
using System.Collections;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Ovoni.Mods.EndlessGalaxy;
using static GalaxyProbe;
using static LayoutProbe;
using static SaveSnapshot;

internal static class RecoveryProbe
{
    internal static IEnumerator Run(string folder, string request)
    {
        WriteProbe.CheckSaving(0);
        string input = Path.Combine(folder, "input.sav");
        string expected = Path.Combine(folder, "expected.json");
        Require(SpeedControlScreen.Instance.IsPaused && SaveLoader.GetActiveSaveFilePath() == input,
            "Unexpected initial save or speed");
        if (request == "Retry")
        {
            using (var write = WriteProbe.Create())
            {
                WriteProbe.Commit(write, out _);
                FaultProbe.PlaceItems();
                for (int i = 0; i < 5; i++) yield return null;
                WriteProbe.CheckSaving(1);
                File.WriteAllText(expected, CheckRecoveredWorld());
                write.Complete();
            }
            WriteProbe.CheckSaving(0);
            TestPaths.SaveManual();
            string output = Path.Combine(folder, "manual.sav");
            Require(SaveLoader.GetActiveSaveFilePath() == output, "Retry save pointer");
            SaveTrial.CheckHeader(output, false);
            for (int i = 0; i < 15; i++) yield return null;
        }
        else
        {
            SaveTrial.CheckHeader(input, false);
            string actual = CheckRecoveredWorld();
            WriteProbe.CheckMigration(folder);
            File.WriteAllText(Path.Combine(folder, "actual.json"), actual);
            Require(SaveTrial.ReadCheckpoint(expected) == actual, "Recovered object identities or clock changed");
            SurveyProbe.Inspect(ClusterManager.Instance.GetWorld(9), 2);
        }
        WriteProbe.CheckSaving(0);
        Log($"T05 {request} verified");
    }

    internal static string CheckRecoveredWorld()
    {
        var manager = ClusterManager.Instance;
        var worlds = manager.WorldContainers.ToArray();
        Require(worlds.Length == 10 && manager.activeWorldId == 0 && manager.PendingRocketInteriorDestructions.Count == 0 &&
            ValidateOwnership(worlds) == 245 && SpeedControlScreen.Instance.IsPaused, "Recovery layout");
        var asteroid = manager.GetWorld(9);
        WriteProbe.CheckMarker(asteroid);
        Require(asteroid.WorldSize == new Vector2I(64, 128) && asteroid.WorldOffset == new Vector2I(602, 0) &&
            asteroid.IsDiscovered && !asteroid.IsDupeVisited && asteroid.ParentWorldId == 9 &&
            ClusterGrid.Instance.cellContents[WriteProbe.Target].Single() == asteroid.GetComponent<AsteroidGridEntity>(),
            "Recovered asteroid mismatch");
        var terrain = LocalTerrain.Generate(703825761);
        for (int i = 0; i < terrain.Length; i++)
        {
            int cell = Grid.XYToCell(602 + i % 64, i / 64);
            if (Grid.WorldIdx[cell] != 9 || Grid.Element[cell].id != terrain[i].Element || Grid.Mass[cell] != terrain[i].Mass ||
                Grid.IsCellBiomeSpaceBiome(cell) != (i / 64 >= 126))
                throw new InvalidOperationException($"Recovery cell {cell} {Grid.Element[cell].id} {Grid.Mass[cell]:R}kg");
        }
        var items = Components.Pickupables.GetWorldItems(9).OrderBy(p => Grid.PosToCell(p)).ToArray();
        Require(items.Length == 2, $"Recovered {items.Length} items");
        CheckItem(items[0], 632, SimHashes.Granite, 17f);
        CheckItem(items[1], 634, SimHashes.Copper, 23f);
        var buildings = BuildingIdentities();
        var people = PersonIdentities();
        Require(buildings.Length == 4046 && people.Length == 2, "Original colony mismatch");
        Log($"Recovery checked worlds={worlds.Length} buildings={buildings.Length} cells={terrain.Length} items={items.Length}");
        return JsonConvert.SerializeObject(new
        {
            Time = GameClock.Instance.GetTimeAsDouble(),
            Worlds = worlds.Select(Describe),
            Buildings = buildings,
            People = people,
            Items = items.Select(p => Identity(p.GetComponent<KPrefabID>()))
        });
    }

    private static void CheckItem(Pickupable item, int x, SimHashes element, float mass)
    {
        var material = item.GetComponent<PrimaryElement>();
        Require(item.storage == null && Grid.PosToCell(item) == Grid.XYToCell(x, 110) &&
            material.ElementID == element && material.Mass == mass, $"Unexpected {element} stack");
        Log($"Verified {Identity(item.GetComponent<KPrefabID>())} {mass}kg");
    }
}
