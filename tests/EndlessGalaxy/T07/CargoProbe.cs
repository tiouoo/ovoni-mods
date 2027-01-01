using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using Newtonsoft.Json;
using Ovoni.Mods.EndlessGalaxy;
using static GalaxyProbe;
using static LayoutProbe;
using static SaveSnapshot;
using static WriteProbe;

internal static class CargoProbe
{
    private static PlanetCatalog Catalog => PlanetCatalog.Current;

    private static Pickupable[] Ordered(WorldContainer world) => Components.Pickupables.GetWorldItems(world.id)
        .OrderBy(item => item.GetComponent<KPrefabID>().InstanceID).ToArray();

    internal static byte[][] Inspect(WorldContainer world)
    {
        var items = Ordered(world);
        Require(items.Length == 3 && items.Sum(item => item.GetComponent<PrimaryElement>().Mass) == 52.5f,
            "Wrong material count or mass");
        var copper = items.Single(item => item.PrefabID() == SimHashes.Copper.CreateTag());
        var handle = GameComps.Gravities.GetHandle(copper.gameObject);
        var motion = GameComps.Gravities.GetData(handle);
        Require(copper.GetComponent<PrimaryElement>().DiseaseCount == 123 &&
            copper.GetComponent<Prioritizable>().GetMasterPriority().priority_value == 8 &&
            motion.velocity.x == 0.125f && motion.velocity.y == -2f && motion.elapsedTime == 0.25f,
            "Lost copper priority, disease or movement");
        var roots = SaveLoader.Instance.saveManager.GetLists().Values.SelectMany(list => list)
            .Where(root => world.ContainsPoint(root.transform.position)).ToArray();
        Require(roots.Length == items.Length && items.All(item => roots.Contains(item.GetComponent<SaveLoadRoot>())),
            "Stack registration mismatch");
        return items.Select(item => MaterialProbe.Capture(world, item)).ToArray();
    }

    internal static void Compare(byte[][] expected, byte[][] actual)
    {
        Require(actual.Length == expected.Length && actual.Select((bytes, i) => bytes.SequenceEqual(expected[i])).All(b => b),
            "Changed material bytes");
    }

    internal static byte[] Encode(ArchivedStack stack)
    {
        using var buffer = new MemoryStream();
        using var writer = new BinaryWriter(buffer);
        stack.Write(writer);
        writer.Flush();
        return buffer.ToArray();
    }

    internal static byte[][] Frozen(WorldContainer world, int count = 3)
    {
        var snapshot = DualProbe.Read(world);
        Require(Catalog.IsFrozen(world) && snapshot.Stacks.Length == count && Ordered(world).Length == 0 &&
            ArchiveEligibility.Check(world).Count == 0 && Catalog.SaveError() == null, "Incomplete stack archive");
        foreach (var stack in snapshot.Stacks)
            Require(ReferenceEquals(KPrefabIDTracker.Get().GetInstance(stack.Id), null), "ID still registered");
        var bytes = snapshot.Stacks.Select(Encode).ToArray();
        Log($"Cargo frozen id={world.id} ids={string.Join(",", snapshot.Stacks.Select(s => s.Id))} " +
            $"bytes={string.Join(",", bytes.Select(b => b.Length))} snapshot={Catalog.Find(world).snapshot.Length}");
        return bytes;
    }

    internal static string DescribeArchive(WorldContainer world)
    {
        var manager = ClusterManager.Instance;
        var buildings = BuildingIdentities();
        var people = PersonIdentities();
        CheckMarker(world);
        Require(manager.activeWorldId == 0 && world.id == 9 && world.WorldOffset == new Vector2I(602, 0) &&
            manager.worldCount == 10 && buildings.Length == 4046 && people.Length == 2, "Unexpected colony layout");
        var stacks = Frozen(world);
        return JsonConvert.SerializeObject(new { Time = GameClock.Instance.GetTimeAsDouble(), Worlds = manager.WorldContainers.Select(Describe),
            Buildings = buildings, People = people, Stacks = stacks, Snapshot = Catalog.Find(world).snapshot });
    }

