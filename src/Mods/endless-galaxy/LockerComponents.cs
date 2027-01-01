using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;

namespace Ovoni.Mods.EndlessGalaxy
{
    internal static class LockerComponents
    {
        private static readonly Type[] Required =
        {
            typeof(Transform), typeof(KPrefabID), typeof(KSelectable), typeof(Klei.AI.Modifiers),
            typeof(PrimaryElement), typeof(InfraredPrimaryElement), typeof(BuildingComplete), typeof(StateMachineController),
            typeof(Deconstructable), typeof(Reconstructable), typeof(SaveLoadRoot), typeof(OccupyArea),
            typeof(DecorProvider), typeof(Operational), typeof(BuildingEnabledButton), typeof(Prioritizable),
            typeof(BuildingHP), typeof(LoopingSounds), typeof(InvalidPortReporter), typeof(Storage),
            typeof(CopyBuildingSettings), typeof(StorageLocker), typeof(UserNameable), typeof(Repairable),
            typeof(KBatchedAnimController), typeof(KBoxCollider2D), typeof(BuildingFacade), typeof(AutoDisinfectable),
            typeof(Disinfectable), typeof(Structure), typeof(Toggleable), typeof(TreeFilterable)
        };

        private const byte Alerts = 1;
        private const byte Partitions = 2;
        private const byte PartitionSwitch = 4;
        private const byte Delivery = 8;

        // Optional components can be regenerated only in their known, unconfigured states.
        internal static byte Check(GameObject box, bool prefab)
        {
            var missing = new HashSet<Type>(Required);
            byte found = 0;
            foreach (var component in box.GetComponents<Component>())
            {
                if (component == null || (component is KMonoBehaviour script && !script.enabled))
                    throw new InvalidDataException("Missing or disabled locker component.");
                if (missing.Remove(component.GetType())) continue;
                byte extra = Identify(component, prefab);
                if (extra == 0 || (found & extra) != 0)
                    throw new InvalidDataException($"Unsupported locker component {component.GetType().FullName}.");
                found |= extra;
            }
            if (missing.Count != 0 || ((found & Partitions) != 0) != ((found & PartitionSwitch) != 0))
                throw new InvalidDataException("Incomplete locker components.");
            return found;
        }

        private static byte Identify(Component component, bool prefab)
        {
            if (ArchiveEligibility.SupportedAlertRules(component, requireEmpty: true)) return Alerts;
            var type = component.GetType();
            string assembly = type.Assembly.GetName().Name;
            if (assembly == "ImprovedFilteredStorage")
            {
                if (type.FullName == "ImprovedFilteredStorage.ImprovedTreeFilterableActivateToggleButton") return PartitionSwitch;
                if (type.FullName == "ImprovedFilteredStorage.ImprovedTreeFilterable" &&
                    (prefab || DefaultPartitions(component))) return Partitions;
            }
            if (assembly == "NoManualDelivery" && type.FullName == "NoManualDelivery.Automatable2" &&
                component is Automatable handler && (prefab || (!handler.GetAutomationOnly() &&
                Field(component, "automationPikup") is false && Field(component, "automationHold") is true &&
                Field(component, "automationHoldPikup") is true))) return Delivery;
            return 0;
        }

        private static bool DefaultPartitions(Component component) =>
            Field(component, "Enabled") is false && Field(component, "capacityBeforePartitions") is -1f &&
            Field(component, "lastPhysicalCapacity") is float capacity && capacity == component.GetComponent<Storage>().capacityKg &&
            Field(component, "acceptedElements") is Dictionary<Tag, float> quotas && quotas.Count == 0 &&
            Field(component, "submittedFetchList") == null;

        private static object Field(Component component, string name)
        {
            var field = AccessTools.DeclaredField(component.GetType(), name);
            if (field == null) throw new InvalidDataException($"Missing locker setting {name}.");
            return field.GetValue(component);
        }
    }
}
