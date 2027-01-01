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

internal static class LockerPayloadProbe
{
    internal static byte[] Capture(WorldContainer world, GameObject box)
    {
        using var buffer = new MemoryStream();
        using var writer = new BinaryWriter(buffer);
        new ArchivedLocker(world, box.GetComponent<StorageLocker>()).Write(writer);
        writer.Flush();
        return buffer.ToArray();
    }

    internal static ArchivedLocker Read(byte[] data)
    {
        using var buffer = new MemoryStream(data, false);
        using var reader = new BinaryReader(buffer);
        var saved = new ArchivedLocker(reader, GameClock.Instance.GetTime());
        Require(buffer.Position == buffer.Length, "Incomplete locker read");
        return saved;
    }

    private static void CheckDamaged(WorldContainer world, byte[] data)
    {
        var saved = Read(data);
        Reject<InvalidDataException>(() => saved.Create(world), "Occupied locker ID");
        Reject<EndOfStreamException>(() => Read(data.Take(data.Length - 1).ToArray()), "");
        void Damage(int offset, byte[] value, string reason)
        {
            var copy = (byte[])data.Clone();
            value.CopyTo(copy, offset);
            Reject<InvalidDataException>(() => Read(copy), reason);
        }
        Damage(0, BitConverter.GetBytes(-1), "Invalid locker identity");
        Damage(0, BitConverter.GetBytes(KPrefabID.NextUniqueID), "Invalid locker identity");
        Damage(0, BitConverter.GetBytes(saved.Contents.Id), "Invalid locker identity");
        Damage(4, BitConverter.GetBytes(0), "Invalid locker identity");
        Damage(4, BitConverter.GetBytes(8191), "Invalid locker identity");
        Damage(4, BitConverter.GetBytes(saved.Index + 1), "Invalid stored stack position");
        Damage(8, new byte[] { 0xff }, "Missing or changed locker prefab");
        Damage(data.Length - 1, new byte[] { 2 }, "Invalid stored visibility");
        Damage(9, BitConverter.GetBytes((int)SimHashes.Vacuum), "Invalid locker material");
        Damage(13, BitConverter.GetBytes(399f), "Invalid locker material");
        Damage(17, BitConverter.GetBytes(float.NaN), "Invalid locker material");
        Damage(21, BitConverter.GetBytes(0), "Invalid locker settings");
        Damage(21, BitConverter.GetBytes(10), "Invalid locker settings");
        using var buffer = new MemoryStream(data, false);
        using var reader = new BinaryReader(buffer);
        buffer.Position = 25;
        reader.ReadString();
        int work = (int)buffer.Position;
        Damage(work, BitConverter.GetBytes(-1), "Invalid locker settings");
        Damage(work, BitConverter.GetBytes(int.MaxValue), "Invalid locker settings");
        Damage(work + 4, BitConverter.GetBytes(double.PositiveInfinity), "Invalid locker time");
        Damage(work + 4, BitConverter.GetBytes(-1d), "Invalid locker time");
        Damage(work + 12, BitConverter.GetBytes(float.NaN), "Invalid locker time");
        Damage(work + 16, BitConverter.GetBytes(-1f), "Invalid locker time");
        int days = data[work + 20];
        if (days > 0) Damage(work + 21, BitConverter.GetBytes(1.1f), "Invalid locker time");
        int stored = work + 21 + days * sizeof(float);
        Damage(stored, BitConverter.GetBytes(saved.Id), "Invalid locker identity");
        Damage(stored + 4, BitConverter.GetBytes(0.5f), "Invalid stored stack position");
        Damage(stored + 16, BitConverter.GetBytes(0f), "Invalid stack material");
        Log($"Locker rejected invalid payloads {saved.Id} days={days} item={stored}");
    }

