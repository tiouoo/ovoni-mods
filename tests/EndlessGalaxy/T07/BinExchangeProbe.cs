using System;
using System.Collections;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Ovoni.Mods.EndlessGalaxy;
using static GalaxyProbe;
using static LayoutProbe;
using static SaveSnapshot;
using static BinArchiveProbe;
using static ExchangeProbe;

internal static class BinExchangeProbe
{
    private static PlanetCatalog Catalog => PlanetCatalog.Current;
    private static WorldContainer A => Catalog.Find(WriteProbe.Target);
    private static WorldContainer B => Catalog.Find(DualProbe.Second);

    internal static bool Handles(string mode) => mode == "BinReuse" || mode == "BinMove" || mode == "BinSwap" ||
        mode == "BinLoad" || mode == "BinClock" || mode == "BinWake" || mode == "PipeReuse" || mode == "PipeMove" ||
        mode == "PipeSwap" || mode == "PipePairLoad" || mode == "PipeClock" || mode == "PipeDay";

    internal static void CheckActive(WorldContainer world, PlanetSnapshot expected)
    {
        if (expected.Pipes.Length == 0) CheckLive(world, expected);
        else PipeExchangeProbe.CheckWorld(world, expected);
    }

    internal static IEnumerator Close(WorldContainer world, PlanetSnapshot expected, string folder)
    {
        var retired = Boxes(world).Select(b => b.GetComponent<Operational>()).ToArray();
        var freeze = LockerProbe.PreserveZero(PipeArchiveProbe.Change(world, true, folder));
        while (freeze.MoveNext()) yield return null;
        Require(retired.Length == 2 && retired.All(op => op == null && LockerProbe.Subscriptions(op) == 0), "Bin clock not released");
        PipeArchiveProbe.Compare(expected, Frozen(world, 2, expected.Pipes.Length));
    }

    private static IEnumerator Reuse(string folder, bool pipes)
    {
        var a = FreezeProbe.LoadFrozen(folder, "source-expected.json");
        var saved = Frozen(a, 2, pipes ? 10 : 0);
        byte[] original = (byte[])Catalog.Find(a).snapshot.Clone();
        var release = Release(a, folder, new DetachProbe(a, Catalog.Find(a)));
        while (release.MoveNext()) yield return null;
        var create = DualProbe.CreateSecond(a, true);
        while (create.MoveNext()) yield return null;
        var b = B;
        Require(b.id == 9 && Components.BuildingCompletes.GetWorldItems(b.id).Count == 0 &&
            Components.Pickupables.GetWorldItems(b.id).Count == 0, "Occupied slot on reuse");
        int blocker = ClusterManager.Instance.AddSaveBlocker("T07 bin reuse");
        try
        {
            var left = Build(b, First, "远征箱 C", 3, SimHashes.SandStone, SimHashes.IronOre, 71f, 282f);
            while (left.MoveNext()) yield return null;
            var right = Build(b, Second, "测温箱 D", 4, SimHashes.Granite, SimHashes.Granite, 39f, 288f);
            while (right.MoveNext()) yield return null;
            int cell = AsteroidPlacement.GameCell(b.WorldOffset, First);
            ElementLoader.FindElementByHash(SimHashes.Copper).substance.SpawnResource(
                Grid.CellToPosCBC(cell, Grid.SceneLayer.Ore), 13f, 294f, byte.MaxValue, 0);
            if (pipes)
            {
                var build = PipeExchangeProbe.BuildSecond(b);
                while (build.MoveNext()) yield return null;
            }
            MarkSecond(a, b);
            var wait = ReclaimProbe.WaitForReadback();
            while (wait.MoveNext()) yield return null;
        }
        finally
        {
            ClusterManager.Instance.RemoveSaveBlocker(blocker);
        }
        var second = SnapshotProbe.Check(b);
        Require(second.Pipes.Length == (pipes ? 12 : 0), "Unexpected second pipe count");
        CheckActive(b, second);
        var close = Close(b, second, folder);
        while (close.MoveNext()) yield return null;
        CheckPlanet(b, false);
        var record = Catalog.Find(a);
        Require(Catalog.IsReleased(a) && record.snapshot.SequenceEqual(original), "Changed released surface");
        PipeArchiveProbe.Compare(saved, PlanetSnapshot.Read(record.snapshot, Catalog.Colony, record));
        var save = OffloadProbe.Save(a, b, folder);
        while (save.MoveNext()) yield return null;
    }

