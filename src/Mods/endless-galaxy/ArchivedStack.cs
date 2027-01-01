using System.IO;
using UnityEngine;

namespace Ovoni.Mods.EndlessGalaxy
{
    // The game's component deserialization directory is discarded on save. Store the supported fields directly.
    internal sealed class ArchivedStack
    {
        private const byte Falling = 1;
        private const byte Used = 2;
        private const int SizeShift = 2;
        private const byte SizeMask = 3 << SizeShift;
        internal readonly int Id;
        private readonly int pickupUses;
        private readonly byte sizeOverride;
        internal bool HasPickupHistory => pickupUses > 0;
        internal bool RequiresVersion3 => HasPickupHistory || sizeOverride != 0;
        private readonly Vector2 local;
        private readonly TerrainCell material;
        private readonly string disease;
        private readonly int count;
        private readonly int priority;
        private readonly bool falling;
        private readonly Vector2 velocity;
        private readonly float elapsed;

        internal float Mass => material.Mass;
        internal Tag ElementTag => material.Element.CreateTag();

        internal ArchivedStack(WorldContainer world, Pickupable item, Storage storage = null)
        {
            StackSupport.Check(world, item, storage);
            Id = item.GetComponent<KPrefabID>().InstanceID;
            pickupUses = StackSupport.Uses(item);
            var position = item.transform.position;
            if (position.z != Grid.GetLayerZ(Grid.SceneLayer.Ore) || !item.transform.rotation.Equals(Quaternion.identity) ||
                !item.transform.localScale.Equals(Vector3.one))
                throw new InvalidDataException("Unsupported stack transform.");
            local = new Vector2(position.x - world.WorldOffset.x, position.y - world.WorldOffset.y);
            var element = item.GetComponent<PrimaryElement>();
            material = new TerrainCell(element.ElementID, element.Mass, element.Temperature);
            sizeOverride = OreSize.Capture(item, element.Mass);
            byte index = element.DiseaseIdx;
            if (index != byte.MaxValue && index >= Db.Get().Diseases.Count)
                throw new InvalidDataException("Unknown stack disease.");
            disease = index == byte.MaxValue ? string.Empty : Db.Get().Diseases.resources[index].Id;
            count = element.DiseaseCount;
            var setting = item.GetComponent<Prioritizable>().GetMasterPriority();
            if (setting.priority_class != PriorityScreen.PriorityClass.basic)
                throw new InvalidDataException("Unsupported stack priority.");
            priority = setting.priority_value;
            falling = GameComps.Gravities.Has(item.gameObject);
            if (falling)
            {
                var motion = Motion(item);
                velocity = motion.velocity;
                elapsed = motion.elapsedTime;
            }
            else if (storage == null) CheckSupport(position);
            StackSupport.CheckTags(item.GetComponent<KPrefabID>(), Validate(), storage != null);
        }

        internal void Write(BinaryWriter writer)
        {
            writer.Write(Id);
            writer.Write(local.x);
            writer.Write(local.y);
            writer.Write((int)material.Element);
            writer.Write(material.Mass);
            writer.Write(material.Temperature);
            writer.Write(disease);
            writer.Write(count);
            writer.Write(priority);
            // Version 2 only used the low bit. Untouched stacks keep their original bytes.
            int flags = sizeOverride << SizeShift;
            if (falling) flags |= Falling;
            if (HasPickupHistory) flags |= Used;
            writer.Write((byte)flags);
            if (falling)
            {
                writer.Write(velocity.x);
                writer.Write(velocity.y);
                writer.Write(elapsed);
            }
            if (HasPickupHistory) writer.Write(pickupUses);
        }

        internal ArchivedStack(BinaryReader reader, bool extended)
        {
            Id = reader.ReadInt32();
            local = new Vector2(reader.ReadSingle(), reader.ReadSingle());
            material = new TerrainCell((SimHashes)reader.ReadInt32(), reader.ReadSingle(), reader.ReadSingle());
            disease = reader.ReadString();
            count = reader.ReadInt32();
            priority = reader.ReadInt32();
            byte flags = reader.ReadByte();
            int allowed = extended ? Falling | Used | SizeMask : Falling;
            if ((flags & ~allowed) != 0) throw new InvalidDataException($"Invalid stack motion {Id}.");
            falling = (flags & Falling) != 0;
            sizeOverride = (byte)(flags >> SizeShift);
            if (falling)
            {
                velocity = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                elapsed = reader.ReadSingle();
            }
            if ((flags & Used) != 0)
            {
                pickupUses = reader.ReadInt32();
                if (pickupUses == 0) throw new InvalidDataException($"Empty stack history {Id}.");
            }
            Validate();
        }