    internal static IEnumerator CheckRejected(WorldContainer world, GameObject box)
    {
        var locker = box.GetComponent<StorageLocker>();
        var storage = box.GetComponent<Storage>();
        var stored = storage.items.Single().GetComponent<Pickupable>();
        var rules = box.GetComponents<Component>().SingleOrDefault(c => c.GetType().FullName == "Ovoni.Mods.NotificationControl.AlertRules");
        var packages = box.GetComponents<Component>().SingleOrDefault(c => c.GetType().FullName == "ImprovedFilteredStorage.ImprovedTreeFilterable");
        var delivery = box.GetComponents<Component>().SingleOrDefault(c => c.GetType().FullName == "NoManualDelivery.Automatable2");
        var before = new ColonySnapshot();
        var op = box.GetComponent<Operational>();
        float start = op.inactiveStartTime;
        op.inactiveStartTime = start - 1.25f;
        var pending = Capture(world, box);
        Require(op.inactiveStartTime == start - 1.25f && pending.SequenceEqual(Capture(world, box)), "Capture moved idle clock");
        op.inactiveStartTime = start;
        var bytes = Capture(world, box);
        Require(!bytes.SequenceEqual(pending), "Uncounted idle interval");
        CheckDamaged(world, bytes);
        var saved = Read(bytes);
        void Refuse(string reason) => Reject<InvalidDataException>(() => saved.Remove(world, locker), reason);
        var marker = box.AddComponent<UnknownArchiveComponent>();
        Refuse("Unsupported locker component");
        UnityEngine.Object.Destroy(marker);
        yield return null;
        var node = new GameObject("Unexpected meter");
        node.transform.SetParent(box.transform, false);
        Refuse("Unknown locker child");
        UnityEngine.Object.Destroy(node);
        yield return null;
        var meter = box.GetComponentsInChildren<KPrefabID>(true).Single(p => p.GetComponent<KBatchedAnimTracker>() != null);
        Require(meter.InstanceID == 0, "Unexpected meter ID");
        meter.InstanceID = saved.Id;
        try
        {
            Refuse("Unknown locker child");
            Require(meter.InstanceID == saved.Id, "Rejection changed the meter");
        }
        finally
        {
            meter.InstanceID = 0;
        }
        var facade = box.GetComponent<BuildingFacade>();
        facade.enabled = false;
        Refuse("Missing or disabled locker component");
        facade.enabled = true;
        var filter = box.GetComponent<TreeFilterable>();
        Tag extra = SimHashes.Copper.CreateTag();
        filter.AcceptedTags.Add(extra);
        Refuse("Unsupported locker contents");
        filter.AcceptedTags.Remove(extra);
        float limit = LockerSupport.Capacity(locker);
        LockerSupport.Capacity(locker) = limit + 1f;
        Refuse("Unsupported locker contents");
        LockerSupport.Capacity(locker) = limit;
        var id = box.GetComponent<KPrefabID>();
        var tag = new Tag("ExtraLockerTag");
        id.AddTag(tag, true);
        Refuse("Unsupported locker identity");
        id.RemoveTag(tag);
        var hp = box.GetComponent<BuildingHP>();
        hp.SetHitPoints(hp.MaxHitPoints - 1);
        Refuse("Unsupported locker condition");
        hp.SetHitPoints(hp.MaxHitPoints);
        float remaining = storage.WorkTimeRemaining;
        storage.WorkTimeRemaining = 0.5f;
        Refuse("Locker has work progress");
        storage.WorkTimeRemaining = remaining;
        var storedRoot = stored.GetComponent<SaveLoadRoot>();
        storedRoot.SetRegistered(true);
        Refuse("Invalid locker save registration");
        storedRoot.SetRegistered(false);
        int ticket = stored.Reserve("T07 bin", 143, 1);
        Refuse("Stored, reserved");
        stored.Unreserve("T07 bin", ticket);
        if (rules != null)
        {
            var muted = Traverse.Create(rules).Field<Dictionary<string, string>>("muted").Value;
            muted.Add("*", "T07");
            Refuse("Unsupported locker component");
            muted.Remove("*");
        }
        if (packages != null)
        {
            var partitions = Traverse.Create(packages).Field<bool>("Enabled");
            partitions.Value = true;
            Refuse("Unsupported locker component");
            partitions.Value = false;
        }
        if (delivery != null)
        {
            var pickup = Traverse.Create(delivery).Field<bool>("automationPikup");
            pickup.Value = true;
            Refuse("Unsupported locker component");
            pickup.Value = false;
        }
        var name = box.GetComponent<UserNameable>();
        string original = name.savedName;
        name.savedName = "Changed before removal";
        Refuse("Changed locker");
        name.savedName = original;
        Require(bytes.SequenceEqual(Capture(world, box)) && LockerProbe.Subscriptions(op) == 1, "Locker changed after rejection");
        saved.Verify(world, locker);
        before.Verify();
        WriteProbe.CheckSaving(1);
        Log($"Locker rejected live changes rules={rules != null} partitions={packages != null} delivery={delivery != null}");
    }
}
