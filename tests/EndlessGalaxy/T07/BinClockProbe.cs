using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using Ovoni.Mods.EndlessGalaxy;
using static GalaxyProbe;
using static LayoutProbe;
using static BinArchiveProbe;
using static BinExchangeProbe;

[HarmonyPatch(typeof(Operational), nameof(Operational.OnNewDay))]
internal static class BinClockProbe
{
    private static readonly Dictionary<Operational, int> Calls = new Dictionary<Operational, int>();
    private static GameClock Clock => GameClock.Instance;
    private static PlanetCatalog Catalog => PlanetCatalog.Current;

    private static void Postfix(Operational __instance)
    {
        if (!Calls.TryGetValue(__instance, out int count)) return;
        Calls[__instance] = count + 1;
        Log($"Bin clock event id={__instance.GetComponent<KPrefabID>().InstanceID} time={Clock.GetTimeAsDouble():R}");
    }

    private static int AgeOffset(byte[] encoded)
    {
        using var reader = new BinaryReader(new MemoryStream(encoded, false));
        reader.BaseStream.Position = 25;
        reader.ReadString();
        reader.ReadInt32();
        return (int)reader.BaseStream.Position;
    }

    private static void CheckClock(Operational op, int days)
    {
        var fields = Traverse.Create(op);
        var history = fields.Field<List<float>>("uptimeData").Value;
        float active = fields.Field<float>("activeTime").Value;
        float inactive = fields.Field<float>("inactiveTime").Value + (Clock.GetTime() - op.inactiveStartTime);
        float age = Clock.GetTime() - op.GetComponent<BuildingComplete>().creationTime;
        int id = op.GetComponent<KPrefabID>().InstanceID;
        Log($"Bin clock id={id} days={history.Count} age={age:R} inactive={inactive:R} active={active:R}");
        Require(LockerProbe.Subscriptions(op) == 1 && history.Count == days && history.All(value => value == 0f) &&
            !op.IsActive && active == 0f && inactive >= 0f, "Unexpected locker activity or history");
        if (days == 1)
            Require(Math.Abs(inactive - Clock.GetTimeSinceStartOfCycle()) < 0.05f && age > 175 && age < 192,
                "Active daily clock failed to reset");
        else Require(Math.Abs(inactive - age) < 0.001f && age > 4 && age < 11, "Frozen locker clock advanced");
    }

    private static IEnumerator NextDay(WorldContainer a, WorldContainer b, string folder)
    {
        var original = Frozen(a, 2);
        var payload = (byte[])Catalog.Find(a).snapshot.Clone();
        var second = Frozen(b, 2);
        int guard = ClusterManager.Instance.AddSaveBlocker("T07 home crew oxygen");
        try
        {
            var provision = new RocketTrial(ClusterManager.Instance.GetWorld(0), b).Provision();
            while (provision.MoveNext()) yield return null;
            var settle = ReclaimProbe.WaitForReadback();
            while (settle.MoveNext()) yield return null;
        }
        finally
        {
            ClusterManager.Instance.RemoveSaveBlocker(guard);
        }
        var open = CargoProbe.Change(b, false, folder);
        while (open.MoveNext()) yield return null;
        CheckLive(b, second);
        double start = Clock.GetTimeAsDouble();
        int cycle = Clock.GetCycle();
        Require(start > 4020 && start < 4035 && cycle == 6, "Unexpected clock input");
        var boxes = Components.BuildingCompletes.GetWorldItems(b.id).ToArray();
        var created = boxes.Select(box => box.creationTime).ToArray();
        foreach (var box in boxes)
        {
            var op = box.GetComponent<Operational>();
            CheckClock(op, 0);
            Calls.Add(op, 0);
        }
        int interval = SaveGame.Instance.AutoSaveCycleInterval;
        try
        {
            SaveGame.Instance.AutoSaveCycleInterval = 0;
            for (int i = 0; i < 3; i++)
            {
                var run = RegionProbe.Observe(b, false, 300);
                while (run.MoveNext()) yield return null;
                CheckCrew();
                original.Verify(a);
                Frozen(a, 2);
                Require(Catalog.Find(a).snapshot.SequenceEqual(payload), "Frozen locker snapshot mutated");
                int events = i == 2 ? 1 : 0;
                Require(Clock.GetCycle() == cycle + events && Calls.Count == 2 && Calls.Values.All(n => n == events),
                    "Missing or repeated new day callback");
                Log($"Bin clock interval={i} cycle={Clock.GetCycle()} time={Clock.GetTimeAsDouble():R} events={events}");
            }
        }
        finally
        {
            SaveGame.Instance.AutoSaveCycleInterval = interval;
            Calls.Clear();
        }
        Require(boxes.Select(box => box.creationTime).SequenceEqual(created) && Clock.GetTimeAsDouble() > 4200 &&
            !Directory.Exists(Path.Combine(folder, "auto_save")), "Changed construction time or unexpected autosave");
        foreach (var box in boxes) CheckClock(box.GetComponent<Operational>(), 1);
        SnapshotProbe.CheckChanged(second, b);
        var current = Capture(b);
        CheckLive(b, current);
        var close = Close(b, current, folder);
        while (close.MoveNext()) yield return null;
        var save = DualProbe.SavePair(folder, true);
        while (save.MoveNext()) yield return null;
    }

