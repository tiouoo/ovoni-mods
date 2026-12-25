using System.Collections.Generic;
using HarmonyLib;
using KSerialization;
using UnityEngine;
using Text = Ovoni.Mods.PlantAutoHarvest.HarvestStrings.UI.OVONIPLANTAUTOHARVEST;

namespace Ovoni.Mods.PlantAutoHarvest
{
    [HarmonyPatch(typeof(EntityConfigManager), nameof(EntityConfigManager.LoadGeneratedEntities))]
    internal static class PlantPrefabs
    {
        internal static readonly HashSet<string> Forage = new();
        internal static readonly Dictionary<string, string> Roots = new()
        {
            [ForestTreeBranchConfig.ID] = ForestTreeConfig.ID,
            [SpaceTreeBranchConfig.ID] = SpaceTreeConfig.ID,
            [VineBranchConfig.ID] = VineMotherConfig.ID,
            [SeaTreeBranchConfig.ID] = SeaTreeRootConfig.ID
        };

        private static void Postfix()
        {
            var plants = new HashSet<Tag>();
            foreach (var prefab in Assets.Prefabs)
            {
                string id = prefab.PrefabTag.ToString();
                if (prefab.TryGetComponent<BasicForagePlantPlanted>(out _)) Forage.Add(id);
                else if (!Roots.ContainsValue(id) &&
                    (prefab.GetComponent<Harvestable>() == null || prefab.GetComponent<Crop>() == null))
                    continue;

                prefab.gameObject.AddOrGet<PlantHarvest>();
                if (!prefab.TryGetComponent<CopyBuildingSettings>(out _))
                    prefab.gameObject.AddComponent<CopyBuildingSettings>().copyGroupTag = new Tag("OvoniPlantAutoHarvest");
                if (!Roots.ContainsKey(id))
                    plants.Add(prefab.PrefabTag);
            }
            HarvestOptions.AddPlants(plants);
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class PlantHarvest : KMonoBehaviour, ISim1000ms
    {
        private enum Choice { Default, Enabled, Disabled }

        [Serialize] private Choice choice;
        private Harvestable harvestable;
        private string species;
        private bool branch;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            harvestable = GetComponent<Harvestable>();
            string id = this.PrefabID().ToString();
            branch = PlantPrefabs.Roots.TryGetValue(id, out species);
            if (!branch) species = id;
            Subscribe((int)GameHashes.RefreshUserMenu, RefreshMenu);
            Subscribe((int)GameHashes.CopySettings, CopySettings);
        }

        private PlantHarvest ParentPlant()
        {
            GameObject parent;
            if (species == VineMotherConfig.ID)
                parent = gameObject.GetSMI<VineBranch.Instance>()?.Mother;
            else if (species == SeaTreeRootConfig.ID)
                parent = gameObject.GetSMI<SeaTreeBranch.Instance>()?.Root;
            else
            {
                var limb = gameObject.GetSMI<PlantBranch.Instance>();
                parent = limb != null && limb.HasTrunk ? limb.trunk.gameObject : null;
            }
            return parent == null ? null : parent.GetComponent<PlantHarvest>();
        }

        // Ignore the master switch here so edits and copies still work while paused.
        public bool Selected
        {
            get
            {
                if (choice != Choice.Default) return choice == Choice.Enabled;
                if (branch && ParentPlant() is PlantHarvest parent) return parent.Selected;
                return HarvestOptions.Instance.Allows(species);
            }
        }

        private void Set(bool value) => choice = value ? Choice.Enabled : Choice.Disabled;

        private void RefreshMenu(object data)
        {
            bool selected = Selected;
            string hint = !HarvestOptions.Instance.Enabled ? Text.PAUSED :
                selected ? Text.OFF_HINT : Text.ON_HINT;
            Game.Instance.userMenu.AddButton(gameObject, new KIconButtonMenu.ButtonInfo(
                "action_harvest", selected ? Text.DISABLE : Text.ENABLE, () => Set(!selected),
                Action.NumActions, null, null, null, hint));
            if (choice != Choice.Default)
                Game.Instance.userMenu.AddButton(gameObject, new KIconButtonMenu.ButtonInfo(
                    "action_cancel", Text.INHERIT, () => choice = Choice.Default,
                    Action.NumActions, null, null, null, Text.INHERIT_HINT));
        }

        private void CopySettings(object data)
        {
            if (data is GameObject source && source.TryGetComponent<PlantHarvest>(out var other))
            {
                Set(other.Selected);
                Game.Instance.userMenu.Refresh(gameObject);
            }
        }

        // Creature traps schedule their fruit 0.2 s later. Forage can play a final
        // animation before its sole drop. Keep the attribution on this plant only.
        internal bool Collecting { get; private set; }
        internal bool IsForage => PlantPrefabs.Forage.Contains(species);

        public void Sim1000ms(float dt)
        {
            if (Collecting && IsForage) return;
            Collecting = false;
            if (harvestable == null || !harvestable.CanBeHarvested || !HarvestOptions.Instance.Enabled ||
                !Selected || harvestable.worker != null || this.HasTag(GameTags.Uprooted))
                return;

            // Cancel the pending chore without changing the native HarvestWhenReady preference.
            if (harvestable.HasChore()) harvestable.ForceCancelHarvest(true);
            Collecting = true;
            try
            {
                harvestable.Harvest();
            }
            finally
            {
                if (!IsForage && species != CritterTrapPlantConfig.ID) Collecting = false;
            }
        }
    }

    // The stock copy tool checks buildings. Planted crops and branches can occupy the plant layer.
    [HarmonyPatch(typeof(CopySettingsTool), "OnDragTool")]
    internal static class CopyPlants
    {
        private static void Postfix(int cell, GameObject ___sourceGameObject,
            Dictionary<GameObject, KPrefabID> ___targets)
        {
            if (___sourceGameObject == null || !___sourceGameObject.TryGetComponent<PlantHarvest>(out _)) return;
            var target = CopyBuildingSettings.ResolveTarget(ObjectLayer.Plants, cell);
            if (target != null && target.gameObject != ___sourceGameObject && target.TryGetComponent<PlantHarvest>(out _))
                ___targets[target.gameObject] = target;
        }
    }

    [HarmonyPatch(typeof(Crop), nameof(Crop.SpawnAndGetSomeFruit))]
    internal static class MultiplyCrops
    {
        private static void Prefix(Crop __instance, Tag cropID, ref float amount)
        {
            if (!__instance.TryGetComponent<PlantHarvest>(out var plant) || !plant.Collecting) return;
            var options = HarvestOptions.Instance;
            if (options.MultiplyCrops && Assets.GetPrefab(cropID)?.GetComponent<Pickupable>() != null)
                amount *= options.CropMultiplier;
        }
    }

    [HarmonyPatch(typeof(SeedProducer), "ProduceSeed")]
    internal static class MultiplySeeds
    {
        private static void Prefix(SeedProducer __instance, ref int units, bool canMutate)
        {
            if (!__instance.TryGetComponent<PlantHarvest>(out var plant) || !plant.Collecting) return;
            var options = HarvestOptions.Instance;
            // The game implements one-off forage food as a seed drop.
            if (plant.IsForage)
            {
                if (options.MultiplyCrops) units *= options.CropMultiplier;
            }
            else if (canMutate && options.MultiplySeeds)
                units *= options.SeedMultiplier;
        }
    }
}
