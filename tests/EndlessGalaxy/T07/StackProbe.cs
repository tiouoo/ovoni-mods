using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using Ovoni.Mods.EndlessGalaxy;
using UnityEngine;
using static GalaxyProbe;
using static LayoutProbe;

// A native component round trip in the same deserialization context, before any new save.
internal sealed class StackProbe
{
    private static Dictionary<int, SimTemperatureTransfer> Heat => Traverse.Create(typeof(SimTemperatureTransfer))
        .Field<Dictionary<int, SimTemperatureTransfer>>("handleInstanceMap").Value;

    private readonly int id;
    private readonly Tag tag;
    private readonly Vector3 local;
    private readonly Quaternion rotation;
    private readonly Vector3 scale;
    private readonly GameObject prefab;
    private readonly byte[] data;
    private readonly (SimHashes, float, float, byte, int) material;
    private readonly string[] components;
    private readonly HashSet<Tag> tags;
    private readonly MaterialProbe saved;
    private Pickupable item;
    private int cell;
    private int handle;
    private SaveLoadRoot Root => item.GetComponent<SaveLoadRoot>();

    private StackProbe(WorldContainer world, Pickupable source, bool independent)
    {
        item = source;
        var identity = source.GetComponent<KPrefabID>();
        id = identity.InstanceID;
        tag = identity.GetSaveLoadTag();
        tags = new HashSet<Tag>(identity.Tags);
        prefab = SaveLoader.Instance.saveManager.GetPrefab(tag);
        local = source.transform.position - Offset(world);
        rotation = source.transform.rotation;
        scale = source.transform.localScale;
        material = ReadMaterial();
        components = ReadComponents();
        data = Serialize();
        if (independent) saved = new MaterialProbe(world, item);
        Require(prefab != null && id > 0 && data.Length > 0, "Invalid source object");
        Log($"Stacks captured {tag}#{id} local={local} bytes={data.Length} material={material}");
    }

    private static Vector3 Offset(WorldContainer world) => new Vector3(world.WorldOffset.x, world.WorldOffset.y, 0);

    private byte[] Serialize()
    {
        using var buffer = new MemoryStream();
        using var writer = new BinaryWriter(buffer);
        Root.SaveWithoutTransform(writer);
        writer.Flush();
        return buffer.ToArray();
    }

    private (SimHashes, float, float, byte, int) ReadMaterial()
    {
        var pe = item.GetComponent<PrimaryElement>();
        return (pe.ElementID, pe.Mass, pe.Temperature, pe.DiseaseIdx, pe.DiseaseCount);
    }

    private string[] ReadComponents() => item.GetComponentsInChildren<Component>(true)
        .Select(component => component.GetType().FullName).OrderBy(name => name).ToArray();

    private void CheckInventory(WorldContainer world, bool present)
    {
        foreach (var owner in ClusterManager.Instance.WorldContainers)
        {
            var items = owner.worldInventory.GetPickupables(tag);
            if (owner == world && present)
                Require(items != null && items.Single() == item, $"Missing inventory {id}");
            else if (items != null)
                Require(!items.Any(p => ReferenceEquals(p, item)), $"Stale inventory {id} on {owner.id}");
        }
    }

