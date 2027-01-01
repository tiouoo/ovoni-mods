using System;
using System.Collections;
using System.IO;
using System.Linq;
using Ovoni.Mods.EndlessGalaxy;
using UnityEngine;
using static GalaxyProbe;
using static LayoutProbe;

internal static class BinArchiveProbe
{
    private static PlanetCatalog Catalog => PlanetCatalog.Current;
    internal const int First = 22 * LocalTerrain.Width + 47;
    internal const int Second = First + 3;
    private static int Cell(WorldContainer world, int index) => AsteroidPlacement.GameCell(world.WorldOffset, index);
    private static GameObject Box(WorldContainer world, int index) => Grid.Objects[Cell(world, index), (int)ObjectLayer.Building];

    internal static IEnumerator Build(WorldContainer world, int index, string name, int priority, SimHashes material,
        SimHashes contents, float amount, float temperature)
    {
        int cell = Cell(world, index);
        var def = Assets.GetBuildingDef(StorageLockerConfig.ID);
        Require(def.IsValidPlaceLocation(null, cell, Orientation.Neutral, out string reason), $"Invalid bin site {cell}: {reason}");
        // Constructable supplies the simulation time. The default -1 is reserved for undated buildings.
        float built = GameClock.Instance.GetTime();
        var box = def.Build(cell, Orientation.Neutral, null, new[] { material.CreateTag() }, 296f, false, built);
        Require(box != null && box == Box(world, index), "Missing construction");
        var ore = ElementLoader.FindElementByHash(contents).substance.SpawnResource(Grid.CellToPosCCC(cell, Grid.SceneLayer.Ore),
            amount, temperature, byte.MaxValue, 0);
        var wait = ReclaimProbe.WaitForReadback();
        while (wait.MoveNext()) yield return null;
        box.GetComponent<UserNameable>().SetName(name);
        box.GetComponent<Prioritizable>().SetMasterPriority(new PrioritySetting(PriorityScreen.PriorityClass.basic, priority));
        var locker = box.GetComponent<StorageLocker>();
        locker.UserMaxCapacity = amount + 25f;
        box.GetComponent<TreeFilterable>().AddTagToFilter(contents.CreateTag());
        Require(box.GetComponent<Storage>().Store(ore, hide_popups: true) == ore, "Storage replaced the new item");
        wait = ReclaimProbe.WaitForReadback();
        while (wait.MoveNext()) yield return null;
        TraceMachines(box, "zero");
        var pending = ArchiveProbe.Reject(world);
        Require(pending.Any(b => b.source.Contains("StorageLocker#")) && pending.Any(b => b.reason == ArchiveBlock.FetchOrder),
            "Accepted a locker with a pending delivery");
        Log($"Bins zero blockers={string.Join(", ", pending)}");
        // A direct Store does not finish a duplicant's fetch chore. Changing capacity cancels it via FilteredStorage.
        locker.UserMaxCapacity = amount;
        CheckBin(world, index, name, priority, material, contents, amount, temperature);
        Log("Bins initial values verified");
        var settle = RegionProbe.Observe(world, false, 25);
        while (settle.MoveNext()) yield return null;
        TraceMachines(box, "settled");
        var building = box.GetComponent<BuildingComplete>();
        Require(building.creationTime == built, "Construction time was not set");
        Log($"Bins created={built:R} now={GameClock.Instance.GetTime():R} " +
            $"temperatures={box.GetComponent<PrimaryElement>().Temperature:R}/{ore.GetComponent<PrimaryElement>().Temperature:R}");
        Log("Bins settled blockers=" + string.Join(", ", ArchiveEligibility.Check(world)));
        var image = new ArchivedLocker(world, locker);
        Log($"Bins built world={world.id} local={index} id={image.Id}/{image.Contents.Id} {contents}={amount:R}kg");
    }

    private static void TraceMachines(GameObject box, string stage)
    {
        foreach (var machine in box.GetComponent<StateMachineController>())
            Log($"Bins {stage} type={machine?.GetType().FullName} run={machine?.IsRunning()} state={machine?.GetCurrentState()?.name}");
    }