    private static void RejectConflicts(string folder, PlanetSnapshot left, PlanetSnapshot right)
    {
        var first = Catalog.Find(A);
        var second = Catalog.Find(B);
        var before = new ColonySnapshot();
        var valid = second.snapshot;
        int pipes = valid.Length - 32 - right.Pipes.Sum(pipe => PipeCopyProbe.Encode(pipe).Length);
        int endOfLockers = right.Pipes.Length == 0 ? pipes : pipes - sizeof(int);
        int start = endOfLockers - right.Lockers.Sum(image => Encode(image).Length);
        int contents = start + Encode(right.Lockers[0]).Length - 1 - CargoProbe.Encode(right.Lockers[0].Contents).Length;
        int loose = start - 4 - CargoProbe.Encode(right.Stacks.Single()).Length;
        Require(BitConverter.ToInt32(valid, start) == right.Lockers[0].Id &&
            BitConverter.ToInt32(valid, contents) == right.Lockers[0].Contents.Id &&
            BitConverter.ToInt32(valid, loose) == right.Stacks.Single().Id, "Wrong second-planet payload offsets");
        void Reject(byte[] damaged, string reason)
        {
            try
            {
                second.snapshot = damaged;
                FaultProbe.CheckSaveGuard(folder, reason);
                WriteProbe.Reject<InvalidDataException>(() => Catalog.StartRestore(A), reason);
                Require(Catalog.IsReleased(A) && Catalog.IsFrozen(B) && Catalog.Moving == null &&
                    !Catalog.RecoveryRequired && second.snapshot == damaged, "Rejected exchange changed binding");
            }
            finally
            {
                second.snapshot = valid;
            }
        }
        Reject(first.snapshot, "Planet snapshot identity");
        var offsets = new System.Collections.Generic.List<int> { start, contents, loose };
        var ids = new System.Collections.Generic.List<int> { left.Lockers[0].Id, left.Lockers[1].Contents.Id, left.Stacks.Single().Id };
        if (right.Pipes.Length != 0)
        {
            Require(BitConverter.ToInt32(valid, pipes) == right.Pipes[0].Id, "Wrong second pipe offset");
            offsets.Add(pipes);
            ids.Add(left.Pipes[0].Id);
        }
        foreach (int index in offsets)
        foreach (int id in ids)
        {
            var copy = (byte[])valid.Clone();
            BitConverter.GetBytes(id).CopyTo(copy, index);
            int end = copy.Length - 32;
            using var sha = System.Security.Cryptography.SHA256.Create();
            sha.ComputeHash(copy, 0, end).CopyTo(copy, end);
            // Frozen worlds are a set. Either owner can be visited second.
            Reject(copy, "Duplicate archived ");
        }
        before.Verify();
        PipeArchiveProbe.Compare(right, Frozen(B, 2, right.Pipes.Length));
        WriteProbe.CheckSaving(0);
        Log($"Bin pair rejected wrong surface and {offsets.Count * ids.Count} cross-planet ID collisions");
    }

    internal static void CheckBoth(PlanetSnapshot first, PlanetSnapshot second)
    {
        CheckActive(A, first);
        CheckActive(B, second);
        int pipeCount = first.Pipes.Length + second.Pipes.Length;
        var buildings = new[] { A, B }.SelectMany(w => Components.BuildingCompletes.GetWorldItems(w.id)).ToArray();
        var items = new[] { A, B }.SelectMany(w => Components.Pickupables.GetWorldItems(w.id)).ToArray();
        var ids = buildings.Select(b => b.GetComponent<KPrefabID>()).Concat(items.Select(i => i.GetComponent<KPrefabID>())).ToArray();
        var mass = items.Sum(item => item.GetComponent<PrimaryElement>().Mass);
        Require(ids.Length == 10 + pipeCount && ids.Select(id => id.InstanceID).Distinct().Count() == ids.Length &&
            ids.All(id => KPrefabIDTracker.Get().GetInstance(id.InstanceID) == id) && mass == 351f &&
            buildings.Select(b => BuildingSupport.RegisteredHandle(b.gameObject)).Distinct().Count() == 4 + pipeCount &&
            items.Select(StackSupport.RegisteredHandle).Distinct().Count() == 6, "Duplicate inventory, ID or heat handle");
        foreach (var world in new[] { A, B })
        {
            CheckSubscriptions(world, true);
            var roots = SaveLoader.Instance.saveManager.GetLists().Values.SelectMany(list => list)
                .Where(root => world.ContainsPoint(root.transform.position)).ToArray();
            int count = (world == A ? first : second).Pipes.Length;
            Require(roots.Length == 3 + count && roots.Count(r => r.GetComponent<BuildingComplete>() != null) == 2 + count &&
                roots.Count(r => r.GetComponent<Pickupable>() != null) == 1, "Mixed save roots");
        }
        Log($"Bin pair live A={A.id} B={B.id} total={mass:R} kg heat={4 + pipeCount}/6 ids={string.Join(",", ids.Select(i => i.InstanceID))}");
    }