        private byte DiseaseIndex => disease.Length == 0 ? byte.MaxValue : Db.Get().Diseases.GetIndex(new HashedString(disease));

        private GameObject Prefab()
        {
            var tag = material.Element.CreateTag();
            var prefab = SaveLoader.Instance.saveManager.GetPrefab(tag);
            if (prefab == null || prefab.activeSelf) throw new InvalidDataException($"Missing stack prefab {tag}.");
            StackSupport.CheckComponents(prefab);
            if (prefab.GetComponent<KPrefabID>().PrefabTag != tag || prefab.GetComponent<PrimaryElement>().ElementID != material.Element)
                throw new InvalidDataException($"Changed stack prefab {tag}.");
            return prefab;
        }

        private GameObject Validate()
        {
            if (pickupUses < 0 || pickupUses == int.MaxValue)
                throw new InvalidDataException($"Invalid stack history {Id}.");
            if (Id < 0 || Id >= KPrefabID.NextUniqueID || !(local.x >= 0 && local.x < LocalTerrain.Width &&
                local.y >= 0 && local.y < LocalTerrain.Height) || priority < 1 || priority > 9 ||
                !(velocity.sqrMagnitude < float.PositiveInfinity && elapsed >= 0 && elapsed < float.PositiveInfinity))
                throw new InvalidDataException($"Invalid stack identity or position {Id}.");
            if (!ElementLoader.elementTable.TryGetValue((int)material.Element, out var element) || element == null ||
                element.id != material.Element || element.disabled || !element.IsSolid || element.idx >= ElementLoader.elements.Count ||
                ElementLoader.elements[element.idx] != element || !(material.Mass > 0 && material.Mass <= PrimaryElement.MAX_MASS &&
                material.Temperature > 0 && material.Temperature <= 10000))
                throw new InvalidDataException($"Invalid stack material {Id}.");
            OreSize.Radius(sizeOverride, material.Mass);
            byte index = DiseaseIndex;
            if (disease.Length == 0 ? count != 0 : count <= 0 || index == byte.MaxValue || Db.Get().Diseases.resources[index].Id != disease)
                throw new InvalidDataException($"Invalid stack disease {Id}.");
            return Prefab();
        }

        internal int CheckCell(ArchivedCell[] cells)
        {
            // Grid applies its own vertical offset, including to items just below a cell edge.
            var xy = Grid.PosToXY(local);
            int index = xy.y * LocalTerrain.Width + xy.x;
            if (index >= cells.Length || ElementLoader.elementTable[(int)cells[index].Material.Element].IsSolid)
                throw new InvalidDataException($"Invalid stack cell {Id}.");
            if (!falling && (xy.y == 0 || !TouchesFloor(local) ||
                !ElementLoader.elementTable[(int)cells[index - LocalTerrain.Width].Material.Element].IsSolid))
                throw new InvalidDataException($"Missing stack floor {Id}.");
            return index;
        }

        internal bool AllowedBy(Storage storage)
        {
            var tags = StackSupport.PrefabTags(Prefab().GetComponent<KPrefabID>());
            return storage.storageFilters.Contains(ElementTag) || tags.Overlaps(storage.storageFilters);
        }

        internal void CheckStoredAt(int index)
        {
            if (falling || local.x != index % LocalTerrain.Width + 0.5f || local.y != index / LocalTerrain.Width + 0.5f)
                throw new InvalidDataException($"Invalid stored stack position {Id}.");
        }

        internal bool Matches(WorldContainer world, Pickupable item) => Matches(new ArchivedStack(world, item));

        internal bool Matches(ArchivedStack actual)
        {
            return Id == actual.Id && pickupUses == actual.pickupUses && sizeOverride == actual.sizeOverride &&
                local.Equals(actual.local) && material.Equals(actual.material) &&
                disease == actual.disease && count == actual.count && priority == actual.priority &&
                falling == actual.falling && velocity.Equals(actual.velocity) && elapsed == actual.elapsed;
        }

        private Vector3 Position(WorldContainer world) => new Vector3(world.WorldOffset.x + local.x,
            world.WorldOffset.y + local.y, Grid.GetLayerZ(Grid.SceneLayer.Ore));

        internal void CheckAbsent()
        {
            if (!ReferenceEquals(KPrefabIDTracker.Get().GetInstance(Id), null))
                throw new InvalidDataException($"Occupied stack ID {Id}.");
        }

