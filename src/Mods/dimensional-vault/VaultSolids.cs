using System;
using System.Collections.Generic;
using HarmonyLib;
using KSerialization;
using UnityEngine;

namespace Ovoni.Mods.DimensionalVault
{
    // Storage serializes the actual SaveLoadRoots, including freshness, mutations and durability.
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class VaultStorage : Storage
    {
        internal static readonly Tag Offered = TagManager.Create("OvoniDimensionalVaultOffered");
        internal static readonly Tag[] Excluded = { Offered };
        protected override void OnSpawn()
        {
            base.OnSpawn();
            if (allowItemRemoval)
                OnStorageChange += ClearOffer;
        }

        private void ClearOffer(GameObject item)
        {
            if (item != null && item.HasTag(Offered) && !items.Contains(item))
                item.GetComponent<KPrefabID>().RemoveTag(Offered);
        }

        internal static void Configure(VaultStorage store, bool output)
        {
            store.capacityKg = float.MaxValue;
            store.allowItemRemoval = output;
            store.ignoreSourcePriority = output;
            store.allowUIItemRemoval = store.showInUI = store.doDiseaseTransfer = false;
            store.allowSettingOnlyFetchMarkedItems = false;
            store.fetchCategory = FetchCategory.Building;
            store.SetDefaultStoredItemModifiers(new List<StoredItemModifier>
            {
                StoredItemModifier.Hide, StoredItemModifier.Seal, StoredItemModifier.Preserve, StoredItemModifier.Insulate
            });
        }
    }

    [HarmonyPatch(typeof(Pickupable), nameof(Pickupable.TryAbsorb))]
    internal static class SeparateMeals
    {
        private static bool Prefix(Pickupable __instance)
        {
            return !(__instance.storage is VaultStorage) ||
                (!__instance.HasTag(GameTags.Liquid) && !__instance.HasTag(GameTags.Gas) &&
                 !__instance.HasTag(GameTags.Edible) && !__instance.HasTag(GameTags.CookingIngredient) &&
                 __instance.GetSMI<Rottable.Instance>() == null);
        }
    }

