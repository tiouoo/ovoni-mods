using System.Collections.Generic;
using HarmonyLib;

namespace Ovoni.Mods.DimensionalVault
{
    // AsyncUpdate has finished gathering reachable items when Sim starts choosing a job.
    // Hundreds of orders can search the same withdrawal stacks in this one call.
    [HarmonyPatch(typeof(SolidTransferArm), "Sim")]
    internal static class VaultSweeper
    {
        private static readonly Dictionary<Tag, List<Pickupable>> byPrefab = new();
        private static readonly Dictionary<Tag, List<Pickupable>> byCategory = new();
        private static readonly List<Pickupable> deposits = new();
        private static bool collectedDeposits;
        private static readonly Stack<List<Pickupable>> pool = new();
        private static List<Pickupable> indexed;
        private static int count;

        private static void Prefix(List<Pickupable> ___pickupables, out bool __state)
        {
            // Finish runs arms serially on the simulation thread. Leave small searches
            // and arms without vault stock on the game's ordinary linear path.
            __state = indexed == null && ___pickupables.Count >= 32 &&
                ___pickupables.Exists(p => p.storage is VaultStorage);
            if (!__state)
                return;

            indexed = ___pickupables;
            count = indexed.Count;
            foreach (var item in ___pickupables)
            {
                Tag tag = item.KPrefabID.PrefabTag;
                if (!byPrefab.TryGetValue(tag, out var group))
                {
                    group = pool.Count > 0 ? pool.Pop() : new List<Pickupable>();
                    byPrefab.Add(tag, group);
                }
                group.Add(item);
            }
        }

        private static void Finalizer(bool __state)
        {
            if (!__state)
                return;
            indexed = null;
            ClearGroups(byPrefab);
            ClearGroups(byCategory);
            deposits.Clear();
            collectedDeposits = false;
        }

        private static void ClearGroups(Dictionary<Tag, List<Pickupable>> groups)
        {
            foreach (var group in groups.Values)
            {
                group.Clear();
                pool.Push(group);
            }
            groups.Clear();
        }

        // Only build lists that this arm's orders actually use. They live for one
        // synchronous job selection, never across arms or simulation steps.
        private static List<Pickupable> Category(Tag tag)
        {
            if (!byCategory.TryGetValue(tag, out var group))
            {
                group = pool.Count > 0 ? pool.Pop() : new List<Pickupable>();
                byCategory.Add(tag, group);
                foreach (var item in indexed)
                    if (item.KPrefabID.HasTag(tag))
                        group.Add(item);
            }
            return group;
        }

        private static List<Pickupable> Deposits()
        {
            if (!collectedDeposits)
            {
                foreach (var item in indexed)
                    if (!item.KPrefabID.HasTag(VaultStorage.Offered))
                        deposits.Add(item);
                collectedDeposits = true;
            }
            return deposits;
        }

        [HarmonyPatch(typeof(SolidTransferArm), nameof(SolidTransferArm.FindFetchTarget))]
        internal static class FindTarget
        {
            private static bool Prefix(List<Pickupable> ___pickupables, Storage destination, FetchChore chore,
                ref Pickupable __result)
            {
                if (!ReferenceEquals(indexed, ___pickupables) || indexed.Count != count)
                    return true;

                // Keep the original order and recheck reservations, priority, germs and
                // forbidden tags on every lookup. Never cache the result of a fetch.
                if (chore.criteria == FetchChore.MatchCriteria.MatchID && chore.tags.Count == 1)
                {
                    foreach (Tag tag in chore.tags)
                        __result = byPrefab.TryGetValue(tag, out var group)
                            ? FetchManager.FindFetchTarget(group, destination, chore)
                            : null;
                    return false;
                }

                if (chore.criteria == FetchChore.MatchCriteria.MatchTags)
                    __result = FetchManager.FindFetchTarget(Category(chore.tagsFirst), destination, chore);
                else if (ReferenceEquals(chore.forbiddenTags, VaultStorage.Excluded))
                    __result = FetchManager.FindFetchTarget(Deposits(), destination, chore);
                else
                    return true;
                return false;
            }
        }
    }
}