        internal void CheckDestination(WorldContainer world)
        {
            CheckAbsent();
            var position = Position(world);
            int cell = Grid.PosToCell(position);
            if (!Grid.IsValidCell(cell) || Grid.WorldIdx[cell] != world.id || Grid.Solid[cell] ||
                Grid.Objects[cell, (int)ObjectLayer.Pickupables] != null)
                throw new InvalidDataException($"Invalid stack destination {Id}.");
            if (!falling) CheckSupport(position);
            if (position.x - world.WorldOffset.x != local.x || position.y - world.WorldOffset.y != local.y)
                throw new InvalidDataException($"Stack position lost precision {Id}.");
        }

        internal Pickupable Create(WorldContainer world)
        {
            CheckDestination(world);
            return Spawn(world);
        }

        // Native storage loads nested save roots before the building's OnSpawn and skips merging stacks.
        internal void CreateStored(WorldContainer world, Storage storage)
        {
            CheckAbsent();
            var item = Spawn(world);
            item.GetComponent<KBatchedAnimController>().enabled = false;
            item.GetComponent<SaveLoadRoot>().SetRegistered(false);
            var result = storage.Store(item.gameObject, hide_popups: true, block_events: true,
                do_disease_transfer: false, is_deserializing: true);
            if (result != item.gameObject) throw new InvalidDataException($"Lost stored stack {Id}.");
            item.OnStore(storage);
        }

        internal void RestoreStoredSize(Pickupable item) => OreSize.Restore(item, sizeOverride);

        private Pickupable Spawn(WorldContainer world)
        {
            var obj = Util.KInstantiate(Validate(), Position(world), Quaternion.identity, initialize_id: false);
            var identity = obj.GetComponent<KPrefabID>();
            identity.InstanceID = Id;
            KPrefabIDTracker.Get().Register(identity);
            var element = obj.GetComponent<PrimaryElement>();
            element.Mass = material.Mass;
            element.Temperature = material.Temperature;
            obj.SetActive(true);
            element.AddDisease(DiseaseIndex, count, "Restored stack");
            obj.GetComponent<Prioritizable>().SetMasterPriority(new PrioritySetting(PriorityScreen.PriorityClass.basic, priority));
            var item = obj.GetComponent<Pickupable>();
            StackSupport.Uses(item) = pickupUses;
            return item;
        }

        private static GravityComponent Motion(Pickupable item)
        {
            var motion = GameComps.Gravities.GetData(GameComps.Gravities.GetHandle(item.gameObject));
            if (motion.transform != item.transform || motion.onLanded?.Method.DeclaringType != typeof(FallerComponents))
                throw new InvalidDataException("Unsupported stack movement.");
            return motion;
        }

        private bool TouchesFloor(Vector2 position)
        {
            // Match FallerComponents.OnPrefabInit, including the native conversion to a cell.
            int below = Grid.CellBelow(Grid.PosToCell(position));
            position.y = position.y - OreSize.Radius(sizeOverride, material.Mass) - 0.07f;
            return Grid.PosToCell(position) == below;
        }

        private void CheckSupport(Vector3 position)
        {
            int cell = Grid.PosToCell(position);
            int below = Grid.CellBelow(cell);
            if (!Grid.IsValidCell(below) || Grid.WorldIdx[below] != Grid.WorldIdx[cell] || !Grid.Solid[below] ||
                !TouchesFloor(position))
                throw new InvalidDataException($"Changed stack support {Id}.");
        }

        internal void RestoreMotion(Pickupable item)
        {
            OreSize.Restore(item, sizeOverride);
            if (!falling)
            {
                CheckSupport(item.transform.position);
                // A fresh stack can enter gravity before its collider reaches the saved size.
                // The native callback removes gravity and reinstates the solid-change listener.
                if (GameComps.Gravities.Has(item.gameObject)) Motion(item).onLanded(item.transform);
                return;
            }
            // A moving stack within the floor tolerance can spawn at rest. Reattach the original faller callback.
            if (!GameComps.Gravities.Has(item.gameObject)) StackSupport.AddGravity(item.transform, velocity);
            var motion = Motion(item);
            motion.extents = GravityComponent.GetExtents(motion.collider2D);
            motion.velocity = velocity;
            motion.elapsedTime = elapsed;
            GameComps.Gravities.SetData(GameComps.Gravities.GetHandle(item.gameObject), motion);
        }
    }
}
