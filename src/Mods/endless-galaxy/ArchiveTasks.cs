using System.Collections.Generic;
using System.Linq;

namespace Ovoni.Mods.EndlessGalaxy
{
    internal static partial class ArchiveEligibility
    {
        internal static IEnumerable<(ArchiveBlock reason, string source)> TaskReferences(WorldContainer world)
        {
            var seen = new HashSet<Chore>();
            var provider = GlobalChoreProvider.Instance;
            foreach (var entry in provider.choreWorldMap)
            foreach (var chore in entry.Value)
                if (References(chore, entry.Key, world) && seen.Add(chore)) yield return DescribeChore(chore);
            foreach (var entry in provider.fetchMap)
            foreach (var chore in entry.Value)
                if (References(chore, entry.Key, world) && seen.Add(chore)) yield return DescribeChore(chore);

            foreach (var person in Components.LiveMinionIdentities.Items)
            {
                var move = person.GetSMI<MoveToLocationMonitor.Instance>();
                if (move != null && move.IsInsideState(move.sm.moving) && InWorld(move.targetCell, world))
                    yield return (ArchiveBlock.MoveOrder, $"{Describe(person)} -> cell={move.targetCell}");
                var driver = person.GetComponent<ChoreDriver>();
                if (driver == null || driver.smi == null) continue;
                var current = driver.GetCurrentChore();
                var next = driver.smi.GetNextChore();
                if (References(current, person.GetMyWorldId(), world) && seen.Add(current)) yield return DescribeChore(current);
                if (References(next, person.GetMyWorldId(), world) && seen.Add(next)) yield return DescribeChore(next);
            }
        }

        private static (ArchiveBlock, string) DescribeChore(Chore chore) =>
            (chore is FetchChore || chore is FetchAreaChore ? ArchiveBlock.FetchOrder : ArchiveBlock.PendingChore,
                $"{chore.choreType.Id}#{chore.id}");

        private static bool References(Chore chore, int owner, WorldContainer world)
        {
            if (chore == null || chore.isNull || chore.isComplete) return false;
            int id = world.id;
            if (owner == id || (chore.gameObject != null && chore.gameObject.GetMyWorldId() == id) ||
                (chore.driver != null && chore.driver.GetMyWorldId() == id)) return true;
            if (chore is FetchChore fetch)
                return (fetch.destination != null && fetch.destination.GetMyWorldId() == id) ||
                    (fetch.fetchTarget != null && fetch.fetchTarget.GetMyWorldId() == id) ||
                    (fetch.fetcher != null && fetch.fetcher.GetMyWorldId() == id);
            if (chore is FetchAreaChore area)
                return (area.GetFetchTarget != null && area.GetFetchTarget.GetMyWorldId() == id) ||
                    area.smi.deliveries.Any(d => d.destination != null && d.destination.GetMyWorldId() == id);
            return false;
        }
    }
}
