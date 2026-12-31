using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection.Emit;
using System.Security.Cryptography;
using HarmonyLib;
using static Ovoni.Mods.EndlessGalaxy.AsteroidPlacement;

namespace Ovoni.Mods.EndlessGalaxy
{
    internal sealed partial class PlanetCatalog
    {
        private readonly Dictionary<WorldContainer, ReleasedSurface> released = new Dictionary<WorldContainer, ReleasedSurface>();
        internal bool IsReleased(WorldContainer world) => world != null && released.ContainsKey(world);

        // The starmap owns the original root. Its physical ID and old grid are available to unrelated planets.
        private sealed class ReleasedSurface
        {
            private const int Version = 1;
            private const int DigestSize = 32;
            internal readonly PlanetRecord Record;
            internal readonly SurfaceSettings Settings;
            internal readonly Grid.VisFlags[] Flags;
            internal readonly float Perimeter;

            internal ReleasedSurface(PlanetRecord record, SurfaceSettings settings, Grid.VisFlags[] flags, float perimeter)
            {
                Record = record;
                Settings = settings;
                Flags = flags;
                Perimeter = perimeter;
            }

            internal byte[] Encode(WorldContainer world)
            {
                using var buffer = new MemoryStream();
                using var writer = new BinaryWriter(buffer);
                writer.Write(Version);
                writer.Write(world.GetComponent<KPrefabID>().InstanceID);
                using var sha = SHA256.Create();
                writer.Write(sha.ComputeHash(Record.snapshot));
                writer.Write(Perimeter);
                foreach (var flag in Flags) writer.Write((byte)flag);
                Settings.Write(writer);
                writer.Write(sha.ComputeHash(buffer.GetBuffer(), 0, (int)buffer.Length));
                return buffer.ToArray();
            }

            internal static ReleasedSurface Decode(WorldContainer world, PlanetRecord record, byte[] data)
            {
                if (data == null || data.Length < 2 * DigestSize + 12 + Size.x * Size.y || record.snapshot == null)
                    throw new InvalidDataException("Missing release data.");
                int length = data.Length - DigestSize;
                using var stream = new MemoryStream(data, 0, length, false);
                using var reader = new BinaryReader(stream);
                if (reader.ReadInt32() != Version) throw new InvalidDataException("Unsupported release version.");
                using var sha = SHA256.Create();
                if (!sha.ComputeHash(data, 0, length).SequenceEqual(data.Skip(length)))
                    throw new InvalidDataException("Release checksum mismatch.");
                if (reader.ReadInt32() != world.GetComponent<KPrefabID>().InstanceID ||
                    !reader.ReadBytes(DigestSize).SequenceEqual(sha.ComputeHash(record.snapshot)))
                    throw new InvalidDataException("Release identity mismatch.");
                float perimeter = reader.ReadSingle();
                if (perimeter != 0 && perimeter != 293) throw new InvalidDataException("Invalid release perimeter.");
                var flags = new Grid.VisFlags[Size.x * Size.y];
                const Grid.VisFlags valid = Grid.VisFlags.Revealed | Grid.VisFlags.PreventFogOfWarReveal |
                    Grid.VisFlags.RenderedByWorld | Grid.VisFlags.AllowPathfinding;
                for (int i = 0; i < flags.Length; i++)
                {
                    flags[i] = (Grid.VisFlags)reader.ReadByte();
                    if ((flags[i] & ~valid) != 0) throw new InvalidDataException("Invalid release visibility.");
                }
                var settings = new SurfaceSettings(reader);
                if (stream.Position != length) throw new InvalidDataException("Trailing release data.");
                return new ReleasedSurface(record, settings, flags, perimeter);
            }

            internal void Verify(WorldContainer world)
            {
                if (!Record.archived || world.id != -1 || world.WorldOffset != Vector2I.zero || world.WorldSize != Vector2I.zero ||
                    world.worldInventory.enabled || world.worldInventory.WorldContainer != world || world.GetChildWorldIds().Count != 0 ||
                    ClusterManager.Instance.WorldContainers.Contains(world) || Flags.Length != Size.x * Size.y)
                    throw new InvalidDataException($"Released planet at {Record.location} still has a physical binding.");
                if (Record.releasedSurface == null || !Encode(world).SequenceEqual(Record.releasedSurface))
                    throw new InvalidDataException("Released surface changed.");
                InventoryEvents.Verify(world.worldInventory, false);
                foreach (var blocker in ArchiveEligibility.RootComponents(world))
                    throw new InvalidDataException($"Released planet at {Record.location}: {blocker.Item1} {blocker.Item2}");
                var root = world.GetComponent<SaveLoadRoot>();
                if (SaveLoader.Instance.saveManager.GetLists().Values.Sum(group => group.Count(item => item == root)) != 1)
                    throw new InvalidDataException($"Invalid released root at {Record.location}.");
            }
        }

