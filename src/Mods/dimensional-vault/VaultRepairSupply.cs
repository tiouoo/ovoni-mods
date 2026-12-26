using System.Collections.Generic;

namespace Ovoni.Mods.DimensionalVault
{
    internal sealed partial class VaultNetwork
    {
        private readonly List<WorldContainer> repairWorlds = new List<WorldContainer>();

        // A fabricator can request two suits for a repeating recipe. Give each
        // world a chance to start one repair before staging a second there.
        private void SupplyRepairs()
        {
            repairWorlds.Clear();
            foreach (var port in Ports)
            {
                if (!port.Output || port.Kind != VaultKind.Solid || !port.Ready)
                    continue;
                var world = port.GetMyWorld();
                if (world != null && !repairWorlds.Contains(world))
                    repairWorlds.Add(world);
            }
            if (repairWorlds.Count < 2)
                return;

            foreach (var world in repairWorlds)
                foreach (var need in world.materialNeeds)
                {
                    if (need.Value < 1)
                        continue;
                    var prefab = Assets.TryGetPrefab(need.Key);
                    if (prefab == null || prefab.GetComponent<RepairableEquipment>() == null ||
                        HasRepairStock(world, need.Key))
                        continue;
                    SupplyRepair(world, need.Key);
                }
        }

        private static bool CanSupply(VaultSolidPort port, Tag tag) =>
            (port.Store.automatable == null || !port.Store.automatable.GetAutomationOnly() ||
                Assets.IsTagSolidTransferArmConveyable(tag)) && MinionGroupProber.Get().IsReachable(port.Store);

        // WorldInventory's amount cache refreshes one tag at a time. Check actual
        // objects so newly staged equipment counts immediately, once per world.
        private bool HasRepairStock(WorldContainer world, Tag tag, Pickupable except = null)
        {
            var local = world.worldInventory.GetPickupables(tag);
            if (local != null)
                foreach (var item in local)
                    if (item != null && item != except && !(item.storage is VaultStorage) &&
                        !item.HasTag(GameTags.StoredPrivate) && !item.HasTag(GameTags.MarkedForMove) &&
                        item.GetMyWorld() == world && world.worldInventory.IsReachable(item))
                        return true;

            foreach (var port in Ports)
            {
                if (!port.Output || port.Kind != VaultKind.Solid || !port.Ready || port.GetMyWorld() != world ||
                    !CanSupply(port, tag))
                    continue;
                foreach (var go in port.Store.items)
                    if (go != null && go.PrefabID() == tag && (except == null || go != except.gameObject))
                        return true;
            }
            return false;
        }

        private void SupplyRepair(WorldContainer target, Tag tag)
        {
            foreach (var source in Ports)
            {
                // Leave explicit orders and temperature-conditioned offers in place.
                if (!source.Output || source.Kind != VaultKind.Solid || !source.Ready ||
                    !source.FilterMode || source.Link.TargetKelvin != 0)
                    continue;
                var origin = source.GetMyWorld();
                if (origin == target || origin == null)
                    continue;

                foreach (var go in source.Store.items)
                {
                    if (go == null || go.PrefabID() != tag || go.HasTag(GameTags.MarkedForMove))
                        continue;
                    var item = go.GetComponent<Pickupable>();
                    if (item == null || item.ReservedAmount > 0 ||
                        (origin.materialNeeds.TryGetValue(tag, out float need) && need >= 1 &&
                            CanSupply(source, tag) && !HasRepairStock(origin, tag, item)))
                        continue;

                    var key = VaultGerms.Key(item);
                    foreach (var port in Ports)
                    {
                        if (!port.Output || port.Kind != VaultKind.Solid || port.GetMyWorld() != target ||
                            port.Room(key) < item.TotalAmount || !CanSupply(port, tag))
                            continue;
                        // Reject a blocked temperature before moving anything. Offer
                        // recalculates and settles heat only for the chosen station.
                        var element = item.PrimaryElement;
                        if (port.Link.TargetKelvin != 0 && !PlanHeat(port.Link, element.Element,
                            element.Temperature, element.Mass, out _, solid: element))
                            continue;

                        // Pass through private storage to unregister the old pickup
                        // before exposing the very same object in its new world.
                        if (!TransferFrom(source.Store, go))
                            return;
                        if (!port.Offer(item, item.TotalAmount))
                            source.Offer(item, item.TotalAmount);
                        return;
                    }
                }
            }
        }
    }
}
