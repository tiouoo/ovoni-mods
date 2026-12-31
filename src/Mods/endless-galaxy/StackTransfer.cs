using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Ovoni.Mods.EndlessGalaxy
{
    // Run preflight for the entire surface before issuing the first asynchronous destroy or spawn.
    internal sealed class StackTransfer
    {
        private readonly WorldContainer world;
        private readonly bool archive;
        private readonly ArchivedStack[] stacks;
        private readonly Pickupable[] items;
        private readonly int[] handles;
        private readonly Tag[] tags;

        internal StackTransfer(WorldContainer world, bool archive, ArchivedStack[] stacks)
        {
            this.world = world;
            this.archive = archive;
            this.stacks = stacks;
            if (archive)
            {
                items = Ordered(Components.Pickupables.GetWorldItems(world.id));
                CheckItems(items);
                handles = items.Select(StackSupport.RegisteredHandle).ToArray();
                tags = items.Select(item => item.GetComponent<KPrefabID>().PrefabTag).ToArray();
            }
            else
            {
                foreach (var stack in stacks) stack.CheckDestination(world);
                items = new Pickupable[stacks.Length];
            }
        }

        private static Pickupable[] Ordered(IEnumerable<Pickupable> items) =>
            items.OrderBy(item => item.GetComponent<KPrefabID>().InstanceID).ToArray();

        private void CheckItems(Pickupable[] actual)
        {
            if (actual.Length != stacks.Length) throw new InvalidDataException("Changed stack count.");
            for (int i = 0; i < stacks.Length; i++)
                if (actual[i] != items[i] || !stacks[i].Matches(world, actual[i]))
                    throw new InvalidDataException($"Changed stack {stacks[i].Id}.");
        }

        internal void Begin()
        {
            for (int i = 0; i < stacks.Length; i++)
            {
                if (archive) Util.KDestroyGameObject(items[i]);
                else items[i] = stacks[i].Create(world);
            }
        }

        internal void Verify()
        {
            var accepted = archive ? null : new List<Pickupable>();
            var blockers = ArchiveEligibility.References(world, accepted);
            if (blockers.Count != 0)
                throw new InvalidDataException($"Surface changed during transfer: {blockers[0].reason} {blockers[0].source}");
            if (!archive)
            {
                for (int i = 0; i < items.Length; i++) stacks[i].RestoreMotion(items[i]);
                CheckItems(Ordered(accepted));
                return;
            }
            for (int i = 0; i < items.Length; i++)
            {
                var stack = stacks[i];
                stack.CheckAbsent();
                var inventory = world.worldInventory.GetPickupables(tags[i]);
                if (items[i] != null || StackSupport.HasHeat(handles[i]) ||
                    (inventory != null && inventory.Any(item => ReferenceEquals(item, items[i]))))
                    throw new InvalidDataException($"Stack removal incomplete {stack.Id}.");
            }
        }
    }
}