    private void CheckLive(WorldContainer world)
    {
        var identity = item.GetComponent<KPrefabID>();
        var transfer = item.GetComponent<SimTemperatureTransfer>();
        handle = Traverse.Create(transfer).Field<int>("simHandle").Value;
        cell = Grid.PosToCell(item);
        bool counted = world.worldInventory.GetPickupables(tag)?.Contains(item) == true;
        Log($"Stacks live {tag}#{identity.InstanceID} world={world.id} cell={cell} handle={handle} counted={counted}");
        Require(identity.InstanceID == id && identity.GetSaveLoadTag() == tag && tags.SetEquals(identity.Tags) &&
            !identity.conflicted && !identity.pendingDestruction && KPrefabIDTracker.Get().GetInstance(id) == identity &&
            item.storage == null && item.ReservedAmount == 0 && item.GetMyWorldId() == world.id &&
            item.transform.position.Equals(Offset(world) + local) && item.transform.rotation.Equals(rotation) &&
            item.transform.localScale.Equals(scale) && material.Equals(ReadMaterial()), $"Changed stack {id}");
        Require(Grid.WorldIdx[cell] == world.id && Grid.Objects[cell, (int)ObjectLayer.Pickupables] == item.gameObject &&
            item.objectLayerListItem.previousItem == null && item.objectLayerListItem.nextItem == null &&
            Components.Pickupables.Items.Count(p => p == item) == 1 &&
            SaveLoader.Instance.saveManager.GetLists()[tag].Count(root => root == Root) == 1 &&
            handle >= 0 && Heat[handle] == transfer, $"Bad registrations {id}");
        var machines = new HashSet<System.Type> { typeof(FetchableMonitor.Instance), typeof(ReachabilityMonitor.Instance) };
        foreach (var machine in item.GetComponent<StateMachineController>())
            Require(machines.Remove(machine.GetType()), $"Unexpected state machine {id}");
        Require(machines.Count == 0 && components.SequenceEqual(ReadComponents()) && data.SequenceEqual(Serialize()),
            $"Changed component state {id}");
        var faller = GameComps.Fallers.GetData(GameComps.Fallers.GetHandle(item.gameObject));
        bool moving = GameComps.Gravities.Has(item.gameObject);
        Require(faller.partitionerEntry.IsValid() != moving, $"Wrong stack support listener {id}");
        if (moving)
        {
            var motion = GameComps.Gravities.GetData(GameComps.Gravities.GetHandle(item.gameObject));
            Require(motion.collider2D == item.GetComponent<KCircleCollider2D>() &&
                motion.extents.Equals(GravityComponent.GetExtents(motion.collider2D)) && !motion.landOnFakeFloors &&
                !motion.mayLeaveWorld, $"Unexpected stack collision bounds or motion {id}");
        }
        saved?.Check(world, item);
        CheckInventory(world, counted);
        // With no resident, unreachable stacks can stay outside the fetchable index. Exercise both events explicitly.
        if (!counted)
        {
            Game.Instance.Trigger((int)GameHashes.AddedFetchable, item.gameObject);
            CheckInventory(world, true);
            Game.Instance.Trigger((int)GameHashes.RemovedFetchable, item.gameObject);
            CheckInventory(world, false);
        }
    }

    private void CheckRemoved()
    {
        Require(item == null && ReferenceEquals(KPrefabIDTracker.Get().GetInstance(id), null) && !Heat.ContainsKey(handle) &&
            !Components.Pickupables.Items.Any(p => ReferenceEquals(p, item)) &&
            ReferenceEquals(Grid.Objects[cell, (int)ObjectLayer.Pickupables], null), $"Incomplete removal {id}");
        CheckInventory(null, false);
        Log($"Stacks removed {tag}#{id} cell={cell} handle={handle}");
    }

    private void Load(WorldContainer world)
    {
        var target = Offset(world) + local;
        int destination = Grid.PosToCell(target);
        Require(Grid.WorldIdx[destination] == world.id && Grid.Element[destination].IsVacuum &&
            Grid.Objects[destination, (int)ObjectLayer.Pickupables] == null, "Stack destination occupied");
        if (saved != null)
        {
            item = saved.Load(world);
            return;
        }
        var reader = new FastReader(data);
        var loaded = SaveLoadRoot.Load(prefab, target, rotation, scale, reader);
        Require(loaded != null && reader.IsFinished, $"Unread bytes for {id} at {reader.Position}/{data.Length}");
        item = loaded.GetComponent<Pickupable>();
    }

    internal static void TraceOre(string point, Pickupable item)
    {
        var shape = item.GetComponent<KCircleCollider2D>();
        var faller = GameComps.Fallers.GetData(GameComps.Fallers.GetHandle(item.gameObject));
        var anim = item.GetComponent<KBatchedAnimController>().CurrentAnim;
        var element = item.GetComponent<PrimaryElement>();
        Log($"Mined {point} mass={element.Mass:R} y={item.transform.position.y:R} radius={shape.radius:R} " +
            $"offset={faller.offset:R} ground={GravityComponent.GetGroundOffset(shape):R} gravity={GameComps.Gravities.Has(item.gameObject)} " +
            $"listener={faller.partitionerEntry.IsValid()} falling={faller.isFalling} anim={anim?.name}");
    }

    internal static IEnumerator CheckMined(WorldContainer world, Pickupable loose)
    {
        TraceOre("source", loose);
        var stack = new StackProbe(world, loose, true);
        var before = new ColonySnapshot(new[] { stack.Root });
        int count = Heat.Count;
        int uses = Traverse.Create(loose).Field<int>("numberOfUses").Value;
        stack.CheckLive(world);
        Util.KDestroyGameObject(loose);
        var wait = ReclaimProbe.WaitForReadback();
        while (wait.MoveNext()) yield return null;
        stack.CheckRemoved();
        Require(Heat.Count == count - 1, "Mined heat leak");
        before.Verify();
        MaterialProbe.ClearDirectory();
        stack.item = stack.saved.Load(world);
        wait = ReclaimProbe.WaitForReadback();
        while (wait.MoveNext()) yield return null;
        TraceOre("spawned", stack.item);
        stack.saved.RestoreMotion(stack.item);
        TraceOre("restored", stack.item);
        stack.CheckLive(world);
        Require(Heat.Count == count && Traverse.Create(stack.item).Field<int>("numberOfUses").Value == uses,
            "Lost mined pickup history");
        before.Verify(inspected: new[] { stack.Root });
        Log($"Mined rebuilt id={stack.id} uses={uses} bytes={stack.data.Length}");
    }

