using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using Ovoni.Mods.EndlessGalaxy;
using UnityEngine;
using static GalaxyProbe;
using static LayoutProbe;
using static WriteProbe;

internal sealed class MaterialProbe
{
    private readonly byte[] data;
    private readonly ArchivedStack saved;

    internal static IEnumerator Prepare(WorldContainer world)
    {
        var source = Components.Pickupables.GetWorldItems(world.id).Single(p => p.PrefabID() == SimHashes.Copper.CreateTag());
        var cell = Grid.XYToCell(world.WorldOffset.x + 11, 24);
        var position = Grid.CellToPosCBC(cell, Grid.SceneLayer.Ore);
        var ore = ElementLoader.FindElementByHash(SimHashes.IronOre).substance.SpawnResource(position, 12.5f, 311f, byte.MaxValue, 0);
        source.GetComponent<PrimaryElement>().AddDisease(0, 123, "T07");
        source.GetComponent<Prioritizable>().SetMasterPriority(new PrioritySetting(PriorityScreen.PriorityClass.basic, 8));
        var handle = GameComps.Gravities.GetHandle(source.gameObject);
        Require(handle.IsValid(), "Expected falling copper");
        var motion = GameComps.Gravities.GetData(handle);
        motion.velocity = new Vector2(0.125f, -2f);
        motion.elapsedTime = 0.25f;
        GameComps.Gravities.SetData(handle, motion);
        var wait = ReclaimProbe.WaitForReadback();
        while (wait.MoveNext()) yield return null;
        Require(!GameComps.Gravities.Has(ore) && Grid.PosToCell(ore) == cell && source.GetComponent<PrimaryElement>().DiseaseCount == 123,
            "Expected stationary ore and contaminated copper");
        foreach (var item in Components.Pickupables.GetWorldItems(world.id))
        {
            var identity = item.GetComponent<KPrefabID>();
            var prototype = SaveLoader.Instance.saveManager.GetPrefab(identity.GetSaveLoadTag()).GetComponent<KPrefabID>();
            var baseTags = Traverse.Create(prototype).Field<HashSet<Tag>>("tags").Value;
            Log($"Materials {identity.PrefabTag} id={identity.InstanceID} next={KPrefabID.NextUniqueID} " +
                $"prefab={string.Join(",", baseTags)} extra={string.Join(",", identity.Tags.Except(baseTags))} " +
                $"missing={string.Join(",", baseTags.Except(identity.Tags))} gravity={GameComps.Gravities.Has(item.gameObject)} " +
                $"disabled={string.Join(",", item.GetComponents<KMonoBehaviour>().Where(c => !c.enabled).Select(c => c.GetType().Name))}");
        }
        var original = new ColonySnapshot();
        var marker = source.gameObject.AddComponent<UnknownArchiveComponent>();
        Reject<InvalidDataException>(() => new ArchivedStack(world, source), "Unsupported stack component");
        UnityEngine.Object.Destroy(marker);
        yield return null;
        int ticket = source.Reserve("T07", 137, 1);
        Reject<InvalidDataException>(() => new ArchivedStack(world, source), "Stored, reserved");
        source.Unreserve("T07", ticket);
        var prefab = source.GetComponent<KPrefabID>();
        var tag = new Tag("OvoniStackProbe");
        prefab.AddTag(tag, true);
        Reject<InvalidDataException>(() => new ArchivedStack(world, source), "Unsupported stack identity");
        prefab.RemoveTag(tag);
        prefab.AddTag(tag);
        Reject<InvalidDataException>(() => new ArchivedStack(world, source), "Changed stack tags");
        prefab.RemoveTag(tag);
        var chunk = source.GetComponent<ElementChunk>();
        chunk.enabled = false;
        Reject<InvalidDataException>(() => new ArchivedStack(world, source), "Disabled stack component");
        chunk.enabled = true;
        var rules = source.GetComponents<Component>().SingleOrDefault(c => c.GetType().FullName == "Ovoni.Mods.NotificationControl.AlertRules");
        if (rules != null)
        {
            var labels = Traverse.Create(rules).Field<Dictionary<string, string>>("muted").Value;
            labels.Add("*", "T07");
            Reject<InvalidDataException>(() => new ArchivedStack(world, source), "Unsupported stack component");
            Require(labels["*"] == "T07", "Lost notification rules");
            labels.Remove("*");
        }
        var clear = source.GetComponent<Clearable>();
        clear.MarkForClear();
        Reject<InvalidDataException>(() => new ArchivedStack(world, source), "Stack has a pending order");
        clear.CancelClearing();
        clear.WorkTimeRemaining = 0;
        Reject<InvalidDataException>(() => new ArchivedStack(world, source), "Stack has work progress on Clearable");
        clear.WorkTimeRemaining = float.PositiveInfinity;
        float initial = source.WorkTimeRemaining;
        source.WorkTimeRemaining = 0.75f;
        Reject<InvalidDataException>(() => new ArchivedStack(world, source), "Stack has work progress on Pickupable");
        source.WorkTimeRemaining = initial;
        original.Verify();
    }

