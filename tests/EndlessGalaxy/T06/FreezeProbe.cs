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
    private static int Pauses => ArchiveProbe.Pauses;
    private static readonly HashSet<int> RadiationCells = new HashSet<int>();
    private static string radiationError;

    [HarmonyPatch(typeof(SimMessages), nameof(SimMessages.ModifyRadiationOnCell))]
    private static class RadiationTrace
    {
        private static void Prefix(int gameCell, float radiationDelta)
        {
            if (PlanetCatalog.Current?.Restoring != true) return;
            Grid.CellToXY(gameCell, out int x, out int y);
            var world = ClusterManager.Instance.GetWorld(Grid.WorldIdx[gameCell]);
            if (world == null || !PlanetCatalog.Current.IsFrozen(world) || x < world.WorldOffset.x || x >= world.WorldOffset.x + 64 ||
                y < world.WorldOffset.y + 126 || y >= world.WorldOffset.y + 128 || radiationDelta != 250f ||
                Grid.Radiation[gameCell] != 0 || !RadiationCells.Add(gameCell) || ClusterManager.Instance.CanSave ||
                !SpeedControlScreen.Instance.IsPaused)
                radiationError = $"Unexpected radiation correction at {gameCell} value={radiationDelta:R}";
        }
    }

    internal static void CheckRadiation(params WorldContainer[] worlds)
    {
        Log($"Radiation readback cells={RadiationCells.Count}");
        Require(radiationError == null && RadiationCells.Count == 128 * worlds.Length, radiationError ?? "Missing radiation corrections");
        foreach (var world in worlds)
        for (int i = 0; i < 128; i++)
            Require(RadiationCells.Contains(Grid.XYToCell(world.WorldOffset.x + i % 64, world.WorldOffset.y + 126 + i / 64)),
                "Unexpected radiation coverage");
    }

    internal static WorldContainer LoadFrozen(string folder, string expected = "expected.json", bool zeroRadiation = false)
    {
        Require(SpeedControlScreen.Instance.IsPaused && SaveLoader.GetActiveSaveFilePath() == Path.Combine(folder, "input.sav"),
            "Unexpected speed or input");
        SaveTrial.CheckHeader(Path.Combine(folder, "input.sav"), false);
        var world = ClusterManager.Instance.GetWorld(9);
        WriteProbe.CheckMigration(folder);
        if (PlanetCatalog.Current.LoadError != null) InspectLoadFailure(world);
        string actual = DescribeFrozen(world);
        if (zeroRadiation)
        {
            // An active save was loaded and immediately frozen before any positive simulation step.
            Require(DualProbe.Read(world).Cells.All(cell => cell.Radiation == 0f), "Expected zero radiation before first step");
            CheckRadiation();
        }
        else CheckRadiation(world);
        File.WriteAllText(Path.Combine(folder, "actual.json"), actual);
        Require(SaveTrial.ReadCheckpoint(Path.Combine(folder, expected)) == actual, "Loaded world or snapshot differs");
        return world;
    }

    internal static IEnumerator Run(string folder, string mode)
    {
        Require(SpeedControlScreen.Instance.IsPaused && SaveLoader.GetActiveSaveFilePath() == Path.Combine(folder, "input.sav"),
            "Unexpected speed or input");
        WorldContainer world;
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
            world = LoadFrozen(folder);
            if (mode == "Access" || mode == "Menu")
            {
                var trial = mode == "Menu" ? MenuProbe.Run(world, folder) : AccessProbe.Run(world, folder);
                while (trial.MoveNext()) yield return null;
                Log($"T06 {mode} verified");
                yield break;
            }
            var faults = CheckDamaged(world, folder);
            while (faults.MoveNext()) yield return null;
            Require(DescribeFrozen(world) == File.ReadAllText(Path.Combine(folder, "actual.json")), "Fault trials altered frozen state");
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
            ObjectProbe.MuteArchived(world);
            var save = SaveFrozen(world, folder);
            while (save.MoveNext()) yield return null;
        }
        var restored = ThawAndCheck(world, snapshot, oxygen);
        while (restored.MoveNext()) yield return null;
        if (mode == "Freeze")
        {
            SurfaceProbe.Resume();
            var running = SurfaceProbe.Advance(1);
            while (running.MoveNext()) yield return null;
            Require(Pauses == 0, "Expected running simulation");
            var interrupted = new ArchiveRequest(world, true);
            interrupted.Start();
            Require(interrupted.IsPending && Pauses == 1, "Missing single pause");
            SpeedControlScreen.Instance.Unpause(false);
            SpeedControlScreen.Instance.Pause(false);
            Require(!interrupted.IsPending && interrupted.Blockers.Single().reason == ArchiveBlock.Cancelled &&
                Pauses == 1 && !record.archived, "User pause consumed by interrupted request");
            WriteProbe.CheckSaving(0);
            SpeedControlScreen.Instance.Unpause(false);
            Log("Archive external resume and immediate pause verified");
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

    internal static IEnumerator ThawAndCheck(WorldContainer world, PlanetSnapshot snapshot, float oxygen)
    {
        var muteLabel = ObjectProbe.MuteLabel(world);
        var thaw = Change(world, false);
        while (thaw.MoveNext()) yield return null;
        snapshot.Verify(world);
        ObjectProbe.CheckRestoredMute(world, muteLabel);
        Reject(world, false, ArchiveBlock.WrongState);
        var resumed = RegionProbe.Observe(world, false, 50);
        while (resumed.MoveNext()) yield return null;
        PhysicsProbe.Check(LocalTerrain.Generate(703825761), 100);
        Require(Grid.Mass[Grid.XYToCell(612, 24)] < oxygen && Grid.Temperature[Grid.XYToCell(650, 23)] > 280.01f &&
            Grid.Temperature[Grid.XYToCell(651, 23)] < 319.99f, "Missing gas or heat movement after thaw");
        SnapshotProbe.CheckChanged(snapshot, world);
    }

    internal static IEnumerator SaveFrozen(WorldContainer world, string folder)
    {
        string expected = Path.Combine(folder, "expected.json");
        File.WriteAllText(expected, DescribeFrozen(world));
        TestPaths.SaveManual();
        string file = Path.Combine(folder, "manual.sav");
        Require(SaveLoader.GetActiveSaveFilePath() == file, "Freeze save pointer");
        SaveTrial.CheckHeader(file, false);
        for (int i = 0; i < 15; i++) yield return null;
        Require(File.ReadAllText(expected) == DescribeFrozen(world), "Saving changed frozen world");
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
            Star = Identity(world.GetComponent<KPrefabID>()), Snapshot = record.snapshot, Mute = ObjectProbe.MuteLabel(world)
        }, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
    }

    private static void Reject(WorldContainer world, bool archive, ArchiveBlock reason)
    {
        Require(ArchiveProbe.Reject(world, archive).Single().reason == reason, $"Expected immediate rejection {reason}");
        Log($"Archive rejected {reason}");
    }

    private static IEnumerator CheckLock(WorldContainer world, string folder)
    {
        int pauses = Pauses;
        var original = new ColonySnapshot();
        var catalog = PlanetCatalog.Current;
        var record = catalog.Find(world);
        var cancel = new ArchiveRequest(world, true);
        cancel.Start();
        Require(cancel.IsPending && catalog.Pending == cancel && Pauses == pauses + 1, "Missing lock");
        WriteProbe.CheckSaving(1);
        Reject(world, true, ArchiveBlock.Busy);
        FaultProbe.CheckSaveGuard(folder, "Planet archive in progress.");
        cancel.Cancel();
        cancel.Cancel();
        Require(!cancel.IsPending && cancel.Blockers.Single().reason == ArchiveBlock.Cancelled && Pauses == pauses, "Cancel ignored");
        WriteProbe.CheckSaving(0);

        var manager = ClusterManager.Instance;
        var other = new ArchiveRequest(world, true);
        other.Start();
        Require(other.IsPending, "Request should have started");
        int blocker = manager.AddSaveBlocker("T06");
        try
        {
            yield return null;
            yield return null;
            Require(!other.IsPending && other.Blockers.Single().reason == ArchiveBlock.Cancelled, "Missed new save blocker");
            WriteProbe.CheckSaving(1);
        }
        finally
        {
            manager.RemoveSaveBlocker(blocker);
        }

        var late = new ArchiveRequest(world, true);
        late.Start();
        Require(late.IsPending, "Did not acquire new lock");
        var marker = world.gameObject.AddComponent<UnknownArchiveComponent>();
        while (late.IsPending) yield return null;
        Require(!late.Succeeded && late.Blockers.Single().reason == ArchiveBlock.UnknownComponent && marker.Value == 37,
            "Late unknown component passed lock");
        UnityEngine.Object.Destroy(marker);
        yield return null;
        Require(!record.archived && record.snapshot == null && catalog.Pending == null && Pauses == pauses,
            "Cancelled or rejected request changed state");
        original.Verify();
        WriteProbe.CheckSaving(0);
        Log("Archive lock, direct saves, cancellation and late reference verified");
    }

    private static IEnumerator CheckDamaged(WorldContainer world, string folder)
    {
        var original = new ColonySnapshot();
        int pauses = Pauses;
        var catalog = PlanetCatalog.Current;
        var record = catalog.Find(world);
        byte[] valid = record.snapshot;
        try
        {
            record.snapshot = null;
            Reject(world, false, ArchiveBlock.InvalidBinding);
            FaultProbe.CheckSaveGuard(folder, "Invalid archive state");
            foreach (bool futureVersion in new[] { false, true })
            {
                byte[] damaged = (byte[])valid.Clone();
                if (futureVersion) damaged[0] = 99;
                else damaged[damaged.Length / 2] ^= 1;
                record.snapshot = damaged;
                string message = futureVersion ? "Unsupported planet snapshot version 99." : "Planet snapshot checksum mismatch.";
                FaultProbe.CheckSaveGuard(folder, message);
                var request = new ArchiveRequest(world, false);
                request.Start();
                Require(request.IsPending, "Did not check damaged snapshot with the lock held");
                Reject(world, false, ArchiveBlock.Busy);
                while (request.IsPending) yield return null;
                var blocker = request.Blockers.Single();
                Log($"Archive damaged {blocker.reason}: {blocker.source}");
                Require(!request.Succeeded && blocker.reason == ArchiveBlock.InvalidSnapshot && blocker.source == message &&
                    record.archived && record.snapshot == damaged && Pauses == pauses, "Damaged snapshot lost or accepted");
                WriteProbe.CheckSaving(0);
            }
        }
        finally
        {
            record.snapshot = valid;
        }
        var marker = world.gameObject.AddComponent<UnknownArchiveComponent>();
        Reject(world, false, ArchiveBlock.UnknownComponent);
        FaultProbe.CheckSaveGuard(folder, "Archived world 9: UnknownComponent");
        Require(marker.Value == 37 && record.archived && record.snapshot == valid, "Late component was lost");
        UnityEngine.Object.Destroy(marker);
        yield return null;
        Require(catalog.SaveError() == null && Pauses == pauses, "Frozen world failed after repair");
        original.Verify();
        WriteProbe.CheckSaving(0);
        Log("Archive rejected missing, damaged, future and changed world");
    }

    internal static IEnumerator Change(WorldContainer world, bool archive)
    {
        int pauses = Pauses;
        var request = new ArchiveRequest(world, archive);
        request.Start();
        while (request.IsPending) yield return null;
        Log($"Archive change={archive} success={request.Succeeded} " + string.Join(", ", request.Blockers));
        var catalog = PlanetCatalog.Current;
        var record = catalog.Find(world);
        Require(request.Succeeded && request.Blockers.Count == 0 && Pauses == pauses && catalog.Pending == null &&
            record.archived == archive && (record.snapshot != null) == archive, "Archive transition failed");
        WriteProbe.CheckSaving(0);
    }
}
