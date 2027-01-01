using System;
using System.Collections;
using System.IO;
using System.Linq;
using Ovoni.Mods.EndlessGalaxy;
using static GalaxyProbe;
using static LayoutProbe;
using static CargoProbe;
using static ExchangeProbe;

internal static class FreightProbe
{
    private static PlanetCatalog Catalog => PlanetCatalog.Current;

    private static void CompareInput(string folder, string actual, bool writing)
    {
        File.WriteAllText(Path.Combine(folder, "actual.json"), actual);
        string name = writing ? "source-expected.json" : "expected.json";
        Require(SaveTrial.ReadCheckpoint(Path.Combine(folder, name)) == actual, "Changed freight save");
    }

    private static byte[][] InspectSecond(WorldContainer world)
    {
        var stacks = Components.Pickupables.GetWorldItems(world.id).OrderBy(item => item.GetComponent<KPrefabID>().InstanceID).ToArray();
        Require(stacks.Length == 2, "Expected two second-planet stacks");
        for (int i = 0; i < stacks.Length; i++)
        {
            var item = stacks[i];
            var material = item.GetComponent<PrimaryElement>();
            int cell = Grid.XYToCell(world.WorldOffset.x + 30 + 2 * i, 110);
            Require(Grid.PosToCell(item) == cell && Grid.Objects[cell, (int)ObjectLayer.Pickupables] == item.gameObject &&
                material.ElementID == (i == 0 ? SimHashes.Copper : SimHashes.Granite) &&
                material.Mass == (i == 0 ? 29f : 13f) && material.Temperature == 305f && material.DiseaseCount == 0,
                "Mixed second-planet cargo");
        }
        return stacks.Select(item => MaterialProbe.Capture(world, item)).ToArray();
    }

    private static IEnumerator CreateSecond(WorldContainer a, string folder)
    {
        var saved = Frozen(a);
        var probe = new DetachProbe(a, Catalog.Find(a));
        var release = Release(a, folder, probe);
        while (release.MoveNext()) yield return null;
        var add = DualProbe.CreateSecond(a, true);
        while (add.MoveNext()) yield return null;
        var b = ClusterManager.Instance.GetWorld(9);
        MarkSecond(a, b);
        Require(Components.Pickupables.GetWorldItems(b.id).Count == 0, "Transferred free slot retained stacks");
        int blocker = ClusterManager.Instance.AddSaveBlocker("T07 second planet cargo");
        try
        {
            for (int i = 0; i < 2; i++)
            {
                int cell = Grid.XYToCell(b.WorldOffset.x + 30 + i * 2, 110);
                var element = ElementLoader.FindElementByHash(i == 0 ? SimHashes.Copper : SimHashes.Granite);
                element.substance.SpawnResource(Grid.CellToPosCCC(cell, Grid.SceneLayer.Ore), i == 0 ? 29f : 13f, 305f, byte.MaxValue, 0);
            }
            var wait = ReclaimProbe.WaitForReadback();
            while (wait.MoveNext()) yield return null;
        }
        finally
        {
            ClusterManager.Instance.RemoveSaveBlocker(blocker);
        }
        var second = InspectSecond(b);
        var archive = Change(b, true, folder);
        while (archive.MoveNext()) yield return null;
        Compare(second, Frozen(b, 2));
        var first = Catalog.Find(a);
        var archived = PlanetSnapshot.Read(first.snapshot, Catalog.Colony, first);
        Compare(saved, archived.Stacks.Select(Encode).ToArray());
        Require(Catalog.IsReleased(a) && Catalog.SaveError() == null, "Lost offloaded cargo");
        CheckPlanet(b, false);
        var save = OffloadProbe.Save(a, b, folder);
        while (save.MoveNext()) yield return null;
    }

    private static void CheckConflict(WorldContainer a, WorldContainer b, string folder)
    {
        var first = Catalog.Find(a);
        var second = Catalog.Find(b);
        int id = PlanetSnapshot.Read(first.snapshot, Catalog.Colony, first).Stacks.First().Id;
        var payloads = Frozen(b, 2);
        byte[] valid = second.snapshot;
        try
        {
            byte[] changed = (byte[])valid.Clone();
            int end = changed.Length - 32;
            BitConverter.GetBytes(id).CopyTo(changed, end - payloads.Sum(p => p.Length));
            using (var sha = System.Security.Cryptography.SHA256.Create())
                sha.ComputeHash(changed, 0, end).CopyTo(changed, end);
            second.snapshot = changed;
            string reason = $"Duplicate archived stack {id}.";
            FaultProbe.CheckSaveGuard(folder, reason);
            WriteProbe.Reject<InvalidDataException>(() => Catalog.StartRestore(a), reason);
            Require(Catalog.IsReleased(a) && Catalog.IsFrozen(b) && Catalog.Moving == null, "Duplicate ID changed bindings");
        }
        finally
        {
            second.snapshot = valid;
        }
        Compare(payloads, Frozen(b, 2));
    }

