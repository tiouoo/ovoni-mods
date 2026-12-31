using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using Newtonsoft.Json;
using Ovoni.Mods.EndlessGalaxy;
using UnityEngine;
using static GalaxyProbe;
using static LayoutProbe;
using static SaveSnapshot;

internal static class FreezeProbe
{
    private static int Pauses => Traverse.Create(SpeedControlScreen.Instance).Field<int>("pauseCount").Value;
    private static readonly HashSet<int> RadiationCells = new HashSet<int>();
    private static string radiationError;

    [HarmonyPatch(typeof(SimMessages), nameof(SimMessages.ModifyRadiationOnCell))]
    private static class RadiationTrace
    {
        private static void Prefix(int gameCell, float radiationDelta)
        {
            if (PlanetCatalog.Current?.Restoring != true) return;
            Grid.CellToXY(gameCell, out int x, out int y);
            if (x < 602 || x >= 666 || y < 126 || y >= 128 || Grid.WorldIdx[gameCell] != 9 || radiationDelta != 250f ||
                Grid.Radiation[gameCell] != 0 || !RadiationCells.Add(gameCell) || ClusterManager.Instance.CanSave ||
                !SpeedControlScreen.Instance.IsPaused)
                radiationError = $"Unexpected radiation correction at {gameCell} value={radiationDelta:R}";
        }
    }

    internal static IEnumerator Run(string folder, string mode)
    {
        Require(SpeedControlScreen.Instance.IsPaused && SaveLoader.GetActiveSaveFilePath() == Path.Combine(folder, "input.sav"),
            "Unexpected speed or input");
        WorldContainer world;
        string expected = Path.Combine(folder, "expected.json");
        if (mode == "Freeze")
        {
            using (var write = WriteProbe.Create())
            {
                var terrain = WriteProbe.Commit(write, out world);
                var warmup = RegionProbe.Observe(world, false, 50);
                while (warmup.MoveNext()) yield return null;
                PhysicsProbe.Check(terrain, 50);
                Reject(world, true, ArchiveBlock.Busy);
                WriteProbe.CheckSaving(1);
                write.Complete();
            }
            var test = CheckLock(world, folder);
            while (test.MoveNext()) yield return null;
            SimMessages.ReplaceElement(Grid.XYToCell(650, 23), SimHashes.Copper, CellEventLogger.Instance.SandBoxTool, 100f, 280f);
            SimMessages.ReplaceElement(Grid.XYToCell(651, 23), SimHashes.Copper, CellEventLogger.Instance.SandBoxTool, 100f, 320f);
            // Request in the write frame. The lock must wait for the simulator to publish the new temperatures.
            var freeze = Change(world, true);
            while (freeze.MoveNext()) yield return null;
            Require(Grid.Temperature[Grid.XYToCell(650, 23)] == 280f && Grid.Temperature[Grid.XYToCell(651, 23)] == 320f,
                "Frozen readback lagged behind the write");
        }
        else
        {
            SaveTrial.CheckHeader(Path.Combine(folder, "input.sav"), false);
            world = ClusterManager.Instance.GetWorld(9);
            WriteProbe.CheckMigration(folder);
            if (PlanetCatalog.Current.LoadError != null) InspectLoadFailure(world);
            string actual = DescribeFrozen(world);
            Log($"Radiation readback cells={RadiationCells.Count}");
            Require(radiationError == null && RadiationCells.Count == 128, radiationError ?? "Missing radiation corrections");
            File.WriteAllText(Path.Combine(folder, "actual.json"), actual);
            Require(File.ReadAllText(expected) == actual, "Loaded world or snapshot differs");
        }
        var catalog = PlanetCatalog.Current;
        var record = catalog.Find(world);
        Reject(world, true, ArchiveBlock.WrongState);
        var snapshot = PlanetSnapshot.Read(record.snapshot, catalog.Colony, record);
        snapshot.Verify(world);
        float oxygen = Grid.Mass[Grid.XYToCell(612, 24)];
        foreach (int count in new[] { 5, 45, 100 })
        {
            var frozen = RegionProbe.Observe(world, true, count);
            while (frozen.MoveNext()) yield return null;
            snapshot.Verify(world);
            WriteProbe.CheckSaving(0);
            Require(record.archived && ClusterGrid.Instance.GetAsteroidAtCell(record.location) == world.GetComponent<AsteroidGridEntity>(),
                "Lost frozen star");
        }
        if (mode == "Freeze")
        {
            File.WriteAllText(expected, DescribeFrozen(world));
            TestPaths.SaveManual();
            string file = Path.Combine(folder, "manual.sav");
            Require(SaveLoader.GetActiveSaveFilePath() == file, "Freeze save pointer");
            SaveTrial.CheckHeader(file, false);
            for (int i = 0; i < 15; i++) yield return null;
            Require(File.ReadAllText(expected) == DescribeFrozen(world), "Saving changed frozen world");
        }
        var thaw = Change(world, false);
        while (thaw.MoveNext()) yield return null;
        snapshot.Verify(world);
        Reject(world, false, ArchiveBlock.WrongState);
        var resumed = RegionProbe.Observe(world, false, 50);
        while (resumed.MoveNext()) yield return null;
        PhysicsProbe.Check(LocalTerrain.Generate(703825761), 100);
        Require(Grid.Mass[Grid.XYToCell(612, 24)] < oxygen && Grid.Temperature[Grid.XYToCell(650, 23)] > 280.01f &&
            Grid.Temperature[Grid.XYToCell(651, 23)] < 319.99f, "Missing gas or heat movement after thaw");
        SnapshotProbe.CheckChanged(snapshot, world);
        if (mode == "Freeze")
        {
            SurfaceProbe.Resume();
            var running = SurfaceProbe.Advance(1);
            while (running.MoveNext()) yield return null;
            Require(Pauses == 0, "Expected running simulation");
            var freeze = Change(world, true);
            while (freeze.MoveNext()) yield return null;
            Require(Pauses == 0, "Running archive left game paused");
            var active = RegionProbe.Observe(world, true, 10);
            while (active.MoveNext()) yield return null;
            PlanetSnapshot.Read(record.snapshot, catalog.Colony, record).Verify(world);
            Log("Archive from running simulation verified");
        }
        WriteProbe.CheckMarker(world);
        WriteProbe.CheckSaving(0);
        Log($"T06 {mode} verified");
    }

