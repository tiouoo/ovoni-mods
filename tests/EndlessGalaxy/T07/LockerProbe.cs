using System;
using System.Collections;
using System.IO;
using System.Linq;
using HarmonyLib;
using Ovoni.Mods.EndlessGalaxy;
using UnityEngine;
using static GalaxyProbe;
using static LayoutProbe;

// Exercise the real mined debris and the bin filled by the pilot in T03 and T04.
internal static class LockerProbe
{
    internal static GameObject DigMarker;
    private static int Mine => Grid.XYToCell(643, 84);
    private static int Site => Grid.XYToCell(640, 85);
    private static Tag Bin => StorageLockerConfig.ID;
    private static int Chunks => Traverse.Create(typeof(SimTemperatureTransfer))
        .Field("handleInstanceMap").GetValue<IDictionary>().Count;
    private static IDictionary Buildings => Traverse.Create(typeof(StructureTemperatureComponents))
        .Field("handleInstanceMap").GetValue<IDictionary>();

    internal static void CheckMine(WorldContainer world)
    {
        var layer = Grid.ObjectLayers[(int)ObjectLayer.DigPlacer];
        bool found = layer.TryGetValue(Mine, out var value);
        bool destroyed = !ReferenceEquals(DigMarker, null) && DigMarker == null;
        Log($"Locker mine cell={Mine} layer=DigPlacer found={found} destroyed={destroyed} null={value == null}");
        Require(!found && destroyed && Diggable.GetDiggable(Mine) == null, "Stale dig marker after mining");
        InspectOre(world);
        DigMarker = null;
    }

    private static Pickupable InspectOre(WorldContainer world)
    {
        var ore = Components.Pickupables.GetWorldItems(world.id).Single(item => item.storage == null);
        Require(Grid.PosToCell(ore) == Mine && Grid.Objects[Mine, (int)ObjectLayer.Pickupables] == ore.gameObject &&
            ore.PrefabID() == SimHashes.Granite.CreateTag() && ore.GetComponent<PrimaryElement>().Mass == 370f,
            "Lost loose granite");
        var identity = ore.GetComponent<KPrefabID>();
        int uses = Traverse.Create(ore).Field<int>("numberOfUses").Value;
        Log($"Locker ore id={identity.InstanceID} work={ore.WorkTimeRemaining:R}/{ore.GetWorkTime():R} uses={uses} " +
            $"unassigned={ore.worker == null} reserved={ore.ReservedAmount:R} pos={ore.transform.position}");
        Require(uses > 0 && ore.WorkTimeRemaining == ore.GetWorkTime() && ore.worker == null && ore.ReservedAmount == 0,
            "Expected completed pickup history without pending work");
        var stack = new ArchivedStack(world, ore);
        Require(stack.HasPickupHistory && stack.Id == identity.InstanceID, "Unrecorded pickup history");
        return ore;
    }

    internal static byte[] Serialize(GameObject box)
    {
        using var buffer = new MemoryStream();
        using var writer = new BinaryWriter(buffer);
        box.GetComponent<SaveLoadRoot>().SaveWithoutTransform(writer);
        writer.Flush();
        return buffer.ToArray();
    }

    internal static int Subscriptions(Operational operational)
    {
        Require(GameClock.Instance.KObj.GetEventSystem(out var events), "Missing clock events");
        var map = Traverse.Create(events).Field("entryMap").GetValue<IDictionary>();
        object list = map[(int)GameHashes.NewDay];
        var at = list.GetType().GetProperty("Item");
        int size = Traverse.Create(list).Field<int>("count").Value;
        int count = 0;
        for (int i = 0; i < size; i++)
        {
            object entry = at.GetValue(list, new object[] { i });
            var handler = Traverse.Create(entry).Field<Action<object>>("handler").Value;
            if (ReferenceEquals(handler?.Target, operational)) count++;
        }
        return count;
    }