    private static void VerifyBoth(WorldContainer a, WorldContainer b, byte[][] first, byte[][] second)
    {
        Compare(first, Inspect(a));
        Compare(second, InspectSecond(b));
        var firstItems = Components.Pickupables.GetWorldItems(a.id);
        var secondItems = Components.Pickupables.GetWorldItems(b.id);
        Require(firstItems.All(item => item.GetMyWorld() == a) && secondItems.All(item => item.GetMyWorld() == b),
            "Wrong material world");
        foreach (var item in secondItems)
        {
            int source = Grid.PosToCell(item) - b.WorldOffset.x + a.WorldOffset.x;
            var original = firstItems.Single(other => Grid.PosToCell(other) == source);
            Require(original.PrefabID() != item.PrefabID(), "Expected different material at the same local cell");
        }
        var items = firstItems.Concat(secondItems).ToArray();
        var ids = items.Select(item => item.GetComponent<KPrefabID>().InstanceID).ToArray();
        var mass = items.Sum(item => item.GetComponent<PrimaryElement>().Mass);
        Require(ids.Distinct().Count() == 5 && items.Select(StackSupport.RegisteredHandle).Distinct().Count() == 5 &&
            mass == 94.5f && Catalog.SaveError() == null, "Duplicated resource or heat handle");
        foreach (var item in items)
        {
            var tag = item.PrefabID();
            var owner = item.GetMyWorld() == a ? a : b;
            var other = owner == a ? b : a;
            Require(owner.worldInventory.GetPickupables(tag)?.Contains(item) != true, "Unexpected reachable stack");
            Game.Instance.Trigger((int)GameHashes.AddedFetchable, item.gameObject);
            Require(owner.worldInventory.GetPickupables(tag).Single() == item && other.worldInventory.GetPickupables(tag)?.Contains(item) != true,
                "Cross-planet inventory event");
            Game.Instance.Trigger((int)GameHashes.RemovedFetchable, item.gameObject);
            Require(owner.worldInventory.GetPickupables(tag).Count == 0, "Inventory retained released stack");
        }
        CheckSubscriptions(a, true);
        CheckSubscriptions(b, true);
        Log($"Freight both A={a.id} B={b.id} ids={string.Join(",", ids)} mass={mass:R} heat=5");
    }

    internal static IEnumerator Run(string folder, string mode)
    {
        string input = Path.Combine(folder, "input.sav");
        Require(SaveLoader.GetActiveSaveFilePath() == input && SpeedControlScreen.Instance.IsPaused, "Unexpected freight input");
        CheckOffsets();
        SaveTrial.CheckHeader(input, false);
        WriteProbe.CheckMigration(folder);
        var a = Catalog.Find(WriteProbe.Target);
        if (mode == "Freight")
        {
            FreezeProbe.CheckRadiation();
            CompareInput(folder, DescribeArchive(a), true);
            var create = CreateSecond(a, folder);
            while (create.MoveNext()) yield return null;
            Log("T07 Freight verified");
            yield break;
        }

        var b = Catalog.Find(DualProbe.Second);
        bool relocate = mode == "Relocate";
        if (relocate)
        {
            OffloadProbe.CheckInput(folder, false);
            CheckConflict(a, b, folder);
            var restore = Restore(a, 10);
            while (restore.MoveNext()) yield return null;
        }
        else
        {
            FreezeProbe.CheckRadiation(b);
            CompareInput(folder, DualProbe.DescribePair(true), false);
        }
        var first = Frozen(a);
        var second = Frozen(b, 2);
        double time = GameClock.Instance.GetTimeAsDouble();
        if (!relocate)
        {
            var operations = new[] { Release(a, folder), Release(b, folder), Restore(a, 9), Restore(b, 10) };
            foreach (var operation in operations)
                while (operation.MoveNext()) yield return null;
            Compare(first, Frozen(a));
            Compare(second, Frozen(b, 2));
        }
        CheckPlanet(a, true);
        CheckPlanet(b, false);
        var thaw = Change(a, false, folder);
        while (thaw.MoveNext()) yield return null;
        Compare(first, Inspect(a));
        Compare(second, Frozen(b, 2));
        thaw = Change(b, false, folder);
        while (thaw.MoveNext()) yield return null;
        VerifyBoth(a, b, first, second);
        Require(GameClock.Instance.GetTimeAsDouble() == time, "Time advanced during restoration");
        var freeze = Change(a, true, folder);
        while (freeze.MoveNext()) yield return null;
        Compare(first, Frozen(a));
        Compare(second, InspectSecond(b));
        if (relocate)
        {
            freeze = Change(b, true, folder);
            while (freeze.MoveNext()) yield return null;
            Compare(second, Frozen(b, 2));
            var save = DualProbe.SavePair(folder, true);
            while (save.MoveNext()) yield return null;
        }
        else
        {
            var run = RegionProbe.Observe(b, false, 10);
            while (run.MoveNext()) yield return null;
            Compare(first, Frozen(a));
            var moved = Components.Pickupables.GetWorldItems(b.id);
            Require(moved.Count == 2 && moved.All(item => item.transform.position.y < 110) &&
                moved.Sum(item => item.GetComponent<PrimaryElement>().Mass) == 42f, "Second cargo failed to resume");
            thaw = Change(a, false, folder);
            while (thaw.MoveNext()) yield return null;
            Compare(first, Inspect(a));
            Log("Freight A paused while B resumed for 10 steps");
        }
        WriteProbe.CheckSaving(0);
        Log($"T07 {mode} verified");
    }
}
