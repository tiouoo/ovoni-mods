using System.IO;
using UnityEngine;

namespace Ovoni.Mods.EndlessGalaxy
{
    // The game's component deserialization directory is discarded on save. Store the supported fields directly.
    internal sealed class ArchivedStack
    {
        internal readonly int Id;
        private readonly Vector2 local;
        private readonly TerrainCell material;
        private readonly string disease;
        private readonly int count;
        private readonly int priority;
        private readonly bool falling;
        private readonly Vector2 velocity;
        private readonly float elapsed;

        internal ArchivedStack(WorldContainer world, Pickupable item)
        {
            StackSupport.Check(world, item);
            Id = item.GetComponent<KPrefabID>().InstanceID;
            var position = item.transform.position;
            if (position.z != Grid.GetLayerZ(Grid.SceneLayer.Ore) || !item.transform.rotation.Equals(Quaternion.identity) ||
                !item.transform.localScale.Equals(Vector3.one))
                throw new InvalidDataException("Unsupported stack transform.");
            local = new Vector2(position.x - world.WorldOffset.x, position.y - world.WorldOffset.y);
            var element = item.GetComponent<PrimaryElement>();
            material = new TerrainCell(element.ElementID, element.Mass, element.Temperature);
            byte index = element.DiseaseIdx;
            if (index != byte.MaxValue && index >= Db.Get().Diseases.Count)
                throw new InvalidDataException("Unknown stack disease.");
            disease = index == byte.MaxValue ? string.Empty : Db.Get().Diseases.resources[index].Id;
            count = element.DiseaseCount;
            var setting = item.GetComponent<Prioritizable>().GetMasterPriority();
            if (setting.priority_class != PriorityScreen.PriorityClass.basic)
                throw new InvalidDataException("Unsupported stack priority.");
            priority = setting.priority_value;
            var handle = GameComps.Gravities.GetHandle(item.gameObject);
            falling = handle.IsValid();
            if (falling)
            {
                var motion = GameComps.Gravities.GetData(handle);
                if (motion.transform != item.transform || motion.onLanded?.Method.DeclaringType != typeof(FallerComponents))
                    throw new InvalidDataException("Unsupported stack movement.");
                velocity = motion.velocity;
                elapsed = motion.elapsedTime;
            }
            StackSupport.CheckTags(item.GetComponent<KPrefabID>(), Validate());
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
            writer.Write(falling);
            if (falling)
            {
                writer.Write(velocity.x);
                writer.Write(velocity.y);
                writer.Write(elapsed);
            }
        }

        internal ArchivedStack(BinaryReader reader)
        {
            Id = reader.ReadInt32();
            local = new Vector2(reader.ReadSingle(), reader.ReadSingle());
            material = new TerrainCell((SimHashes)reader.ReadInt32(), reader.ReadSingle(), reader.ReadSingle());
            disease = reader.ReadString();
            count = reader.ReadInt32();
            priority = reader.ReadInt32();
            byte moving = reader.ReadByte();
            if (moving > 1) throw new InvalidDataException($"Invalid stack motion {Id}.");
            falling = moving == 1;
            if (falling)
            {
                velocity = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                elapsed = reader.ReadSingle();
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
            if (Id < 0 || Id >= KPrefabID.NextUniqueID || !(local.x >= 0 && local.x < LocalTerrain.Width &&
                local.y >= 0 && local.y < LocalTerrain.Height) || priority < 1 || priority > 9 ||
                !(velocity.sqrMagnitude < float.PositiveInfinity && elapsed >= 0 && elapsed < float.PositiveInfinity))
                throw new InvalidDataException($"Invalid stack identity or position {Id}.");
            if (!ElementLoader.elementTable.TryGetValue((int)material.Element, out var element) || element == null ||
                element.id != material.Element || element.disabled || !element.IsSolid || element.idx >= ElementLoader.elements.Count ||
                ElementLoader.elements[element.idx] != element || !(material.Mass > 0 && material.Mass <= PrimaryElement.MAX_MASS &&
                material.Temperature > 0 && material.Temperature <= 10000))
                throw new InvalidDataException($"Invalid stack material {Id}.");
            byte index = DiseaseIndex;
            if (disease.Length == 0 ? count != 0 : count <= 0 || index == byte.MaxValue || Db.Get().Diseases.resources[index].Id != disease)
                throw new InvalidDataException($"Invalid stack disease {Id}.");
            return Prefab();
        }

        internal int LocalCell => (int)local.y * LocalTerrain.Width + (int)local.x;

        internal bool Matches(WorldContainer world, Pickupable item)
        {
            var actual = new ArchivedStack(world, item);
            return Id == actual.Id && local.Equals(actual.local) && material.Equals(actual.material) &&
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
            if (position.x - world.WorldOffset.x != local.x || position.y - world.WorldOffset.y != local.y)
                throw new InvalidDataException($"Stack position lost precision {Id}.");
        }

        internal Pickupable Create(WorldContainer world)
        {
            CheckDestination(world);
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
            return obj.GetComponent<Pickupable>();
        }

        // Pickupable.OnSpawn creates the faller. Apply its saved progress while the simulation is still paused.
        internal void RestoreMotion(Pickupable item)
        {
            var handle = GameComps.Gravities.GetHandle(item.gameObject);
            if (handle.IsValid() != falling) throw new InvalidDataException($"Changed stack support {Id}.");
            if (!falling) return;
            var motion = GameComps.Gravities.GetData(handle);
            motion.velocity = velocity;
            motion.elapsedTime = elapsed;
            GameComps.Gravities.SetData(handle, motion);
        }
    }
}