    private static void InspectLoadFailure(WorldContainer world)
    {
        var catalog = PlanetCatalog.Current;
        Log($"Load error: {catalog.LoadError}");
        var record = Traverse.Create(catalog).Field<List<PlanetRecord>>("planets").Value.Single();
        var snapshot = PlanetSnapshot.Read(record.snapshot, catalog.Colony, record);
        int differences = 0;
        for (int i = 0; i < snapshot.Cells.Length; i++)
        {
            var actual = new ArchivedCell(Grid.XYToCell(602 + i % 64, i / 64));
            if (snapshot.Cells[i].Equals(actual)) continue;
            differences++;
            if (differences <= 2 || i % 64 == 0) Log($"Readback ({i % 64},{i / 64}) {snapshot.Cells[i]} -> {actual}");
        }
        Log($"Frozen load differences={differences}");
    }

    private static string DescribeFrozen(WorldContainer world)
    {
        var manager = ClusterManager.Instance;
        var worlds = manager.WorldContainers.ToArray();
        WriteProbe.CheckMarker(world);
        var catalog = PlanetCatalog.Current;
        var record = catalog.Find(world);
        Require(record.archived && manager.activeWorldId == 0 && worlds.Length == 10 && ValidateOwnership(worlds) == 245 &&
            manager.PendingRocketInteriorDestructionCount == 0 && ArchiveEligibility.Check(world).Count == 0,
            "Unexpected frozen layout or blocker");
        var snapshot = PlanetSnapshot.Read(record.snapshot, catalog.Colony, record);
        snapshot.Verify(world);
        var clock = GameClock.Instance.GetTimeAsDouble();
        Require(clock - snapshot.Time >= 29.5, "Frozen interval too short");
        var people = PersonIdentities();
        var buildings = BuildingIdentities();
        Require(people.Length == 2 && buildings.Length == 4046, "Lost original colony");
        Log($"Frozen at {snapshot.Time:R}, checked at {clock:R}, size={record.snapshot.Length}, cells={snapshot.Cells.Length}");
        return JsonConvert.SerializeObject(new
        {
            Time = clock, Worlds = worlds.Select(Describe), Buildings = buildings, People = people,
            Star = Identity(world.GetComponent<KPrefabID>()), Snapshot = record.snapshot
        });
    }

    private static void Reject(WorldContainer world, bool archive, ArchiveBlock reason)
    {
        int pauses = Pauses;
        var request = new ArchiveRequest(world, archive);
        using var run = request.Run();
        Require(!run.MoveNext() && !request.Succeeded && request.Blockers.Single().reason == reason && Pauses == pauses,
            $"Expected immediate rejection {reason}");
        Log($"Archive rejected {reason}");
    }

    private static IEnumerator CheckLock(WorldContainer world, string folder)
    {
        int pauses = Pauses;
        var original = new ColonySnapshot();
        var catalog = PlanetCatalog.Current;
        var record = catalog.Find(world);
        var cancel = new ArchiveRequest(world, true);
        using (var pending = cancel.Run())
        {
            Require(pending.MoveNext() && catalog.Pending == cancel && Pauses == pauses + 1, "Missing lock");
            WriteProbe.CheckSaving(1);
            Reject(world, true, ArchiveBlock.Busy);
            FaultProbe.CheckSaveGuard(folder, "Planet archive in progress.");
            cancel.Cancel();
            Require(!pending.MoveNext() && cancel.Blockers.Single().reason == ArchiveBlock.Cancelled, "Cancel ignored");
        }
        WriteProbe.CheckSaving(0);
        var late = new ArchiveRequest(world, true);
        using (var pending = late.Run())
        {
            Require(pending.MoveNext(), "Did not acquire second lock");
            var marker = world.gameObject.AddComponent<UnknownArchiveComponent>();
            while (pending.MoveNext()) yield return null;
            Require(!late.Succeeded && late.Blockers.Single().reason == ArchiveBlock.UnknownComponent && marker.Value == 37,
                "Late unknown component passed lock");
            UnityEngine.Object.Destroy(marker);
            yield return null;
        }
        Require(!record.archived && record.snapshot == null && catalog.Pending == null && Pauses == pauses,
            "Cancelled or rejected request changed state");
        original.Verify();
        WriteProbe.CheckSaving(0);
        Log("Archive lock, direct saves, cancellation and late reference verified");
    }

    private static IEnumerator Change(WorldContainer world, bool archive)
    {
        int pauses = Pauses;
        var request = new ArchiveRequest(world, archive);
        using var pending = request.Run();
        while (pending.MoveNext()) yield return null;
        Log($"Archive change={archive} success={request.Succeeded} " + string.Join(", ", request.Blockers));
        var catalog = PlanetCatalog.Current;
        var record = catalog.Find(world);
        Require(request.Succeeded && request.Blockers.Count == 0 && Pauses == pauses && catalog.Pending == null &&
            record.archived == archive && (record.snapshot != null) == archive, "Archive transition failed");
        WriteProbe.CheckSaving(0);
    }
}