    private static IEnumerator CheckRejections(WorldContainer world)
    {
        var before = new ColonySnapshot();
        var items = Ordered(world);
        var request = new ArchiveRequest(world, true);
        request.Start();
        Require(request.IsPending && !request.ChangingObjects, "No protection before capture");
        int ticket = items[0].Reserve("T07", 137, 1);
        while (request.IsPending) yield return null;
        Require(!request.Succeeded && request.Blockers.Single().reason == ArchiveBlock.UnsupportedObject &&
            items[0].ReservedAmount == 1 && !Catalog.IsFrozen(world), "Missed late reservation");
        items[0].Unreserve("T07", ticket);
        var root = items[0].GetComponent<SaveLoadRoot>();
        var list = SaveLoader.Instance.saveManager.GetLists().Values.Single(l => l.Contains(root));
        int index = list.IndexOf(root);
        list.RemoveAt(index);
        try
        {
            Require(ArchiveProbe.Reject(world).Single().reason == ArchiveBlock.UnsupportedObject, "Missing root accepted");
        }
        finally
        {
            list.Insert(index, root);
        }
        var marker = items[1].gameObject.AddComponent<UnknownArchiveComponent>();
        Require(ArchiveProbe.Reject(world).Single().reason == ArchiveBlock.UnsupportedObject, "Unknown script accepted");
        UnityEngine.Object.Destroy(marker);
        yield return null;
        before.Verify();
        CheckSaving(0);
        Log("Cargo late reservation, missing root and unknown component rejected");
    }

    private static SaveLoadRoot[] Roots(WorldContainer world) => Ordered(world).Where(item => item.storage == null)
        .Select(item => item.GetComponent<SaveLoadRoot>()).Concat(Components.BuildingCompletes.GetWorldItems(world.id)
            .Select(building => building.GetComponent<SaveLoadRoot>())).ToArray();

    internal static IEnumerator Change(WorldContainer world, bool archive, string folder, bool fault = false)
    {
        int pauses = ArchiveProbe.Pauses;
        var record = Catalog.Find(world);
        var snapshot = record.snapshot;
        var existing = Roots(world);
        var colony = new ColonySnapshot(existing);
        int nextId = KPrefabID.NextUniqueID;
        var request = new ArchiveRequest(world, archive);
        request.Start();
        var wait = RollbackProbe.Wait(() => !request.IsPending || request.ChangingObjects, "object transfer");
        while (wait.MoveNext()) yield return null;
        Require(request.IsPending && request.ChangingObjects && record.archived != archive && record.snapshot == snapshot,
            "Transfer did not wait: " + string.Join(", ", request.Blockers));
        CheckSaving(1);
        FaultProbe.CheckSaveGuard(folder, "Planet archive in progress.");
        request.Cancel();
        Require(request.IsPending, "Released protection during object writes");
        if (fault) record.snapshot = new byte[1];
        wait = RollbackProbe.Wait(() => !request.IsPending, "object completion");
        while (wait.MoveNext()) yield return null;
        if (KPrefabID.NextUniqueID != nextId)
        {
            var added = KPrefabIDTracker.Get().GetInstance(nextId);
            string owner = added == null ? "unregistered" : $"{added.PrefabTag} {added.name} {added.transform.position}";
            throw new InvalidOperationException($"Object transfer ID counter {nextId} -> {KPrefabID.NextUniqueID}, first={owner}");
        }
        CheckSaving(0);
        Log($"Cargo change={archive} ok={request.Succeeded} interrupted={fault} blockers={string.Join(", ", request.Blockers)}");
        if (fault)
        {
            record.snapshot = snapshot;
            Require(!request.Succeeded && Catalog.RecoveryRequired && Catalog.IsFrozen(world) && record.archived &&
                request.Blockers.Single().reason == ArchiveBlock.InvalidSnapshot && Catalog.SaveError() == Catalog.LoadError,
                "Partial restore allowed");
            for (int i = 0; i <= pauses; i++) SpeedControlScreen.Instance.Unpause(false);
            Require(ArchiveProbe.Pauses == 1, "Isolated game resumed");
            FaultProbe.CheckSaveGuard(folder, "Incomplete planet transfer objects on world 9");
            Reject<InvalidOperationException>(Catalog.RebuildBindings, "Busy planet catalog");
            Log(Catalog.LoadError);
            yield break;
        }
        Require(request.Succeeded && record.archived == archive && Catalog.IsFrozen(world) == archive &&
            ArchiveProbe.Pauses == pauses && Catalog.SaveError() == null, "Stack transition failed");
        if (archive) Require(existing.All(item => item == null), "Old item still present");
        colony.Verify(inspected: Roots(world));
        ExchangeProbe.CheckSubscriptions(world, true);
    }

