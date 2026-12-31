using System.Collections.Generic;
using TUNING;

namespace Ovoni.Mods.EndlessGalaxy
{
    internal static partial class ArchiveEligibility
    {
        internal static IEnumerable<(ArchiveBlock reason, string source)> TransportReferences(WorldContainer world)
        {
            var location = world.GetComponent<AsteroidGridEntity>().Location;
            var nav = Pathfinding.Instance.GetNavGrid(DUPLICANTSTATS.STANDARD.BaseStats.NAV_GRID_NAME);
            foreach (var link in nav.teleportTransitions)
            {
                if (InWorld(link.Key, world) || InWorld(link.Value, world))
                    yield return (ArchiveBlock.TeleportLink, $"cell={link.Key} -> {link.Value}");
            }
            foreach (var teleporter in Components.Teleporters.Items)
            {
                var target = teleporter.teleportTarget.Get();
                if (teleporter.GetMyWorldId() == world.id || (target != null && target.GetMyWorldId() == world.id))
                    yield return (ArchiveBlock.TeleportLink, Describe(teleporter));
            }

            // A payload stores the runtime world ID separately from its cluster destination.
            foreach (var traveler in Components.ClusterTravelers.Items)
            {
                if (traveler.GetComponent<Clustercraft>() != null) continue;
                var payload = traveler.GetSMI<RailGunPayload.StatesInstance>();
                var lander = traveler.GetSMI<TravellingCargoLander.StatesInstance>();
                var selector = traveler.GetComponent<ClusterDestinationSelector>();
                if ((payload != null && payload.sm.destinationWorld.Get(payload) == world.id) ||
                    (lander != null && lander.sm.destinationWorld.Get(lander) == world.id) ||
                    traveler.CurrentLocation == location || (selector != null && selector.GetDestination() == location))
                    yield return (ArchiveBlock.Payload, Describe(traveler));
            }

            // Warp devices discover partners dynamically. Querying them may spawn a missing partner.
            foreach (var group in SaveLoader.Instance.saveManager.GetLists().Values)
            foreach (var root in group)
            {
                if (root.GetMyWorldId() == world.id && (root.GetComponent<WarpPortal>() != null ||
                    root.GetComponent<WarpReceiver>() != null || root.GetComponent<WarpConduitSender>() != null ||
                    root.GetComponent<WarpConduitReceiver>() != null))
                    yield return (ArchiveBlock.WarpDevice, Describe(root));
                var selector = root.GetComponent<ClusterDestinationSelector>();
                if (selector != null && selector.GetComponent<ClusterTraveler>() == null && selector.GetDestination() == location)
                    yield return (ArchiveBlock.DeliveryTarget, Describe(root));
            }
        }

        private static bool InWorld(int cell, WorldContainer world) => Grid.IsValidCell(cell) && Grid.WorldIdx[cell] == world.id;
    }
}
