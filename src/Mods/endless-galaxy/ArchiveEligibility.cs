using System.Collections.Generic;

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
        UnsupportedObject
    }

    internal static partial class ArchiveEligibility
    {
        internal static IEnumerable<(ArchiveBlock reason, string source)> WorldReferences(WorldContainer world)
        {
            var manager = ClusterManager.Instance;
            if (world == null || manager.GetWorld(world.id) != world)
            {
                yield return (ArchiveBlock.MissingWorld, "WorldContainer");
                yield break;
            }
            string label = $"world={world.id}";
            if (world.IsStartWorld || world.IsModuleInterior || !world.HasTag(GeneratedAsteroid.Marker))
            {
                if (world.IsStartWorld) yield return (ArchiveBlock.Home, label);
                else if (world.IsModuleInterior) yield return (ArchiveBlock.Interior, label);
                else yield return (ArchiveBlock.Original, label);
                yield break;
            }

            var catalog = PlanetCatalog.Current;
            var record = catalog.LoadError == null ? catalog.Find(world) : null;
            var entity = world.GetComponent<AsteroidGridEntity>();
            if (record == null || entity == null || record.location != entity.Location ||
                ClusterGrid.Instance.GetAsteroidAtCell(record.location) != entity || world.ParentWorldId != world.id)
            {
                yield return (ArchiveBlock.InvalidBinding, catalog.LoadError ?? label);
                yield break;
            }
            if (manager.activeWorld == world) yield return (ArchiveBlock.Current, label);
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
                if (craft.Location == record.location || craft.GetOrbitAsteroid() == entity)
                    yield return (craft.Status == Clustercraft.CraftStatus.Grounded ? ArchiveBlock.Docked : ArchiveBlock.Orbit,
                        Describe(craft));
                if (craft.Destination == record.location)
                    yield return (craft.Status == Clustercraft.CraftStatus.Grounded ? ArchiveBlock.Destination : ArchiveBlock.Inbound,
                        Describe(craft));
                // The selector remembers pads for other destinations after the route changes.
                var linked = selector.GetDestinationPad(record.location);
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
