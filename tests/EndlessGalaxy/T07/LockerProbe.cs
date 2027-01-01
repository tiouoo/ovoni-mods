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
        bool original = !ReferenceEquals(DigMarker, null) && ReferenceEquals(DigMarker, value);
        Log($"Locker mine cell={Mine} layer=DigPlacer found={found} original={original} null={value == null}");
        Require(found && original && value == null && Diggable.GetDiggable(Mine) == null, "Unexpected dig marker lifetime");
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

    private static byte[] Serialize(GameObject box)
    {
        using var buffer = new MemoryStream();
        using var writer = new BinaryWriter(buffer);
        box.GetComponent<SaveLoadRoot>().SaveWithoutTransform(writer);
        writer.Flush();
        return buffer.ToArray();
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
        var data = Serialize(box);
        int heat = StackSupport.RegisteredHandle(cargo);
        Require(storage.ShouldSaveItems && cargo.ReservedAmount == 0, "Pending delivery or hidden contents");
        var filter = box.GetComponent<TreeFilterable>();
        var state = Traverse.Create(box.GetComponent<StorageLocker>()).Field<FilteredStorage>("filteredStorage").Value;
        Require(filter.OnFilterChanged.GetInvocationList().Count(cb => ReferenceEquals(cb.Target, state)) == 1 &&
            Traverse.Create(state).Field<FetchList2>("fetchList").Value == null, "Duplicate bin callback or fetch task");
        Log($"Locker live id={id} stored={contents} bytes={data.Length} heat={Heat(box)}/{heat} " +
            $"temperatures={box.GetComponent<PrimaryElement>().Temperature:R}/{item.GetComponent<PrimaryElement>().Temperature:R}");
        int length = Math.Min(data.Length, expected.Length);
        int first = 0;
        while (first < length && data[first] == expected[first]) first++;
        Require(first == expected.Length && data.Length == first, $"Changed locker byte {first}/{expected.Length}");
    }

    private static void CheckRemoved(WorldContainer world, int id, int contents, int heat, int storedHeat, Pickupable loose)
    {
        Require(ReferenceEquals(KPrefabIDTracker.Get().GetInstance(id), null) &&
            ReferenceEquals(KPrefabIDTracker.Get().GetInstance(contents), null) && !Buildings.Contains(heat) &&
            !StackSupport.HasHeat(storedHeat), "Retained bin IDs or heat");
        Require(ReferenceEquals(Grid.Objects[Site, (int)ObjectLayer.Building], null) &&
            ReferenceEquals(Grid.Objects[Site + Grid.WidthInCells, (int)ObjectLayer.Building], null) &&
            BuildingInventory.Instance.BuildingCountForWorld_BAD_PERF(Bin, world.id) == 0 &&
            !Components.BuildingCompletes.GetWorldItems(world.id).Any(b => b.PrefabID() == Bin) &&
            Components.Pickupables.GetWorldItems(world.id).Single() == loose, "Bin leaked building or contents");
        Log($"Locker removed id={id} stored={contents} heat={heat}/{storedHeat}");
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
            var restore = StackProbe.CheckMined(world, loose);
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
        var pad = Components.LaunchPads.GetWorldItems(world.id).Single();
        var home = ClusterManager.Instance.GetStartWorld();
        var selector = Components.LaunchPads.GetWorldItems(home.id).Single().LandedRocket.CraftInterface.GetClusterDestinationSelector();
        var location = pad.GetMyWorldLocation();
        var blockers = ArchiveProbe.Reject(world);
        Log("Locker loaded blockers=" + string.Join(", ", blockers.Select(b => $"{b.reason} {b.source}")));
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
        Log("Locker components=" + string.Join(",", box.GetComponents<Component>().Select(c => c.GetType().FullName)));
        foreach (var machine in box.GetComponent<StateMachineController>()) Log($"Locker machine={machine.GetType()}");
        var colony = new ColonySnapshot(new[] { box.GetComponent<SaveLoadRoot>() });
        double time = GameClock.Instance.GetTimeAsDouble();
        int count = Buildings.Count;
        int chunks = Chunks;
        CheckLive(world, box, id, contents, data);
        int blocker = ClusterManager.Instance.AddSaveBlocker("T07 storage round trip");
        try
        {
            selector.SetDestinationPad(null);
            Require(selector.GetDestinationPad(location) == pad && selector.PreviousDestination == location && !selector.Repeat,
                "Changing to an empty pad altered the previous destination");
            Log("Locker remembered platform after SetDestinationPad(null)");
            for (int i = 0; i < 2; i++)
            {
                int heat = Heat(box);
                var storage = box.GetComponent<Storage>();
                var stored = storage.items.Single();
                int storedHeat = StackSupport.RegisteredHandle(stored.GetComponent<Pickupable>());
                storage.ConsumeIgnoringDisease(stored);
                Require(storage.items.Count == 0, "Storage not empty before removal");
                Util.KDestroyGameObject(box);
                var wait = ReclaimProbe.WaitForReadback();
                while (wait.MoveNext()) yield return null;
                Require(box == null && stored == null && Buildings.Count == count - 1 && Chunks == chunks - 1,
                    "Unexpected removal count");
                CheckRemoved(world, id, contents, heat, storedHeat, loose);
                colony.Verify();
                var reader = new FastReader(data);
                var loaded = SaveLoadRoot.Load(prefab, position, rotation, scale, reader);
                Require(loaded != null && reader.IsFinished, "Unread locker bytes");
                box = loaded.gameObject;
                wait = ReclaimProbe.WaitForReadback();
                while (wait.MoveNext()) yield return null;
                CheckLive(world, box, id, contents, data);
                Require(Buildings.Count == count && Chunks == chunks && InspectOre(world) == loose &&
                    StackSupport.RegisteredHandle(loose) == looseHeat && selector.GetDestinationPad(location) == pad,
                    "Changed heat count, loose item or pad");
                colony.Verify(inspected: new[] { loaded });
                WriteProbe.CheckSaving(1);
            }
            var check = StackProbe.CheckMined(world, loose);
            while (check.MoveNext()) yield return null;
            InspectOre(world);
        }
        finally
        {
            ClusterManager.Instance.RemoveSaveBlocker(blocker);
        }
        WriteProbe.CheckSaving(0);
        Require(time == GameClock.Instance.GetTimeAsDouble() && blockers.SequenceEqual(ArchiveProbe.Reject(world)),
            "Changed time or references");
    }
}