    internal static void CompareComponents(byte[] expected, byte[] actual)
    {
        var left = new FastReader(expected);
        var right = new FastReader(actual);
        int count = left.ReadInt32();
        Require(count == right.ReadInt32(), "Different component count");
        for (int i = 0; i < count; i++)
        {
            string type = left.ReadKleiString();
            Require(type == right.ReadKleiString(), $"Different component at {type}");
            int a = left.ReadInt32();
            int b = right.ReadInt32();
            int first = 0;
            while (first < Math.Min(a, b) && expected[left.Position + first] == actual[right.Position + first]) first++;
            if (first != a || first != b)
                Log($"Building changed {type} {first}/{a}/{b} " +
                    $"{BitConverter.ToString(expected, left.Position + first, Math.Min(24, a - first))} -> " +
                    BitConverter.ToString(actual, right.Position + first, Math.Min(24, b - first)));
            left.SkipBytes(a);
            right.SkipBytes(b);
        }
    }

    private static int Id(GameObject obj) => obj.GetComponent<KPrefabID>().InstanceID;

    private static void CheckId(GameObject obj, int id)
    {
        var identity = obj.GetComponent<KPrefabID>();
        Require(identity.InstanceID == id && !identity.conflicted && !identity.pendingDestruction &&
            KPrefabIDTracker.Get().GetInstance(id) == identity, $"Invalid object {id}");
    }

    private static int Heat(GameObject box)
    {
        var handle = GameComps.StructureTemperatures.GetHandle(box);
        Require(handle.IsValid(), "Missing building temperature component");
        GameComps.StructureTemperatures.GetData(handle, out var header, out var payload);
        Require(header.simHandle >= 0 && handle.Equals(Buildings[header.simHandle]) &&
            payload.primaryElement == box.GetComponent<PrimaryElement>(), "Wrong building temperature owner");
        return header.simHandle;
    }

    private static void CheckLive(WorldContainer world, GameObject box, int id, int contents, byte[] expected)
    {
        RocketTrial.CheckStock(world, Site - 6);
        var storage = box.GetComponent<Storage>();
        var item = storage.items.Single();
        CheckId(box, id);
        CheckId(item, contents);
        var root = box.GetComponent<SaveLoadRoot>();
        var tag = box.GetComponent<KPrefabID>().GetSaveLoadTag();
        var cargo = item.GetComponent<Pickupable>();
        var building = box.GetComponent<BuildingComplete>();
        var inventory = BuildingInventory.Instance;
        Require(building.PlacementCells.Length == 2 && building.PlacementCells.All(cell =>
            Grid.WorldIdx[cell] == world.id && Grid.Objects[cell, (int)ObjectLayer.Building] == box) &&
            inventory.BuildingCountForWorld_BAD_PERF(Bin, world.id) == 1 && inventory.GetBuildings(Bin).Contains(building) &&
            Components.BuildingCompletes.GetWorldItems(world.id).Count(b => b == building) == 1 &&
            SaveLoader.Instance.saveManager.GetLists()[tag].Count(r => r == root) == 1, "Missing or duplicated locker");
        Require(cargo.storage == storage && item.transform.parent == box.transform && Grid.PosToCell(item) == Site &&
            item.GetMyWorld() == world && Components.Pickupables.GetWorldItems(world.id).Count(p => p == cargo) == 1 &&
            !SaveLoader.Instance.saveManager.GetLists().Values.Any(list => list.Contains(item.GetComponent<SaveLoadRoot>())),
            "Stored granite registered independently");
        Require(!item.GetComponent<KSelectable>().IsSelectable && cargo.cachedCell == Site &&
            cargo.objectLayerListItem == null && !GameComps.Gravities.Has(item) &&
            !GameComps.Fallers.Has(item) && !item.GetComponent<KBatchedAnimController>().enabled &&
            Grid.Objects[Site, (int)ObjectLayer.Pickupables] == null, "Stored stack leaked into scene");
        Require(Subscriptions(box.GetComponent<Operational>()) == 1, "Clock subscription mismatch");
        var data = Serialize(box);
        if (!data.SequenceEqual(expected)) CompareComponents(expected, data);
        int heat = StackSupport.RegisteredHandle(cargo);
        Require(storage.ShouldSaveItems && cargo.ReservedAmount == 0, "Pending delivery or hidden contents");
        var filter = box.GetComponent<TreeFilterable>();
        var state = Traverse.Create(box.GetComponent<StorageLocker>()).Field<FilteredStorage>("filteredStorage").Value;
        Require(filter.OnFilterChanged.GetInvocationList().Count(cb => ReferenceEquals(cb.Target, state)) == 1 &&
            Traverse.Create(state).Field<FetchList2>("fetchList").Value == null, "Duplicate bin callback or fetch task");
        Log($"Locker live id={id} stored={contents} bytes={data.Length} heat={Heat(box)}/{heat} hidden={!item.GetComponent<KSelectable>().enabled} " +
            $"temperatures={box.GetComponent<PrimaryElement>().Temperature:R}/{item.GetComponent<PrimaryElement>().Temperature:R}");
        int length = Math.Min(data.Length, expected.Length);
        int first = 0;
        while (first < length && data[first] == expected[first]) first++;
        Require(first == expected.Length && data.Length == first, $"Changed locker byte {first}/{expected.Length}");
    }

