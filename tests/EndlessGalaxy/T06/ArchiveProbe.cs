using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Ovoni.Mods.EndlessGalaxy;
using static GalaxyProbe;
using static LayoutProbe;

internal static class ArchiveProbe
{
    internal static bool Enabled;
    private static int checks;

    internal static int Pauses => Traverse.Create(SpeedControlScreen.Instance).Field<int>("pauseCount").Value;

    internal static IReadOnlyList<(ArchiveBlock reason, string source)> Reject(WorldContainer world, bool archive = true)
    {
        var catalog = PlanetCatalog.Current;
        var pending = catalog.Pending;
        int pauses = Pauses;
        var manager = Traverse.Create(ClusterManager.Instance);
        int blocker = manager.Field<int>("lastSaveBlockerID").Value;
        var request = new ArchiveRequest(world, archive);
        request.Start();
        Require(!request.Succeeded && !request.IsPending && request.Blockers.Count != 0 && pending == catalog.Pending &&
            Pauses == pauses && blocker == manager.Field<int>("lastSaveBlockerID").Value, "Rejected request changed locks");
        var expected = ArchiveEligibility.Check(world);
        if (expected.Count == 0)
            Require(request.Blockers.Count == 1 && (request.Blockers[0].reason == ArchiveBlock.Busy ||
                request.Blockers[0].reason == ArchiveBlock.WrongState), "Unexpected rejection on clear target");
        else Require(expected.SequenceEqual(request.Blockers), "Request changed rejection details");
        return request.Blockers;
    }

    internal static void Check(WorldContainer world, string point, params ArchiveBlock[] expected)
    {
        if (!Enabled) return;
        var before = new ColonySnapshot();
        var blockers = Reject(world);
        Log($"T06 {point} world={world.id} blockers=" + string.Join(", ", blockers.Select(b => $"{b.reason} {b.source}")));
        foreach (var reason in expected)
            Require(blockers.Any(b => b.reason == reason && !string.IsNullOrEmpty(b.source)), $"Missing {reason} at {point}");
        if (expected.Length == 0) Require(blockers.Single().reason == ArchiveBlock.Busy, $"Expected write at {point}");
        if (point == "view") Require(blockers.Count == 1, "Camera or selection nodes counted as simulation objects");
        if (point == "docked" || point == "occupied")
            Require(blockers.Count(b => b.reason == ArchiveBlock.TeleportLink) == 2, "Missing rocket door links");
        if (point == "returned")
        {
            LockerProbe.CheckMine(world);
            var objects = blockers.Where(b => b.reason == ArchiveBlock.UnsupportedObject).ToArray();
            Require(!objects.Any(b => b.source.Contains("Missing object")), "Destroyed dig still prevents archiving");
            Require(objects.Any(b => b.source.Contains("LaunchPad#")) && objects.Any(b => b.source.Contains("StorageLocker#")),
                "Missing surface buildings");
        }
        before.Verify();
        WriteProbe.CheckSaving(1);
        checks++;
    }

    internal static void CheckWithStacks(WorldContainer world, string point, ArchiveBlock[] expected)
    {
        var before = new ColonySnapshot();
        var blockers = expected.Length > 0 ? Reject(world) : ArchiveEligibility.Check(world);
        Log($"T06 {point}: " + string.Join(", ", blockers.Select(b => $"{b.reason} {b.source}")));
        Require(blockers.Select(b => b.reason).SequenceEqual(expected), $"Unexpected references at {point}");
        var items = Components.Pickupables.GetWorldItems(world.id);
        Require(items.Count == 2 && items.Any(p => p.PrefabID() == SimHashes.Granite.CreateTag()) &&
            items.Any(p => p.PrefabID() == SimHashes.Copper.CreateTag()), $"Expected both stacks at {point}");
        before.Verify();
        WriteProbe.CheckSaving(0);
    }

    internal static void Finish()
    {
        Require(checks == 11, $"Missing T06 reference checks, ran {checks}");
        Log("T06 Eligibility verified");
    }
}
