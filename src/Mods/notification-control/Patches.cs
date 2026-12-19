using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Ovoni.Mods.NotificationControl
{
    [HarmonyPatch(typeof(Assets), nameof(Assets.AddPrefab))]
    internal static class AddRules
    {
        private static void Postfix(KPrefabID prefab)
        {
            if (prefab == null || prefab.GetComponent<KSelectable>() == null) return;
            bool building = prefab.GetComponent<BuildingComplete>() != null;
            if (building || prefab.GetComponent<MinionIdentity>() != null || prefab.GetComponent<CreatureBrain>() != null ||
                prefab.HasTag(GameTags.Plant) || prefab.HasTag(GameTags.Egg))
            {
                prefab.gameObject.AddOrGet<AlertRules>();
                if (building)
                    prefab.gameObject.AddOrGet<CopyBuildingSettings>();
            }
        }
    }

    // Wildness is transferred from the egg to the hatchling by IncubationMonitor.
    [HarmonyPatch(typeof(Klei.AI.Amount), nameof(Klei.AI.Amount.Copy))]
    internal static class InheritEgg
    {
        private static void Postfix(Klei.AI.Amount __instance, GameObject to, GameObject from)
        {
            if (__instance == Db.Get().Amounts.Wildness && from.HasTag(GameTags.Egg) &&
                from.TryGetComponent<AlertRules>(out var source) && to.TryGetComponent<AlertRules>(out var target))
                target.CopyFrom(source);
        }
    }

    [HarmonyPatch(typeof(Game), nameof(Game.AddStatusItem))]
    internal static class FilterIcon
    {
        private static bool Prefix(Transform transform, StatusItem status_item) =>
            !transform.TryGetComponent<AlertRules>(out var rules) || !rules.Blocks(status_item);
    }

    [HarmonyPatch(typeof(BuildingHP.SMInstance), nameof(BuildingHP.SMInstance.ShowProgressBar))]
    internal static class FilterDamage
    {
        private static void Prefix(BuildingHP.SMInstance __instance, ref bool show)
        {
            if (show && __instance.gameObject.TryGetComponent<AlertRules>(out var rules) && rules.Blocks(AlertRules.Damage))
                show = false;
        }
    }

    [HarmonyPatch(typeof(Messenger), nameof(Messenger.QueueMessage))]
    internal static class FilterCards
    {
        private static bool Prefix(Message message) => !NotificationOptions.Instance.Hides(message);
    }

    [HarmonyPatch(typeof(NotificationManager), nameof(NotificationManager.AddNotification))]
    internal static class FilterAlerts
    {
        private static bool Prefix(Notification notification)
        {
            if (!NotificationOptions.Instance.Hides(notification) &&
                (!notification.expires || AlertRules.Owner(notification)?.Blocks(notification) != true))
                return true;

            // Notifier.Add has already assigned ownership. An ignored alert will never
            // expire on screen, so allow its producer to reuse it after unmuting.
            notification.Notifier = null;
            return false;
        }
    }

    [HarmonyPatch(typeof(NotificationScreen), nameof(NotificationScreen.AddNotification))]
    internal static class FilterPersistent
    {
        private static bool Prefix(Notification notification) =>
            notification.expires || AlertRules.Owner(notification)?.Blocks(notification) != true;
    }

    [HarmonyPatch(typeof(BuildMenuCategoriesScreen), nameof(BuildMenuCategoriesScreen.UpdateNotifications))]
    internal static class HotkeyBuildMenu
    {
        private static void Prefix(ref ICollection<HashedString> updated_categories)
        {
            if (NotificationOptions.Instance.HideResearch)
                updated_categories = System.Array.Empty<HashedString>();
        }
    }

    [HarmonyPatch(typeof(PlanScreen))]
    internal static class ResearchBadges
    {
        private static readonly System.Type Entry = AccessTools.Inner(typeof(PlanScreen), "ToggleEntry");
        private static readonly System.Reflection.FieldInfo Info = AccessTools.Field(Entry, "toggleInfo");
        private static readonly System.Reflection.FieldInfo Pending = AccessTools.Field(Entry, "pendingResearchAttentions");

        // Let the game refresh its research cache and enable the new recipes first.
        [HarmonyPostfix, HarmonyPatch(nameof(PlanScreen.OnResearchComplete))]
        private static void Completed(IEnumerable ___toggleEntries)
        {
            if (NotificationOptions.Instance.HideResearch)
                Clear(___toggleEntries, null);
        }

        [HarmonyPrefix, HarmonyPatch(nameof(PlanScreen.CloseCategoryPanel))]
        private static void Closing(PlanScreen __instance, IEnumerable ___toggleEntries) =>
            Leaving(__instance, ___toggleEntries);

        [HarmonyPrefix, HarmonyPatch("OpenCategoryPanel")]
        private static void Leaving(PlanScreen __instance, IEnumerable ___toggleEntries)
        {
            var category = __instance.ActiveCategoryToggleInfo;
            if (category != null && NotificationOptions.Instance.FastClear)
                Clear(___toggleEntries, category);
        }

        private static void Clear(IEnumerable entries, KIconToggleMenu.ToggleInfo category)
        {
            foreach (object entry in entries)
            {
                var info = (KIconToggleMenu.ToggleInfo)Info.GetValue(entry);
                if (category != null && category != info) continue;
                var pending = (List<Tag>)Pending.GetValue(entry);
                if (pending.Count == 0) continue;
                pending.Clear();
                info.toggle.GetComponent<PlanCategoryNotifications>().ToggleAttention(false);
            }
        }
    }
}
