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
        private static readonly AccessTools.FieldRef<TreeFilterable, List<Tag>> OldFilter =
            AccessTools.FieldRefAccess<TreeFilterable, List<Tag>>("acceptedTags");

        internal static void Check(WorldContainer world, StorageLocker locker, GameObject prefab)
        {
            var box = locker.gameObject;
            BuildingSupport.Check(world, box, prefab);
            var building = box.GetComponent<BuildingComplete>();
            int cell = Grid.PosToCell(locker);
            if (building.PlacementCells.Length != 2 || !building.PlacementCellsContainCell(Grid.CellAbove(cell)))
                throw new InvalidDataException("Unsupported locker placement.");
            CheckSite(world, cell, box);
            var button = box.GetComponent<BuildingEnabledButton>();
            var op = box.GetComponent<Operational>();
            if (!button.IsEnabled || button.WaitingForDisable || !op.IsOperational || op.IsActive)
                throw new InvalidDataException("Unsupported locker condition or work order.");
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
            var contents = storage.items[0].GetComponent<SaveLoadRoot>();
            if (contents == null || !contents.isSpawned || BuildingSupport.IsRegistered(contents))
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
