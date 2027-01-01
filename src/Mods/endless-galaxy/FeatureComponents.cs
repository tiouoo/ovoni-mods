using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Klei.AI;
using UnityEngine;

namespace Ovoni.Mods.EndlessGalaxy
{
    internal static class FeatureComponents
    {
        private const byte Alerts = 1;
        private const byte Harvest = 2;
        private const byte Cracking = 4;
        private const byte Movable = 8;
        internal const string HarvestType = "Ovoni.Mods.PlantAutoHarvest.PlantHarvest";
        internal const string CrackType = "HexiGeyserCracking.Crackable";
        private const string MoveType = "MovableFeatures.Movables.CMovable";
        private const string HandlerType = "MovableFeatures.Movables.Handlers.GeyserHandler";
        private static readonly Type[] Common =
        {
            typeof(Transform), typeof(KPrefabID), typeof(KSelectable), typeof(KBatchedAnimController), typeof(SaveLoadRoot),
            typeof(StateMachineController), typeof(PrimaryElement), typeof(InfraredPrimaryElement), typeof(SimTemperatureTransfer),
            typeof(InfoDescription), typeof(Notifier), typeof(KBoxCollider2D), typeof(OccupyArea), typeof(Modifiers),
            typeof(DecorProvider), typeof(Prioritizable), typeof(LoopingSounds)
        };
        private static readonly Type[] Plant =
        {
            typeof(EntombVulnerable), typeof(PressureVulnerable), typeof(WiltCondition), typeof(Uprootable), typeof(Effects),
            typeof(UprootedMonitor), typeof(ReceptacleMonitor), typeof(DrowningMonitor), typeof(TemperatureVulnerable),
            typeof(MutantPlant), typeof(SymbolOverrideController), typeof(Crop), typeof(Growing), typeof(Harvestable),
            typeof(HarvestDesignatable), typeof(Traits), typeof(StandardCropPlant), typeof(DirectlyEdiblePlant_Growth),
            typeof(SeedProducer), typeof(ManualDeliveryKG), typeof(PlantFiberProducer)
        };
        private static readonly Type[] Spring =
        {
            typeof(Uncoverable), typeof(CodexEntryRedirector), typeof(Geyser), typeof(GeyserConfigurator), typeof(Studyable)
        };

        internal static Component Optional(GameObject obj, string type) =>
            obj.GetComponents<Component>().FirstOrDefault(c => c != null && c.GetType().FullName == type);

        internal static FieldInfo Field(Component component, string field) => AccessTools.Field(component.GetType(), field) ??
            throw new InvalidDataException($"Missing feature setting {field}.");

        internal static byte Check(GameObject obj, bool crop, bool prefab)
        {
            var required = new HashSet<Type>(Common);
            required.UnionWith(crop ? Plant : Spring);
            byte extensions = 0;
            if (!crop && !prefab)
            {
                required.Add(typeof(UserNameable));
                required.Add(typeof(ElementEmitter));
                required.Add(typeof(EntityCellVisualizer));
            }
            if (crop && Optional(obj, HarvestType) is Component harvest)
            {
                CheckExtension(harvest, "OvoniPlantAutoHarvest", required);
                required.Add(typeof(CopyBuildingSettings));
                extensions |= Harvest;
            }
            if (!crop && Optional(obj, CrackType) is Component crack)
            {
                CheckExtension(crack, "OvoniGeyserCracking", required);
                required.Add(typeof(Storage));
                required.Add(typeof(ManualDeliveryKG));
                extensions |= Cracking;
            }
            if (!crop && Optional(obj, MoveType) is Component move)
            {
                var handler = Optional(obj, HandlerType);
                CheckExtension(move, "MovableFeatures", required);
                CheckExtension(handler, "MovableFeatures", required);
                if (!prefab && (!(Field(move, "originalCell").GetValue(move) is int cell) || cell != Grid.PosToCell(obj) ||
                    !ReferenceEquals(Field(move, "_handler").GetValue(move), handler) ||
                    !(Field(handler, "_manualDeliveryKgAndPaused").GetValue(handler) is Dictionary<ManualDeliveryKG, bool> changes) || changes.Count != 0))
                    throw new InvalidDataException("Pending or modified feature relocation.");
                extensions |= Movable;
            }
            foreach (var component in obj.GetComponents<Component>())
            {
                if (component == null || component is KMonoBehaviour script && (!script.enabled || !prefab && !script.isSpawned))
                    throw new InvalidDataException($"Missing or inactive feature component {component?.GetType().Name}.");
                if (required.Remove(component.GetType())) continue;
                if ((extensions & Alerts) != 0 || !ArchiveEligibility.SupportedAlertRules(component, requireEmpty: true))
                    throw new InvalidDataException($"Unsupported feature component {component.GetType().FullName}.");
                extensions |= Alerts;
            }
            if (required.Count != 0) throw new InvalidDataException($"Missing feature component {required.First().Name}.");
            if (!prefab) CheckWork(obj);
            return extensions;
        }

        private static void CheckExtension(Component component, string assembly, HashSet<Type> required)
        {
            if (component == null || component.GetType().Assembly.GetName().Name != assembly)
                throw new InvalidDataException($"Incompatible feature extension {assembly}.");
            required.Add(component.GetType());
        }

        private static void CheckWork(GameObject obj)
        {
            foreach (var work in obj.GetComponents<Workable>())
            {
                if (work.worker != null || work.WorkTimeRemaining != work.GetWorkTime() ||
                    (work is not Harvestable && work is not Studyable && StackSupport.Uses(work) != 0))
                    throw new InvalidDataException($"Pending feature work {work.GetType().Name}.");
            }
            var delivery = obj.GetComponent<ManualDeliveryKG>();
            if (delivery != null && (!delivery.IsPaused || delivery.DebugFetchList != null ||
                Field(delivery, "userPaused").GetValue(delivery) is not false || delivery.DebugStorage != obj.GetComponent<Storage>()))
                throw new InvalidDataException("Pending feature delivery.");
            if (obj.GetComponent<Modifiers>().sicknesses.Count != 0) throw new InvalidDataException("Feature has sicknesses.");
        }
    }
}