    private static void SetHistory(WorldContainer world)
    {
        var ordered = Ordered(world);
        var moving = ordered[1];
        var uses = Traverse.Create(moving).Field<int>("numberOfUses");
        foreach (int invalid in new[] { -1, int.MaxValue })
        {
            uses.Value = invalid;
            Require(ArchiveProbe.Reject(world).Single().reason == ArchiveBlock.UnsupportedObject, "Invalid uses accepted");
        }
        uses.Value = 7;
        Traverse.Create(ordered[2]).Field<int>("numberOfUses").Value = 3;
        var other = Traverse.Create(moving.GetComponent<Movable>()).Field<int>("numberOfUses");
        other.Value = 1;
        Require(ArchiveProbe.Reject(world).Single().reason == ArchiveBlock.UnsupportedObject, "Move history ignored");
        other.Value = 0;
        moving.WorkTimeRemaining = 0.75f;
        Require(ArchiveProbe.Reject(world).Single().reason == ArchiveBlock.UnsupportedObject, "Partial pickup accepted");
        moving.WorkTimeRemaining = moving.GetWorkTime();
        Require(ArchiveEligibility.Check(world).Count == 0, "Valid pickup history rejected");
    }

    private static void CheckHistory(WorldContainer world, bool history)
    {
        var ordered = Ordered(world);
        var uses = ordered.Select(p => Traverse.Create(p).Field<int>("numberOfUses").Value).ToArray();
        Require(uses.SequenceEqual(history ? new[] { 0, 7, 3 } : new[] { 0, 0, 0 }), "Lost pickup history");
        var iron = ordered[2];
        float radius = iron.GetComponent<KCircleCollider2D>().radius;
        var faller = GameComps.Fallers.GetData(GameComps.Fallers.GetHandle(iron.gameObject));
        Require(radius == (history ? 0.25f : 0.15f) && faller.offset == radius && faller.partitionerEntry.IsValid() &&
            !GameComps.Gravities.Has(iron.gameObject), "Restored iron size or support changed");
        Log($"Cargo restored uses={string.Join(",", uses)} radius={radius:R} y={iron.transform.position.y:R}");
    }

    private static IEnumerator Prepare(WorldContainer world, string folder, bool history)
    {
        Require(RecoveryProbe.CheckRecoveredWorld() == SaveTrial.ReadCheckpoint(Path.Combine(folder, "source-expected.json")),
            "Cargo needs two source stacks");
        int blocker = ClusterManager.Instance.AddSaveBlocker("T07 Cargo");
        try
        {
            var prepare = MaterialProbe.Prepare(world, split: history);
            while (prepare.MoveNext()) yield return null;
            if (history) SetHistory(world);
            CheckHistory(world, history);
        }
        finally
        {
            ClusterManager.Instance.RemoveSaveBlocker(blocker);
        }
        var expected = Inspect(world);
        var rejects = CheckRejections(world);
        while (rejects.MoveNext()) yield return null;
        Compare(expected, Inspect(world));
        var archive = Change(world, true, folder);
        while (archive.MoveNext()) yield return null;
        Compare(expected, Frozen(world));
        Require(BitConverter.ToInt32(Catalog.Find(world).snapshot, 0) == (history ? 3 : 2), "Wrong stack version");
    }

