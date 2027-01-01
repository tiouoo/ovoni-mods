using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace Ovoni.Mods.EndlessGalaxy
{
    internal static class BuildingSupport
    {
        internal static readonly AccessTools.FieldRef<SaveLoadRoot, bool> IsRegistered =
            AccessTools.FieldRefAccess<SaveLoadRoot, bool>("registered");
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

        internal static HashSet<Type> CommonComponents() => new HashSet<Type>
        {
            typeof(Transform), typeof(KPrefabID), typeof(KSelectable), typeof(Klei.AI.Modifiers),
            typeof(PrimaryElement), typeof(InfraredPrimaryElement), typeof(BuildingComplete), typeof(StateMachineController),
            typeof(Deconstructable), typeof(Reconstructable), typeof(SaveLoadRoot), typeof(OccupyArea),
            typeof(DecorProvider), typeof(Prioritizable), typeof(BuildingHP), typeof(InvalidPortReporter),
            typeof(CopyBuildingSettings), typeof(Repairable), typeof(KBatchedAnimController), typeof(KBoxCollider2D),
            typeof(BuildingFacade), typeof(AutoDisinfectable), typeof(Disinfectable)
        };

        internal static bool HasHeat(int id) => Heat.ContainsKey(id);

        internal static int RegisteredHandle(GameObject obj)
        {
            var handle = GameComps.StructureTemperatures.GetHandle(obj);
            if (!handle.IsValid()) throw new InvalidDataException($"Missing {Kind(obj.PrefabID())} temperature component.");
            GameComps.StructureTemperatures.GetData(handle, out var header, out var payload);
            if (header.simHandle < 0 || !Heat.TryGetValue(header.simHandle, out var owner) || !owner.Equals(handle) ||
                payload.primaryElement != obj.GetComponent<PrimaryElement>() || payload.building != obj.GetComponent<BuildingComplete>())
                throw new InvalidDataException($"Unregistered {Kind(obj.PrefabID())} heat transfer.");
            return header.simHandle;
        }

        private static string Kind(Tag tag) => tag == StorageLockerConfig.ID ? "locker" : tag.ToString();

        internal static void Check(WorldContainer world, GameObject obj, GameObject prefab)
        {
            var template = prefab.GetComponent<KPrefabID>();
            var tag = template.PrefabTag;
            bool locker = tag == StorageLockerConfig.ID;
            string kind = Kind(tag);
            var identity = obj.GetComponent<KPrefabID>();
            var tags = new HashSet<Tag>(StackSupport.PrefabTags(template)) { GameTags.HasChores };
            if (locker) tags.Add(GameTags.Operational);
            if (identity.pendingDestruction || identity.conflicted || identity.GetSaveLoadTag() != tag ||
                identity.PrefabTag != tag || KPrefabIDTracker.Get().GetInstance(identity.InstanceID) != identity ||
                StackSupport.SavedTags(identity).Count != 0 || !tags.SetEquals(identity.Tags))
                throw new InvalidDataException($"Unsupported {kind} identity or tags.");
            var root = obj.GetComponent<SaveLoadRoot>();
            if (!root.isSpawned || !IsRegistered(root)) throw new InvalidDataException($"Invalid {kind} save registration.");
            var building = obj.GetComponent<BuildingComplete>();
            int cell = Grid.PosToCell(building);
            var transform = obj.transform;
            if (transform.parent != null || !transform.rotation.Equals(Quaternion.identity) || !transform.localScale.Equals(Vector3.one) ||
                building.Orientation != Orientation.Neutral || building.Def != prefab.GetComponent<BuildingComplete>().Def ||
                !transform.position.Equals(Grid.CellToPosCBC(cell, building.Def.SceneLayer)) || building.GetMyWorldId() != world.id ||
                !building.PlacementCellsContainCell(cell) || !BuildingInventory.Instance.GetBuildings(tag).Contains(building) ||
                !Components.BuildingCompletes.GetWorldItems(world.id).Contains(building))
                throw new InvalidDataException($"Unsupported {kind} placement.");
            RegisteredHandle(obj);
            var element = obj.GetComponent<PrimaryElement>();
            var construction = obj.GetComponent<Deconstructable>().constructionElements;
            if (element.Units != 1f || element.MassPerUnit != building.Def.Mass[0] || element.DiseaseCount != 0 ||
                element.DiseaseIdx != byte.MaxValue || construction == null || construction.Length != 1 ||
                construction[0] != element.ElementID.CreateTag())
                throw new InvalidDataException($"Unsupported {kind} material.");
            CheckIdle(obj, kind, locker);
        }

        private static void CheckIdle(GameObject obj, string kind, bool locker)
        {
            var deconstruct = obj.GetComponent<Deconstructable>();
            var rebuild = obj.GetComponent<Reconstructable>();
            var hp = obj.GetComponent<BuildingHP>();
            if (deconstruct.IsMarkedForDeconstruction() || deconstruct.HasBeenDestroyed || rebuild.ReconstructRequested ||
                Replacement(rebuild) != null || Repair(obj.GetComponent<Repairable>()) != null || hp.HitPoints != hp.MaxHitPoints ||
                !hp.GetDamageSourceInfo().Equals(default(BuildingHP.DamageSourceInfo)) ||
                !AutoDisinfect(obj.GetComponent<AutoDisinfectable>()) || Disinfect(obj.GetComponent<Disinfectable>()) ||
                obj.GetComponent<BuildingFacade>().CurrentFacade != null)
                throw new InvalidDataException($"Unsupported {kind} condition or work order.");
            string subject = locker ? "Locker" : kind;
            foreach (var work in obj.GetComponents<Workable>())
                if (work.worker != null || work.WorkTimeRemaining != work.GetWorkTime() ||
                    (!(work is Storage) && StackSupport.Uses(work) != 0))
                    throw new InvalidDataException($"{subject} has work progress on {work.GetType().Name}.");
            var modifiers = obj.GetComponent<Klei.AI.Modifiers>();
            if (modifiers.amounts.Count != 0 || modifiers.sicknesses.Count != 0)
                throw new InvalidDataException($"{subject} has active modifiers.");
            var states = new Dictionary<Type, string>
            {
                { typeof(BuildingHP.SMInstance), "root.healthy.perfect" },
                { typeof(Repairable.SMInstance), "root.repaired" }
            };
            if (locker) states.Add(typeof(StorageController.Instance), "root.on");
            foreach (var machine in obj.GetComponent<StateMachineController>())
            {
                if (machine == null || !machine.IsRunning() || !states.TryGetValue(machine.GetType(), out string state) ||
                    machine.GetCurrentState()?.name != state)
                    throw new InvalidDataException($"Unsupported {kind} state machine.");
                states.Remove(machine.GetType());
            }
            if (states.Count != 0) throw new InvalidDataException($"Missing {kind} state machine.");
        }

        internal static bool ValidMaterial(BuildingDef def, TerrainCell construction) =>
            def != null && def.Mass != null && def.Mass.Length == 1 && def.Mass[0] == construction.Mass &&
            def.MaterialCategory != null && def.MaterialCategory.Length == 1 &&
            construction.Temperature > 0 && construction.Temperature <= 10000 &&
            ElementLoader.elementTable.TryGetValue((int)construction.Element, out var material) && material != null &&
            material.IsSolid && material.id == construction.Element && !material.disabled &&
            material.idx < ElementLoader.elements.Count && ElementLoader.elements[material.idx] == material &&
            MaterialSelector.GetValidMaterials(def.MaterialCategory[0], true).Contains(material.tag);

        internal static GameObject Create(GameObject prefab, int cell, int id, TerrainCell construction, int priority, float created)
        {
            var scene = prefab.GetComponent<BuildingComplete>().Def.SceneLayer;
            var obj = Util.KInstantiate(prefab, Grid.CellToPosCBC(cell, scene), Quaternion.identity, initialize_id: false);
            var identity = obj.GetComponent<KPrefabID>();
            identity.InstanceID = id;
            KPrefabIDTracker.Get().Register(identity);
            var element = obj.GetComponent<PrimaryElement>();
            element.SetElement(construction.Element, false);
            element.Mass = construction.Mass;
            element.Temperature = construction.Temperature;
            obj.SetActive(true);
            obj.GetComponent<Prioritizable>().SetMasterPriority(new PrioritySetting(PriorityScreen.PriorityClass.basic, priority));
            obj.GetComponent<BuildingComplete>().creationTime = created;
            obj.GetComponent<Deconstructable>().constructionElements = new[] { construction.Element.CreateTag() };
            return obj;
        }
    }
}
