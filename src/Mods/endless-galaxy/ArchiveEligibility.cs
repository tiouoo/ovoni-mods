using System;
using System.Collections.Generic;
using System.IO;

namespace Ovoni.Mods.EndlessGalaxy
{
    internal enum ArchiveBlock
    {
        MissingWorld,
        Home,
        Interior,
        Original,
        InvalidBinding,
        Current,
        Resident,
        StoredResident,
        ChildWorld,
        Docked,
        Orbit,
        Destination,
        ReturnRoute,
        Inbound,
        LinkedPad,
        UnresolvedRocket,
        Payload,
        DeliveryTarget,
        TeleportLink,
        WarpDevice,
        MoveOrder,
        PendingChore,
        FetchOrder,
        InvalidRoot,
        UnknownComponent,
        UnknownMachine,
        ActiveSeason,
        ActiveAlert,
        UnsupportedObject,
        Busy,
        WrongState,
        Cancelled,
        InvalidSnapshot
    }

    internal static partial class ArchiveEligibility
    {
        internal static IReadOnlyList<(ArchiveBlock reason, string source)> Check(WorldContainer world)
        {
            if (!Game.IsOnMainThread()) throw new InvalidOperationException("Main thread required.");
            var manager = ClusterManager.Instance;
            if (world == null || manager == null || manager.GetWorld(world.id) != world)
                return new[] { (ArchiveBlock.MissingWorld, "WorldContainer") };
            string label = $"world={world.id}";
            if (world.IsStartWorld) return new[] { (ArchiveBlock.Home, label) };
            if (world.IsModuleInterior) return new[] { (ArchiveBlock.Interior, label) };
            if (!world.HasTag(GeneratedAsteroid.Marker)) return new[] { (ArchiveBlock.Original, label) };

            var catalog = PlanetCatalog.Current;
            if (catalog == null) return new[] { (ArchiveBlock.InvalidBinding, label) };
            try
            {
                catalog.ValidateBindings();
            }
            catch (InvalidDataException failure)
            {
                return new[] { (ArchiveBlock.InvalidBinding, failure.Message) };
            }
            return References(world, catalog.IsFrozen(world) ? null : new List<Pickupable>());
        }

        internal static IReadOnlyList<(ArchiveBlock reason, string source)> References(WorldContainer world,
            List<Pickupable> accepted = null)
        {
            var blockers = new List<(ArchiveBlock, string)>();
            blockers.AddRange(WorldReferences(world));
            blockers.AddRange(TransportReferences(world));
            blockers.AddRange(TaskReferences(world));
            blockers.AddRange(ObjectReferences(world, accepted));
            return blockers;
        }

        private static IEnumerable<(ArchiveBlock, string)> WorldReferences(WorldContainer world)
        {
            var manager = ClusterManager.Instance;
            var entity = world.GetComponent<AsteroidGridEntity>();
            if (manager.activeWorld == world) yield return (ArchiveBlock.Current, $"world={world.id}");
            foreach (var person in Components.LiveMinionIdentities.GetWorldItems(world.id))
                yield return (ArchiveBlock.Resident, Describe(person));
            foreach (var stored in Components.StoredMinionIdentities.GetWorldItems(world.id))
                yield return (ArchiveBlock.StoredResident, Describe(stored));
            foreach (var storage in Components.MinionStorages.GetWorldItems(world.id))
                if (storage.GetStoredMinionInfo().Count > 0) yield return (ArchiveBlock.StoredResident, Describe(storage));
            foreach (var child in manager.WorldContainers)
                if (child != world && child.ParentWorldId == world.id) yield return (ArchiveBlock.ChildWorld, $"world={child.id}");
            foreach (var pad in Components.LaunchPads.GetWorldItems(world.id))
                if (pad.HasRocket()) yield return (ArchiveBlock.Docked, Describe(pad));

            foreach (var craft in Components.Clustercrafts.Items)
            {
                var modules = craft.ModuleInterface;
                var selector = modules == null ? null : modules.GetClusterDestinationSelector();
                if (selector == null)
                {
                    yield return (ArchiveBlock.UnresolvedRocket, Describe(craft));
                    continue;
                }
                if (craft.Location == entity.Location || craft.GetOrbitAsteroid() == entity)
                    yield return (craft.Status == Clustercraft.CraftStatus.Grounded ? ArchiveBlock.Docked : ArchiveBlock.Orbit,
                        Describe(craft));
                if (craft.Destination == entity.Location)
                    yield return (craft.Status == Clustercraft.CraftStatus.Grounded ? ArchiveBlock.Destination : ArchiveBlock.Inbound,
                        Describe(craft));
                // A repeat trip assigns the previous location without going through SetDestination.
                if (selector.PreviousDestination == entity.Location && (selector.Repeat || craft.Status != Clustercraft.CraftStatus.Grounded))
                    yield return (ArchiveBlock.ReturnRoute, Describe(craft));
                // The selector remembers pads for other destinations after the route changes.
                var linked = selector.GetDestinationPad(entity.Location);
                if (linked != null) yield return (ArchiveBlock.LinkedPad, $"{Describe(craft)} -> {Describe(linked)}");
            }
        }

        private static string Describe(KMonoBehaviour item)
        {
            var prefab = item.GetComponent<KPrefabID>();
            return prefab == null ? item.name : $"{prefab.PrefabTag}#{prefab.InstanceID}";
        }
    }
}
