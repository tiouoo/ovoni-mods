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

        internal Pickupable FindAvailable(Tag tag, string filter, VaultNetwork network = null)
        {
            var index = VaultInventory.Live;
            var group = index != null && index.Stock == this ? index.Stacks(tag) : items;
            foreach (var item in group)
            {
                if (item == null || item.PrefabID() != tag || (network != null && !network.Owns(item)))
                    continue;
                var pickup = item.GetComponent<Pickupable>();
                if (pickup != null && pickup.ReservedAmount <= 0 && !pickup.HasTag(GameTags.Assigned) &&
                    VaultGerms.Matches(filter, VaultGerms.Of(pickup.PrimaryElement)))
                    return pickup;
            }
            return null;
        }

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

    // Storage applies modifiers both to new arrivals and to every item on load.
    // Insulate disables the component but leaves a live sim handle. Updating the
    // mass or temperature of a merged stack would give that handle heat capacity again.
    [HarmonyPatch(typeof(Storage), "ApplyStoredItemModifiers")]
    internal static class VaultInsulation
    {
        private const int RegistrationPending = -2;
        private static readonly Action<SimTemperatureTransfer> Unregister =
            AccessTools.MethodDelegate<Action<SimTemperatureTransfer>>(
                AccessTools.Method(typeof(SimTemperatureTransfer), "SimUnregister"));

        private static void Postfix(Storage __instance, GameObject go, bool is_stored)
        {
            if (__instance is not VaultStorage || go == null ||
                !go.TryGetComponent<SimTemperatureTransfer>(out var transfer)) return;

            // A transfer between stores can release and re-store the item before
            // the sim answers. Let the pending registration finish exactly once.
            if (transfer.SimHandle == RegistrationPending)
            {
                transfer.onSimRegistered -= OnRegistered;
                if (is_stored) transfer.onSimRegistered += OnRegistered;
            }
            else if (is_stored && Sim.IsValidHandle(transfer.SimHandle))
                Unregister(transfer);
        }

        private static void OnRegistered(SimTemperatureTransfer transfer)
        {
            transfer.onSimRegistered -= OnRegistered;
            if (transfer.enabled) return;

            // The sim can already differ by up to 0.1 K before its callback.
            // Keep the stored temperature, including any merge while waiting.
            float stored = transfer.pe.InternalTemperature;
            Unregister(transfer);
            transfer.pe.InternalTemperature = stored;
        }
    }

    [HarmonyPatch(typeof(Pickupable), nameof(Pickupable.TryAbsorb))]
    internal static class SeparateVaultStacks
    {
        private static bool Prefix(Pickupable __instance, Pickupable other)
        {
            if (!(__instance.storage is VaultStorage))
                return true;
            // Storage tries every existing stack, including unrelated materials.
            return other != null && __instance.KPrefabID.PrefabTag == other.KPrefabID.PrefabTag &&
                 VaultNetwork.SameOwner(__instance, other) &&
                 !__instance.HasTag(GameTags.Liquid) && !__instance.HasTag(GameTags.Gas) &&
                 !__instance.HasTag(GameTags.Edible) && !__instance.HasTag(GameTags.CookingIngredient) &&
                 __instance.GetSMI<Rottable.Instance>() == null &&
                 VaultGerms.Of(__instance.PrimaryElement) == VaultGerms.Of(other.PrimaryElement);
        }
    }

    // The optimized partial delivery path merges by element without calling TryAbsorb.
    [HarmonyPatch(typeof(Storage), "TryTransferPartialChunkByMerge")]
    internal static class SeparateVaultDeliveries
    {
        private static bool Prefix(Storage dest_storage) => !(dest_storage is VaultStorage);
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
        private VaultNetwork inventory;
        internal VaultNetwork Network => inventory;
        private int parent = -1;

        private Operational operational;
        internal VaultStorage Store;
        // Keep the original component and rule names so existing solid stations load unchanged.
        internal VaultKind Kind { get; private set; }
        internal bool Output => Store.allowItemRemoval;
        internal bool Ready => operational.IsOperational;
        internal WorldInventory World => this.GetMyWorld().worldInventory;

        internal void CheckScope()
        {
            int current = this.GetMyParentWorldId();
            if (parent == current) return;
            parent = current;
            VaultInventory.Live?.InvalidateAmounts();
        }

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
            if (Kind == VaultKind.Solid)
            {
                // A private inlet is still a storage destination for priority comparisons.
                Store.onlyTransferFromLowerPriority = !Output;
                Store.ignoreSourcePriority = false;
            }
            inventory = GetComponent<VaultLink>().Network;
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
            InvalidateSupply();
        }

        private void Copy(object data)
        {
            var other = ((GameObject)data).GetComponent<VaultSolidPort>();
            if (other == null || other == this || other.Output != Output || other.Kind != Kind)
                return;
            Reset();
            rules.Clear();
            InvalidateSupply();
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
                    Left = r.Batch };
            }
        }

        internal void Reconnect(VaultNetwork network)
        {
            // Reclaim staged withdrawals under their original owner before rebinding.
            Reset();
            if (!Output)
            {
                StoreDeliveries();
                // Invalid deliveries cannot follow the station to another network.
                if (Store.items.Count != 0)
                    Store.DropAll();
            }
            inventory.Ports.Remove(this);
            inventory = network;
            inventory.Ports.Add(this);
            InvalidateSupply();
        }

        private void InvalidateSupply()
        {
            if (Output && Kind == VaultKind.Solid) VaultInventory.Live?.InvalidateAmounts();
        }

        private void OnSignal(object data)
        {
            if (inventory == null)
                return;
            if (!Ready)
                Reset();
            InvalidateSupply();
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
            InvalidateSupply();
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
            var (tag, disease) = VaultGerms.Split(first);
            return count == 1 ? VaultGerms.Name(tag, disease) : VaultStrings.BUILDINGS.CONFIGURED + "  " + count;
        }

        internal SolidRule Rule(Tag tag)
        {
            rules.TryGetValue(RuleKey(tag), out var rule);
            return rule;
        }

        // A legacy quota is shared by the variants until the player gives one its own rule.
        private Tag RuleKey(Tag key)
        {
            if (rules.ContainsKey(key))
                return key;
            Tag tag = VaultGerms.Split(key).Tag;
            return rules.ContainsKey(tag) ? tag : key;
        }

        internal bool Allows(Tag key)
        {
            Tag tag = VaultGerms.Split(key).Tag;
            return Accepts(tag) && (FilterMode ? FilterAllows(key) : Rule(key)?.Enabled ?? All);
        }

        internal void Configure(Tag key, bool enabled, float amount, bool repeat)
        {
            Tag tag = VaultGerms.Split(key).Tag;
            if (!Accepts(tag))
                return;
            if (Output)
                ReturnItems(true, tag);
            Rule(key)?.Cancel();
            rules[key] = new SolidRule { Enabled = enabled, Left = amount, Batch = amount, Repeat = repeat };
            if (Output)
                InvalidateSupply();
        }

        internal void SelectAll(bool enabled)
        {
            All = enabled;
            foreach (var r in rules.Values)
                r.Enabled = enabled;
            if (!enabled)
                ReturnItems(true);
            InvalidateSupply();
        }

        private bool CanCollect(Pickupable item)
        {
            var source = item.storage;
            return source == null || (source is not VaultStorage && (source.ignoreSourcePriority ||
                !Store.ShouldOnlyTransferFromLowerPriority || source.masterPriority < Store.masterPriority));
        }

        internal bool CanSupply(Storage destination, Tag key)
        {
            if (!destination.ShouldOnlyTransferFromLowerPriority) return true;
            var priority = destination.masterPriority;
            if (priority <= Store.masterPriority) return false;
            if (destination.fetchCategory != Storage.FetchCategory.GeneralStorage) return true;

            // A higher-priority inlet could immediately take this delivery back, even
            // when the player has set the outlet itself below the storage bin.
            foreach (var inlet in inventory.Ports)
            {
                if (inlet.Output || inlet.Kind != VaultKind.Solid || !inlet.Ready ||
                    (inlet.FilterMode && inlet.SweepOnly) || inlet.Store.masterPriority <= priority ||
                    inlet.GetMyParentWorldId() != destination.GetMyParentWorldId()) continue;
                if (inlet.Allows(key)) return false;
            }
            return true;
        }

        internal float Available(Tag key)
        {
            var (tag, disease) = VaultGerms.Split(key);
            var items = World.GetPickupables(tag);
            if (items == null)
                return 0;
            double available = 0, total = 0;
            foreach (var item in items)
                if (item != null && item.PrefabID() == tag && CanCollect(item) &&
                    (disease == VaultGerms.Legacy ? !rules.ContainsKey(VaultGerms.Key(item)) :
                        disease == VaultGerms.Of(item.PrimaryElement)) &&
                    !item.HasTag(GameTags.StoredPrivate) && !item.HasTag(GameTags.MarkedForMove) &&
                    item.isChoreAllowedToPickup(Db.Get().ChoreTypes.FetchCritical) && World.IsReachable(item))
                {
                    total += item.TotalAmount;
                    available += item.UnreservedFetchAmount / item.PrimaryElement.MassPerUnit;
                }

            // Two inlets can submit in the same simulation tick, before a dupe reserves anything.
            double uncommitted = Math.Min(total, World.GetAmount(tag, false));
            foreach (var port in SaveGame.Instance.GetComponent<VaultInventory>().AllStations)
            {
                if (port.Output || port.Kind != Kind || port.World != World)
                    continue;
                var rule = port.Rule(key);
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

            StoreDeliveries();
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
                Tag tag = VaultGerms.Split(pair.Key).Tag;
                float mass = r.Left * FetchChore.GetMassPerUnit(tag);
                r.Fetch = new FetchList2(Store, Db.Get().ChoreTypes.FetchCritical);
                r.Fetch.Add(tag, VaultStorage.Excluded, mass, Operational.State.Operational);
                r.Fetch.Submit(() => r.Fetch = null, false);
            }
        }

        private void StoreDeliveries()
        {
            for (int i = Store.items.Count - 1; i >= 0; i--)
            {
                var item = Store.items[i];
                if (item == null)
                    continue;
                var element = item.GetComponent<PrimaryElement>();
                string disease = VaultGerms.Of(element);
                var key = VaultGerms.Key(item.PrefabID(), disease);
                var rule = Rule(key);
                if (!Allows(key) || (!FilterMode && rule == null))
                {
                    Store.Drop(item);
                    continue;
                }
                float units = element.Units;
                Tag delivered = item.PrefabID();
                if (Kind == VaultKind.Solid)
                {
                    if (!inventory.TransferFrom(Store, item))
                        continue;
                    inventory.NoticeSolid(delivered, disease);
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
                var tag = RuleKey(VaultGerms.Key(item.GetComponent<Pickupable>()));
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

        internal void ReturnItems(bool force, Tag only = default, string filter = VaultGerms.Legacy)
        {
            Account();
            for (int i = Store.items.Count - 1; i >= 0; i--)
            {
                var item = Store.items[i];
                if (item == null || (only.IsValid && only != item.PrefabID()))
                    continue;
                var pickup = item.GetComponent<Pickupable>();
                // EquipChore reserves the assigned item only once the duplicant starts moving.
                if (!force && (pickup.ReservedAmount > 0 ||
                    (pickup.HasTag(GameTags.Assigned) && !VaultGroupedPickup.AutomationOnly(pickup))))
                    continue;
                if (!VaultGerms.Matches(filter, VaultGerms.Of(pickup.PrimaryElement)))
                    continue;
                var rule = Rule(VaultGerms.Key(pickup));
                if (!FilterMode && rule != null)
                    rule.Staged = Mathf.Max(0, rule.Staged - pickup.TotalAmount);
                ReturnItem(item);
            }
        }

        private void ReturnItem(GameObject item)
        {
            if (Kind == VaultKind.Solid)
            {
                if (item.HasTag(GameTags.Assigned) && item.TryGetComponent<Equippable>(out var gear))
                    gear.Unassign();
                item.GetComponent<KPrefabID>().RemoveTag(VaultStorage.Offered);
                inventory.TransferFrom(Store, item);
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

        private void RecordOffer(Tag key, float units)
        {
            if (FilterMode)
                return;
            Tag tag = RuleKey(key);
            if (!rules.TryGetValue(tag, out var rule))
                rules[tag] = rule = new SolidRule { Enabled = true };
            rule.Staged += units;
        }

        internal Pickupable Stage(Pickupable item, float units)
        {
            var tag = VaultGerms.Key(item);
            if (item.storage != inventory.Reserve || !inventory.Owns(item.gameObject) || item.ReservedAmount > 0 ||
                units <= 0 || units > item.TotalAmount || units > Room(tag) ||
                (units < item.TotalAmount && item.OnTake == null))
                return null;
            item = inventory.PrepareSolid(item, units * item.PrimaryElement.MassPerUnit);
            if (item == null)
                return null;
            if (item.storage == inventory.Reserve)
                inventory.Reserve.Remove(item.gameObject, false);
            RecordOffer(tag, item.TotalAmount);
            item.KPrefabID.AddTag(VaultStorage.Offered);
            return Store.Store(item.gameObject, true).GetComponent<Pickupable>();
        }
    }

    internal sealed partial class VaultNetwork
    {
        internal readonly List<VaultSolidPort> Ports = new List<VaultSolidPort>();
        internal VaultStorage Reserve => SaveGame.Instance.GetComponent<VaultStorage>();

        // Split only the outgoing portion. The remainder keeps its network ownership.
        internal Pickupable PrepareSolid(Pickupable item, float mass)
        {
            VaultInventory.Live?.Changed(item.PrefabID());
            if (mass < item.PrimaryElement.Mass && item.OnTake != null)
                item = VaultGerms.Take(item, mass);
            if (item != null)
                Release(item);
            return item;
        }

        // Match the requested batch even when other batches are still in the reserve.
        // ReturnItems accounts for staged quotas and leaves duplicant reservations alone.
        internal bool ReclaimStock(VaultKind kind, Tag tag, string filter)
        {
            foreach (var port in Ports)
            {
                if (!port.Output || port.Kind != kind || port.Store.FindAvailable(tag, filter) == null)
                    continue;
                port.ReturnItems(false, tag, filter);
                return true;
            }
            return false;
        }

        public void Sim1000ms(float dt)
        {
            ReturnIdleItems();
        }

        internal void ReturnIdleItems()
        {
            foreach (var port in Ports)
            {
                if (!port.Output) continue;
                if (port.Kind == VaultKind.Solid) port.CheckScope();
                if (port.Store.Count == 0) continue;
                // Also recover legacy preallocated stacks and cancelled pickups. Active
                // reservations remain in place until the game releases them.
                port.ReturnItems(!port.Ready);
            }
        }
    }
}
