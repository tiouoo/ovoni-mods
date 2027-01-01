using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Ovoni.Mods.EndlessGalaxy
{
    // Validate all destinations and owners before issuing the first asynchronous destroy or spawn.
    internal sealed class ObjectTransfer
    {
        private readonly WorldContainer world;
        private readonly bool archive;
        private readonly PlanetSnapshot snapshot;
        private readonly Pickupable[] loose;
        private readonly StorageLocker[] lockers;
        private readonly PipeTransfer pipes;
        private readonly (Pickupable item, Tag tag, int heat)[] retiredItems;
        private readonly (BuildingComplete building, Tag tag, int heat)[] retiredBuildings;
        private readonly HashSet<SaveLoadRoot> retiredRoots;

        internal ObjectTransfer(WorldContainer world, bool archive, PlanetSnapshot snapshot)
        {
            this.world = world;
            this.archive = archive;
            this.snapshot = snapshot;
            if (snapshot.Pipes.Length != 0) pipes = new PipeTransfer(world, snapshot.Pipes, archive);
            if (archive)
            {
                loose = LooseItems();
                lockers = Lockers();
                CheckLive();
                retiredItems = Components.Pickupables.GetWorldItems(world.id)
                    .Select(item => (item, item.GetComponent<KPrefabID>().PrefabTag, StackSupport.RegisteredHandle(item))).ToArray();
                retiredBuildings = Components.BuildingCompletes.GetWorldItems(world.id)
                    .Select(b => (b, b.GetComponent<KPrefabID>().PrefabTag, BuildingSupport.RegisteredHandle(b.gameObject))).ToArray();
                retiredRoots = new HashSet<SaveLoadRoot>(retiredItems.Select(entry => entry.item.GetComponent<SaveLoadRoot>()));
                retiredRoots.UnionWith(retiredBuildings.Select(entry => entry.building.GetComponent<SaveLoadRoot>()));
            }
            else
            {
                foreach (var stack in snapshot.Stacks) stack.CheckDestination(world);
                foreach (var locker in snapshot.Lockers) locker.CheckDestination(world);
                loose = new Pickupable[snapshot.Stacks.Length];
                lockers = new StorageLocker[snapshot.Lockers.Length];
            }
        }

        private Pickupable[] LooseItems() => Components.Pickupables.GetWorldItems(world.id)
            .Where(item => item.storage == null).OrderBy(item => item.GetComponent<KPrefabID>().InstanceID).ToArray();

        private StorageLocker[] Lockers() => Components.BuildingCompletes.GetWorldItems(world.id)
            .Select(building => building.GetComponent<StorageLocker>()).Where(locker => locker != null)
            .OrderBy(locker => locker.GetComponent<KPrefabID>().InstanceID).ToArray();

        private void CheckLive()
        {
            if (loose.Length != snapshot.Stacks.Length || lockers.Length != snapshot.Lockers.Length ||
                Components.BuildingCompletes.GetWorldItems(world.id).Count != lockers.Length + snapshot.Pipes.Length ||
                Components.Pickupables.GetWorldItems(world.id).Count != loose.Length + lockers.Length)
                throw new InvalidDataException("Changed surface object count.");
            for (int i = 0; i < loose.Length; i++)
                if (!snapshot.Stacks[i].Matches(world, loose[i]))
                    throw new InvalidDataException($"Changed stack {snapshot.Stacks[i].Id}.");
            for (int i = 0; i < lockers.Length; i++) snapshot.Lockers[i].Verify(world, lockers[i]);
        }

        internal void Begin()
        {
            pipes?.Begin();
            for (int i = 0; i < lockers.Length; i++)
            {
                if (archive) snapshot.Lockers[i].Remove(world, lockers[i]);
                else lockers[i] = snapshot.Lockers[i].Create(world);
            }
            for (int i = 0; i < loose.Length; i++)
            {
                if (archive) Util.KDestroyGameObject(loose[i]);
                else loose[i] = snapshot.Stacks[i].Create(world);
            }
        }

        internal void Verify()
        {
            var blockers = ArchiveEligibility.References(world, allowObjects: !archive);
            if (blockers.Count != 0)
                throw new InvalidDataException($"Surface changed during transfer: {blockers[0].reason} {blockers[0].source}");
            pipes?.Verify();
            if (!archive)
            {
                if (!loose.SequenceEqual(LooseItems()) || !lockers.SequenceEqual(Lockers()))
                    throw new InvalidDataException("Changed surface object owners.");
                for (int i = 0; i < loose.Length; i++) snapshot.Stacks[i].RestoreMotion(loose[i]);
                for (int i = 0; i < lockers.Length; i++) snapshot.Lockers[i].RestoreContents(lockers[i]);
                CheckLive();
                return;
            }
            snapshot.CheckAbsent(new HashSet<int>());
            // Destroyed Unity objects compare equal to null and are skipped by the normal scene scan.
            if (retiredRoots.Overlaps(SaveLoader.Instance.saveManager.GetLists().Values.SelectMany(roots => roots)))
                throw new InvalidDataException("Retained archived save root.");
            foreach (var (item, tag, heat) in retiredItems)
            {
                var inventory = world.worldInventory.GetPickupables(tag);
                if (item != null || StackSupport.HasHeat(heat) ||
                    (inventory != null && inventory.Any(candidate => ReferenceEquals(candidate, item))))
                    throw new InvalidDataException($"Item removal incomplete for {tag}.");
            }
            foreach (var (building, tag, heat) in retiredBuildings)
            {
                if (building != null || BuildingSupport.HasHeat(heat) || BuildingInventory.Instance.GetBuildings(tag)
                    .Any(candidate => ReferenceEquals(candidate, building)))
                    throw new InvalidDataException($"Building removal incomplete for {tag}.");
            }
        }
    }
}