    internal static byte[] Encode(ArchivedLocker image)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        image.Write(writer);
        writer.Flush();
        return stream.ToArray();
    }

    private static void CheckBin(WorldContainer world, int index, string name, int priority, SimHashes material,
        SimHashes contents, float amount, float? initialTemperature = null)
    {
        var box = Box(world, index);
        var storage = box.GetComponent<Storage>();
        var ore = storage.items.Single();
        var element = ore.GetComponent<PrimaryElement>();
        Require(box.name == name && box.GetComponent<UserNameable>().savedName == name &&
            box.GetComponent<Prioritizable>().GetMasterPriority().priority_value == priority &&
            box.GetComponent<PrimaryElement>().ElementID == material &&
            box.GetComponent<TreeFilterable>().AcceptedTags.Single() == contents.CreateTag() &&
            box.GetComponent<StorageLocker>().UserMaxCapacity == amount && LockerProbe.Subscriptions(box.GetComponent<Operational>()) == 1,
            $"Changed settings in bin {name}");
        Require(box.GetMyWorld() == world && Box(world, index + LocalTerrain.Width) == box && ore.GetMyWorld() == world &&
            ore.GetComponent<Pickupable>().storage == storage && ore.transform.parent == box.transform &&
            element.ElementID == contents && element.Mass == amount &&
            !ore.GetComponent<KSelectable>().IsSelectable && !ore.GetComponent<KBatchedAnimController>().enabled,
            $"Wrong placement or content in bin {name}");
        if (initialTemperature.HasValue)
            Require(box.GetComponent<PrimaryElement>().Temperature == 296f && element.Temperature == initialTemperature.Value,
                $"Unexpected initial temperature in bin {name}");
    }

    internal static void CheckLive(WorldContainer world, PlanetSnapshot saved)
    {
        var buildings = Components.BuildingCompletes.GetWorldItems(world.id);
        var items = Components.Pickupables.GetWorldItems(world.id);
        int count = saved.Lockers.Length;
        Require(buildings.Count == count + saved.Pipes.Length && items.Count == count + saved.Stacks.Length &&
            BuildingInventory.Instance.BuildingCountForWorld_BAD_PERF(StorageLockerConfig.ID, world.id) == count &&
            !Catalog.IsFrozen(world) && Catalog.SaveError() == null, "Unexpected active bin count");
        var blockers = ArchiveEligibility.Check(world);
        Require(blockers.Count == 0, "Active bin blocked: " + string.Join(", ", blockers));
        foreach (var image in saved.Lockers)
        {
            var box = Box(world, image.Index);
            image.Verify(world, box.GetComponent<StorageLocker>());
            Require(Encode(image).SequenceEqual(LockerPayloadProbe.Capture(world, box)), "Changed bin payload");
        }
        bool first = Catalog.Find(world).location == WriteProbe.Target;
        if (first) CheckBin(world, First, "勘测箱 A", 6, SimHashes.Granite, SimHashes.Granite, 150f);
        else CheckBin(world, First, "远征箱 C", 3, SimHashes.SandStone, SimHashes.IronOre, 71f);
        if (count == 2)
        {
            if (first) CheckBin(world, Second, "返航箱 B", 8, SimHashes.SandStone, SimHashes.Copper, 55f);
            else CheckBin(world, Second, "测温箱 D", 4, SimHashes.Granite, SimHashes.Granite, 39f);
            var loose = items.Single(item => item.storage == null);
            int cell = Cell(world, First);
            Require(Grid.PosToCell(loose) == cell && Grid.Objects[cell, (int)ObjectLayer.Pickupables] == loose.gameObject &&
                loose.PrefabID() == (first ? SimHashes.IronOre : SimHashes.Copper).CreateTag() &&
                loose.GetComponent<PrimaryElement>().Mass == (first ? 23f : 13f) && saved.Stacks.Single().Matches(world, loose),
                "Changed loose material at bin base");
        }
        Log($"Bins live world={world.id} count={count} items={items.Count} bytes={string.Join(",", saved.Lockers.Select(l => Encode(l).Length))}");
    }

    internal static PlanetSnapshot Frozen(WorldContainer world, int count, int pipeCount = 0)
    {
        var record = Catalog.Find(world);
        var snapshot = DualProbe.Read(world);
        Require(Catalog.IsFrozen(world) && BitConverter.ToInt32(record.snapshot, 0) == (pipeCount == 0 ? 4 : 5) &&
            snapshot.Lockers.Length == count && snapshot.Stacks.Length == count - 1 && snapshot.Pipes.Length == pipeCount &&
            Components.BuildingCompletes.GetWorldItems(world.id).Count == 0 && Components.Pickupables.GetWorldItems(world.id).Count == 0 &&
            ArchiveEligibility.Check(world).Count == 0 && Catalog.SaveError() == null, "Incomplete building archive");
        foreach (var image in snapshot.Lockers)
        {
            Require(Box(world, image.Index) == null && Box(world, image.Index + LocalTerrain.Width) == null &&
                ReferenceEquals(KPrefabIDTracker.Get().GetInstance(image.Id), null) &&
                ReferenceEquals(KPrefabIDTracker.Get().GetInstance(image.Contents.Id), null), "Retained bin or contents");
        }
        foreach (var pipe in snapshot.Pipes) pipe.CheckVacancy(world);
        Log($"Bins frozen world={world.id} bytes={record.snapshot.Length} " +
            $"ids={string.Join(",", snapshot.Lockers.Select(l => l.Id + "/" + l.Contents.Id))} loose={snapshot.Stacks.Length}");
        return snapshot;
    }

    private static IEnumerator RejectChanges(WorldContainer world)
    {
        var locker = Box(world, First).GetComponent<StorageLocker>();
        var storage = locker.GetComponent<Storage>();
        var contents = storage.items.Single().GetComponent<SaveLoadRoot>();
        var before = new ColonySnapshot();
        contents.SetRegistered(true);
        try
        {
            Require(ArchiveProbe.Reject(world).Any(b => b.source.Contains("StorageLocker#")), "Independently saved contents accepted");
        }
        finally
        {
            contents.SetRegistered(false);
        }
        var layer = Grid.ObjectLayers[(int)ObjectLayer.Building];
        int extra = Cell(world, First + 2 * LocalTerrain.Width);
        Require(!layer.ContainsKey(extra), "Expected a free third cell");
        layer.Add(extra, locker.gameObject);
        try
        {
            Require(ArchiveProbe.Reject(world).Any(b => b.source.Contains("StorageLocker#")), "Extra locker cell accepted");
        }
        finally
        {
            layer.Remove(extra);
        }
        var request = new ArchiveRequest(world, true);
        request.Start();
        Require(request.IsPending, "Bin did not pass initial check: " + string.Join(", ", request.Blockers));
        float amount = LockerSupport.Capacity(locker);
        try
        {
            LockerSupport.Capacity(locker) = amount + 1;
            while (request.IsPending) yield return null;
            Require(!request.Succeeded && !Catalog.IsFrozen(world) && storage.items.Single() == contents.gameObject &&
                request.Blockers.Any(b => b.source.Contains("StorageLocker#")), "Late capacity change ignored");
        }
        finally
        {
            LockerSupport.Capacity(locker) = amount;
        }
        WriteProbe.CheckSaving(0);
        before.Verify();
        Log("Bins rejected separate registration, third cell and late capacity change");
    }

    private static IEnumerator Prepare(WorldContainer world, string folder)
    {
        var open = FreezeProbe.Change(world, false);
        while (open.MoveNext()) yield return null;
        for (int count = 1; count <= 2; count++)
        {
            int blocker = ClusterManager.Instance.AddSaveBlocker("T07 bin setup");
            try
            {
                var build = count == 1
                    ? Build(world, First, "勘测箱 A", 6, SimHashes.Granite, SimHashes.Granite, 150f, 308f)
                    : Build(world, Second, "返航箱 B", 8, SimHashes.SandStone, SimHashes.Copper, 55f, 312f);
                while (build.MoveNext()) yield return null;
                if (count == 2)
                {
                    ElementLoader.FindElementByHash(SimHashes.IronOre).substance.SpawnResource(
                        Grid.CellToPosCBC(Cell(world, First), Grid.SceneLayer.Ore), 23f, 310f, byte.MaxValue, 0);
                    var wait = ReclaimProbe.WaitForReadback();
                    while (wait.MoveNext()) yield return null;
                }
            }
            finally
            {
                ClusterManager.Instance.RemoveSaveBlocker(blocker);
            }
            var expected = SnapshotProbe.Check(world);
            CheckLive(world, expected);
            var reject = RejectChanges(world);
            while (reject.MoveNext()) yield return null;
            var old = Components.BuildingCompletes.GetWorldItems(world.id).Select(b => b.GetComponent<Operational>()).ToArray();
            var freeze = CargoProbe.Change(world, true, folder);
            while (freeze.MoveNext()) yield return null;
            var saved = Frozen(world, count);
            Require(old.All(op => op == null && LockerProbe.Subscriptions(op) == 0), "Bin clock not cleared");
            CargoProbe.Compare(expected.Lockers.Select(Encode).ToArray(), saved.Lockers.Select(Encode).ToArray());
            if (count == 1)
            {
                var restore = CargoProbe.Change(world, false, folder);
                while (restore.MoveNext()) yield return null;
                CheckLive(world, saved);
            }
        }
        var elapsed = RegionProbe.Observe(world, true, 160);
        while (elapsed.MoveNext()) yield return null;
        Frozen(world, 2);
        var save = FreezeProbe.SaveFrozen(world, folder);
        while (save.MoveNext()) yield return null;
    }

    private static IEnumerator RejectDamage(WorldContainer world, PlanetSnapshot snapshot, string folder)
    {
        var before = new ColonySnapshot();
        var valid = Catalog.Find(world).snapshot;
        var left = snapshot.Lockers[0];
        var right = snapshot.Lockers[1];
        int end = valid.Length - 32;
        int second = end - Encode(right).Length;
        int first = second - Encode(left).Length;
        int stored = second - 1 - CargoProbe.Encode(left.Contents).Length;
        int other = end - 1 - CargoProbe.Encode(right.Contents).Length;
        int loose = first - 4 - CargoProbe.Encode(snapshot.Stacks.Single()).Length;
        Require(BitConverter.ToInt32(valid, first - 4) == 2 && BitConverter.ToInt32(valid, loose - 4) == 1 &&
            BitConverter.ToInt32(valid, stored) == left.Contents.Id && BitConverter.ToInt32(valid, other) == right.Contents.Id,
            "Wrong locker section");
        var cases = new (int index, int value, string reason)[]
        {
            (0, 3, "Unexpected trailing planet data"),
            (0, 5, "Missing planet pipe count"),
            (0, 6, "Unsupported planet snapshot version"),
            (loose - 4, -1, "Invalid planet stack count"),
            (first - 4, 0, "Invalid planet locker count"),
            (first - 4, 4097, "Invalid planet locker count"),
            (first, world.GetComponent<KPrefabID>().InstanceID, "Occupied locker ID"),
            (second, left.Id, "Duplicate or unordered locker"),
            (second, left.Contents.Id, "Duplicate or unordered locker"),
            (stored, world.GetComponent<KPrefabID>().InstanceID, "Occupied stack ID"),
            (other, left.Id, "Duplicate or unordered locker"),
            (other, left.Contents.Id, "Duplicate or unordered locker"),
            (other, snapshot.Stacks.Single().Id, "Duplicate or unordered locker"),
            (loose, right.Id, "Duplicate or unordered locker"),
            (first + 4, First + 1, "Invalid stored stack position"),
            (first + 13, 0, "Invalid locker material"),
            (second + 21, 10, "Invalid locker settings")
        };
        foreach (var (index, value, reason) in cases)
        {
            var copy = (byte[])valid.Clone();
            BitConverter.GetBytes(value).CopyTo(copy, index);
            var reject = CargoProbe.RejectDamage(world, folder, copy, reason, "Bins");
            while (reject.MoveNext()) yield return null;
        }
        foreach (int site in new[] { First, Second + LocalTerrain.Width, Second - LocalTerrain.Width })
        {
            var copy = (byte[])valid.Clone();
            BitConverter.GetBytes(site).CopyTo(copy, second + 4);
            BitConverter.GetBytes(site % LocalTerrain.Width + 0.5f).CopyTo(copy, other + 4);
            BitConverter.GetBytes(site / LocalTerrain.Width + 0.5f).CopyTo(copy, other + 8);
            var reject = CargoProbe.RejectDamage(world, folder, copy, "Invalid archived locker site", "Bins");
            while (reject.MoveNext()) yield return null;
        }
        var restore = new ArchiveRequest(world, false);
        restore.Start();
        Require(restore.IsPending && !restore.ChangingObjects, "Missing restore preflight");
        int top = Cell(world, Second + LocalTerrain.Width);
        var layer = Grid.ObjectLayers[(int)ObjectLayer.Building];
        var foreign = new GameObject("T07 occupied bin cell");
        foreign.SetActive(false);
        foreign.transform.position = Grid.CellToPosCCC(top, Grid.SceneLayer.Building);
        Require(!layer.ContainsKey(top), "Unexpected object before conflict");
        layer.Add(top, foreign);
        try
        {
            while (restore.IsPending) yield return null;
            Require(!restore.Succeeded && !restore.ChangingObjects && Catalog.IsFrozen(world) && !Catalog.RecoveryRequired &&
                restore.Blockers.Any(b => b.source.Contains("T07 occupied bin cell")) && layer[top] == foreign &&
                Catalog.Find(world).snapshot == valid, "Restore overwrote a late occupant");
        }
        finally
        {
            layer.Remove(top);
            UnityEngine.Object.Destroy(foreign);
        }
        yield return null;
        before.Verify();
        Frozen(world, 2);
        WriteProbe.CheckSaving(0);
        Log("Bins damaged data rejected before writes");
    }

    private static IEnumerator Resume(WorldContainer world, PlanetSnapshot saved, string folder)
    {
        double elapsed = GameClock.Instance.GetTimeAsDouble() - saved.Time;
        Require(elapsed >= 29.5, "Bins were not left frozen for the test interval");
        var restore = CargoProbe.Change(world, false, folder);
        while (restore.MoveNext()) yield return null;
        CheckLive(world, saved);
        var current = Components.BuildingCompletes.GetWorldItems(world.id).OrderBy(b => Grid.PosToCell(b)).ToArray();
        var ages = current.Select(b => GameClock.Instance.GetTime() - b.creationTime).ToArray();
        Log($"Bins elapsed={elapsed:R} ages={string.Join(",", ages)}");
        Require(ages[0] > 9 && ages[0] < 11 && ages[1] > 4.5f && ages[1] < 5.5f, "Time accumulated during archive");
        AccessProbe.DismissLoadNotice();
        yield return null;
        var select = AccessProbe.Select(world);
        while (select.MoveNext()) yield return null;
        var freeze = MenuProbe.Change(world, true, closeMap: true);
        while (freeze.MoveNext()) yield return null;
        var advance = RegionProbe.Observe(world, true, 50);
        while (advance.MoveNext()) yield return null;
        var again = Frozen(world, 2);
        CargoProbe.Compare(saved.Lockers.Select(Encode).ToArray(), again.Lockers.Select(Encode).ToArray());
        select = AccessProbe.Select(world);
        while (select.MoveNext()) yield return null;
        restore = MenuProbe.Change(world, false, closeMap: true);
        while (restore.MoveNext()) yield return null;
        CheckLive(world, saved);
        var released = Box(world, Second);
        var storage = released.GetComponent<Storage>();
        var item = storage.items.Single();
        var identity = item.GetComponent<KPrefabID>();
        released.GetComponent<TreeFilterable>().RemoveTagFromFilter(SimHashes.Copper.CreateTag());
        Require(storage.items.Count == 0 && item.GetComponent<Pickupable>().storage == null && item.transform.parent == null &&
            item.GetComponent<KSelectable>().IsSelectable && item.GetComponent<KBatchedAnimController>().enabled &&
            KPrefabIDTracker.Get().GetInstance(identity.InstanceID) == identity && identity.InstanceID == saved.Lockers[1].Contents.Id &&
            SaveLoader.Instance.saveManager.GetLists()[identity.GetSaveLoadTag()].Single(root => root.gameObject == item) != null,
            "Stored item not released or registered");
        var run = RegionProbe.Observe(world, false, 20);
        while (run.MoveNext()) yield return null;
        var items = Components.Pickupables.GetWorldItems(world.id);
        float total = items.Sum(p => p.GetComponent<PrimaryElement>().Mass);
        Require(items.Count == 3 && total == 228f && Grid.PosToCell(item) == Cell(world, Second) &&
            item.GetComponent<PrimaryElement>().Mass == 55f && !GameComps.Gravities.Has(item) &&
            Box(world, First).GetComponent<Storage>().ExactMassStored() == 150f &&
            ArchiveProbe.Reject(world).Any(b => b.source.Contains("StorageLocker#" + saved.Lockers[1].Id)),
            "Changed active storage or loose mass");
        Log($"Bins released id={identity.InstanceID} copper=55kg total={total:R}kg");
    }

    internal static IEnumerator Run(string folder, string mode)
    {
        bool prepare = mode == "Bins";
        var world = FreezeProbe.LoadFrozen(folder, prepare ? "source-expected.json" : "expected.json");
        if (prepare)
        {
            var create = Prepare(world, folder);
            while (create.MoveNext()) yield return null;
        }
        else
        {
            var saved = Frozen(world, 2);
            var reject = RejectDamage(world, saved, folder);
            while (reject.MoveNext()) yield return null;
            var resume = Resume(world, saved, folder);
            while (resume.MoveNext()) yield return null;
        }
        WriteProbe.CheckSaving(0);
        Log($"T07 {mode} verified");
    }
}
