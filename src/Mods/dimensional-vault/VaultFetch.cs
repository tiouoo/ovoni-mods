using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Context = Chore.Precondition.Context;

namespace Ovoni.Mods.DimensionalVault
{
    // FetchChore's native search only sees public, local objects. Extend its main-thread
    // availability test, leaving vanilla priority comparison, reservation and hauling intact.
    [HarmonyPatch]
    internal static class VaultFetchCondition
    {
        private static MethodBase TargetMethod() => AccessTools.GetDeclaredConstructors(typeof(FetchChore))
            .Find(c => !c.IsStatic && c.GetParameters().Length > 0);

        private static void Postfix(FetchChore __instance)
        {
            // Vault deposit orders must never refill themselves from a withdrawal station.
            if (ReferenceEquals(__instance.forbiddenTags, VaultStorage.Excluded)) return;
            var conditions = __instance.GetPreconditions();
            for (int i = 0; i < conditions.Count; i++)
            {
                var entry = conditions[i];
                if (entry.condition.fn != FetchChore.IsFetchTargetAvailable.fn) continue;
                entry.condition.fn = Available;
                conditions[i] = entry;
                break;
            }
        }

        private static bool Available(ref Context context, object data)
        {
            bool supplied = context.data != null;
            if (FetchChore.IsFetchTargetAvailable.fn(ref context, data)) return true;
            if (supplied || VaultFetch.Active != context.consumerState.consumer) return false;
            var inventory = VaultInventory.Live;
            return inventory != null && inventory.FindStock(ref context);
        }
    }

    [HarmonyPatch(typeof(ChoreConsumer), nameof(ChoreConsumer.FindNextChore))]
    internal static class VaultFetch
    {
        internal static ChoreConsumer Active;

        private static void Prefix(ChoreConsumer __instance, out ChoreConsumer __state)
        {
            __state = Active;
            Active = __instance;
            VaultInventory.Live?.BeginSearch();
        }

        private static void Postfix(ref Context out_context, ref bool __result)
        {
            if (__result && out_context.chore is EatChore && VaultInventory.Live != null)
            {
                __result = VaultInventory.Live.ServeMeal(out_context.consumerState);
                if (!__result) out_context = default;
                return;
            }
            if (!__result || out_context.chore is not FetchChore chore ||
                out_context.data is not Pickupable item || item.storage is not VaultStorage source) return;
            var inventory = VaultInventory.Live;
            if (inventory == null || source != inventory.Stock) return;

            // Only the winning job may split/move an item. Replace the context before
            // FetchAreaChore builds its pickup list and reserves this exact object.
            var pickup = inventory.Dispatch(chore, item, out_context.consumerState);
            if (pickup == null)
            {
                __result = false;
                out_context = default;
            }
            else out_context.data = pickup;
        }

        private static void Finalizer(ChoreConsumer __state) => Active = __state;
    }

    public sealed partial class VaultInventory
    {
        private readonly List<(VaultSolidPort Port, int Cost)> reachable = new();
        private ChoreConsumer searched;

        internal void BeginSearch() => searched = null;

        // Compute paths only on the first potentially satisfiable miss in a job search.
        private void FindPorts(ChoreConsumerState state)
        {
            if (searched == state.consumer) return;
            searched = state.consumer;
            reachable.Clear();
            if (!state.hasSolidTransferArm && (state.navigator == null || state.worker == null || state.worker.IsFetchDrone())) return;
            foreach (var port in AllStations)
            {
                if (!port.Output || port.Kind != VaultKind.Solid || !port.Ready ||
                    (!state.hasSolidTransferArm && port.Store.automatable != null && port.Store.automatable.GetAutomationOnly()))
                    continue;
                if (state.consumer.GetNavigationCost(port.Store, out int cost))
                    reachable.Add((port, cost));
            }
            if (reachable.Count > 1) reachable.Sort((a, b) => a.Cost.CompareTo(b.Cost));
        }

        internal bool FindStock(ref Context context)
        {
            var chore = (FetchChore)context.chore;
            if (chore.destination == null || chore.requiredTag == GameTags.Garbage) return false;
            if (chore.criteria == FetchChore.MatchCriteria.MatchID)
            {
                foreach (var id in chore.tags)
                    if (FindStack(id, chore, ref context)) return true;
            }
            else
            {
                if (FindStack(chore.tagsFirst, chore, ref context)) return true;
                foreach (var id in Category(chore.tagsFirst))
                    if (id != chore.tagsFirst && FindStack(id, chore, ref context)) return true;
            }
            return false;
        }

        private bool FindStack(Tag id, FetchChore chore, ref Context context)
        {
            var group = Stacks(id);
            if (group.Count == 0 || (context.consumerState.hasSolidTransferArm &&
                !Assets.IsTagSolidTransferArmConveyable(id))) return false;
            FindPorts(context.consumerState);
            if (reachable.Count == 0) return false;
            foreach (var go in group)
            {
                if (go == null) continue;
                var item = go.GetComponent<Pickupable>();
                if (!Eligible(item, chore) || !Locate(item, chore, out _, out _, out int cost)) continue;
                context.data = item;
                context.cost += cost;
                return true;
            }
            return false;
        }

        private bool Eligible(Pickupable item, FetchChore chore) =>
            item != null && item.storage == Stock && item.ReservedAmount <= 0 &&
            !item.HasTag(GameTags.Creatures.ReservedByCreature) &&
            FetchManager.IsFetchablePickup(item, chore, chore.destination);

        private bool Locate(Pickupable item, FetchChore chore, out VaultSolidPort station, out float units, out int cost)
        {
            var key = VaultGerms.Key(item);
            float perUnit = item.PrimaryElement.MassPerUnit;
            float requested = chore.originalAmount / perUnit;
            foreach (var (port, distance) in reachable)
            {
                if (port.Store == chore.destination || !port.Network.Owns(item.gameObject)) continue;
                float count = Mathf.Min(port.Room(key), Mathf.Min(requested, item.TotalAmount));
                if (perUnit != 1f || Assets.IsTagCountable(item.PrefabID()))
                    count = PrimaryElement.IsWholeUnits(count) ? Mathf.Round(count) : Mathf.Floor(count);
                if (count <= 0 || (count < item.TotalAmount && item.OnTake == null)) continue;
                station = port;
                units = count;
                cost = distance;
                return true;
            }
            station = null;
            units = 0;
            cost = 0;
            return false;
        }

        internal Pickupable Dispatch(FetchChore chore, Pickupable item, ChoreConsumerState state)
        {
            FindPorts(state);
            if (!Eligible(item, chore) || !Locate(item, chore, out var port, out float units, out _)) return null;
            float carry = Db.Get().Attributes.CarryAmount.Lookup(state.consumer).GetTotalValue();
            float perUnit = item.PrimaryElement.MassPerUnit;
            if (item.OnTake != null)
            {
                float limit = Mathf.Max(1f, carry / perUnit);
                if (perUnit != 1f || Assets.IsTagCountable(item.PrefabID())) limit = Mathf.Floor(limit);
                units = Mathf.Min(units, limit);
            }
            return port.Stage(item, units);
        }
    }
}
