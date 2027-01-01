using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;

namespace Ovoni.Mods.EndlessGalaxy
{
    // Element chunks may be loose or embedded in an explicitly supported storage.
    internal static class StackSupport
    {
        // Inactive prefabs have no initialized public Tags view.
        internal static readonly AccessTools.FieldRef<KPrefabID, HashSet<Tag>> PrefabTags =
            AccessTools.FieldRefAccess<KPrefabID, HashSet<Tag>>("tags");
        internal static readonly AccessTools.FieldRef<KPrefabID, HashSet<Tag>> SavedTags =
            AccessTools.FieldRefAccess<KPrefabID, HashSet<Tag>>("serializedTags");
        private static readonly AccessTools.FieldRef<KSelectable, bool> Selectable =
            AccessTools.FieldRefAccess<KSelectable, bool>("selectable");
        private static readonly AccessTools.FieldRef<Clearable, bool> Marked =
            AccessTools.FieldRefAccess<Clearable, bool>("isMarkedForClear");
        private static readonly AccessTools.FieldRef<Movable, Ref<Storage>> Destination =
            AccessTools.FieldRefAccess<Movable, Ref<Storage>>("storageProxy");
        internal static readonly Action<Transform, Vector2> AddGravity =
            AccessTools.MethodDelegate<Action<Transform, Vector2>>(AccessTools.Method(typeof(FallerComponents), "AddGravity"));
        internal static readonly AccessTools.FieldRef<Workable, int> Uses =
            AccessTools.FieldRefAccess<Workable, int>("numberOfUses");
        private static readonly AccessTools.FieldRef<SimTemperatureTransfer, int> HeatHandle =
            AccessTools.FieldRefAccess<SimTemperatureTransfer, int>("simHandle");

        private static readonly Dictionary<int, SimTemperatureTransfer> HeatTransfers =
            AccessTools.StaticFieldRefAccess<SimTemperatureTransfer, Dictionary<int, SimTemperatureTransfer>>("handleInstanceMap");

        internal static int RegisteredHandle(KMonoBehaviour item)
        {
            var transfer = item.GetComponent<SimTemperatureTransfer>();
            if (transfer == null) throw new InvalidDataException("Missing heat transfer.");
            int handle = HeatHandle(transfer);
            if (handle < 0 || !HeatTransfers.TryGetValue(handle, out var owner) || owner != transfer)
                throw new InvalidDataException("Unregistered heat transfer.");
            return handle;
        }

        internal static bool HasHeat(int handle) => HeatTransfers.ContainsKey(handle);

        private static readonly Type[] ComponentsRequired =
        {
            typeof(Transform), typeof(KPrefabID), typeof(PrimaryElement), typeof(InfraredPrimaryElement),
            typeof(Pickupable), typeof(KSelectable), typeof(SaveLoadRoot), typeof(StateMachineController),
            typeof(Clearable), typeof(Prioritizable), typeof(KBatchedAnimController), typeof(SimTemperatureTransfer),
            typeof(Klei.AI.Modifiers), typeof(Movable), typeof(OccupyArea), typeof(DecorProvider),
            typeof(ElementChunk), typeof(KCircleCollider2D)
        };

        internal static void CheckComponents(GameObject obj, bool stored = false)
        {
            var required = new HashSet<Type>(ComponentsRequired);
            bool foundRules = false;
            foreach (var component in obj.GetComponentsInChildren<Component>(true))
            {
                if (component == null || component.gameObject != obj)
                    throw new InvalidDataException("Missing or nested stack component.");
                if (component is KMonoBehaviour behaviour && !behaviour.enabled && !(stored && component is KSelectable))
                    throw new InvalidDataException($"Disabled stack component {component.GetType().FullName}.");
                if (required.Remove(component.GetType())) continue;
                if (foundRules || !ArchiveEligibility.SupportedAlertRules(component, requireEmpty: true))
                    throw new InvalidDataException($"Unsupported stack component {component.GetType().FullName}.");
                foundRules = true;
            }
            if (required.Count != 0) throw new InvalidDataException("Missing stack component.");
        }

