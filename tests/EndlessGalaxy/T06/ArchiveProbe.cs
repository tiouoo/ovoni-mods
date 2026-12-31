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
        var blockers = ArchiveEligibility.WorldReferences(world).ToArray();
        Log($"T06 {point} world={world.id} blockers=" + string.Join(", ", blockers.Select(b => $"{b.reason} {b.source}")));
        foreach (var reason in expected)
            Require(blockers.Any(b => b.reason == reason && !string.IsNullOrEmpty(b.source)), $"Missing {reason} at {point}");
        if (expected.Length == 0) Require(blockers.Length == 0, $"Unexpected references at {point}");
        before.Verify();
        WriteProbe.CheckSaving(1);
        checks++;
    }

    internal static void Finish()
    {
        Require(checks == 10, $"Missing T06 reference checks, ran {checks}");
        Log("T06 Eligibility verified");
    }
}