    internal MaterialProbe(WorldContainer world, Pickupable item)
    {
        data = Capture(world, item);
        saved = Read(data);
        Reject<InvalidDataException>(() => saved.Create(world), "Occupied stack ID");
        Reject<EndOfStreamException>(() => Read(data.Take(data.Length - 1).ToArray()), "");
        void Damage(int offset, byte[] replacement, string reason)
        {
            var changed = (byte[])data.Clone();
            replacement.CopyTo(changed, offset);
            Reject<InvalidDataException>(() => Read(changed), reason);
        }
        Damage(0, BitConverter.GetBytes(KPrefabID.InvalidInstanceID), "Invalid stack identity");
        Damage(0, BitConverter.GetBytes(KPrefabID.NextUniqueID), "Invalid stack identity");
        Damage(4, BitConverter.GetBytes(64f), "Invalid stack identity");
        Damage(8, BitConverter.GetBytes(float.NaN), "Invalid stack identity");
        Damage(12, BitConverter.GetBytes((int)SimHashes.Vacuum), "Invalid stack material");
        Damage(16, BitConverter.GetBytes(float.PositiveInfinity), "Invalid stack material");
        Damage(20, BitConverter.GetBytes(0f), "Invalid stack material");
        int flag = data.Length - (GameComps.Gravities.Has(item.gameObject) ? 13 : 1);
        Damage(flag - 8, BitConverter.GetBytes(-1), "Invalid stack disease");
        Damage(flag - 4, BitConverter.GetBytes(0), "Invalid stack identity");
        Damage(flag, new byte[] { 2 }, "Invalid stack motion");
        if (flag < data.Length - 1)
        {
            Damage(flag + 1, BitConverter.GetBytes(float.NaN), "Invalid stack identity");
            Damage(flag + 9, BitConverter.GetBytes(-1f), "Invalid stack identity");
        }
        Log($"Materials checked id={saved.Id} bytes={data.Length}");
    }

    private static ArchivedStack Read(byte[] encoded)
    {
        using var buffer = new MemoryStream(encoded);
        using var reader = new BinaryReader(buffer);
        var value = new ArchivedStack(reader);
        Require(buffer.Position == buffer.Length, "Incomplete stack read");
        return value;
    }

    internal static byte[] Capture(WorldContainer world, Pickupable item)
    {
        using var buffer = new MemoryStream();
        using var writer = new BinaryWriter(buffer);
        new ArchivedStack(world, item).Write(writer);
        writer.Flush();
        return buffer.ToArray();
    }

    internal static void ClearDirectory()
    {
        KSerialization.Manager.Clear();
        Require(!KSerialization.Manager.HasDeserializationMapping(typeof(PrimaryElement)), "Unexpected load mapping");
        Log("Materials load directory cleared");
    }

    internal Pickupable Load(WorldContainer world) => saved.Create(world);
    internal void RestoreMotion(Pickupable item) => saved.RestoreMotion(item);

    internal void Check(WorldContainer world, Pickupable item) =>
        Require(data.SequenceEqual(Capture(world, item)), $"Changed stack payload {saved.Id}");
}
