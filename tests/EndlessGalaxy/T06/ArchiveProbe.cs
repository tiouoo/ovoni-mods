using System.Linq;
using Ovoni.Mods.EndlessGalaxy;
using static GalaxyProbe;
using static LayoutProbe;

internal static class ArchiveProbe
{
    internal static bool Enabled;
    private static int checks;

    internal static void Check(WorldContainer world, string point, params ArchiveBlock[] expected)
    {
        if (!Enabled) return;
        var before = new ColonySnapshot();
        var blockers = ArchiveEligibility.Check(world);
        Log($"T06 {point} world={world.id} blockers=" + string.Join(", ", blockers.Select(b => $"{b.reason} {b.source}")));
        foreach (var reason in expected)
            Require(blockers.Any(b => b.reason == reason && !string.IsNullOrEmpty(b.source)), $"Missing {reason} at {point}");
        if (expected.Length == 0) Require(blockers.Count == 0, $"Unexpected references at {point}");
        if (point == "view") Require(blockers.Count == 1, "Camera or selection nodes counted as simulation objects");
        if (point == "docked" || point == "occupied")
            Require(blockers.Count(b => b.reason == ArchiveBlock.TeleportLink) == 2, "Missing rocket door links");
        if (point == "returned")
        {
            var objects = blockers.Where(b => b.reason == ArchiveBlock.UnsupportedObject).ToArray();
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
        var blockers = ArchiveEligibility.Check(world);
        Log($"T06 {point}: " + string.Join(", ", blockers.Select(b => $"{b.reason} {b.source}")));
        var stacks = blockers.Where(b => b.reason == ArchiveBlock.UnsupportedObject).ToArray();
        Require(stacks.Length == 2 && stacks.Any(b => b.source.Contains("Granite#")) &&
            stacks.Any(b => b.source.Contains("Copper#")), $"Expected both stacks at {point}");
        Require(blockers.Where(b => b.reason != ArchiveBlock.UnsupportedObject).Select(b => b.reason).SequenceEqual(expected),
            $"Unexpected references at {point}");
        before.Verify();
        WriteProbe.CheckSaving(0);
    }

    internal static void Finish()
    {
        Require(checks == 10, $"Missing T06 reference checks, ran {checks}");
        Log("T06 Eligibility verified");
    }
}