    private static void CheckRemoved(WorldContainer world, int id, int contents, int heat, int storedHeat, Pickupable loose)
    {
        Require(ReferenceEquals(KPrefabIDTracker.Get().GetInstance(id), null) &&
            ReferenceEquals(KPrefabIDTracker.Get().GetInstance(contents), null) && !Buildings.Contains(heat) && !BuildingSupport.HasHeat(heat) &&
            !StackSupport.HasHeat(storedHeat), "Retained bin IDs or heat");
        Require(ReferenceEquals(Grid.Objects[Site, (int)ObjectLayer.Building], null) &&
            ReferenceEquals(Grid.Objects[Site + Grid.WidthInCells, (int)ObjectLayer.Building], null) &&
            BuildingInventory.Instance.BuildingCountForWorld_BAD_PERF(Bin, world.id) == 0 &&
            !Components.BuildingCompletes.GetWorldItems(world.id).Any(b => b.PrefabID() == Bin) &&
            Components.Pickupables.GetWorldItems(world.id).Single() == loose, "Bin leaked building or contents");
        Log($"Locker removed id={id} stored={contents} heat={heat}/{storedHeat}");
    }

    private static IEnumerator RemoveLocker(WorldContainer world, ArchivedLocker image, GameObject box)
    {
        var meter = box.GetComponentsInChildren<KPrefabID>(true).Single(p => p.GetComponent<KBatchedAnimTracker>() != null);
        Require(KPrefabIDTracker.Get().GetInstance(0) != meter && meter.InstanceID == 0 && image.Id != 0 && image.Contents.Id != 0,
            "Unexpected meter or owner of ID 0");
        var check = PreserveZero(Remove());
        while (check.MoveNext()) yield return null;
        Require(meter == null, "Retained locker meter");

        IEnumerator Remove()
        {
            image.Remove(world, box.GetComponent<StorageLocker>());
            var wait = ReclaimProbe.WaitForReadback();
            while (wait.MoveNext()) yield return null;
        }
    }

    internal static IEnumerator PreserveZero(IEnumerator removal)
    {
        // Native meters are created by Unity.Instantiate with the default InstanceID 0.
        // Exercise cleanup with a different owner of that ID, even in a late-game save.
        var tracker = KPrefabIDTracker.Get();
        var zero = tracker.GetInstance(0);
        GameObject standIn = null;
        if (ReferenceEquals(zero, null))
        {
            standIn = new GameObject("T07 meter control");
            standIn.SetActive(false);
            zero = standIn.AddComponent<KPrefabID>();
            zero.InstanceID = 0;
            tracker.Register(zero);
        }
        try
        {
            Require(zero != null && ReferenceEquals(tracker.GetInstance(0), zero), "Missing test owner of ID 0");
            while (removal.MoveNext()) yield return null;
            Require(zero != null && ReferenceEquals(tracker.GetInstance(0), zero),
                "Locker meter destroyed an unrelated owner of ID 0");
            Log($"Locker meter preserved ID 0 fixture={standIn != null}");
        }
        finally
        {
            if (standIn != null)
            {
                if (ReferenceEquals(tracker.GetInstance(0), zero)) tracker.Unregister(zero);
                zero.InstanceID = KPrefabID.InvalidInstanceID;
                UnityEngine.Object.Destroy(standIn);
            }
        }
    }

