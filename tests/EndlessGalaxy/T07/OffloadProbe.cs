using System;
using System.Collections;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Ovoni.Mods.EndlessGalaxy;
using static GalaxyProbe;
using static LayoutProbe;
using static SaveSnapshot;

internal static class OffloadProbe
{
    internal static void RejectDamage(WorldContainer world, string folder)
    {
        var catalog = PlanetCatalog.Current;
        var record = catalog.Find(world);
        var bytes = record.releasedSurface;
        Require(bytes != null && bytes.Length > 8192, "Missing surface settings");
        try
        {
            record.releasedSurface = null;
            FaultProbe.CheckSaveGuard(folder, "Mismatched released planet");
            record.releasedSurface = (byte[])bytes.Clone();
            record.releasedSurface[bytes.Length / 2] ^= 1;
            FaultProbe.CheckSaveGuard(folder, "Released surface changed");
            WriteProbe.Reject<InvalidDataException>(() => catalog.StartRestore(world), "Released surface changed");
        }
        finally
        {
            record.releasedSurface = bytes;
        }
        Require(catalog.SaveError() == null && catalog.IsReleased(world), "Corruption check changed planet");
        Log($"Offload missing and modified data rejected, bytes={bytes.Length}");
    }

    private static string DescribeReleased(WorldContainer a, WorldContainer b)
    {
        var catalog = PlanetCatalog.Current;
        var manager = ClusterManager.Instance;
        var worlds = manager.WorldContainers.ToArray();
        var first = catalog.Find(a);
        var second = catalog.Find(b);
        bool empty = catalog.IsReleased(b);
        int expected = empty ? 9 : 10;
        Require(catalog.Count == 2 && manager.activeWorldId == 0 && worlds.Length == expected && ValidateOwnership(worlds) == 255 - expected &&
            manager.PendingRocketInteriorDestructionCount == 0 && catalog.SaveError() == null && manager.CanSave &&
            catalog.IsFrozen(a) && catalog.IsReleased(a) && catalog.IsFrozen(b) &&
            catalog.Find(WriteProbe.Target) == a && catalog.Find(DualProbe.Second) == b &&
            first.seed == 703825761 && second.seed == DualProbe.SecondSeed && first.releasedSurface != null &&
            (second.releasedSurface != null) == empty && a.id == -1 && a.ParentWorldId == -1 &&
            !worlds.Contains(a) && manager.GetWorld(-1) == null && a.WorldSize == Vector2I.zero &&
            a.WorldOffset == Vector2I.zero && !a.worldInventory.enabled,
            "Wrong offloaded binding");
        ExchangeProbe.CheckSubscriptions(a, false);
        ExchangeProbe.CheckSubscriptions(b, !empty);
        if (empty)
        {
            Require(!worlds.Contains(b) && b.id == -1 && b.ParentWorldId == -1 && b.WorldSize == Vector2I.zero &&
                b.WorldOffset == Vector2I.zero && !b.worldInventory.enabled, "Unbound world still owns a slot");
            PlanetSnapshot.Read(second.snapshot, catalog.Colony, second).VerifySettings(b);
            Require(AsteroidPlacement.Find(manager.WorldContainers, manager.PendingRocketInteriorDestructions) == new Vector2I(602, 0),
                "Reclaimed grid unavailable");
        }
        else
        {
            Require(b.id == 9 && b.WorldOffset == new Vector2I(602, 0), "Slot 9 was not reused");
            ExchangeProbe.CheckPlanet(b, false);
            DualProbe.Read(b);
        }
        var people = PersonIdentities();
        var buildings = BuildingIdentities();
        Require(people.Length == 2 && buildings.Length == 4046, "Original colony changed");
        PlanetSnapshot.Read(first.snapshot, catalog.Colony, first).VerifySettings(a);
        var planets = new[] { a, b }.Select(world => new
        {
            Star = Identity(world.GetComponent<KPrefabID>()), Snapshot = catalog.Find(world).snapshot,
            Settings = catalog.Find(world).releasedSurface, Mute = ObjectProbe.MuteLabel(world)
        });
        Log($"Offload physical={worlds.Length} snapshots={first.snapshot.Length}/{second.snapshot.Length} " +
            $"settings={first.releasedSurface.Length} stars={catalog.Count}");
        return JsonConvert.SerializeObject(new { Time = GameClock.Instance.GetTimeAsDouble(), Worlds = worlds.Select(Describe),
            Buildings = buildings, People = people, Planets = planets });
    }

