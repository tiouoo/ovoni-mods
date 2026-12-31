using System;
using System.Collections;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Ovoni.Mods.EndlessGalaxy;
using UnityEngine;
using static GalaxyProbe;
using static LayoutProbe;
using static SaveSnapshot;

internal static class DualProbe
{
    internal static readonly AxialI Second = new AxialI(0, -2);
    internal const int SecondSeed = -1619280120;
    internal const string SecondName = "Ovoni Beta";

    internal static IEnumerator Run(string folder, string mode)
    {
        var manager = ClusterManager.Instance;
        var catalog = PlanetCatalog.Current;
        var expected = Path.Combine(folder, "expected.json");
        Require(SpeedControlScreen.Instance.IsPaused && SaveLoader.GetActiveSaveFilePath() == Path.Combine(folder, "input.sav"),
            "Unexpected save or speed");
        var a = manager.GetWorld(9);
        if (mode == "Dual")
        {
            Require(FreezeProbe.LoadFrozen(folder) == a, "Missing original asteroid");
            var original = Read(a);
            var add = CreateSecond(a);
            while (add.MoveNext()) yield return null;
            original.Verify(a);
            var b = manager.GetWorld(10);
            var freeze = FreezeProbe.Change(b, true);
            while (freeze.MoveNext()) yield return null;
            var second = Read(b);
            var advance = RegionProbe.Observe(b, true, 50);
            while (advance.MoveNext()) yield return null;
            original.Verify(a);
            second.Verify(b);
            var save = SavePair(folder, false);
            while (save.MoveNext()) yield return null;
        }
        else
        {
            SaveTrial.CheckHeader(Path.Combine(folder, "input.sav"), false);
            WriteProbe.CheckMigration(folder);
            Require(!catalog.Migrated && catalog.LoadError == null, catalog.LoadError ?? "Unexpected migration");
            var b = manager.GetWorld(10);
            FreezeProbe.CheckRadiation(a, b);
            string actual = DescribePair();
            File.WriteAllText(Path.Combine(folder, "actual.json"), actual);
            Require(actual == File.ReadAllText(expected), "Dual planet save changed across reload");
            var first = catalog.Find(a);
            var second = catalog.Find(b);
            byte[] saved = first.snapshot;
            try
            {
                first.snapshot = second.snapshot;
                FaultProbe.CheckSaveGuard(folder, "Planet snapshot identity");
                var request = new ArchiveRequest(a, false);
                request.Start();
                while (request.IsPending) yield return null;
                Require(!request.Succeeded && request.Blockers.Single().reason == ArchiveBlock.InvalidSnapshot &&
                    first.archived && second.archived, "Cross-planet snapshot accepted");
            }
            finally
            {
                first.snapshot = saved;
            }
            Require(DescribePair() == actual, "Snapshot rejection changed state");
            var original = Read(a);
            var other = Read(b);
            float oxygen = Grid.Mass[Grid.XYToCell(612, 24)];
            var restore = FreezeProbe.ThawAndCheck(a, original, oxygen);
            while (restore.MoveNext()) yield return null;
            other.Verify(b);
            Require(!catalog.IsFrozen(a) && catalog.IsFrozen(b), "Wrong thawed planet");
            var refreeze = FreezeProbe.Change(a, true);
            while (refreeze.MoveNext()) yield return null;
            original = Read(a);
            var thaw = FreezeProbe.Change(b, false);
            while (thaw.MoveNext()) yield return null;
            var advance = RegionProbe.Observe(b, false, 50);
            while (advance.MoveNext()) yield return null;
            original.Verify(a);
            SnapshotProbe.CheckChanged(other, b);
            PhysicsProbe.Check(LocalTerrain.Generate(SecondSeed), 100, b, 225);
            Require(catalog.IsFrozen(a) && !catalog.IsFrozen(b), "Wrong refrozen planet");
        }
        Require(catalog.SaveError() == null, "Unusable planet catalog");
        WriteProbe.CheckSaving(0);
        Log($"T07 {mode} verified");
    }

    internal static IEnumerator SavePair(string folder, bool swapped)
    {
        string state = DescribePair(swapped);
        File.WriteAllText(Path.Combine(folder, "expected.json"), state);
        TestPaths.SaveManual();
        for (int frame = 0; frame < 15; frame++) yield return null;
        var output = Path.Combine(folder, "manual.sav");
        Require(SaveLoader.GetActiveSaveFilePath() == output && state == DescribePair(swapped), "Changed dual save");
        SaveTrial.CheckHeader(output, false);
    }

