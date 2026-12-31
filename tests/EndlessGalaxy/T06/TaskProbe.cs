using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ovoni.Mods.EndlessGalaxy;
using static GalaxyProbe;
using static LayoutProbe;

internal static class TaskProbe
{
    internal static void Run(string folder)
    {
        var world = ClusterManager.Instance.GetWorld(9);
        var expected = File.ReadAllText(Path.Combine(folder, "expected.json"));
        Require(RecoveryProbe.CheckRecoveredWorld() == expected, "Invalid task baseline");
        var original = new ColonySnapshot();
        var worker = Components.LiveMinionIdentities.GetWorldItems(0).First();
        var move = worker.GetSMI<MoveToLocationMonitor.Instance>();
        Require(move.IsInsideState(move.sm.satisfied), "Existing move order");
        Check(world, "initial");
        var cell = Grid.XYToCell(633, 110);
        try
        {
            move.MoveToLocation(cell);
            Check(world, "move", ArchiveBlock.MoveOrder);
            Require(move.targetCell == cell && move.IsInsideState(move.sm.moving), "Lost move order");
        }
        finally
        {
            move.GoTo(move.sm.satisfied);
        }
        Require(move.targetCell == cell, "Expected stale move cell");
        Check(world, "move cancelled");
        var tag = SimHashes.Granite.CreateTag();
        var stack = Components.Pickupables.GetWorldItems(world.id).Single(p => p.PrefabID() == tag);
        var order = new FetchChore(Db.Get().ChoreTypes.StorageFetch, worker.GetComponent<Storage>(), 1f,
            new HashSet<Tag> { tag }, FetchChore.MatchCriteria.MatchID, Tag.Invalid);
        try
        {
            Require(GlobalChoreProvider.Instance.fetchMap[0].Contains(order), "Missing home fetch");
            Check(world, "home fetch");
            order.fetchTarget = stack;
            Check(world, "remote stack", ArchiveBlock.FetchOrder);
            Require(order.fetchTarget == stack && !order.isComplete, "Lost pickup reservation");
        }
        finally
        {
            order.Cancel("T06 cancel test fetch");
        }
        Check(world, "fetch cancelled");
        original.Verify();
        Require(RecoveryProbe.CheckRecoveredWorld() == expected, "Task trial changed recovered world");
        Log("T06 Tasks verified");
    }

    private static void Check(WorldContainer world, string point, params ArchiveBlock[] expected)
    {
        var before = new ColonySnapshot();
        var blockers = ArchiveEligibility.TaskReferences(world).ToArray();
        Log($"T06 tasks {point}: " + string.Join(", ", blockers.Select(b => $"{b.reason} {b.source}")));
        Require(blockers.Select(b => b.reason).SequenceEqual(expected), $"Unexpected tasks at {point}");
        before.Verify();
        WriteProbe.CheckSaving(0);
    }
}
