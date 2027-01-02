using System.Collections.Generic;
using HarmonyLib;
using KSerialization;
using UnityEngine;

namespace Ovoni.Mods.DimensionalVault
{
    // Check both the station's own orders and items already staged for public pickup.
    [HarmonyPatch(typeof(FetchManager), nameof(FetchManager.IsFetchablePickup))]
    internal static class VaultDeliveryFilter
    {
        private static void Postfix(FetchChore chore, Pickupable pickup, ref bool __result)
        {
            if (!__result) return;
            if (pickup.storage is VaultStorage && pickup.KPrefabID.HasTag(GameTags.Assigned))
                __result = false;
            else if (ReferenceEquals(chore.forbiddenTags, VaultStorage.Excluded) && chore.destination is VaultStorage store)
                __result = store.GetComponent<VaultSolidPort>().MatchesOrder(chore, pickup);
            else if (pickup.storage is VaultStorage source && source.allowItemRemoval &&
                chore.destination.ShouldOnlyTransferFromLowerPriority &&
                source.TryGetComponent<VaultSolidPort>(out var port) && port.Kind == VaultKind.Solid)
                __result = port.CanSupply(chore.destination, VaultGerms.Key(pickup));
        }
    }

    // The game keeps only the closest pickup per priority and tag hash. Keep one
    // candidate per strain for materials currently filtered by a vault inlet.
    [HarmonyPatch(typeof(FetchManager), nameof(FetchManager.UpdatePickups))]
    internal static class VaultPickupGroups
    {
        private static readonly HashSet<Tag> filtered = new HashSet<Tag>();

        private static void Prefix()
        {
            filtered.Clear();
            var inventory = SaveGame.Instance?.GetComponent<VaultInventory>();
            if (inventory == null)
                return;
            foreach (var port in inventory.AllStations)
                if (!port.Output && port.Ready)
                    foreach (var key in port.ConfiguredKeys)
                    {
                        var (tag, disease) = VaultGerms.Split(key);
                        if (disease != VaultGerms.Legacy)
                            filtered.Add(tag);
                    }
        }

        // UpdatePickups starts and joins the worker jobs. They only read the set,
        // and operate on their own temporary list, never the item's actual tags.
        [HarmonyPatch(typeof(FetchManager.FetchablesByPrefabId), "GatherReachablePickups")]
        internal static class SeparateCandidates
        {
            private static void Postfix(FetchManager.FetchablesByPrefabId __instance)
            {
                var list = __instance.finalPickups;
                // A restricted root pickup would leave the duplicant with an empty
                // reservation and the same job next frame. Exclude it before the
                // nearest stack wins. Sweepers build their own candidate list.
                list.RemoveAll(candidate => VaultGroupedPickup.AutomationOnly(candidate.pickupable));
                if (list.Count < 2 || !filtered.Contains(__instance.prefabId))
                    return;
                for (int i = 0; i < list.Count; i++)
                {
                    var candidate = list[i];
                    var element = candidate.pickupable.PrimaryElement;
                    if (element.DiseaseCount <= 0)
                        continue;
                    candidate.tagBitsHash ^= unchecked((element.DiseaseIdx + 1) * 16777619);
                    list[i] = candidate;
                }
            }
        }
    }

    public sealed partial class VaultSolidPort
    {
        [Serialize] private bool modeSet;
        [Serialize] internal bool FilterMode;
        [Serialize] internal bool SweepOnly;
        [Serialize] internal bool FilterAll;
        // With "all" checked, store exclusions so newly discovered resources are accepted too.
        [Serialize] private HashSet<Tag> exceptions = new HashSet<Tag>();
        private FetchList2 filterFetch;
        private int discoveryCount = -1;

        internal bool Accepts(Tag tag) => AcceptsKind(Kind, tag);

        internal static bool AcceptsKind(VaultKind kind, Tag tag)
        {
            if (kind == VaultKind.Solid)
                return IsSolidItem(tag);
            var element = ElementLoader.GetElement(tag);
            return element != null && !element.disabled &&
                (kind == VaultKind.Liquid ? element.IsLiquid : element.IsGas);
        }

        private static bool IsSolidItem(Tag tag)
        {
            var prefab = Assets.TryGetPrefab(tag);
            if (prefab == null || prefab.GetComponent<Pickupable>() == null ||
                prefab.GetComponent<PrimaryElement>() == null || prefab.GetComponent<SaveLoadRoot>() == null ||
                prefab.HasTag(GameTags.Creature) || prefab.HasTag(GameTags.BaseMinion) ||
                prefab.HasTag(GameTags.Liquid) || prefab.HasTag(GameTags.Gas))
                return false;
            var element = ElementLoader.GetElement(tag);
            return element == null || element.IsSolid;
        }

