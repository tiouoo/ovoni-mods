using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace Ovoni.Mods.EndlessGalaxy
{
    // A full, idle, single-stack bin can be rebuilt without issuing construction or delivery orders.
    internal static class LockerSupport
    {
        internal static readonly AccessTools.FieldRef<StorageLocker, float> Capacity =
            AccessTools.FieldRefAccess<StorageLocker, float>("userMaxCapacity");
        private static readonly AccessTools.FieldRef<StorageLocker, FilteredStorage> Filtered =
            AccessTools.FieldRefAccess<StorageLocker, FilteredStorage>("filteredStorage");
        private static readonly AccessTools.FieldRef<FilteredStorage, FetchList2> Fetch =
            AccessTools.FieldRefAccess<FilteredStorage, FetchList2>("fetchList");
        private static readonly AccessTools.FieldRef<FilteredStorage, MeterController> Meter =
            AccessTools.FieldRefAccess<FilteredStorage, MeterController>("meter");
        private static readonly AccessTools.FieldRef<SaveLoadRoot, bool> Registered =
            AccessTools.FieldRefAccess<SaveLoadRoot, bool>("registered");
        private static readonly AccessTools.FieldRef<TreeFilterable, List<Tag>> OldFilter =
            AccessTools.FieldRefAccess<TreeFilterable, List<Tag>>("acceptedTags");
        private static readonly AccessTools.FieldRef<AutoDisinfectable, bool> AutoDisinfect =
            AccessTools.FieldRefAccess<AutoDisinfectable, bool>("enableAutoDisinfect");
        private static readonly AccessTools.FieldRef<Disinfectable, bool> Disinfect =
            AccessTools.FieldRefAccess<Disinfectable, bool>("isMarkedForDisinfect");
        private static readonly AccessTools.FieldRef<Reconstructable, Tag[]> Replacement =
            AccessTools.FieldRefAccess<Reconstructable, Tag[]>("selectedElementsTags");
        private static readonly AccessTools.FieldRef<Repairable, byte[]> Repair =
            AccessTools.FieldRefAccess<Repairable, byte[]>("storedData");
        private static readonly Dictionary<int, HandleVector<int>.Handle> Heat =
            AccessTools.StaticFieldRefAccess<StructureTemperatureComponents, Dictionary<int, HandleVector<int>.Handle>>("handleInstanceMap");

        internal static bool HasHeat(int id) => Heat.ContainsKey(id);

        internal static int RegisteredHandle(GameObject box)
        {
            var handle = GameComps.StructureTemperatures.GetHandle(box);
            if (!handle.IsValid()) throw new InvalidDataException("Missing locker temperature component.");
            GameComps.StructureTemperatures.GetData(handle, out var header, out var payload);
            if (header.simHandle < 0 || !Heat.TryGetValue(header.simHandle, out var owner) || !owner.Equals(handle) ||
                payload.primaryElement != box.GetComponent<PrimaryElement>())
                throw new InvalidDataException("Unregistered locker heat transfer.");
            return header.simHandle;
        }

        internal static void Check(WorldContainer world, StorageLocker locker, GameObject prefab)
        {
            var box = locker.gameObject;
            var identity = box.GetComponent<KPrefabID>();
            var tags = new HashSet<Tag>(StackSupport.PrefabTags(prefab.GetComponent<KPrefabID>()))
                { GameTags.Operational, GameTags.HasChores };
            if (identity.pendingDestruction || identity.conflicted || identity.GetSaveLoadTag() != StorageLockerConfig.ID ||
                identity.PrefabTag != StorageLockerConfig.ID || KPrefabIDTracker.Get().GetInstance(identity.InstanceID) != identity ||
                StackSupport.SavedTags(identity).Count != 0 || !tags.SetEquals(identity.Tags))
                throw new InvalidDataException("Unsupported locker identity or tags.");
            var building = box.GetComponent<BuildingComplete>();
            int cell = Grid.PosToCell(locker);
            int top = Grid.CellAbove(cell);
            var transform = box.transform;
            if (transform.parent != null || !transform.rotation.Equals(Quaternion.identity) || !transform.localScale.Equals(Vector3.one) ||
                building.Orientation != Orientation.Neutral || building.Def != prefab.GetComponent<BuildingComplete>().Def ||
                !transform.position.Equals(Grid.CellToPosCBC(cell, building.Def.SceneLayer)) || locker.GetMyWorldId() != world.id ||
                building.PlacementCells.Length != 2 || !building.PlacementCellsContainCell(cell) || !building.PlacementCellsContainCell(top) ||
                !BuildingInventory.Instance.GetBuildings(StorageLockerConfig.ID).Contains(building) ||
                !Components.BuildingCompletes.GetWorldItems(world.id).Contains(building))
                throw new InvalidDataException("Unsupported locker placement.");
            CheckSite(world, cell, box);
            RegisteredHandle(box);
            var element = box.GetComponent<PrimaryElement>();
            var construction = box.GetComponent<Deconstructable>().constructionElements;
            if (element.Units != 1f || element.MassPerUnit != building.Def.Mass[0] || element.DiseaseCount != 0 ||
                element.DiseaseIdx != byte.MaxValue || construction == null || construction.Length != 1 ||
                construction[0] != element.ElementID.CreateTag())
                throw new InvalidDataException("Unsupported locker material.");
            CheckIdle(box);
            CheckStorage(locker);
        }

        internal static void CheckSite(WorldContainer world, int cell, GameObject expected)
        {
            int top = Grid.CellAbove(cell);
            int floor = Grid.CellBelow(cell);
            if (!Grid.IsValidCell(floor) || !Grid.IsValidCell(top) || Grid.WorldIdx[cell] != world.id ||
                Grid.WorldIdx[top] != world.id || Grid.WorldIdx[floor] != world.id || !Grid.Solid[floor] ||
                Grid.Solid[cell] || Grid.Solid[top] || !ReferenceEquals(Grid.Objects[cell, (int)ObjectLayer.Building], expected) ||
                !ReferenceEquals(Grid.Objects[top, (int)ObjectLayer.Building], expected))
                throw new InvalidDataException($"Invalid locker site {cell}.");
        }

        private static void CheckIdle(GameObject box)
        {
            var button = box.GetComponent<BuildingEnabledButton>();
            var deconstruct = box.GetComponent<Deconstructable>();
            var rebuild = box.GetComponent<Reconstructable>();
            var hp = box.GetComponent<BuildingHP>();
            var op = box.GetComponent<Operational>();
            if (!button.IsEnabled || button.WaitingForDisable || !op.IsOperational || op.IsActive ||
                deconstruct.IsMarkedForDeconstruction() || deconstruct.HasBeenDestroyed || rebuild.ReconstructRequested ||
                Replacement(rebuild) != null || Repair(box.GetComponent<Repairable>()) != null || hp.HitPoints != hp.MaxHitPoints ||
                !hp.GetDamageSourceInfo().Equals(default(BuildingHP.DamageSourceInfo)) ||
                !AutoDisinfect(box.GetComponent<AutoDisinfectable>()) || Disinfect(box.GetComponent<Disinfectable>()) ||
                box.GetComponent<BuildingFacade>().CurrentFacade != null)
                throw new InvalidDataException("Unsupported locker condition or work order.");
            foreach (var work in box.GetComponents<Workable>())
                if (work.worker != null || work.WorkTimeRemaining != work.GetWorkTime() ||
                    (!(work is Storage) && StackSupport.Uses(work) != 0))
                    throw new InvalidDataException($"Locker has work progress on {work.GetType().Name}.");
            var modifiers = box.GetComponent<Klei.AI.Modifiers>();
            if (modifiers.amounts.Count != 0 || modifiers.sicknesses.Count != 0)
                throw new InvalidDataException("Locker has active modifiers.");
            var states = new Dictionary<Type, string>
            {
                { typeof(StorageController.Instance), "root.on" },
                { typeof(BuildingHP.SMInstance), "root.healthy.perfect" },
                { typeof(Repairable.SMInstance), "root.repaired" }
            };
            foreach (var machine in box.GetComponent<StateMachineController>())
            {
                if (machine == null || !machine.IsRunning() || !states.TryGetValue(machine.GetType(), out string state) ||
                    machine.GetCurrentState()?.name != state)
                    throw new InvalidDataException("Unsupported locker state machine.");
                states.Remove(machine.GetType());
            }
            if (states.Count != 0) throw new InvalidDataException("Missing locker state machine.");
        }

        internal static KPrefabID MeterIdentity(StorageLocker locker)
        {
            var display = Meter(Filtered(locker))?.gameObject;
            return display == null ? null : display.GetComponent<KPrefabID>();
        }

        private static void CheckStorage(StorageLocker locker)
        {
            var storage = locker.GetComponent<Storage>();
            var filter = locker.GetComponent<TreeFilterable>();
            var delivery = Filtered(locker);
            if (!storage.ShouldSaveItems || storage.GetOnlyFetchMarkedItems() || storage.items.Count != 1 ||
                storage.items[0] == null || storage.items[0].GetComponent<Pickupable>() == null ||
                locker.lockerName != string.Empty || Capacity(locker) != storage.ExactMassStored() ||
                filter.AcceptedTags.Count != 1 || !filter.AcceptedTags.Contains(storage.items[0].PrefabID()) ||
                OldFilter(filter).Count != 0 || filter.ForbiddenTags.Count != 0 || delivery == null ||
                Fetch(delivery) != null || filter.OnFilterChanged?.GetInvocationList().Count(cb => ReferenceEquals(cb.Target, delivery)) != 1)
                throw new InvalidDataException("Unsupported locker contents or filter.");
            var root = locker.GetComponent<SaveLoadRoot>();
            var contents = storage.items[0].GetComponent<SaveLoadRoot>();
            if (!root.isSpawned || !Registered(root) || contents == null || !contents.isSpawned || Registered(contents))
                throw new InvalidDataException("Invalid locker save registration.");
            var display = MeterIdentity(locker);
            if (display == null || display.InstanceID != 0 || display.pendingDestruction || display.conflicted ||
                ReferenceEquals(KPrefabIDTracker.Get().GetInstance(0), display) || StackSupport.SavedTags(display).Count != 0 ||
                display.PrefabTag != new Tag(display.name) || display.transform.parent != locker.transform || display.transform.childCount != 0 ||
                locker.transform.childCount != 2 ||
                display.GetComponents<Component>().Length != 4 ||
                Meter(delivery).meterController == null || Meter(delivery).meterController.gameObject != display.gameObject ||
                display.GetComponent<KBatchedAnimTracker>() == null)
                throw new InvalidDataException("Unknown locker child or meter.");
        }
    }
}
