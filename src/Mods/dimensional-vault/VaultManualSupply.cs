using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using FetchJob = FetchAreaChore.StatesInstance;
using Native = STRINGS.UI.UISIDESCREENS.AUTOMATABLE_SIDE_SCREEN;

namespace Ovoni.Mods.DimensionalVault
{
    [HarmonyPatch(typeof(AutomatableSideScreen), nameof(AutomatableSideScreen.SetTarget))]
    internal static class VaultSupplyLabel
    {
        private static void Postfix(AutomatableSideScreen __instance, GameObject target)
        {
            // The same side screen is reused by conveyor loaders and other mods.
            bool station = target != null && target.GetComponent<VaultSolidPort>() != null;
            string original = Native.ALLOWMANUALBUTTON;
            string supply = VaultStrings.BUILDINGS.MANUAL_SUPPLY;
            foreach (var label in __instance.GetComponentsInChildren<LocText>(true))
                if (label.text == (station ? original : supply))
                    label.SetText(station ? supply : original);
        }
    }

    // The native pickup check only covers the first stack. A fetch can reserve
    // additional matching stacks from nearby storage in the same trip.
    [HarmonyPatch(typeof(FetchJob), nameof(FetchJob.ReservePickupables))]
    internal static class VaultGroupedPickup
    {
        private static void Prefix(ref Chore.Precondition.Context ___rootContext, List<Pickupable> ___fetchables)
        {
            // Use the same flag as SetupFetch. TargetParameter.Get<T> logs an error
            // when the component is absent, which is normal for duplicants.
            if (!___rootContext.consumerState.hasSolidTransferArm)
                ___fetchables.RemoveAll(AutomationOnly);
        }

        // Also called by FetchManager's workers. Read only managed fields there.
        internal static bool AutomationOnly(Pickupable item) =>
            item is not null && item.storage is VaultStorage store &&
            store.automatable is not null && store.automatable.GetAutomationOnly();
    }

    [HarmonyPatch]
    internal static class VaultManualSupply
    {
        private static readonly AccessTools.FieldRef<FetchJob, List<FetchJob.Reservation>> Reservations =
            AccessTools.FieldRefAccess<FetchJob, List<FetchJob.Reservation>>("reservations");

        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(Automatable), nameof(Automatable.SetAutomationOnly));
            yield return AccessTools.Method(typeof(Automatable), "OnCopySettings");
        }

        private static void Prefix(Automatable __instance, out bool __state) =>
            __state = __instance.GetAutomationOnly();

        private static void Postfix(Automatable __instance, bool __state)
        {
            if (__state == __instance.GetAutomationOnly() ||
                !__instance.TryGetComponent<VaultSolidPort>(out var port) || port.Store == null)
                return;
            if (port.Output && port.Kind == VaultKind.Solid) VaultInventory.Live?.InvalidateAmounts();
            if (__state) return;

            // Let the game release reservations and reissue unfinished orders.
            // Never reclaim staged stock or stop a sweeper when changing permissions.
            foreach (var dupe in Components.LiveMinionIdentities.Items)
                StopFetch(dupe.GetComponent<ChoreDriver>(), port.Store);
            foreach (var robot in Components.LiveRobotsIdentities.Items)
                StopFetch(robot.GetComponent<ChoreDriver>(), port.Store);
        }

        private static void StopFetch(ChoreDriver driver, VaultStorage store)
        {
            if (driver != null && driver.GetCurrentChore() is FetchAreaChore job && Uses(job.smi, store))
                driver.StopChore();
        }

        private static bool Uses(FetchJob job, VaultStorage store)
        {
            if (store.allowItemRemoval)
            {
                foreach (var reservation in Reservations(job))
                    if (reservation.pickupable != null && reservation.pickupable.storage == store)
                        return true;
            }
            else
                foreach (var delivery in job.deliveries)
                    if (delivery.destination == store)
                        return true;
            return false;
        }
    }
}