    // Return staged stock before Storage's normal demolition handler can scatter it.
    [HarmonyPatch(typeof(Storage), "OnQueueDestroyObject")]
    internal static class ReturnStock
    {
        private static void Prefix(Storage __instance)
        {
            if (__instance is VaultStorage)
                __instance.GetComponent<VaultSolidPort>()?.Detach();
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    internal sealed class SolidRule
    {
        [Serialize] internal bool Enabled;
        [Serialize] internal bool Repeat;
        [Serialize] internal float Batch;
        [Serialize] internal float Left = -1;
        [Serialize] internal float Staged;
        internal FetchList2 Fetch;

        internal void Cancel()
        {
            Fetch?.Cancel("Vault order changed");
            Fetch = null;
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed partial class VaultSolidPort : KMonoBehaviour, ISim1000ms
    {
        [Serialize] private Dictionary<Tag, SolidRule> rules = new Dictionary<Tag, SolidRule>();
        [Serialize] internal bool All;
        private VaultInventory inventory;
        private Operational operational;
        internal VaultStorage Store;
        // Keep the original component and rule names so existing solid stations load unchanged.
        internal VaultKind Kind { get; private set; }
        internal bool Output => Store.allowItemRemoval;
        internal bool Ready => operational.IsOperational;
        internal WorldInventory World => this.GetMyWorld().worldInventory;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            Store = GetComponent<VaultStorage>();
            Kind = GetComponent<Building>().Def.PrefabID switch
            {
                LiquidDepositConfig.ID or LiquidWithdrawConfig.ID => VaultKind.Liquid,
                GasDepositConfig.ID or GasWithdrawConfig.ID => VaultKind.Gas,
                _ => VaultKind.Solid
            };
            operational = GetComponent<Operational>();
            inventory = SaveGame.Instance.GetComponent<VaultInventory>();
            inventory.Ports.Add(this);
            // Existing ports with orders keep their precise settings after upgrading.
            if (!modeSet)
            {
                FilterMode = !All && rules.Count == 0;
                modeSet = true;
            }
            ApplyFetchMode();
            foreach (var go in Store.items)
                if (Output && go != null)
                    go.GetComponent<KPrefabID>().AddTag(VaultStorage.Offered);
            Subscribe((int)GameHashes.OperationalChanged, OnSignal);
            Subscribe((int)GameHashes.CopySettings, Copy);
            RequestDistribution();
        }

        private void Copy(object data)
        {
            var other = ((GameObject)data).GetComponent<VaultSolidPort>();
            if (other == null || other == this || other.Output != Output || other.Kind != Kind)
                return;
            Reset();
            rules.Clear();
            RequestDistribution();
            FilterMode = other.FilterMode;
            FilterAll = other.FilterAll;
            SweepOnly = other.SweepOnly;
            exceptions = new HashSet<Tag>(other.exceptions);
            ApplyFetchMode();
            All = other.All;
            foreach (var pair in other.rules)
            {
                var r = pair.Value;
                rules[pair.Key] = new SolidRule { Enabled = r.Enabled, Repeat = r.Repeat, Batch = r.Batch,
                    Left = Output ? r.Left : r.Batch };
            }
        }

        private void RequestDistribution()
        {
            if (Kind == VaultKind.Solid)
                inventory.Redistribute = true;
            else
                inventory.RedistributeFluids = true;
        }

        private void OnSignal(object data)
        {
            if (inventory == null)
                return;
            if (!Ready)
                Reset();
            RequestDistribution();
        }

        private void Reset()
        {
            StopFilter();
            foreach (var rule in rules.Values)
                rule.Cancel();
            if (Output)
                ReturnItems(true);
        }

        internal void Detach()
        {
            if (inventory == null)
                return;
            Reset();
            inventory.Ports.Remove(this);
            RequestDistribution();
            inventory = null;
        }

        protected override void OnCleanUp()
        {
            if (inventory != null)
            {
                inventory.Ports.Remove(this);
                StopFilter();
                foreach (var rule in rules.Values)
                    rule.Cancel();
            }
            base.OnCleanUp();
        }

        internal string Summary()
        {
            int count = 0;
            Tag first = Tag.Invalid;
            foreach (var pair in rules)
                if (pair.Value.Enabled)
                {
                    first = pair.Key;
                    count++;
                }
            if (All && count == rules.Count)
                return VaultStrings.BUILDINGS.ALL_ON;
            if (All)
                return VaultStrings.BUILDINGS.ALL_ON + "  −" + (rules.Count - count);
            if (count == 0)
                return VaultStrings.BUILDINGS.VAULT_IDLE;
            return count == 1 ? first.ProperNameStripLink() : VaultStrings.BUILDINGS.CONFIGURED + "  " + count;
        }

        internal SolidRule Rule(Tag tag)
        {
            rules.TryGetValue(tag, out var rule);
            return rule;
        }

        internal bool Allows(Tag tag) => Accepts(tag) &&
            (FilterMode ? FilterAll != exceptions.Contains(tag) : Rule(tag)?.Enabled ?? All);

        internal void Configure(Tag tag, bool enabled, float amount, bool repeat)
        {
            if (!Accepts(tag))
                return;
            if (Output)
                ReturnItems(true, tag);
            Rule(tag)?.Cancel();
            rules[tag] = new SolidRule { Enabled = enabled, Left = amount, Batch = amount, Repeat = repeat };
            if (Output)
                RequestDistribution();
        }

        internal void SelectAll(bool enabled)
        {
            All = enabled;
            foreach (var r in rules.Values)
                r.Enabled = enabled;
            if (!enabled)
                ReturnItems(true);
            RequestDistribution();
        }

        internal float Available(Tag tag)
        {
            var items = World.GetPickupables(tag);
            if (items == null)
                return 0;
            double available = 0, total = 0;
            foreach (var item in items)
                if (item != null && item.PrefabID() == tag && !(item.storage is VaultStorage) &&
                    !item.HasTag(GameTags.StoredPrivate) && !item.HasTag(GameTags.MarkedForMove) &&
                    item.isChoreAllowedToPickup(Db.Get().ChoreTypes.FetchCritical) && World.IsReachable(item))
                {
                    total += item.TotalAmount;
                    available += item.UnreservedFetchAmount / item.PrimaryElement.MassPerUnit;
                }

            // Two inlets can submit in the same simulation tick, before a dupe reserves anything.
            double uncommitted = Math.Min(total, World.GetAmount(tag, false));
            foreach (var port in inventory.Ports)
            {
                if (port.Output || port.Kind != Kind || port.World != World)
                    continue;
                var rule = port.Rule(tag);
                if (rule?.Fetch != null)
                    uncommitted -= rule.Left;
            }
            return Mathf.Max(0, (float)Math.Min(available, uncommitted));
        }

        public void Sim1000ms(float dt)
        {
            if (inventory == null || !Ready)
                return;
            if (Output)
            {
                Account();
                return;
            }

            for (int i = Store.items.Count - 1; i >= 0; i--)
            {
                var item = Store.items[i];
                if (item == null)
                    continue;
                var rule = Rule(item.PrefabID());
                if (!Allows(item.PrefabID()) || (!FilterMode && rule == null))
                {
                    Store.Drop(item);
                    continue;
                }
                float units = item.GetComponent<PrimaryElement>().Units;
                Tag delivered = item.PrefabID();
                if (Kind == VaultKind.Solid)
                {
                    if (!Store.Transfer(item, inventory.Reserve, hide_popups: true))
                        continue;
                    inventory.NoticeSolid(delivered);
                    inventory.PendingStock = true;
                }
                else if (!DepositFluid(item))
                    continue;
                if (FilterMode)
                    continue;
                rule.Left = Mathf.Max(0, rule.Left - units);
                if (rule.Left <= 0.00001f)
                {
                    rule.Cancel();
                    rule.Enabled = rule.Repeat;
                    rule.Left = rule.Repeat ? rule.Batch : 0;
                }
            }

            if (FilterMode)
            {
                FetchFiltered();
                return;
            }
            foreach (var pair in rules)
            {
                var r = pair.Value;
                if (!r.Enabled || r.Left <= 0 || r.Fetch != null || Available(pair.Key) < r.Left)
                    continue;
                float mass = r.Left * FetchChore.GetMassPerUnit(pair.Key);
                r.Fetch = new FetchList2(Store, Db.Get().ChoreTypes.FetchCritical);
                r.Fetch.Add(pair.Key, VaultStorage.Excluded, mass, Operational.State.Operational);
                r.Fetch.Submit(() => r.Fetch = null, false);
            }
        }

        private readonly Dictionary<Tag, float> remaining = new Dictionary<Tag, float>();

        // Only what disappeared from this public storage was actually taken. Reclaiming
        // stock to change a filter, move it to another asteroid or disable a port is free.
        internal void Account()
        {
            if (FilterMode)
                return;
            remaining.Clear();
            foreach (var item in Store.items)
            {
                if (item == null)
                    continue;
                var tag = item.PrefabID();
                remaining.TryGetValue(tag, out float units);
                remaining[tag] = units + item.GetComponent<PrimaryElement>().Units;
            }
            foreach (var pair in rules)
            {
                var rule = pair.Value;
                if (rule.Staged <= 0)
                    continue;
                remaining.TryGetValue(pair.Key, out float present);
                if (rule.Left >= 0)
                    rule.Left = Mathf.Max(0, rule.Left - Mathf.Max(0, rule.Staged - present));
                rule.Staged = present;
            }
        }

        internal void ReturnItems(bool force, Tag only = default)
        {
            Account();
            for (int i = Store.items.Count - 1; i >= 0; i--)
            {
                var item = Store.items[i];
                if (item == null || (only.IsValid && only != item.PrefabID()))
                    continue;
                var pickup = item.GetComponent<Pickupable>();
                if (!force && pickup.ReservedAmount > 0)
                    continue;
                var rule = Rule(item.PrefabID());
                if (!FilterMode && rule != null)
                    rule.Staged = Mathf.Max(0, rule.Staged - pickup.TotalAmount);
                ReturnItem(item);
            }
        }

        private void ReturnItem(GameObject item)
        {
            if (Kind == VaultKind.Solid)
            {
                item.GetComponent<KPrefabID>().RemoveTag(VaultStorage.Offered);
                Store.Transfer(item, inventory.Reserve, hide_popups: true);
            }
            else if (!DepositFluid(item))
                Store.Drop(item);
        }

        internal float Room(Tag tag)
        {
            if (!Output || !Ready || !Allows(tag))
                return 0;
            if (FilterMode)
                return float.MaxValue;
            var rule = Rule(tag);
            return rule == null || rule.Left < 0 ? float.MaxValue : Mathf.Max(0, rule.Left - rule.Staged);
        }

        private void RecordOffer(Tag tag, float units)
        {
            if (FilterMode)
                return;
            if (!rules.TryGetValue(tag, out var rule))
                rules[tag] = rule = new SolidRule { Enabled = true };
            rule.Staged += units;
        }

        internal bool Offer(Pickupable item, float units)
        {
            var tag = item.PrefabID();
            if (units < item.TotalAmount)
            {
                if (item.OnTake == null)
                    return false;
                item = item.TakeUnit(units);
                if (item == null)
                    return false;
            }
            else
                inventory.Reserve.Remove(item.gameObject, false);
            RecordOffer(tag, item.TotalAmount);
            item.KPrefabID.AddTag(VaultStorage.Offered);
            Store.Store(item.gameObject, true);
            return true;
        }
    }

    public sealed partial class VaultInventory : ISim1000ms
    {
        internal readonly List<VaultSolidPort> Ports = new List<VaultSolidPort>();
        internal VaultStorage Reserve => GetComponent<VaultStorage>();
        internal bool Redistribute;
        internal bool PendingStock;
        private int nextOutput;
        private readonly List<VaultSolidPort> candidates = new List<VaultSolidPort>();

        public void Sim1000ms(float dt)
        {
            DistributeFluids();
            if (!Redistribute && !PendingStock)
                return;
            foreach (var port in Ports)
            {
                if (!port.Output || port.Kind != VaultKind.Solid)
                    continue;
                if (Redistribute)
                    port.ReturnItems(!port.Ready);
                else
                    port.Account();
            }
            Redistribute = PendingStock = false;
            var reserve = Reserve;
            for (int i = reserve.items.Count - 1; i >= 0; i--)
            {
                var go = reserve.items[i];
                if (go == null)
                    continue;
                var tag = go.PrefabID();
                var item = go.GetComponent<Pickupable>();
                candidates.Clear();
                for (int n = 0; n < Ports.Count; n++)
                {
                    var port = Ports[(nextOutput + n) % Ports.Count];
                    if (port.Kind == VaultKind.Solid && port.Room(tag) > 0)
                        candidates.Add(port);
                }
                // Fill small quotas first so they cannot strand the remainder of a stack.
                if (candidates.Count > 1)
                    candidates.Sort((a, b) => a.Room(tag).CompareTo(b.Room(tag)));
                int count = candidates.Count;
                for (int n = 0; n < candidates.Count && count > 0; n++)
                {
                    var port = candidates[n];
                    float room = port.Room(tag);
                    if (room <= 0)
                        continue;
                    float share = item.TotalAmount / count--;
                    if (item.OnTake == null || item.HasTag(GameTags.Edible) || item.HasTag(GameTags.CookingIngredient))
                        share = item.TotalAmount;
                    else if (Assets.IsTagCountable(tag) || item.PrimaryElement.MassPerUnit != 1)
                        share = Mathf.Ceil(share);
                    float units = Mathf.Min(room, share);
                    if (units <= 0)
                        continue;
                    bool last = units >= item.TotalAmount;
                    if (!port.Offer(item, units))
                        continue;
                    if (last)
                    {
                        nextOutput = Ports.IndexOf(port) + 1;
                        break;
                    }
                }
            }
        }
    }
}