        private void LoadReleasedRoots()
        {
            foreach (var world in unboundOnLoad)
            {
                var location = world.GetComponent<AsteroidGridEntity>().Location;
                var record = planets?.SingleOrDefault(item => item != null && item.location == location);
                if (version != CurrentVersion || record == null || !record.archived || record.releasedSurface == null)
                    throw new InvalidDataException($"Missing released planet at {location}.");
                released.Add(world, ReleasedSurface.Decode(world, record, record.releasedSurface));
            }
            unboundOnLoad.Clear();
        }

        // Disable only this inventory's three notification handles. Re-register the native callbacks once on bind.
        private static class InventoryEvents
        {
            private static readonly AccessTools.FieldRef<WorldInventory, Dictionary<Tag, HashSet<Pickupable>>> Inventory =
                AccessTools.FieldRefAccess<WorldInventory, Dictionary<Tag, HashSet<Pickupable>>>("Inventory");
            private static readonly AccessTools.FieldRef<WorldInventory, int> Added =
                AccessTools.FieldRefAccess<WorldInventory, int>("addedFetchableSubscriptionId");
            private static readonly AccessTools.FieldRef<WorldInventory, int> Removed =
                AccessTools.FieldRefAccess<WorldInventory, int>("removedFetchableSubscriptionId");
            private static readonly AccessTools.FieldRef<WorldInventory, int> Day =
                AccessTools.FieldRefAccess<WorldInventory, int>("newDaySubscriptionId");
            private static readonly Action<object, object> OnAdded = Handler("OnAddedFetchableDelegate");
            private static readonly Action<object, object> OnRemoved = Handler("OnRemovedFetchableDelegate");
            private static readonly Action<object, object> OnDay = Handler("OnNewDayDelegate");

            private static Action<object, object> Handler(string name) =>
                (Action<object, object>)AccessTools.Field(typeof(WorldInventory), name).GetValue(null);

            internal static void Verify(WorldInventory inventory, bool bound)
            {
                if (inventory.enabled != bound || (Added(inventory) >= 0) != bound || (Removed(inventory) >= 0) != bound ||
                    (Day(inventory) >= 0) != bound || OnAdded == null || OnRemoved == null || OnDay == null)
                    throw new InvalidDataException("Unexpected planet inventory subscriptions.");
                if (Inventory(inventory).Values.Any(items => items.Count != 0) ||
                    inventory.GetAccessibleAmounts().Values.Any(amount => amount != 0) ||
                    inventory.WorldContainer.materialNeeds.Values.Any(amount => amount != 0))
                    throw new InvalidDataException("Planet inventory still contains items or requests.");
            }

            internal static void Detach(WorldInventory inventory)
            {
                inventory.enabled = false;
                inventory.Unsubscribe(ref Day(inventory));
                inventory.Unsubscribe(Game.Instance.gameObject, ref Added(inventory));
                inventory.Unsubscribe(Game.Instance.gameObject, ref Removed(inventory));
            }

            internal static void Attach(WorldInventory inventory)
            {
                Verify(inventory, false);
                Added(inventory) = inventory.Subscribe(Game.Instance.gameObject, (int)GameHashes.AddedFetchable, OnAdded, inventory);
                Removed(inventory) = inventory.Subscribe(Game.Instance.gameObject, (int)GameHashes.RemovedFetchable, OnRemoved, inventory);
                Day(inventory) = inventory.Subscribe((int)GameHashes.NewDay, OnDay, inventory);
                inventory.enabled = true;
            }
        }

        [HarmonyPatch(typeof(WorldContainer), "OnCleanUp")]
        private static class ReleaseCleanup
        {
            // Retain the native unsubscribe and base cleanup calls. Only skip the old selection slot for our released roots.
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var wipe = AccessTools.Method(typeof(MaterialSelectorSerializer), nameof(MaterialSelectorSerializer.WipeWorldSelectionData));
                var cleanup = AccessTools.Method(typeof(ReleaseCleanup), nameof(Wipe));
                foreach (var instruction in instructions)
                {
                    if (instruction.Calls(wipe))
                    {
                        yield return new CodeInstruction(OpCodes.Ldarg_0).MoveLabelsFrom(instruction);
                        instruction.opcode = OpCodes.Call;
                        instruction.operand = cleanup;
                    }
                    yield return instruction;
                }
            }

            private static void Wipe(MaterialSelectorSerializer serializer, int id, WorldContainer world)
            {
                if (id == -1 && world.HasTag(GeneratedAsteroid.Marker)) return;
                serializer.WipeWorldSelectionData(id);
            }
        }
    }
}
