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

        private void CountStacks(Tag id, Supply entry)
        {
            entry.Quantities.Clear();
            foreach (var go in Stacks(id))
            {
                if (go == null) continue;
                var item = go.GetComponent<Pickupable>();
                if (item.ReservedAmount > 0 || item.HasTag(GameTags.MarkedForMove)) continue;
                var network = Default;
                if (!Default.Owns(go))
                    foreach (var candidate in networks)
                        if (candidate.Owns(go))
                        {
                            network = candidate;
                            break;
                        }
                var key = (network, VaultGerms.Key(item));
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
                if (Stacks(id).Count == 0) return 0;
                amounts.Add(id, entry = new Supply());
            }
            if (entry.Dirty) CountStacks(id, entry);
            if (entry.Revision != portRevision)
            {
                entry.Visible.Clear();
                entry.Revision = portRevision;
            }
            int scope = related ? world.ParentWorldId : world.id;
            var cacheKey = (scope, related);
            if (entry.Visible.TryGetValue(cacheKey, out float value)) return value;
            countedQuotas.Clear();
            foreach (var pair in entry.Quantities)
            {
                float limit = 0;
                foreach (var port in pair.Key.Network.Ports)
                {
                    if (!port.Output || port.Kind != VaultKind.Solid || !port.Ready ||
                        (related ? port.GetMyParentWorldId() : port.GetMyWorldId()) != scope) continue;
                    if (port.Store.automatable != null && port.Store.automatable.GetAutomationOnly() &&
                        !Assets.IsTagSolidTransferArmConveyable(id)) continue;
                    float room = port.Room(pair.Key.Variant);
                    if (room <= 0) continue;
                    // Legacy ports can share one finite quota across several germ variants.
                    if (entry.Quantities.Count > 1 && room < float.MaxValue)
                    {
                        var rule = port.Rule(pair.Key.Variant);
                        countedQuotas.TryGetValue(rule, out float used);
                        room = Mathf.Max(0, room - used);
                        countedQuotas[rule] = used + Mathf.Min(room, pair.Value - limit);
                    }
                    limit += room;
                    if (limit >= pair.Value) break;
                }
                value += Mathf.Min(pair.Value, limit);
            }
            return entry.Visible[cacheKey] = value;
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