    internal static IEnumerator CheckSettledOre()
    {
        var world = ClusterManager.Instance.GetWorld(9);
        var speed = SpeedControlScreen.Instance;
        int blocker = ClusterManager.Instance.AddSaveBlocker("T07 mined stack");
        speed.Pause(false);
        try
        {
            var wait = ReclaimProbe.WaitForReadback();
            while (wait.MoveNext()) yield return null;
            var loose = InspectOre(world);
            Require(!GameComps.Gravities.Has(loose.gameObject), "Expected settled mined granite");
            var restore = CheckTransfer(world, nativeControls: false);
            while (restore.MoveNext()) yield return null;
            wait = ReclaimProbe.WaitForReadback();
            while (wait.MoveNext()) yield return null;
            loose = InspectOre(world);
            var faller = GameComps.Fallers.GetData(GameComps.Fallers.GetHandle(loose.gameObject));
            Require(!GameComps.Gravities.GetHandle(loose.gameObject).IsValid() && faller.partitionerEntry.IsValid(),
                "Restored item lacks a solid-change listener");
            RocketTrial.CheckStock(world, Site - 6);
            int floor = Grid.CellBelow(Mine);
            Require(Grid.Solid[floor] && Grid.Solid[Grid.CellBelow(floor)] && Grid.WorldIdx[floor] == world.id,
                "Invalid floor for drop check");
            SimMessages.ReplaceElement(floor, SimHashes.Vacuum, CellEventLogger.Instance.SandBoxTool, 0f);
            wait = ReclaimProbe.WaitForReadback();
            while (wait.MoveNext()) yield return null;
            Require(!Grid.Solid[floor] && GameComps.Gravities.Has(loose.gameObject), "Restored stack missed floor removal");
            SurfaceProbe.Resume();
            var advance = SurfaceProbe.Advance(2);
            while (advance.MoveNext()) yield return null;
            speed.Pause(false);
            wait = ReclaimProbe.WaitForReadback();
            while (wait.MoveNext()) yield return null;
            Log($"Mined dropped cell={Grid.PosToCell(loose)} y={loose.transform.position.y:R}");
            Require(Grid.PosToCell(loose) == floor && !GameComps.Gravities.Has(loose.gameObject) &&
                loose.GetComponent<PrimaryElement>().Mass == 370f, "Restored stack did not land under removed floor");
            RocketTrial.CheckStock(world, Site - 6);
            RocketTrial.ReleaseGranite(world, Grid.Objects[Site, (int)ObjectLayer.Building].GetComponent<Storage>());
        }
        finally
        {
            ClusterManager.Instance.RemoveSaveBlocker(blocker);
            speed.Unpause(false);
        }
        WriteProbe.CheckSaving(0);
    }

    internal static IEnumerator RoundTrip(WorldContainer world)
    {
        var before = ArchiveProbe.Reject(world);
        int blocker = ClusterManager.Instance.AddSaveBlocker("T07 storage round trip");
        try
        {
            var test = CheckTransfer(world, nativeControls: true);
            while (test.MoveNext()) yield return null;
        }
        finally
        {
            ClusterManager.Instance.RemoveSaveBlocker(blocker);
        }
        WriteProbe.CheckSaving(0);
        Require(before.SequenceEqual(ArchiveProbe.Reject(world)), "Changed unlocked locker references");
    }