    private static IEnumerator Exchange(string folder, bool reverse, bool pipes)
    {
        var a = A;
        var b = B;
        double time = GameClock.Instance.GetTimeAsDouble();
        var first = PlanetSnapshot.Read(Catalog.Find(a).snapshot, Catalog.Colony, Catalog.Find(a));
        Require(first.Pipes.Length == (pipes ? 10 : 0), "Unexpected first pipe count");
        var second = Frozen(b, 2, pipes ? 12 : 0);
        if (reverse)
        {
            Frozen(a, 2, first.Pipes.Length);
            var operations = new[] { Release(a, folder), Release(b, folder), Restore(a, 9), Restore(b, 10) };
            foreach (var operation in operations)
                while (operation.MoveNext()) yield return null;
        }
        else
        {
            RejectConflicts(folder, first, second);
            var restore = Restore(a, 10);
            while (restore.MoveNext()) yield return null;
        }
        CheckPlanet(a, true, first);
        CheckPlanet(b, false);
        second.Verify(b);
        PipeArchiveProbe.Compare(first, Frozen(a, 2, first.Pipes.Length));
        PipeArchiveProbe.Compare(second, Frozen(b, 2, second.Pipes.Length));
        var open = PipeArchiveProbe.Change(a, false, folder);
        while (open.MoveNext()) yield return null;
        CheckActive(a, first);
        PipeArchiveProbe.Compare(second, Frozen(b, 2, second.Pipes.Length));
        open = PipeArchiveProbe.Change(b, false, folder);
        while (open.MoveNext()) yield return null;
        CheckBoth(first, second);
        Require(GameClock.Instance.GetTimeAsDouble() == time, "Time advanced during bin restoration");
        var close = Close(a, first, folder);
        while (close.MoveNext()) yield return null;
        CheckActive(b, second);
        if (!reverse)
        {
            close = Close(b, second, folder);
            while (close.MoveNext()) yield return null;
            var pair = DualProbe.SavePair(folder, true);
            while (pair.MoveNext()) yield return null;
            yield break;
        }
        var advance = AdvanceOne(b, second);
        while (advance.MoveNext()) yield return null;
        PipeArchiveProbe.Compare(first, Frozen(a, 2, first.Pipes.Length));
        first.Verify(a);
        var updated = Capture(b);
        close = Close(b, updated, folder);
        while (close.MoveNext()) yield return null;
        open = PipeArchiveProbe.Change(a, false, folder);
        while (open.MoveNext()) yield return null;
        CheckActive(a, first);
        advance = AdvanceOne(a, first);
        while (advance.MoveNext()) yield return null;
        PipeArchiveProbe.Compare(updated, Frozen(b, 2, updated.Pipes.Length));
        updated.Verify(b);
        var updatedA = Capture(a);
        open = PipeArchiveProbe.Change(b, false, folder);
        while (open.MoveNext()) yield return null;
        CheckBoth(updatedA, updated);
        string expected = DescribeActive(pipes);
        File.WriteAllText(Path.Combine(folder, "expected.json"), expected);
        TestPaths.SaveManual();
        for (int frame = 0; frame < 15; frame++) yield return null;
        string path = Path.Combine(folder, "manual.sav");
        Require(SaveLoader.GetActiveSaveFilePath() == path && DescribeActive(pipes) == expected, "Changed active bin save");
        SaveTrial.CheckHeader(path, false);
    }

    internal static PlanetSnapshot Capture(WorldContainer world) =>
        PlanetSnapshot.Read(PlanetSnapshot.Capture(world), Catalog.Colony, Catalog.Find(world));

    internal static BuildingComplete[] Boxes(WorldContainer world) => Components.BuildingCompletes.GetWorldItems(world.id)
        .Where(b => b.GetComponent<StorageLocker>() != null).ToArray();

    private static IEnumerator AdvanceOne(WorldContainer world, PlanetSnapshot before)
    {
        var boxes = Boxes(world);
        var stored = boxes.Select(b => b.GetComponent<Storage>().items.Single().GetComponent<PrimaryElement>()).ToArray();
        var temperatures = stored.Select(e => e.Temperature).ToArray();
        var created = boxes.Select(b => b.creationTime).ToArray();
        var advance = RegionProbe.Observe(world, false, 25);
        if (before.Pipes.Length != 0) advance = PipeExchangeProbe.Observe(world, advance);
        while (advance.MoveNext()) yield return null;
        SnapshotProbe.CheckChanged(before, world);
        for (int i = 0; i < boxes.Length; i++)
        {
            var box = boxes[i];
            float delta = Math.Abs(temperatures[i] - box.GetComponent<PrimaryElement>().Temperature);
            float remaining = Math.Abs(stored[i].Temperature - box.GetComponent<PrimaryElement>().Temperature);
            Log($"Bin pair heat world={world.id} name={box.name} {temperatures[i]:R} -> {stored[i].Temperature:R} age={GameClock.Instance.GetTime() - box.creationTime:R}");
            Require(remaining < delta && box.creationTime == created[i], "Bin heat exchange or creation time changed unexpectedly");
        }
    }