        internal void SetMode(bool filtered)
        {
            if (FilterMode == filtered)
                return;
            Reset();
            FilterMode = filtered;
            ApplyFetchMode();
            RequestDistribution();
        }

        internal void ToggleSweep()
        {
            StopFilter();
            SweepOnly = !SweepOnly;
            ApplyFetchMode();
        }

        private void ApplyFetchMode()
        {
            if (Output)
                return;
            Store.fetchCategory = !FilterMode ? Storage.FetchCategory.Building :
                SweepOnly ? Storage.FetchCategory.StorageSweepOnly : Storage.FetchCategory.GeneralStorage;
            Store.SetOnlyFetchMarkedItems(FilterMode && SweepOnly);
        }

        internal bool MatchesOrder(FetchChore chore, Pickupable pickup)
        {
            // Grouped fetches can pass the carrier's storage instead of the actual destination.
            if (!CanCollect(pickup)) return false;
            var key = VaultGerms.Key(pickup);
            if (FilterMode)
                return FilterAllows(key);
            var rule = Rule(key);
            if (rule?.Fetch == null)
                return false;
            foreach (var order in rule.Fetch.FetchOrders)
                if (order.Chores.Contains(chore))
                    return true;
            return false;
        }

        // A plain exception from a previous save applies to all variants. Each
        // variant may independently override that inherited state.
        private bool FilterAllows(Tag key)
        {
            Tag tag = VaultGerms.Split(key).Tag;
            bool inherited = FilterAll != exceptions.Contains(tag);
            return key == tag ? inherited : inherited != exceptions.Contains(key);
        }

        internal IEnumerable<Tag> Variants(Tag tag)
        {
            if (Output)
                yield break;
            var local = World.GetPickupables(tag);
            if (local != null)
                foreach (var item in local)
                    if (item != null && item.PrefabID() == tag && item.PrimaryElement.DiseaseCount > 0)
                        yield return VaultGerms.Key(item);
        }

        internal IEnumerable<Tag> ConfiguredKeys => FilterMode ? (IEnumerable<Tag>)exceptions : rules.Keys;

        internal void SetFilter(IEnumerable<Tag> tags, bool allow)
        {
            if (tags == null)
            {
                FilterAll = allow;
                exceptions.Clear();
            }
            else
                foreach (Tag key in tags)
                    if (FilterAllows(key) != allow && !exceptions.Remove(key))
                        exceptions.Add(key);
            if (!FilterMode)
                return;
            if (Output)
            {
                for (int i = Store.items.Count - 1; i >= 0; i--)
                {
                    var item = Store.items[i];
                    if (item != null && !Allows(VaultGerms.Key(item.GetComponent<Pickupable>())))
                        ReturnItem(item);
                }
                RequestDistribution();
            }
            else
                StopFilter();
        }

        private void StopFilter()
        {
            filterFetch?.Cancel("Vault filter changed");
            filterFetch = null;
            discoveryCount = -1;
        }

        private void FetchFiltered()
        {
            var discovered = DiscoveredResources.Instance.GetDiscovered();
            if (discoveryCount == discovered.Count)
                return;
            StopFilter();
            discoveryCount = discovered.Count;
            var allowed = new HashSet<Tag>();
            foreach (var key in FilterAll ? discovered : exceptions)
            {
                Tag tag = VaultGerms.Split(key).Tag;
                if (Accepts(tag) && (FilterAllows(tag) || FilterAllows(key)))
                    allowed.Add(tag);
            }
            if (FilterAll)
                foreach (var key in exceptions)
                    if (FilterAllows(key))
                        allowed.Add(VaultGerms.Split(key).Tag);
            if (allowed.Count == 0)
                return;

            // One storage chore handles all selected types. Renew it when a bin load is complete.
            filterFetch = new FetchList2(Store, Db.Get().ChoreTypes.StorageFetch) { ShowStatusItem = false };
            filterFetch.Add(allowed, VaultStorage.Excluded, 20000f, Operational.State.Operational);
            filterFetch.Submit(() =>
            {
                filterFetch = null;
                discoveryCount = -1;
            }, false);
        }
    }
}