        internal static void CheckTags(KPrefabID identity, GameObject prefab, bool stored)
        {
            var tags = new HashSet<Tag>(PrefabTags(prefab.GetComponent<KPrefabID>())) { GameTags.Pickupable, GameTags.HasChores };
            if (stored) tags.Add(GameTags.Stored);
            if (!tags.SetEquals(identity.Tags)) throw new InvalidDataException("Changed stack tags.");
        }

        internal static void Check(WorldContainer world, Pickupable item, Storage storage)
        {
            if (item == null || !item.isSpawned || !item.isActiveAndEnabled || item.transform.parent != storage?.transform ||
                item.GetMyWorldId() != world.id || !world.ContainsPoint(item.transform.position))
                throw new InvalidDataException("Unregistered stack.");
            CheckComponents(item.gameObject, storage != null);
            var identity = item.GetComponent<KPrefabID>();
            var material = item.GetComponent<PrimaryElement>();
            if (identity.pendingDestruction || identity.conflicted || identity.GetSaveLoadTag() != identity.PrefabTag ||
                identity.PrefabTag != material.ElementID.CreateTag() || KPrefabIDTracker.Get().GetInstance(identity.InstanceID) != identity ||
                SavedTags(identity).Count != 0 || material.KeepZeroMassObject || material.MassPerUnit != 1f)
                throw new InvalidDataException("Unsupported stack identity or element.");
            if (!ReferenceEquals(item.storage, storage) || item.ReservedAmount != 0f || item.IsEntombed ||
                !item.handleFallerComponents || !item.deleteOffGrid)
                throw new InvalidDataException("Stored, reserved or unsettled stack.");
            RegisteredHandle(item);
            int cell = Grid.PosToCell(item);
            if (Grid.WorldIdx[cell] != world.id || Grid.Solid[cell]) throw new InvalidDataException("Invalid stack cell.");
            if (storage != null)
            {
                var selectable = item.GetComponent<KSelectable>();
                if (Selectable(selectable) || selectable.IsSelected || Grid.PosToCell(storage) != cell ||
                    item.cachedCell != cell || item.objectLayerListItem != null ||
                    GameComps.Fallers.Has(item.gameObject) || GameComps.Gravities.Has(item.gameObject) ||
                    item.GetComponent<KBatchedAnimController>().enabled || !storage.items.Contains(item.gameObject))
                    throw new InvalidDataException("Invalid stored stack.");
            }
            else if (!GameComps.Fallers.Has(item.gameObject) || item.objectLayerListItem == null ||
                Grid.Objects[cell, (int)ObjectLayer.Pickupables] != item.gameObject || item.objectLayerListItem.pickupable != item ||
                item.objectLayerListItem.nextItem != null || item.objectLayerListItem.previousItem != null)
                throw new InvalidDataException("Invalid or shared stack cell.");
            var movable = item.GetComponent<Movable>();
            if (Marked(item.GetComponent<Clearable>()) || movable.IsMarkedForMove || Destination(movable) != null ||
                movable.onDeliveryComplete != null || movable.onPickupComplete != null)
                throw new InvalidDataException("Stack has a pending order.");
            foreach (var action in item.GetComponents<Workable>())
            {
                // Clearable skips Workable.OnPrefabInit and retains its initial infinity.
                float initial = action is Clearable ? float.PositiveInfinity : action.GetWorkTime();
                if (action.worker != null || action.WorkTimeRemaining != initial || (action != item && Uses(action) != 0))
                    throw new InvalidDataException($"Stack has work progress on {action.GetType().Name}.");
            }
            var modifiers = item.GetComponent<Klei.AI.Modifiers>();
            if (modifiers.amounts.Count != 0 || modifiers.sicknesses.Count != 0)
                throw new InvalidDataException("Stack has active modifiers.");
            var required = new HashSet<Type> { typeof(FetchableMonitor.Instance), typeof(ReachabilityMonitor.Instance) };
            foreach (var machine in item.GetComponent<StateMachineController>())
                if (machine == null || !required.Remove(machine.GetType()))
                    throw new InvalidDataException("Unsupported stack state machine.");
            if (required.Count != 0) throw new InvalidDataException("Missing stack state machine.");
        }
    }
}