    internal static IEnumerator Save(WorldContainer a, WorldContainer b, string folder)
    {
        var wait = RegionProbe.Observe(b, true, 50);
        while (wait.MoveNext()) yield return null;
        var expected = DescribeReleased(a, b);
        File.WriteAllText(Path.Combine(folder, "expected.json"), expected);
        TestPaths.SaveManual();
        for (int i = 0; i < 15; i++) yield return null;
        string path = Path.Combine(folder, "manual.sav");
        Require(SaveLoader.GetActiveSaveFilePath() == path && DescribeReleased(a, b) == expected, "Offload save changed");
        SaveTrial.CheckHeader(path, false);
    }

    internal static void CheckInput(string folder, bool empty)
    {
        var catalog = PlanetCatalog.Current;
        Require(catalog.LoadError == null, catalog.LoadError);
        SaveTrial.CheckHeader(Path.Combine(folder, "input.sav"), false);
        WriteProbe.CheckMigration(folder);
        var a = catalog.Find(WriteProbe.Target);
        var b = catalog.Find(DualProbe.Second);
        if (empty) FreezeProbe.CheckRadiation();
        else FreezeProbe.CheckRadiation(b);
        string actual = DescribeReleased(a, b);
        File.WriteAllText(Path.Combine(folder, "actual.json"), actual);
        string file = empty ? "expected.json" : "source-expected.json";
        Require(actual == SaveTrial.ReadCheckpoint(Path.Combine(folder, file)), "Offloaded archive changed");
        RejectDamage(a, folder);
    }

    internal static IEnumerator VacateOrRefill(string folder, string mode)
    {
        bool refill = mode == "Refill";
        ExchangeProbe.CheckOffsets();
        CheckInput(folder, refill);
        var catalog = PlanetCatalog.Current;
        var a = catalog.Find(WriteProbe.Target);
        var b = catalog.Find(DualProbe.Second);
        var first = catalog.Find(a);
        var second = catalog.Find(b);
        if (!refill)
        {
            var release = ExchangeProbe.Release(b, folder);
            while (release.MoveNext()) yield return null;
        }
        var data = first.releasedSurface;
        try
        {
            first.releasedSurface = second.releasedSurface;
            FaultProbe.CheckSaveGuard(folder, "Released surface changed");
            WriteProbe.Reject<InvalidDataException>(() => catalog.StartRestore(a), "Released surface changed");
        }
        finally
        {
            first.releasedSurface = data;
        }
        if (refill)
        {
            var advance = RegionProbe.Observe(a, true, 50);
            while (advance.MoveNext()) yield return null;
            DescribeReleased(a, b);
            var restore = ExchangeProbe.Restore(a, 9);
            while (restore.MoveNext()) yield return null;
            restore = ExchangeProbe.Restore(b, 10);
            while (restore.MoveNext()) yield return null;
            DualProbe.DescribePair();
            ExchangeProbe.CheckPlanet(a, true);
            ExchangeProbe.CheckPlanet(b, false);
            var original = DualProbe.Read(a);
            var thaw = FreezeProbe.Change(b, false);
            while (thaw.MoveNext()) yield return null;
            advance = RegionProbe.Observe(b, false, 50);
            while (advance.MoveNext()) yield return null;
            PhysicsProbe.Check(LocalTerrain.Generate(DualProbe.SecondSeed), 100, b, 225);
            original.Verify(a);
        }
        else
        {
            var save = Save(a, b, folder);
            while (save.MoveNext()) yield return null;
        }
        Require(catalog.SaveError() == null, "Cannot save offloaded worlds");
        WriteProbe.CheckSaving(0);
        Log($"T07 {mode} verified");
    }

    internal static IEnumerator Reattach(string folder)
    {
        CheckInput(folder, false);
        var catalog = PlanetCatalog.Current;
        var a = catalog.Find(WriteProbe.Target);
        var b = catalog.Find(DualProbe.Second);
        var first = catalog.Find(a);
        var original = PlanetSnapshot.Read(first.snapshot, catalog.Colony, first);
        var second = DualProbe.Read(b);
        var restore = ExchangeProbe.Restore(a, 10);
        while (restore.MoveNext()) yield return null;
        original.Verify(a);
        second.Verify(b);
        Require(first.releasedSurface == null, "Retained settings after reattachment");
        ExchangeProbe.CheckPlanet(a, true);
        ExchangeProbe.CheckPlanet(b, false);
        var save = DualProbe.SavePair(folder, true);
        while (save.MoveNext()) yield return null;
    }
}