    private static IEnumerator CheckTransfer(WorldContainer world, bool nativeControls)
    {
        WriteProbe.CheckSaving(1);
        var pad = Components.LaunchPads.GetWorldItems(world.id).Single();
        var home = ClusterManager.Instance.GetStartWorld();
        var selector = Components.LaunchPads.GetWorldItems(home.id).Single().LandedRocket.CraftInterface.GetClusterDestinationSelector();
        var location = pad.GetMyWorldLocation();
        var blockers = ArchiveProbe.Reject(world);
        Log("Locker loaded blockers=" + string.Join(", ", blockers.Select(b => $"{b.reason} {b.source}")));
        Require(blockers.Single(b => b.reason == ArchiveBlock.UnsupportedObject).source.Contains("LaunchPad#"),
            "Locker or stored granite still blocked");
        Require(!Grid.ObjectLayers[(int)ObjectLayer.DigPlacer].ContainsKey(Mine) &&
            blockers.Any(b => b.reason == ArchiveBlock.LinkedPad) && selector.GetDestinationPad(location) == pad,
            "Reloaded marker or linked platform mismatch");
        var loose = InspectOre(world);
        int looseHeat = StackSupport.RegisteredHandle(loose);
        var box = Grid.Objects[Site, (int)ObjectLayer.Building];
        var prefab = SaveLoader.Instance.saveManager.GetPrefab(box.GetComponent<KPrefabID>().GetSaveLoadTag());
        var transform = box.transform;
        var position = transform.position;
        var rotation = transform.rotation;
        var scale = transform.localScale;
        int id = Id(box);
        int contents = Id(box.GetComponent<Storage>().items.Single());
        var data = Serialize(box);
        Log($"Locker source native={nativeControls} id={id} contents={contents} saved={data.Length}");
        Log("Locker components=" + string.Join(",", box.GetComponents<Component>().Select(c => c.GetType().FullName)));
        foreach (var machine in box.GetComponent<StateMachineController>()) Log($"Locker machine={machine.GetType()}");
        var colony = new ColonySnapshot(new[] { box.GetComponent<SaveLoadRoot>() });
        double time = GameClock.Instance.GetTimeAsDouble();
        int count = Buildings.Count;
        int chunks = Chunks;
        CheckLive(world, box, id, contents, data);
        if (nativeControls)
        {
            selector.SetDestinationPad(null);
            Require(selector.GetDestinationPad(location) == pad && selector.PreviousDestination == location && !selector.Repeat,
                "Changing to an empty pad altered the previous destination");
            Log("Locker remembered platform after SetDestinationPad(null)");
            var reject = LockerPayloadProbe.CheckRejected(world, box);
            while (reject.MoveNext()) yield return null;
            CheckLive(world, box, id, contents, data);
        }
        // A directly constructed locker may have no deserialization directory for its components.
        for (int i = nativeControls ? 0 : 2; i < 3; i++)
        {
            var operational = box.GetComponent<Operational>();
            byte[] independent = LockerPayloadProbe.Capture(world, box);
            var image = LockerPayloadProbe.Read(independent);
            Log($"Bin recorded {image.Id}/{image.Contents.Id} local={image.Index} bytes={independent.Length}");
            int heat = Heat(box);
            var storage = box.GetComponent<Storage>();
            var stored = storage.items.Single();
            int storedHeat = StackSupport.RegisteredHandle(stored.GetComponent<Pickupable>());
            var wait = RemoveLocker(world, image, box);
            while (wait.MoveNext()) yield return null;
            Require(box == null && stored == null && Buildings.Count == count - 1 && Chunks == chunks - 1,
                "Unexpected removal count");
            Require(Subscriptions(operational) == 0, "Retained NewDay callback");
            CheckRemoved(world, id, contents, heat, storedHeat, loose);
            colony.Verify();
            SaveLoadRoot loaded;
            if (i < 2)
            {
                var reader = new FastReader(data);
                loaded = SaveLoadRoot.Load(prefab, position, rotation, scale, reader);
                Require(loaded != null && reader.IsFinished, "Unread locker bytes");
            }
            else
            {
                MaterialProbe.ClearDirectory();
                image = LockerPayloadProbe.Read(independent);
                loaded = image.Create(world).GetComponent<SaveLoadRoot>();
            }
            box = loaded.gameObject;
            wait = ReclaimProbe.WaitForReadback();
            while (wait.MoveNext()) yield return null;
            if (i == 2) image.RestoreContents(box.GetComponent<StorageLocker>());
            image.Verify(world, box.GetComponent<StorageLocker>());
            Require(independent.SequenceEqual(LockerPayloadProbe.Capture(world, box)), "Changed independent locker bytes");
            CheckLive(world, box, id, contents, data);
            Require(Buildings.Count == count && Chunks == chunks && InspectOre(world) == loose &&
                StackSupport.RegisteredHandle(loose) == looseHeat && selector.GetDestinationPad(location) == pad,
                "Changed heat count, loose item or pad");
            colony.Verify(inspected: new[] { loaded });
            Require(blockers.SequenceEqual(ArchiveEligibility.Check(world)), $"Changed locker references in round {i}");
            Log($"Bin checked {i} time={GameClock.Instance.GetTimeAsDouble():R} clock=0/1 references matched");
            WriteProbe.CheckSaving(1);
        }
        var check = StackProbe.CheckMined(world, loose);
        while (check.MoveNext()) yield return null;
        InspectOre(world);
        WriteProbe.CheckSaving(1);
        Require(time == GameClock.Instance.GetTimeAsDouble(), $"Time changed from {time:R} to {GameClock.Instance.GetTimeAsDouble():R}");
        var after = ArchiveProbe.Reject(world);
        Require(blockers.SequenceEqual(after), "Changed references: " + string.Join(", ", after.Select(b => $"{b.reason} {b.source}")));
    }
}
