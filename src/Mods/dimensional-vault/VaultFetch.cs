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
                if (entry.condition.fn == FetchChore.IsFetchTargetAvailable.fn)
                    entry.condition.fn = Available;
                else if (entry.condition.fn == FetchChore.CanFetchDroneComplete.fn)
                    entry.condition.fn = DroneCanComplete;
                else continue;
                conditions[i] = entry;
            }
        }

        private static bool DroneCanComplete(ref Context context, object data)
        {
            var state = context.consumerState;
            if (context.data is FluidRequest)
                return !state.worker.IsFetchDrone() || (VaultFetch.Active == state.consumer && (GameObject)data != state.gameObject);
            if (context.data is not Pickupable item || item.storage is not VaultStorage ||
                VaultInventory.Live == null || item.storage != VaultInventory.Live.Stock || !state.worker.IsFetchDrone())
                return FetchChore.CanFetchDroneComplete.fn(ref context, data);

            // FindStock checked the actual outlet. The reserve's cached cell belongs to SaveGame.
            return VaultFetch.Active == state.consumer && (GameObject)data != state.gameObject &&
                (item.targetWorkable == null || item.targetWorkable is Pickupable) &&
                FetchManager.IsFetchablePickup(item, (FetchChore)context.chore, state.storage);
        }

        private static bool Available(ref Context context, object data)
        {
            bool supplied = context.data != null;
            int initialCost = context.cost;
            bool found = FetchChore.IsFetchTargetAvailable.fn(ref context, data);
            if (supplied || VaultFetch.Active != context.consumerState.consumer ||
                (found && context.data is not Pickupable { storage: VaultStorage })) return found;
            var inventory = VaultInventory.Live;
            return (inventory != null && inventory.FindStock(ref context, initialCost, found)) || found;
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
            if (!__result || VaultInventory.Live == null) return;
            var inventory = VaultInventory.Live;
            if (out_context.chore is EatChore or ReloadElectrobankChore or UseSolidLubricantChore)
            {
                __result = out_context.chore is EatChore
                    ? inventory.ServeMeal(out_context.consumerState)
                    : inventory.SupplyBionic(out_context.consumerState, out_context.chore is UseSolidLubricantChore);
                if (!__result) out_context = default;
                return;
            }
            if (out_context.chore is not FetchChore chore) return;

            // Only the winning job may split/move an item. Replace the context before
            // FetchAreaChore builds its pickup list and reserves this exact object.
            Pickupable pickup;
            if (out_context.data is FluidRequest fluid)
                pickup = fluid.Dispatch(chore, out_context.consumerState);
            else if (out_context.data is Pickupable item && item.storage == inventory.Stock)
                pickup = inventory.Dispatch(chore, item, out_context.consumerState);
            else return;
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
            if (!state.hasSolidTransferArm && (state.navigator == null || state.worker == null)) return;
            foreach (var port in AllStations)
            {
                if (!port.Output || !port.Ready ||
                    (!state.hasSolidTransferArm && port.Store.automatable != null && port.Store.automatable.GetAutomationOnly()))
                    continue;
                if (state.consumer.GetNavigationCost(port.Store, out int cost))
                    reachable.Add((port, cost));
            }
            if (reachable.Count > 1) reachable.Sort((a, b) => a.Cost != b.Cost ? a.Cost.CompareTo(b.Cost) :
                b.Port.Store.masterPriority.CompareTo(a.Port.Store.masterPriority));
        }

        private VaultSolidPort FindUnitPort(Pickupable item, out int cost)
        {
            var key = VaultGerms.Key(item);
            foreach (var entry in reachable)
                if (entry.Port.Network.Owns(item.gameObject) && entry.Port.Room(key) >= 1)
                {
                    cost = entry.Cost;
                    return entry.Port;
                }
            cost = int.MaxValue;
            return null;
        }

        internal bool FindStock(ref Context context, int initialCost, bool found)
        {
            var chore = (FetchChore)context.chore;
            if (chore.destination == null || chore.requiredTag == GameTags.Garbage) return false;
            int bestCost = found ? context.cost - initialCost : int.MaxValue;
            object best = null;
            if (chore.criteria == FetchChore.MatchCriteria.MatchID)
            {
                foreach (var id in chore.tags)
                    if (FindStack(id, chore, context.consumerState, ref best, ref bestCost)) break;
            }
            else if (!FindStack(chore.tagsFirst, chore, context.consumerState, ref best, ref bestCost))
            {
                foreach (var id in Category(chore.tagsFirst))
                    if (id != chore.tagsFirst && FindStack(id, chore, context.consumerState, ref best, ref bestCost)) break;
            }
            if (best == null) return false;
            context.data = best;
            context.cost = initialCost + bestCost;
            return true;
        }

        // Stop only when no other material or network can offer a shorter path.
        private bool FindStack(Tag id, FetchChore chore, ChoreConsumerState state, ref object best, ref int bestCost)
        {
            var group = Stacks(id);
            if (group.Count == 0)
            {
                var element = ElementLoader.GetElement(id);
                return element != null && !element.disabled && (element.IsLiquid || element.IsGas) &&
                    (!state.hasSolidTransferArm || Assets.IsTagSolidTransferArmConveyable(id)) &&
                    FindFluid(element, chore, state, ref best, ref bestCost);
            }
            if (state.hasSolidTransferArm && !Assets.IsTagSolidTransferArmConveyable(id)) return false;
            FindPorts(state);
            if (reachable.Count == 0 || reachable[0].Cost >= bestCost) return true;
            foreach (var go in group)
            {
                if (go == null) continue;
                var item = go.GetComponent<Pickupable>();
                if (!Eligible(item, chore) || !Locate(item, chore, out _, out _, out int cost) || cost >= bestCost) continue;
                best = item;
                bestCost = cost;
                if (cost == reachable[0].Cost) return true;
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
                if (count <= 0 || (count < item.TotalAmount && item.OnTake == null) ||
                    !port.CanSupply(chore.destination, key)) continue;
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