    internal static IEnumerator RejectDamage(WorldContainer world, string folder, byte[] damaged, string reason, string subject)
    {
        var record = Catalog.Find(world);
        var valid = record.snapshot;
        int end = damaged.Length - 32;
        using (var sha = System.Security.Cryptography.SHA256.Create())
            sha.ComputeHash(damaged, 0, end).CopyTo(damaged, end);
        try
        {
            record.snapshot = damaged;
            FaultProbe.CheckSaveGuard(folder, reason);
            var request = new ArchiveRequest(world, false);
            request.Start();
            while (request.IsPending) yield return null;
            var blocker = request.Blockers.Single();
            Require(!request.Succeeded && !request.ChangingObjects && blocker.reason == ArchiveBlock.InvalidSnapshot &&
                blocker.source.StartsWith(reason, StringComparison.Ordinal) && record.archived && record.snapshot == damaged &&
                !Catalog.RecoveryRequired, $"Accepted or changed damaged {subject}: {reason}");
            Log($"{subject} rejected {blocker.source}");
        }
        finally
        {
            record.snapshot = valid;
        }
    }

    private static IEnumerator CheckDamaged(WorldContainer world, string folder, byte[][] materials)
    {
        var before = new ColonySnapshot();
        var record = Catalog.Find(world);
        var valid = record.snapshot;
        int end = valid.Length - 32;
        int first = end - materials.Sum(bytes => bytes.Length);
        int second = first + materials[0].Length;
        int version = BitConverter.ToInt32(valid, 0);
        Require((version == 2 || version == 3) && BitConverter.ToInt32(valid, first - 4) == 3 &&
            valid.Skip(first).Take(end - first).SequenceEqual(materials.SelectMany(bytes => bytes)), "Missing material section");
        var cases = new List<(int, byte[], string)>
        {
            (first - 4, BitConverter.GetBytes(int.MaxValue), "Invalid planet stack count"),
            (second, materials[0].Take(4).ToArray(), "Duplicate or unordered stack"),
            (second + 4, materials[0].Skip(4).Take(8).ToArray(), "Duplicate or unordered stack"),
            (first, BitConverter.GetBytes(world.GetComponent<KPrefabID>().InstanceID), "Occupied stack ID"),
            (first + 16, BitConverter.GetBytes(float.NaN), "Invalid stack material"),
            (second + 4, materials[0].Skip(4).Take(4).Concat(BitConverter.GetBytes(109.98f)).ToArray(), "Duplicate or unordered stack"),
            (first + 8, BitConverter.GetBytes(127.98f), "Invalid stack cell")
        };
        if (version == 3)
        {
            cases.Add((0, BitConverter.GetBytes(2), "Invalid stack motion"));
            cases.Add((end - 5, new byte[] { 6 }, "Invalid ore size override"));
            cases.Add((end - 5, new byte[] { 2 }, "Missing stack floor"));
            cases.Add((end - 4, BitConverter.GetBytes(0), "Empty stack history"));
            cases.Add((end - 4, BitConverter.GetBytes(-1), "Invalid stack history"));
            cases.Add((second + materials[1].Length - 4, BitConverter.GetBytes(int.MaxValue), "Invalid stack history"));
        }
        else cases.Add((end - 1, new byte[] { 2 }, "Invalid stack motion"));
        foreach (var (index, replacement, reason) in cases)
        {
            var damaged = (byte[])valid.Clone();
            replacement.CopyTo(damaged, index);
            var reject = RejectDamage(world, folder, damaged, reason, "Cargo");
            while (reject.MoveNext()) yield return null;
        }
        int cell = Grid.XYToCell(world.WorldOffset.x + 30, 110);
        var extra = ElementLoader.FindElementByHash(SimHashes.Granite).substance.SpawnResource(
            Grid.CellToPosCCC(cell, Grid.SceneLayer.Ore), 18f, 290f, byte.MaxValue, 0);
        for (int i = 0; i < 10; i++) yield return null;
        Require(ArchiveProbe.Reject(world, false).Single().reason == ArchiveBlock.UnsupportedObject,
            "Unexpected live stack on archived planet accepted");
        FaultProbe.CheckSaveGuard(folder, "Archived world 9: UnsupportedObject");
        Require(extra.GetComponent<PrimaryElement>().Mass == 18f, "Removed blocking stack");
        Util.KDestroyGameObject(extra);
        for (int i = 0; i < 10; i++) yield return null;
        CheckSaving(0);
        before.Verify();
        Compare(materials, Frozen(world));
        Log("Cargo protected preflight verified");
    }

