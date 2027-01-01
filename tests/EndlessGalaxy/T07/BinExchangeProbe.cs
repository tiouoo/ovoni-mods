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
        mode == "BinLoad" || mode == "BinClock" || mode == "BinWake";

    private static void CompareObjects(PlanetSnapshot expected, PlanetSnapshot actual)
    {
        CargoProbe.Compare(expected.Lockers.Select(Encode).ToArray(), actual.Lockers.Select(Encode).ToArray());
        CargoProbe.Compare(expected.Stacks.Select(CargoProbe.Encode).ToArray(), actual.Stacks.Select(CargoProbe.Encode).ToArray());
    }

    internal static IEnumerator Close(WorldContainer world, PlanetSnapshot expected, string folder)
    {
        var retired = Components.BuildingCompletes.GetWorldItems(world.id).Select(b => b.GetComponent<Operational>()).ToArray();
        var freeze = LockerProbe.PreserveZero(CargoProbe.Change(world, true, folder));
        while (freeze.MoveNext()) yield return null;
        Require(retired.Length == 2 && retired.All(op => op == null && LockerProbe.Subscriptions(op) == 0), "Bin clock not released");
        CompareObjects(expected, Frozen(world, 2));
    }

    private static IEnumerator Reuse(string folder)
    {
        var a = FreezeProbe.LoadFrozen(folder, "source-expected.json");
        var saved = Frozen(a, 2);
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
            MarkSecond(a, b);
            var wait = ReclaimProbe.WaitForReadback();
            while (wait.MoveNext()) yield return null;
        }
        finally
        {
            ClusterManager.Instance.RemoveSaveBlocker(blocker);
        }
        var second = SnapshotProbe.Check(b);
        CheckLive(b, second);
        var close = Close(b, second, folder);
        while (close.MoveNext()) yield return null;
        CheckPlanet(b, false);
        var record = Catalog.Find(a);
        Require(Catalog.IsReleased(a) && record.snapshot.SequenceEqual(original), "Changed released surface");
        CompareObjects(saved, PlanetSnapshot.Read(record.snapshot, Catalog.Colony, record));
        var save = OffloadProbe.Save(a, b, folder);
        while (save.MoveNext()) yield return null;
    }

    private static void RejectConflicts(string folder)
    {
        var first = Catalog.Find(A);
        var second = Catalog.Find(B);
        var left = PlanetSnapshot.Read(first.snapshot, Catalog.Colony, first);
        var right = Frozen(B, 2);
        var before = new ColonySnapshot();
        var valid = second.snapshot;
        int start = valid.Length - 32 - right.Lockers.Sum(image => Encode(image).Length);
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
        foreach (int index in new[] { start, contents, loose })
        foreach (int id in new[] { left.Lockers[0].Id, left.Lockers[1].Contents.Id, left.Stacks.Single().Id })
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
        CompareObjects(right, Frozen(B, 2));
        WriteProbe.CheckSaving(0);
        Log("Bin pair rejected wrong surface and all nine cross-planet ID collisions");
    }

    internal static void CheckBoth(PlanetSnapshot first, PlanetSnapshot second)
    {
        CheckLive(A, first);
        CheckLive(B, second);
        var buildings = new[] { A, B }.SelectMany(w => Components.BuildingCompletes.GetWorldItems(w.id)).ToArray();
        var items = new[] { A, B }.SelectMany(w => Components.Pickupables.GetWorldItems(w.id)).ToArray();
        var ids = buildings.Select(b => b.GetComponent<KPrefabID>()).Concat(items.Select(i => i.GetComponent<KPrefabID>())).ToArray();
        var mass = items.Sum(item => item.GetComponent<PrimaryElement>().Mass);
        Require(ids.Length == 10 && ids.Select(id => id.InstanceID).Distinct().Count() == 10 &&
            ids.All(id => KPrefabIDTracker.Get().GetInstance(id.InstanceID) == id) && mass == 351f &&
            buildings.Select(b => BuildingSupport.RegisteredHandle(b.gameObject)).Distinct().Count() == 4 &&
            items.Select(StackSupport.RegisteredHandle).Distinct().Count() == 6, "Duplicate inventory, ID or heat handle");
        foreach (var world in new[] { A, B })
        {
            CheckSubscriptions(world, true);
            var roots = SaveLoader.Instance.saveManager.GetLists().Values.SelectMany(list => list)
                .Where(root => world.ContainsPoint(root.transform.position)).ToArray();
            Require(roots.Length == 3 && roots.Count(r => r.GetComponent<BuildingComplete>() != null) == 2 &&
                roots.Count(r => r.GetComponent<Pickupable>() != null) == 1, "Mixed save roots");
        }
        Log($"Bin pair live A={A.id} B={B.id} total={mass:R} kg heat=4/6 ids={string.Join(",", ids.Select(i => i.InstanceID))}");
    }

    private static IEnumerator Exchange(string folder, bool reverse)
    {
        var a = A;
        var b = B;
        double time = GameClock.Instance.GetTimeAsDouble();
        var first = PlanetSnapshot.Read(Catalog.Find(a).snapshot, Catalog.Colony, Catalog.Find(a));
        var second = Frozen(b, 2);
        if (reverse)
        {
            Frozen(a, 2);
            var operations = new[] { Release(a, folder), Release(b, folder), Restore(a, 9), Restore(b, 10) };
            foreach (var operation in operations)
                while (operation.MoveNext()) yield return null;
        }
        else
        {
            RejectConflicts(folder);
            var restore = Restore(a, 10);
            while (restore.MoveNext()) yield return null;
        }
        CheckPlanet(a, true, first);
        CheckPlanet(b, false);
        second.Verify(b);
        CompareObjects(first, Frozen(a, 2));
        CompareObjects(second, Frozen(b, 2));
        var open = CargoProbe.Change(a, false, folder);
        while (open.MoveNext()) yield return null;
        CheckLive(a, first);
        CompareObjects(second, Frozen(b, 2));
        open = CargoProbe.Change(b, false, folder);
        while (open.MoveNext()) yield return null;
        CheckBoth(first, second);
        Require(GameClock.Instance.GetTimeAsDouble() == time, "Time advanced during bin restoration");
        var close = Close(a, first, folder);
        while (close.MoveNext()) yield return null;
        CheckLive(b, second);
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
        CompareObjects(first, Frozen(a, 2));
        first.Verify(a);
        var updated = Capture(b);
        close = Close(b, updated, folder);
        while (close.MoveNext()) yield return null;
        open = CargoProbe.Change(a, false, folder);
        while (open.MoveNext()) yield return null;
        CheckLive(a, first);
        advance = AdvanceOne(a, first);
        while (advance.MoveNext()) yield return null;
        CompareObjects(updated, Frozen(b, 2));
        updated.Verify(b);
        open = CargoProbe.Change(b, false, folder);
        while (open.MoveNext()) yield return null;
        CheckBoth(Capture(a), updated);
        string expected = DescribeActive();
        File.WriteAllText(Path.Combine(folder, "expected.json"), expected);
        TestPaths.SaveManual();
        for (int frame = 0; frame < 15; frame++) yield return null;
        string path = Path.Combine(folder, "manual.sav");
        Require(SaveLoader.GetActiveSaveFilePath() == path && DescribeActive() == expected, "Changed active bin save");
        SaveTrial.CheckHeader(path, false);
    }

    internal static PlanetSnapshot Capture(WorldContainer world) =>
        PlanetSnapshot.Read(PlanetSnapshot.Capture(world), Catalog.Colony, Catalog.Find(world));

    private static IEnumerator AdvanceOne(WorldContainer world, PlanetSnapshot before)
    {
        var boxes = Components.BuildingCompletes.GetWorldItems(world.id).ToArray();
        var stored = boxes.Select(b => b.GetComponent<Storage>().items.Single().GetComponent<PrimaryElement>()).ToArray();
        var temperatures = stored.Select(e => e.Temperature).ToArray();
        var created = boxes.Select(b => b.creationTime).ToArray();
        var advance = RegionProbe.Observe(world, false, 25);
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

    private static string DescribeActive(bool loaded = false)
    {
        var worlds = ClusterManager.Instance.WorldContainers.ToArray();
        var people = PersonIdentities();
        var buildings = BuildingIdentities();
        Require(A.id == 9 && B.id == 10 && worlds.Length == 11 && ValidateOwnership(worlds) == 244 &&
            people.Length == 2 && buildings.Length == 4050 && Catalog.Count == 2 && Catalog.SaveError() == null,
            "Changed active bin colony");
        var planets = new[] { A, B }.Select(world =>
        {
            var snapshot = Capture(world);
            var cells = snapshot.Cells.Select(c => (c.Material.Element, c.Material.Mass, c.Material.Temperature,
                c.Disease, c.Count, c.Properties, c.Zone));
            return new { Star = Identity(world.GetComponent<KPrefabID>()), Mute = ObjectProbe.MuteLabel(world),
                Lockers = snapshot.Lockers.Select(image => NativePayload(image, loaded)),
                Stacks = snapshot.Stacks.Select(CargoProbe.Encode), Cells = cells };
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
        if (mode == "BinReuse")
        {
            var create = Reuse(folder);
            while (create.MoveNext()) yield return null;
        }
        else if (mode == "BinMove")
        {
            OffloadProbe.CheckInput(folder, false);
            var move = Exchange(folder, false);
            while (move.MoveNext()) yield return null;
        }
        else
        {
            SaveTrial.CheckHeader(input, false);
            WriteProbe.CheckMigration(folder);
            bool active = mode == "BinLoad";
            if (active) FreezeProbe.CheckRadiation();
            else FreezeProbe.CheckRadiation(A, B);
            string actual = active ? DescribeActive(loaded: true) : DualProbe.DescribePair(true);
            File.WriteAllText(Path.Combine(folder, "actual.json"), actual);
            string source = active || mode == "BinWake" ? "expected.json" : "source-expected.json";
            Require(actual == File.ReadAllText(Path.Combine(folder, source)), "Changed bin pair after reload");
            if (mode == "BinClock" || mode == "BinWake")
            {
                var clocks = BinClockProbe.Run(A, B, folder, mode == "BinWake");
                while (clocks.MoveNext()) yield return null;
            }
            else if (active)
            {
                var first = Capture(A);
                var second = Capture(B);
                CheckBoth(first, second);
                var close = Close(B, second, folder);
                while (close.MoveNext()) yield return null;
                CheckLive(A, first);
                close = Close(A, first, folder);
                while (close.MoveNext()) yield return null;
            }
            else
            {
                var swap = Exchange(folder, true);
                while (swap.MoveNext()) yield return null;
            }
        }
        WriteProbe.CheckSaving(0);
        Log($"T07 {mode} verified");
    }
}
