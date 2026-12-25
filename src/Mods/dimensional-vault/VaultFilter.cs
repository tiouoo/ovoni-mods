using System.Collections.Generic;
using KSerialization;
using UnityEngine;

namespace Ovoni.Mods.DimensionalVault
{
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

        internal void SetFilter(IEnumerable<Tag> tags, bool allow)
        {
            if (tags == null)
            {
                FilterAll = allow;
                exceptions.Clear();
            }
            else if (allow == FilterAll)
                exceptions.ExceptWith(tags);
            else
                exceptions.UnionWith(tags);
            if (!FilterMode)
                return;
            if (Output)
            {
                for (int i = Store.items.Count - 1; i >= 0; i--)
                {
                    var item = Store.items[i];
                    if (item != null && !Allows(item.PrefabID()))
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
            foreach (var tag in FilterAll ? discovered : exceptions)
                if (Allows(tag))
                    allowed.Add(tag);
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
