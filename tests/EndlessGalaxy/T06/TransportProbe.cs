using System.Collections;
using System.IO;
using System.Linq;
using Ovoni.Mods.EndlessGalaxy;
using TUNING;
using static GalaxyProbe;
using static LayoutProbe;

internal static class TransportProbe
{
    internal static IEnumerator Run(string folder)
    {
        var manager = ClusterManager.Instance;
        var planet = manager.GetWorld(9);
        var origin = manager.GetStartWorld().GetComponent<AsteroidGridEntity>().Location;
        var target = planet.GetComponent<AsteroidGridEntity>().Location;
        var expected = File.ReadAllText(Path.Combine(folder, "expected.json"));
        Require(RecoveryProbe.CheckRecoveredWorld() == expected, "Invalid transport baseline");
        Check(planet, "initial");
        int home = Grid.XYToCell(12, 240);
        int remote = Grid.XYToCell(633, 110);
        Require(Grid.WorldIdx[home] == 0 && Grid.WorldIdx[remote] == planet.id, "Transport fixture cells");
        var links = Pathfinding.Instance.GetNavGrid(DUPLICANTSTATS.STANDARD.BaseStats.NAV_GRID_NAME).teleportTransitions;
        Require(!links.ContainsKey(home) && !links.ContainsKey(remote), "Existing navigation link");
        try
        {
            links.Add(home, remote);
            Check(planet, "incoming", ArchiveBlock.TeleportLink);
            Require(links[home] == remote, "Incoming link changed");
            links.Remove(home);
            links.Add(remote, home);
            Check(planet, "outgoing", ArchiveBlock.TeleportLink);
            Require(links[remote] == home, "Outgoing link changed");
        }
        finally
        {
            links.Remove(home);
            links.Remove(remote);
        }
        Check(planet, "unlinked");

        var package = Util.KInstantiate(Assets.GetPrefab(RailGunPayloadConfig.ID), Grid.CellToPosCBC(home, Grid.SceneLayer.Front));
        try
        {
            package.GetComponent<Storage>().SetContentsDeleteOffGrid(false);
            package.SetActive(true);
            var payload = package.GetSMI<RailGunPayload.StatesInstance>();
            payload.takeoffVelocity = 35f;
            payload.StartSM();
            payload.Launch(origin, target);
            var selector = package.GetComponent<ClusterDestinationSelector>();
            Require(payload.sm.destinationWorld.Get(payload) == planet.id && selector.GetDestination() == target,
                "Payload destination not set");
            Check(planet, "takeoff", ArchiveBlock.Payload);
            selector.SetDestination(origin);
            Require(payload.sm.destinationWorld.Get(payload) == planet.id && selector.GetDestination() == origin,
                "Payload no longer retains the world ID");
            Check(planet, "ID only", ArchiveBlock.Payload);
        }
        finally
        {
            Util.KDestroyGameObject(package);
        }
        for (int i = 0; i < 5; i++) yield return null;
        Check(planet, "removed");
        Require(RecoveryProbe.CheckRecoveredWorld() == expected, "Original state changed after transport trial");
        Log("T06 Transport verified");
    }

    private static void Check(WorldContainer world, string step, params ArchiveBlock[] expected)
    {
        var original = new ColonySnapshot();
        var blockers = ArchiveEligibility.TransportReferences(world).ToArray();
        Log($"T06 transport {step}: " + string.Join(", ", blockers.Select(b => $"{b.reason} {b.source}")));
        Require(blockers.Select(b => b.reason).SequenceEqual(expected), $"Unexpected transport references at {step}");
        original.Verify();
        WriteProbe.CheckSaving(0);
    }
}