    internal static IEnumerator Run(string folder, string mode)
    {
        var manager = ClusterManager.Instance;
        var a = manager.GetWorld(9);
        Require(SaveLoader.GetActiveSaveFilePath() == Path.Combine(folder, "input.sav") &&
            RecoveryProbe.CheckRecoveredWorld() == SaveTrial.ReadCheckpoint(Path.Combine(folder, "expected.json")), "Invalid Retry input");
        WriteProbe.CheckMigration(folder);
        var before = new ColonySnapshot();
        double time = GameClock.Instance.GetTimeAsDouble();
        using (var write = new AsteroidWrite(DualProbe.Second))
        {
            var b = write.Generate(DualProbe.SecondName);
            Require(b.id == 10 && b.WorldOffset == new Vector2I(668, 0), "Expected second planet");
            before.Verify(b);
            var wait = ReclaimProbe.WaitForReadback();
            while (wait.MoveNext()) yield return null;
            bool independent = mode == "Materials";
            if (independent)
            {
                var setup = MaterialProbe.Prepare(a);
                while (setup.MoveNext()) yield return null;
            }
            var stacks = Components.Pickupables.GetWorldItems(a.id).Select(p => new StackProbe(a, p, independent)).ToArray();
            Require(stacks.Length == (independent ? 3 : 2) && stacks.Select(s => s.id).Distinct().Count() == stacks.Length,
                "Expected distinct stacks");
            var colony = new ColonySnapshot(stacks.Select(s => s.Root));
            foreach (var stack in stacks) stack.CheckLive(a);
            int heatCount = Heat.Count;
            foreach (var target in new[] { b, a })
            {
                foreach (var stack in stacks) Util.KDestroyGameObject(stack.item);
                wait = ReclaimProbe.WaitForReadback();
                while (wait.MoveNext()) yield return null;
                foreach (var stack in stacks) stack.CheckRemoved();
                Require(Heat.Count == heatCount - stacks.Length && Components.Pickupables.GetWorldItems(9).Count == 0 &&
                    Components.Pickupables.GetWorldItems(10).Count == 0, "Unexpected item after removal");
                colony.Verify();
                if (independent) MaterialProbe.ClearDirectory();
                foreach (var stack in stacks) stack.Load(target);
                wait = ReclaimProbe.WaitForReadback();
                while (wait.MoveNext()) yield return null;
                foreach (var stack in stacks)
                {
                    stack.saved?.RestoreMotion(stack.item);
                    stack.CheckLive(target);
                }
                Require(Heat.Count == heatCount && Components.Pickupables.GetWorldItems(target.id).Count == stacks.Length &&
                    Components.Pickupables.GetWorldItems(target == a ? b.id : a.id).Count == 0, "Stack count changed");
                ExchangeProbe.CheckSubscriptions(a, true);
                ExchangeProbe.CheckSubscriptions(b, true);
                colony.Verify(inspected: stacks.Select(s => s.Root));
                WriteProbe.CheckSaving(1);
            }
            if (independent)
            {
                // The saved motion must also win when a newly spawned item is already within floor tolerance.
                var ore = Components.Pickupables.GetWorldItems(a.id).Single(p => p.PrefabID() == SimHashes.IronOre.CreateTag());
                var velocity = new Vector2(0f, 0.5f);
                Traverse.Create(typeof(FallerComponents)).Method("AddGravity", ore.transform, velocity).GetValue();
                Require(GameComps.Gravities.Has(ore.gameObject), "Missing near-floor motion");
                var moving = CheckMined(a, ore);
                while (moving.MoveNext()) yield return null;
                var restored = Components.Pickupables.GetWorldItems(a.id).Single(p => p.PrefabID() == SimHashes.IronOre.CreateTag());
                var motion = GameComps.Gravities.GetData(GameComps.Gravities.GetHandle(restored.gameObject));
                Require(motion.velocity.Equals(velocity) && motion.elapsedTime == 0f, "Lost near-floor velocity");
                Log("Materials restored near-floor motion");
            }
            Require(time == GameClock.Instance.GetTimeAsDouble() && PlanetCatalog.Current.SaveError() == null, "Clock or catalog");
            write.Complete();
        }
        WriteProbe.CheckSaving(0);
        Log($"T07 {mode} verified");
    }
}
