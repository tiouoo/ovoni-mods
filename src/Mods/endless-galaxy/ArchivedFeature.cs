using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Ovoni.Mods.EndlessGalaxy
{
    // These placed entities share the building layer, but have their own temperature handles and save roots.
    internal sealed class ArchivedFeature
    {
        internal const string PlantTag = BasicSingleHarvestPlantConfig.ID;
        internal const string SpringTag = GeyserGenericConfig.ID + "_" + GeyserGenericConfig.HotWater;
        private const int Width = LocalTerrain.Width;
        internal readonly int Id;
        internal readonly int Index;
        private readonly int priority;
        private readonly float temperature;
        private readonly byte extensions;
        private readonly ArchivedPlant plant;
        private readonly ArchivedGeyser spring;
        private bool IsPlant => plant != null;
        internal Tag Tag => IsPlant ? PlantTag : SpringTag;

        internal static bool Supported(Tag tag) => tag == PlantTag || tag == SpringTag;

        internal ArchivedFeature(WorldContainer world, KPrefabID id)
        {
            if (id == null || !Supported(id.PrefabTag) || !id.isSpawned || !id.isActiveAndEnabled || id.pendingDestruction ||
                id.conflicted || StackSupport.SavedTags(id).Count != 0 || id.GetSaveLoadTag() != id.PrefabTag ||
                KPrefabIDTracker.Get().GetInstance(id.InstanceID) != id || id.GetMyWorldId() != world.id ||
                !world.ContainsPoint(id.transform.position)) throw new InvalidDataException("Invalid feature identity.");
            bool crop = id.PrefabTag == PlantTag;
            extensions = FeatureComponents.Check(id.gameObject, crop, false);
            Id = id.InstanceID;
            int cell = Grid.PosToCell(id);
            var position = Grid.CellToXY(cell);
            Index = (position.y - world.WorldOffset.y) * Width + position.x - world.WorldOffset.x;
            var transform = id.transform;
            var root = id.GetComponent<SaveLoadRoot>();
            if (transform.parent != null || !transform.rotation.Equals(Quaternion.identity) || !transform.localScale.Equals(Vector3.one) ||
                !transform.position.Equals(Grid.CellToPosCBC(cell, Grid.SceneLayer.BuildingBack)) || !BuildingSupport.IsRegistered(root) ||
                !root.isSpawned || !id.GetComponent<KSelectable>().IsSelectable)
                throw new InvalidDataException($"Invalid feature placement or registration {Id}.");
            StackSupport.RegisteredHandle(id);
            var material = id.GetComponent<PrimaryElement>();
            temperature = material.Temperature;
            if (material.DiseaseIdx != byte.MaxValue || material.DiseaseCount != 0 ||
                material.ElementID != (crop ? SimHashes.Creature : SimHashes.Katairite) || material.Mass != (crop ? 1f : 2000f))
                throw new InvalidDataException($"Changed feature material {Id}.");
            var setting = id.GetComponent<Prioritizable>().GetMasterPriority();
            if (setting.priority_class != PriorityScreen.PriorityClass.basic) throw new InvalidDataException("Unsupported feature priority.");
            priority = setting.priority_value;
            if (crop) plant = new ArchivedPlant(id.gameObject);
            else spring = new ArchivedGeyser(id.gameObject);
            var prefab = Validate();
            var tags = new HashSet<Tag>(StackSupport.PrefabTags(prefab.GetComponent<KPrefabID>())) { GameTags.HasChores };
            if (crop)
            {
                tags.Add(GameTags.GrowingPlant);
                tags.Add(id.GetComponent<MutantPlant>().SubSpeciesID);
            }
            if (!tags.SetEquals(id.Tags)) throw new InvalidDataException($"Changed feature tags {Id}.");
            CheckSite(world, id.gameObject);
        }

        internal void Write(BinaryWriter writer)
        {
            writer.Write(Id);
            writer.Write(Index);
            writer.Write(IsPlant);
            writer.Write(extensions);
            writer.Write((byte)priority);
            writer.Write(temperature);
            if (IsPlant) plant.Write(writer);
            else spring.Write(writer);
        }

        internal ArchivedFeature(BinaryReader reader, double capturedAt)
        {
            Id = reader.ReadInt32();
            Index = reader.ReadInt32();
            byte kind = reader.ReadByte();
            extensions = reader.ReadByte();
            priority = reader.ReadByte();
            temperature = reader.ReadSingle();
            if (kind == 1) plant = new ArchivedPlant(reader);
            else if (kind == 0) spring = new ArchivedGeyser(reader, capturedAt);
            else throw new InvalidDataException("Unknown feature type.");
            Validate();
        }

        private GameObject Validate()
        {
            int x = Index % Width;
            if (Id <= 0 || Id >= KPrefabID.NextUniqueID || Index < Width || Index >= Width * (LocalTerrain.Height - 1) ||
                x < (IsPlant ? 1 : 2) || x >= Width - (IsPlant ? 1 : 3) || priority < 1 || priority > 9 ||
                !(temperature > 0f && temperature <= 10000f)) throw new InvalidDataException($"Invalid feature settings {Id}.");
            var prefab = SaveLoader.Instance.saveManager.GetPrefab(Tag);
            if (prefab == null || prefab.activeSelf || prefab.transform.childCount != 0 || prefab.GetComponent<KPrefabID>().PrefabTag != Tag ||
                FeatureComponents.Check(prefab, IsPlant, true) != extensions) throw new InvalidDataException($"Changed feature prefab {Tag}.");
            ValidateArea(prefab.GetComponent<OccupyArea>());
            if (IsPlant) plant.Validate(prefab);
            else spring.Validate(prefab, temperature);
            return prefab;
        }

        private void ValidateArea(OccupyArea area)
        {
            var offsets = area.OccupiedCellsOffsets;
            if (area.objectLayers == null || area.objectLayers.Length != 1 || area.objectLayers[0] != ObjectLayer.Building ||
                offsets == null || offsets.Length != (IsPlant ? 2 : 8) ||
                offsets.Any(o => o.x < (IsPlant ? 0 : -1) || o.x > (IsPlant ? 0 : 2) || o.y < 0 || o.y > 1) ||
                offsets.Distinct().Count() != offsets.Length) throw new InvalidDataException($"Changed footprint {Tag}.");
        }

        internal IEnumerable<int> Footprint()
        {
            for (int x = IsPlant ? 0 : -1; x <= (IsPlant ? 0 : 2); x++)
            {
                yield return Index + x;
                yield return Index + x + Width;
            }
        }

        private void CheckSite(WorldContainer world, GameObject owner)
        {
            if (owner != null) ValidateArea(owner.GetComponent<OccupyArea>());
            foreach (int local in Footprint())
            {
                int cell = AsteroidPlacement.GameCell(world.WorldOffset, local);
                int floor = Grid.CellBelow(cell);
                if (Grid.WorldIdx[cell] != world.id || Grid.Solid[cell] || !ReferenceEquals(Grid.Objects[cell, (int)ObjectLayer.Building], owner) ||
                    (local / Width == Index / Width && (!Grid.Solid[floor] || Grid.WorldIdx[floor] != world.id)))
                    throw new InvalidDataException($"Invalid feature site {cell}.");
            }
        }

        internal void CheckAbsent()
        {
            if (!ReferenceEquals(KPrefabIDTracker.Get().GetInstance(Id), null)) throw new InvalidDataException($"Occupied feature ID {Id}.");
        }

        internal void CheckDestination(WorldContainer world)
        {
            CheckAbsent();
            CheckSite(world, null);
            spring?.CheckClock();
        }

        internal void Verify(WorldContainer world, KPrefabID id)
        {
            var other = new ArchivedFeature(world, id);
            if (other.Id != Id || other.Index != Index || other.Tag != Tag || other.priority != priority ||
                other.extensions != extensions || other.temperature != temperature ||
                !(IsPlant ? plant.Matches(other.plant) : spring.Matches(other.spring)))
                throw new InvalidDataException($"Changed feature {Id}.");
        }

        internal void Remove(WorldContainer world, KPrefabID id)
        {
            Verify(world, id);
            // As with a locker's meter, the tracker is an unregistered visual with a default ID of zero.
            if (!IsPlant) ArchivedGeyser.Meter(id.gameObject).InstanceID = KPrefabID.InvalidInstanceID;
            Util.KDestroyGameObject(id);
        }

        internal KPrefabID Create(WorldContainer world)
        {
            CheckDestination(world);
            int cell = AsteroidPlacement.GameCell(world.WorldOffset, Index);
            var obj = Util.KInstantiate(Validate(), Grid.CellToPosCBC(cell, Grid.SceneLayer.BuildingBack), Quaternion.identity, initialize_id: false);
            var id = obj.GetComponent<KPrefabID>();
            id.InstanceID = Id;
            KPrefabIDTracker.Get().Register(id);
            obj.GetComponent<PrimaryElement>().Temperature = temperature;
            spring?.Configure(obj);
            obj.SetActive(true);
            obj.GetComponent<Prioritizable>().SetMasterPriority(new PrioritySetting(PriorityScreen.PriorityClass.basic, priority));
            if (IsPlant) plant.Restore(obj);
            else spring.Restore(obj);
            return id;
        }
    }
}
