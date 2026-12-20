using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Ovoni.Mods.SuitRestock
{
    [HarmonyPatch]
    internal static class DockPrefabs
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (var type in new[] { typeof(SuitLockerConfig), typeof(JetSuitLockerConfig),
                typeof(LeadSuitLockerConfig), typeof(OxygenMaskLockerConfig) })
                yield return AccessTools.Method(type, nameof(SuitLockerConfig.DoPostConfigureComplete));
        }

        private static void Postfix(GameObject go)
        {
            // Automatable supplies the native checkbox, serialization, Copy Settings and fetch rules.
            if (go.GetComponent<Automatable>() == null)
            {
                go.AddComponent<Automatable>().SetAutomationOnly(false);
                // Unity doesn't clone the private KSerialization field. Initialize each copy
                // before save deserialization restores an existing player's choice.
                go.GetComponent<KPrefabID>().instantiateFn += dock =>
                    dock.GetComponent<Automatable>().SetAutomationOnly(false);
            }

            // FetchManager excludes transfers within one storage network, even across priorities.
            var storage = go.GetComponent<Storage>();
            if (storage.storageNetworkID == -1)
                storage.storageNetworkID = new HashedString("OvoniSuitRestock").GetHashCode();
        }
    }

    [HarmonyPatch(typeof(SuitLocker), nameof(SuitLocker.EquipTo))]
    internal static class RestockAfterEquip
    {
        private static void Prefix(SuitLocker __instance, out KPrefabID __state)
        {
            __state = __instance.GetStoredOutfit();
        }

        private static void Postfix(SuitLocker __instance, Equipment equipment, KPrefabID __state)
        {
            if (__state != null && equipment.GetAssignable(Db.Get().AssignableSlots.Suit) ==
                __state.GetComponent<Equippable>() && __instance.GetStoredOutfit() == null)
                __instance.ConfigRequestSuit();
        }
    }

    [HarmonyPatch(typeof(SuitLocker), nameof(SuitLocker.CanDropOffSuit))]
    internal static class AcceptReturns
    {
        private static void Postfix(SuitLocker __instance, ref bool __result)
        {
            var smi = __instance.smi;
            if (!__result && smi.sm.isWaitingForSuit.Get(smi) && smi.sm.isConfigured.Get(smi))
                __result = __instance.GetStoredOutfit() == null;
        }
    }

    [HarmonyPatch(typeof(SuitLocker.States), nameof(SuitLocker.States.InitializeStates))]
    internal static class ReturnWhileWaiting
    {
        private static void Postfix(SuitLocker.States __instance)
        {
            // Leaving empty normally cancels idle and urgent returns. Bind them to waiting too,
            // including when loading a save. Storage changes still end the native fetch chore.
            __instance.waitingforsuit
                .Enter("OvoniCreateReturns", smi => smi.master.returnSuitWorkable.CreateChore())
                .Exit("OvoniCancelReturns", smi => smi.master.returnSuitWorkable.CancelChore());
        }
    }

    [HarmonyPatch]
    internal static class StopManualDelivery
    {
        private static readonly AccessTools.FieldRef<SuitLocker, FetchChore> Fetch =
            AccessTools.FieldRefAccess<SuitLocker, FetchChore>("fetchChore");

        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(Automatable), nameof(Automatable.SetAutomationOnly));
            yield return AccessTools.Method(typeof(Automatable), "OnCopySettings");
        }

        private static void Postfix(Automatable __instance)
        {
            if (!__instance.GetAutomationOnly() || !__instance.TryGetComponent<SuitLocker>(out var dock))
                return;

            // Native automation checks only run when picking a job. Reissue an already claimed
            // manual delivery so a sweeper can take over without interrupting other deliveries.
            var fetcher = Fetch(dock)?.fetcher;
            if (fetcher != null && fetcher.GetComponent<MinionIdentity>() != null)
            {
                dock.ConfigNoSuit();
                dock.ConfigRequestSuit();
            }
        }
    }

    [HarmonyPatch(typeof(AutomatableSideScreen), nameof(AutomatableSideScreen.SetTarget))]
    internal static class DeliveryTooltip
    {
        private static void Postfix(AutomatableSideScreen __instance, GameObject target)
        {
            if (target == null) return;
            // This side screen is shared with conveyor loaders.
            __instance.allowManualToggle.transform.parent.GetComponent<ToolTip>().SetSimpleTooltip(
                target.GetComponent<SuitLocker>() != null
                    ? Ovoni.UI.ToggleText.Hint(SuitRestockStrings.UI.OVONI_SUIT_DELIVERY, SuitRestockStrings.UI.OVONI_SUIT_AUTO)
                    : STRINGS.UI.UISIDESCREENS.AUTOMATABLE_SIDE_SCREEN.ALLOWMANUALBUTTONTOOLTIP);
        }
    }

    [HarmonyPatch(typeof(Notifier), nameof(Notifier.Add))]
    internal static class QuietSuitDrop
    {
        private static bool Prefix(Notifier __instance, Notification notification)
        {
            return notification?.titleText != (string)STRINGS.MISC.NOTIFICATIONS.SUIT_DROPPED.NAME ||
                __instance.GetComponent<SuitTank>() == null;
        }
    }
}
