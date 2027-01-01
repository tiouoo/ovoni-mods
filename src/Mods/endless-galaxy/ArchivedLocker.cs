using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace Ovoni.Mods.EndlessGalaxy
{
    internal sealed class ArchivedLocker
    {
        private static readonly AccessTools.FieldRef<Operational, List<float>> Uptime =
            AccessTools.FieldRefAccess<Operational, List<float>>("uptimeData");
        private static readonly AccessTools.FieldRef<Operational, float> Active =
            AccessTools.FieldRefAccess<Operational, float>("activeTime");
        private static readonly AccessTools.FieldRef<Operational, float> Inactive =
            AccessTools.FieldRefAccess<Operational, float>("inactiveTime");

        internal readonly int Id;
        internal readonly int Index;
        internal readonly ArchivedStack Contents;
        private readonly byte components;
        private readonly TerrainCell construction;
        private readonly int priority;
        private readonly string name;
        private readonly int deliveries;
        private readonly bool hidden;
        private readonly double age;
        private readonly float active;
        private readonly float inactive;
        private readonly float[] uptime;

        internal ArchivedLocker(WorldContainer world, StorageLocker locker)
        {
            if (locker == null || !locker.isSpawned || !locker.isActiveAndEnabled || !world.ContainsPoint(locker.transform.position))
                throw new InvalidDataException("Unregistered locker.");
            components = LockerComponents.Check(locker.gameObject, false);
            var prefab = Prefab();
            LockerSupport.Check(world, locker, prefab);
            Id = locker.GetComponent<KPrefabID>().InstanceID;
            var xy = Grid.CellToXY(Grid.PosToCell(locker));
            Index = (xy.y - world.WorldOffset.y) * LocalTerrain.Width + xy.x - world.WorldOffset.x;
            var element = locker.GetComponent<PrimaryElement>();
            construction = new TerrainCell(element.ElementID, element.Mass, element.Temperature);
            var setting = locker.GetComponent<Prioritizable>().GetMasterPriority();
            if (setting.priority_class != PriorityScreen.PriorityClass.basic)
                throw new InvalidDataException("Unsupported locker priority.");
            priority = setting.priority_value;
            name = locker.GetComponent<UserNameable>().savedName;
            var storage = locker.GetComponent<Storage>();
            deliveries = StackSupport.Uses(storage);
            Contents = new ArchivedStack(world, storage.items[0].GetComponent<Pickupable>(), storage);
            hidden = !storage.items[0].GetComponent<KSelectable>().enabled;

            // Operational.OnSerializing mutates its counters. Accrue the idle interval on the copy only.
            var op = locker.GetComponent<Operational>();
            float now = GameClock.Instance.GetTime();
            age = (double)now - locker.GetComponent<BuildingComplete>().creationTime;
            active = Active(op);
            inactive = Inactive(op) + (now - op.inactiveStartTime);
            uptime = Uptime(op).ToArray();
            Validate(prefab, now);
        }

        internal void Write(BinaryWriter writer)
        {
            writer.Write(Id);
            writer.Write(Index);
            writer.Write(components);
            writer.Write((int)construction.Element);
            writer.Write(construction.Mass);
            writer.Write(construction.Temperature);
            writer.Write(priority);
            writer.Write(name);
            writer.Write(deliveries);
            writer.Write(age);
            writer.Write(active);
            writer.Write(inactive);
            writer.Write((byte)uptime.Length);
            foreach (float value in uptime) writer.Write(value);
            Contents.Write(writer);
            writer.Write(hidden);
        }

        internal ArchivedLocker(BinaryReader reader, float capturedAt)
        {
            Id = reader.ReadInt32();
            Index = reader.ReadInt32();
            components = reader.ReadByte();
            construction = new TerrainCell((SimHashes)reader.ReadInt32(), reader.ReadSingle(), reader.ReadSingle());
            priority = reader.ReadInt32();
            name = reader.ReadString();
            deliveries = reader.ReadInt32();
            age = reader.ReadDouble();
            active = reader.ReadSingle();
            inactive = reader.ReadSingle();
            uptime = new float[reader.ReadByte()];
            for (int i = 0; i < uptime.Length; i++) uptime[i] = reader.ReadSingle();
            Contents = new ArchivedStack(reader, true);
            byte state = reader.ReadByte();
            if (state > 1) throw new InvalidDataException($"Invalid stored visibility {Id}.");
            hidden = state == 1;
            Validate(Prefab(), capturedAt);
        }

        private GameObject Prefab()
        {
            var prefab = SaveLoader.Instance.saveManager.GetPrefab(StorageLockerConfig.ID);
            if (prefab == null || prefab.activeSelf || prefab.transform.childCount != 0 ||
                LockerComponents.Check(prefab, true) != components || prefab.GetComponent<KPrefabID>().PrefabTag != StorageLockerConfig.ID)
                throw new InvalidDataException("Missing or changed locker prefab.");
            return prefab;
        }

        private void Validate(GameObject prefab, float capturedAt)
        {
            if (Id < 0 || Id >= KPrefabID.NextUniqueID || Id == Contents.Id || Index < LocalTerrain.Width ||
                Index >= LocalTerrain.Width * (LocalTerrain.Height - 1))
                throw new InvalidDataException($"Invalid locker identity or position {Id}.");
            var def = prefab.GetComponent<BuildingComplete>().Def;
            if (!BuildingSupport.ValidMaterial(def, construction))
                throw new InvalidDataException($"Invalid locker material {Id}.");
            Contents.CheckStoredAt(Index);
            var storage = prefab.GetComponent<Storage>();
            if (!Contents.AllowedBy(storage)) throw new InvalidDataException($"Unsupported locker item {Id}.");
            if (priority < 1 || priority > 9 || string.IsNullOrEmpty(name) || name.Length > 1024 || name.Contains("\0") ||
                deliveries < 0 || deliveries == int.MaxValue || Contents.Mass > storage.capacityKg)
                throw new InvalidDataException($"Invalid locker settings {Id}.");
            if (!(age >= 0 && age <= capturedAt) || !(active >= 0 && active <= 600f) ||
                !(inactive >= 0 && inactive <= capturedAt) || uptime.Length > 5 ||
                uptime.Any(value => !(value >= 0 && value <= 1)))
                throw new InvalidDataException($"Invalid locker time {Id}.");
        }

        internal void CheckAbsent()
        {
            if (!ReferenceEquals(KPrefabIDTracker.Get().GetInstance(Id), null))
                throw new InvalidDataException($"Occupied locker ID {Id}.");
            Contents.CheckAbsent();
        }

        internal int CheckDestination(WorldContainer world)
        {
            CheckAbsent();
            int cell = AsteroidPlacement.GameCell(world.WorldOffset, Index);
            LockerSupport.CheckSite(world, cell, null);
            return cell;
        }

        internal void Verify(WorldContainer world, StorageLocker locker)
        {
            var actual = new ArchivedLocker(world, locker);
            if (Id != actual.Id || Index != actual.Index || components != actual.components ||
                !construction.Equals(actual.construction) || priority != actual.priority || name != actual.name ||
                deliveries != actual.deliveries || Created != locker.GetComponent<BuildingComplete>().creationTime ||
                active != actual.active || inactive != actual.inactive || !uptime.SequenceEqual(actual.uptime) ||
                hidden != actual.hidden || !Contents.Matches(actual.Contents))
                throw new InvalidDataException($"Changed locker {Id}.");
        }

        private float Created => (float)(GameClock.Instance.GetTime() - age);

        internal void Remove(WorldContainer world, StorageLocker locker)
        {
            Verify(world, locker);
            var storage = locker.GetComponent<Storage>();
            // The visual meter was never registered. KPrefabID cleanup would still remove key 0 by number.
            LockerSupport.MeterIdentity(locker).InstanceID = KPrefabID.InvalidInstanceID;
            // Native Operational subscribes directly on the clock and never keeps the subscription ID.
            GameClock.Instance.Unsubscribe_obsolete((int)GameHashes.NewDay, locker.GetComponent<Operational>().OnNewDay);
            storage.ConsumeIgnoringDisease(storage.items[0]);
            if (storage.items.Count != 0) throw new InvalidDataException($"Locker did not empty {Id}.");
            Util.KDestroyGameObject(locker.gameObject);
        }

        internal void RestoreContents(StorageLocker locker)
        {
            var storage = locker.GetComponent<Storage>();
            if (storage.items.Count != 1 || storage.items[0] == null ||
                storage.items[0].GetComponent<KPrefabID>().InstanceID != Contents.Id)
                throw new InvalidDataException($"Changed locker contents {Id}.");
            var item = storage.items[0];
            Contents.RestoreStoredSize(item.GetComponent<Pickupable>());
            // A delivery disables the selection component. Native loading hides only the animation.
            if (hidden) Storage.MakeItemInvisible(item, is_stored: true, is_initializing: false);
        }

        internal StorageLocker Create(WorldContainer world)
        {
            int cell = CheckDestination(world);
            var prefab = Prefab();
            Validate(prefab, GameClock.Instance.GetTime());
            var box = BuildingSupport.Create(prefab, cell, Id, construction, priority, Created);
            box.GetComponent<UserNameable>().savedName = name;
            var locker = box.GetComponent<StorageLocker>();
            LockerSupport.Capacity(locker) = Contents.Mass;
            box.GetComponent<TreeFilterable>().AcceptedTags.Add(Contents.ElementTag);
            var op = box.GetComponent<Operational>();
            op.inactiveStartTime = op.activeStartTime = GameClock.Instance.GetTime();
            Active(op) = active;
            Inactive(op) = inactive;
            Uptime(op).AddRange(uptime);
            var storage = box.GetComponent<Storage>();
            StackSupport.Uses(storage) = deliveries;
            Contents.CreateStored(world, storage);
            return locker;
        }
    }
}