    internal static IEnumerator CreateSecond(WorldContainer a, bool reuse = false)
    {
        var catalog = PlanetCatalog.Current;
        var first = catalog.Find(a);
        string colony = catalog.Colony;
        var before = new ColonySnapshot();
        var terrain = LocalTerrain.Generate(SecondSeed);
        WorldContainer b;
        using (var duplicate = new AsteroidWrite(first.location))
            WriteProbe.Reject<InvalidOperationException>(() => duplicate.Generate(SecondName), "Planet already registered");
        using var write = new AsteroidWrite(Second);
        int id = reuse ? 9 : 10;
        int x = reuse ? 602 : 668;
        WriteTrace.Begin(terrain, id, x);
        try
        {
            WriteProbe.Reject<InvalidDataException>(() => write.Generate(" "), "Missing planet name");
            byte[] saved = first.snapshot;
            try
            {
                first.snapshot = null;
                WriteProbe.Reject<InvalidDataException>(() => write.Generate(SecondName), "Invalid archive state");
            }
            finally
            {
                first.snapshot = saved;
            }
            before.Verify();
            WriteTrace.CheckCounts(0, 0);
            WriteProbe.CheckSaving(0);
            b = write.Generate(SecondName);
            Log($"Dual added {Describe(b)} seed={catalog.Find(b).seed}");
            WriteTrace.CheckCounts(1, 5394);
        }
        finally
        {
            WriteTrace.End();
        }
        before.Verify(b);
        Require(b.id == id && b.WorldOffset == new Vector2I(x, 0) && catalog.Colony == colony && catalog.Find(a) == first &&
            catalog.Find(b).seed == SecondSeed && catalog.Find(b).generationRules == 1 && catalog.Count == 2,
            "Second planet identity changed");
        WriteProbe.CheckSaving(1);
        var warmup = RegionProbe.Observe(b, false, 50);
        while (warmup.MoveNext()) yield return null;
        PhysicsProbe.Check(terrain, 50, b, 225);
        string expectedError = reuse ? "Released planet pending restoration." : null;
        Require(catalog.SaveError() == expectedError, "Second generation damaged the first planet");
        write.Complete();
    }

    internal static PlanetSnapshot Read(WorldContainer world)
    {
        var catalog = PlanetCatalog.Current;
        var record = catalog.Find(world);
        var snapshot = PlanetSnapshot.Read(record.snapshot, catalog.Colony, record);
        snapshot.Verify(world);
        return snapshot;
    }

    internal static string DescribePair(bool swapped = false)
    {
        var manager = ClusterManager.Instance;
        var catalog = PlanetCatalog.Current;
        var worlds = manager.WorldContainers.ToArray();
        var people = PersonIdentities();
        var buildings = BuildingIdentities();
        Require(manager.activeWorldId == 0 && worlds.Length == 11 && ValidateOwnership(worlds) == 244 &&
            manager.PendingRocketInteriorDestructionCount == 0 && people.Length == 2 && buildings.Length == 4046 &&
            catalog.Count == 2 && catalog.SaveError() == null && !catalog.Migrated &&
            catalog.Colony == SaveLoader.Instance.GameInfo.colonyGuid.ToString("N"), "Dual colony state");
        foreach (var world in worlds)
        {
            bool marked = world.id == 9 || world.id == 10;
            Require(world.HasTag(GeneratedAsteroid.Marker) == marked && world.GetComponents<AsteroidVisit>().Length == (marked ? 1 : 0) &&
                (catalog.Find(world) != null) == marked, "Wrong generated asteroid");
        }
        var planets = worlds.Skip(9).Select(world =>
        {
            var record = catalog.Find(world);
            bool first = world.id == (swapped ? 10 : 9);
            var entity = world.GetComponent<AsteroidGridEntity>();
            Require(catalog.IsFrozen(world) && record.archived && catalog.Find(record.location) == world &&
                record.location == (first ? WriteProbe.Target : Second) && record.seed == (first ? 703825761 : SecondSeed) &&
                record.generationRules == (first ? 0 : 1) && record.name == (first ? "OvoniEndlessGalaxy" : SecondName) &&
                world.WorldOffset == new Vector2I(world.id == 9 ? 602 : 668, 0) && ClusterGrid.Instance.cellContents[record.location].Single() == entity &&
                ArchiveEligibility.Check(world).Count == 0, "Wrong asteroid binding or reference");
            var snapshot = Read(world);
            Log($"Dual world={world.id} seed={record.seed} time={snapshot.Time:R} bytes={record.snapshot.Length}");
            return new { Star = Identity(world.GetComponent<KPrefabID>()), Snapshot = record.snapshot, Mute = ObjectProbe.MuteLabel(world) };
        }).ToArray();
        return JsonConvert.SerializeObject(new { Time = GameClock.Instance.GetTimeAsDouble(), Worlds = worlds.Select(Describe),
            People = people, Buildings = buildings, Planets = planets });
    }
}
