using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Ovoni.Mods.DimensionalVault
{
    // Construction and fabricators check local amounts before they issue a fetch.
    // Publish quantities, not private Pickupables with a fictitious navigation cell.
    public sealed partial class VaultInventory
    {
        private sealed class Supply
        {
            internal readonly Dictionary<(VaultNetwork Network, Tag Variant), float> Quantities = new();
            internal readonly Dictionary<(int World, bool Related), float> Visible = new();
            internal int Revision;
            internal bool Dirty = true;
        }

        private readonly Dictionary<Tag, Supply> amounts = new();
        private readonly Dictionary<SolidRule, float> countedQuotas = new();
        private int portRevision;

        internal void InvalidateAmounts() => portRevision++;

        internal void Changed(Tag id)
        {
            if (amounts.TryGetValue(id, out var entry)) entry.Dirty = true;
        }

        private VaultNetwork OwnerOf(GameObject item)
        {
            if (!Default.Owns(item))
                foreach (var network in networks)
                    if (network.Owns(item)) return network;
            return Default;
        }

        private void CountStacks(Tag id, Supply entry, Tag additionalTag = default)
        {
            entry.Quantities.Clear();
            foreach (var go in Stacks(id))
            {
                if (go == null || (additionalTag.IsValid && !go.HasTag(additionalTag))) continue;
                var item = go.GetComponent<Pickupable>();
                if (item.ReservedAmount > 0 || item.HasTag(GameTags.MarkedForMove)) continue;
                var key = (OwnerOf(go), VaultGerms.Key(item));
                entry.Quantities.TryGetValue(key, out float previous);
                entry.Quantities[key] = previous + item.TotalAmount;
            }
            entry.Dirty = false;
            entry.Visible.Clear();
        }

        internal float SharedAmount(WorldContainer world, Tag id, bool related)
        {
            if (!amounts.TryGetValue(id, out var entry))
            {
                // A planter's pending delivery status also queries the subspecies tag directly.
                if (Stacks(id).Count == 0)
                    return seedTypes.TryGetValue(id, out var seed) ? SeedAmount(world, seed, id, related) : 0;
                amounts.Add(id, entry = new Supply());
            }
            if (entry.Dirty) CountStacks(id, entry);
            if (entry.Revision != portRevision)
            {
                entry.Visible.Clear();
                entry.Revision = portRevision;
            }
            return VisibleAmount(world, id, related, entry);
        }

        internal float SeedAmount(WorldContainer world, Tag id, Tag subspecies, bool related)
        {
            if (!subspecies.IsValid) return SharedAmount(world, id, related);
            if (Stacks(id).Count == 0) return 0;
            var seeds = new Supply();
            CountStacks(id, seeds, subspecies);
            return VisibleAmount(world, id, related, seeds);
        }

        private float VisibleAmount(WorldContainer world, Tag id, bool related, Supply entry)
        {
            int scope = related ? world.ParentWorldId : world.id;
            var cacheKey = (scope, related);
            if (entry.Visible.TryGetValue(cacheKey, out float value)) return value;
            countedQuotas.Clear();
            foreach (var pair in entry.Quantities)
                value += VisibleUnits(pair.Key.Network, pair.Key.Variant, id, pair.Value, scope, related);
            return entry.Visible[cacheKey] = value;
        }

        // Count each finite port quota once across all stacks and germ variants of this prefab.
        private float VisibleUnits(VaultNetwork network, Tag key, Tag id, float amount, int scope, bool related)
        {
            float limit = 0;
            foreach (var port in network.Ports)
            {
                if (!port.Output || port.Kind != VaultKind.Solid || !port.Ready ||
                    (related ? port.GetMyParentWorldId() : port.GetMyWorldId()) != scope) continue;
                if (port.Store.automatable != null && port.Store.automatable.GetAutomationOnly() &&
                    !Assets.IsTagSolidTransferArmConveyable(id)) continue;
                float room = port.Room(key);
                if (room <= 0) continue;
                if (room < float.MaxValue)
                {
                    var rule = port.Rule(key);
                    countedQuotas.TryGetValue(rule, out float used);
                    room = Mathf.Max(0, room - used);
                    countedQuotas[rule] = used + Mathf.Min(room, amount - limit);
                }
                limit += room;
                if (limit >= amount) return amount;
            }
            return limit;
        }
    }

    [HarmonyPatch(typeof(WorldInventory), nameof(WorldInventory.GetTotalAmount))]
    internal static class VaultWorldAmount
    {
        private static void Postfix(WorldInventory __instance, Tag tag, ref float __result)
        {
            if (!Game.IsOnMainThread() || VaultRelatedAmount.Counting || VaultInventory.Live == null) return;
            __result += VaultInventory.Live.SharedAmount(__instance.WorldContainer, tag, false);
        }
    }

    // Vanilla sums the parent asteroid and grounded rockets. Count shared stock just once.
    [HarmonyPatch(typeof(ClusterUtil), nameof(ClusterUtil.GetAmountFromRelatedWorlds))]
    internal static class VaultRelatedAmount
    {
        [System.ThreadStatic] internal static bool Counting;

        private static void Prefix(out bool __state)
        {
            __state = Counting;
            Counting = true;
        }

        private static void Postfix(WorldInventory worldInventory, Tag element, ref float __result)
        {
            if (!Game.IsOnMainThread() || VaultInventory.Live == null) return;
            var origin = worldInventory.WorldContainer;
            float extra = VaultInventory.Live.SharedAmount(origin, element, true);
            if (extra <= 0) return;
            foreach (var world in ClusterManager.Instance.WorldContainers)
                if (world.ParentWorldId == origin.ParentWorldId && world.materialNeeds.TryGetValue(element, out float need))
                    extra -= Mathf.Max(0, need - world.worldInventory.GetTotalAmount(element, false));
            __result += Mathf.Max(0, extra);
        }

        private static void Finalizer(bool __state) => Counting = __state;
    }
}