    internal static IEnumerator Run(string folder, string mode)
    {
        var world = ClusterManager.Instance.GetWorld(9);
        string input = Path.Combine(folder, "input.sav");
        string expected = Path.Combine(folder, "expected.json");
        Require(SpeedControlScreen.Instance.IsPaused && SaveLoader.GetActiveSaveFilePath() == input, "Unexpected cargo input");
        SaveTrial.CheckHeader(input, false);
        CheckMigration(folder);
        CheckSaving(0);
        if (mode == "Cargo" || mode == "History")
        {
            var archive = Prepare(world, folder, mode == "History");
            while (archive.MoveNext()) yield return null;
            var advance = RegionProbe.Observe(world, true, 50);
            while (advance.MoveNext()) yield return null;
            string saved = DescribeArchive(world);
            File.WriteAllText(expected, saved);
            TestPaths.SaveManual();
            for (int i = 0; i < 15; i++) yield return null;
            SaveTrial.CheckHeader(Path.Combine(folder, "manual.sav"), false);
            Require(saved == DescribeArchive(world), "Saving changed cargo");
        }
        else
        {
            string actual = DescribeArchive(world);
            File.WriteAllText(Path.Combine(folder, "actual.json"), actual);
            Require(SaveTrial.ReadCheckpoint(expected) == actual, "Changed frozen cargo after load");
            var saved = Frozen(world);
            bool history = File.ReadAllText(Path.Combine(folder, "source.txt")).Trim() == "History";
            Require(BitConverter.ToInt32(Catalog.Find(world).snapshot, 0) == (history ? 3 : 2), "Changed saved version");
            if (mode == "Unpack")
            {
                var damage = CheckDamaged(world, folder, saved);
                while (damage.MoveNext()) yield return null;
            }
            var restore = Change(world, false, folder, mode == "Quarantine");
            while (restore.MoveNext()) yield return null;
            Compare(saved, Inspect(world));
            CheckHistory(world, history);
            if (mode == "Unpack")
            {
                var archive = Change(world, true, folder);
                while (archive.MoveNext()) yield return null;
                Compare(saved, Frozen(world));
                var advance = RegionProbe.Observe(world, true, 50);
                while (advance.MoveNext()) yield return null;
                var resume = Change(world, false, folder);
                while (resume.MoveNext()) yield return null;
                Compare(saved, Inspect(world));
                var run = RegionProbe.Observe(world, false, 10);
                while (run.MoveNext()) yield return null;
                CheckHistory(world, history);
                var items = Ordered(world);
                Require(items.Length == 3 && items.Take(2).All(item => item.transform.position.y < 110) &&
                    items.Sum(p => p.GetComponent<PrimaryElement>().Mass) == 52.5f, "Gravity or total mass after restoring");
                Log($"Cargo resumed heights={string.Join(",", items.Select(p => p.transform.position.y))}");
            }
        }
        CheckSaving(0);
        Log($"T07 {mode} verified");
    }
}