    private static byte[] NativePayload(ArchivedLocker image, bool loaded)
    {
        var bytes = Encode(image);
        int hidden = bytes.Length - 1;
        // A live delivery disables KSelectable. Native Storage.OnSpawn skips that component on load.
        Require(bytes[hidden] == (loaded ? 0 : 1), "Unexpected native storage selection state");
        if (!loaded) bytes[hidden] = 0;
        return bytes;
    }

    private static string DescribeActive(bool pipes, bool loaded = false)
    {
        var worlds = ClusterManager.Instance.WorldContainers.ToArray();
        var people = PersonIdentities();
        var buildings = BuildingIdentities();
        Require(A.id == 9 && B.id == 10 && worlds.Length == 11 && ValidateOwnership(worlds) == 244 &&
            people.Length == 2 && buildings.Length == (pipes ? 4072 : 4050) && Catalog.Count == 2 && Catalog.SaveError() == null,
            "Changed active bin colony");
        var planets = new[] { A, B }.Select(world =>
        {
            var snapshot = Capture(world);
            var cells = snapshot.Cells.Select(c => (c.Material.Element, c.Material.Mass, c.Material.Temperature,
                c.Disease, c.Count, c.Properties, c.Zone));
            var surface = new { Star = Identity(world.GetComponent<KPrefabID>()), Mute = ObjectProbe.MuteLabel(world),
                Lockers = snapshot.Lockers.Select(image => NativePayload(image, loaded)),
                Stacks = snapshot.Stacks.Select(CargoProbe.Encode), Cells = cells };
            if (!pipes) return (object)surface;
            Require(snapshot.Pipes.Length == (world == A ? 10 : 12), "Missing active pipes");
            return new { Surface = surface, Pipes = snapshot.Pipes.Select(pipe => PipeExchangeProbe.NativePayload(pipe, loaded)) };
        });
        return JsonConvert.SerializeObject(new { Time = GameClock.Instance.GetTimeAsDouble(), Worlds = worlds.Select(Describe),
            People = people, Buildings = buildings, Planets = planets });
    }

    internal static IEnumerator Run(string folder, string mode)
    {
        string input = Path.Combine(folder, "input.sav");
        Require(SaveLoader.GetActiveSaveFilePath() == input && SpeedControlScreen.Instance.IsPaused && Catalog.LoadError == null,
            Catalog.LoadError ?? "Unexpected bin input");
        CheckOffsets();
        bool pipes = mode.StartsWith("Pipe", StringComparison.Ordinal);
        if (mode == "BinReuse" || mode == "PipeReuse")
        {
            var create = Reuse(folder, pipes);
            while (create.MoveNext()) yield return null;
        }
        else if (mode == "BinMove" || mode == "PipeMove")
        {
            OffloadProbe.CheckInput(folder, false);
            var move = Exchange(folder, false, pipes);
            while (move.MoveNext()) yield return null;
        }
        else
        {
            SaveTrial.CheckHeader(input, false);
            WriteProbe.CheckMigration(folder);
            bool active = mode == "BinLoad" || mode == "PipePairLoad";
            if (active) FreezeProbe.CheckRadiation();
            else FreezeProbe.CheckRadiation(A, B);
            string actual = active ? DescribeActive(pipes, loaded: true) : DualProbe.DescribePair(true);
            File.WriteAllText(Path.Combine(folder, "actual.json"), actual);
            bool wake = mode == "BinWake" || mode == "PipeDay";
            string source = active || wake ? "expected.json" : "source-expected.json";
            Require(SaveTrial.MatchesSurface(Path.Combine(folder, source), actual), "Changed bin pair after reload");
            if (mode == "BinClock" || mode == "PipeClock" || wake)
            {
                var clocks = BinClockProbe.Run(A, B, folder, wake, pipes);
                while (clocks.MoveNext()) yield return null;
            }
            else if (active)
            {
                var first = Capture(A);
                var second = Capture(B);
                CheckBoth(first, second);
                var close = Close(B, second, folder);
                while (close.MoveNext()) yield return null;
                CheckActive(A, first);
                close = Close(A, first, folder);
                while (close.MoveNext()) yield return null;
            }
            else
            {
                var swap = Exchange(folder, true, pipes);
                while (swap.MoveNext()) yield return null;
            }
        }
        WriteProbe.CheckSaving(0);
        Log($"T07 {mode} verified");
    }
}