    private static void CheckCrew()
    {
        var crew = Components.LiveMinionIdentities.Items;
        Require(crew.Count == 2, "Lost home crew");
        foreach (var dupe in crew)
        {
            var equipment = dupe.GetEquipment();
            var suit = equipment.GetAssignable(Db.Get().AssignableSlots.Suit)?.GetComponent<SuitTank>();
            float breath = Db.Get().Amounts.Breath.Lookup(dupe).value;
            Require(dupe.GetMyWorld().id == 0 && breath > 0 && suit != null && suit.HasOxygen() &&
                equipment.IsEquipped(suit.GetComponent<Equippable>()) && !dupe.HasTag(GameTags.SuffocatingIncapacitated) &&
                !dupe.HasTag(GameTags.Dying), "Unprotected home crew");
            Log($"Bin clock home id={dupe.GetComponent<KPrefabID>().InstanceID} breath={breath:R} oxygen={suit.GetTankAmount():R}");
        }
    }

    private static void CheckRestored(WorldContainer world, PlanetSnapshot expected, int days)
    {
        expected.Verify(world);
        var current = Capture(world);
        for (int i = 0; i < expected.Lockers.Length; i++)
        {
            var image = expected.Lockers[i];
            var box = KPrefabIDTracker.Get().GetInstance(image.Id).GetComponent<StorageLocker>();
            image.Verify(world, box);
            var data = Encode(image);
            int time = AgeOffset(data);
            double age = BitConverter.ToDouble(data, time);
            // Creation time lives in one native float. Predict the nearest representable timestamp.
            float now = Clock.GetTime();
            float created = (float)(now - age);
            double observed = (double)now - created;
            Log($"Bin clock restore id={image.Id} age={age:R} expected={observed:R} error={observed - age:R}");
            Require(box.GetComponent<BuildingComplete>().creationTime == created && Math.Abs(observed - age) <= 1d / 4096,
                "Creation time drift beyond half a float step");
            BitConverter.GetBytes(observed).CopyTo(data, time);
            Require(data.SequenceEqual(Encode(current.Lockers[i])), "Changed locker across new day");
            CheckClock(box.GetComponent<Operational>(), days);
        }
        CargoProbe.Compare(expected.Stacks.Select(CargoProbe.Encode).ToArray(), current.Stacks.Select(CargoProbe.Encode).ToArray());
    }

    private static IEnumerator RejectTimes(WorldContainer world, PlanetSnapshot saved, string folder)
    {
        var record = Catalog.Find(world);
        byte[] valid = record.snapshot;
        int time = Enumerable.Range(0, valid.Length - 7).Single(i => BitConverter.ToDouble(valid, i) == saved.Time);
        int first = valid.Length - 32 - saved.Lockers.Sum(image => Encode(image).Length);
        int age = first + AgeOffset(Encode(saved.Lockers[0]));
        Require(BitConverter.ToInt32(valid, first) == saved.Lockers[0].Id, "Wrong locker offset");
        var invalid = new (int offset, byte[] value, string reason)[]
        {
            (time, BitConverter.GetBytes(Clock.GetTimeAsDouble() + 1), "Invalid snapshot time"),
            (time, BitConverter.GetBytes(double.NaN), "Invalid snapshot time"),
            (age, BitConverter.GetBytes(saved.Time + 1), "Invalid locker time"),
            (age + 12, BitConverter.GetBytes((float)saved.Time + 1), "Invalid locker time"),
            (age + 8, BitConverter.GetBytes(601f), "Invalid locker time")
        };
        var before = new ColonySnapshot();
        foreach (var (offset, value, reason) in invalid)
        {
            var damaged = (byte[])valid.Clone();
            value.CopyTo(damaged, offset);
            var reject = CargoProbe.RejectDamage(world, folder, damaged, reason, "Bin clock");
            while (reject.MoveNext()) yield return null;
        }
        before.Verify();
        Frozen(world, 2);
        WriteProbe.CheckSaving(0);
    }

    private static IEnumerator Wake(WorldContainer a, WorldContainer b, string folder)
    {
        CheckCrew();
        var first = Frozen(a, 2);
        var second = Frozen(b, 2);
        Require(first.Time < 4096 && second.Time == Clock.GetTimeAsDouble() && second.Time > 4200 &&
            second.Time - first.Time > 178, "Missing clock boundary");
        var reject = RejectTimes(a, first, folder);
        while (reject.MoveNext()) yield return null;
        var open = CargoProbe.Change(a, false, folder);
        while (open.MoveNext()) yield return null;
        CheckRestored(a, first, 0);
        var awake = Capture(a);
        open = CargoProbe.Change(b, false, folder);
        while (open.MoveNext()) yield return null;
        CheckRestored(b, second, 1);
        CheckBoth(awake, second);
        var close = Close(a, awake, folder);
        while (close.MoveNext()) yield return null;
        close = Close(b, second, folder);
        while (close.MoveNext()) yield return null;
        open = CargoProbe.Change(a, false, folder);
        while (open.MoveNext()) yield return null;
        CheckLive(a, awake);
        CheckRestored(a, first, 0);
        var run = RegionProbe.Observe(a, false, 25);
        while (run.MoveNext()) yield return null;
        CheckLive(a, Capture(a));
        CheckCrew();
        SnapshotProbe.CheckChanged(first, a);
        second.Verify(b);
        Frozen(b, 2);
    }

    internal static IEnumerator Run(WorldContainer a, WorldContainer b, string folder, bool wake) =>
        wake ? Wake(a, b, folder) : NextDay(a, b, folder);
}
