using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using KSerialization;
using TUNING;
using UnityEngine;
using static Ovoni.Mods.PiTweak.PiOptions;

namespace Ovoni.Mods.PiTweak
{
    internal sealed class NaturalSite : IBuildingConfig
    {
        internal const string Tile = "OvoniNaturalTile", Wall = "OvoniNaturalWall", Plant = "OvoniWildPlant";
        private readonly string id;

        private NaturalSite(string id) => this.id = id;

        internal static void Register()
        {
            void Add(string name, bool show)
            {
                Construction.Declare(name, PiStrings.SiteName(name), PiStrings.SiteEffect(name), "Farm", FarmTileConfig.ID, show);
                BuildingConfigManager.Instance.RegisterBuilding(new NaturalSite(name));
            }
            if (Active.WildPlant) Assets.AddCountableTag(GameTags.Seed);
            Add(Plant, Active.WildPlant);
            if (DlcManager.IsContentSubscribed("DLC5_ID")) Add(Wall, Active.NaturalWall);
            Add(Tile, Active.NaturalTile);
        }

        public override BuildingDef CreateBuildingDef()
        {
            bool plant = id == Plant;
            var def = BuildingTemplates.CreateBuildingDef(id, 1, 1, plant ? "planterbox_kanim" :
                id == Wall ? "walls_kanim" : "farmtilerotating_kanim", 30,
                plant ? Active.PlantTime : Active.NaturalTime, new float[] { plant ? 1 : Active.NaturalMass },
                new[] { plant ? GameTags.Seed.Name : "Farmable&BuildableRaw&Metal&ConsumableOre&Ice" },
                9999, BuildLocationRule.Anywhere, BUILDINGS.DECOR.NONE, NOISE_POLLUTION.NONE);
            def.Floodable = def.Entombable = def.Overheatable = false;
            def.DragBuild = true;
            def.PreventBuildOverPlants = true;
            def.AudioCategory = "HollowMetal";
            def.AudioSize = "small";
            if (id == Wall) def.ObjectLayer = ObjectLayer.Backwall;
            if (plant) def.ObjectLayer = ObjectLayer.AttachableBuilding;
            return def;
        }

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag)
        {
            GeneratedBuildings.MakeBuildingAlwaysOperational(go);
            BuildingConfigManager.Instance.IgnoreDefaultKComponent(typeof(RequiresFoundation), prefab_tag);
        }

        public override void DoPostConfigureComplete(GameObject go)
        {
            go.GetComponent<Deconstructable>().allowDeconstruction = false;
            go.AddOrGet<FinishSite>();
        }

        public override void DoPostConfigureUnderConstruction(GameObject go)
        {
            if (id == Plant) go.AddOrGet<SeedOrder>();
        }
    }

    [HarmonyPatch]
    internal static class SeedMaterials
    {
        // Keep seeds out of the global list of elements and other buildings' recipes.
        [HarmonyPostfix, HarmonyPatch(typeof(MaterialSelector), nameof(MaterialSelector.GetValidMaterials))]
        private static void Seeds(Tag _materialTypeTag, List<Tag> __result)
        {
            if (_materialTypeTag != GameTags.Seed) return;
            foreach (var category in new[] { GameTags.Seed, GameTags.CropSeed, GameTags.DecorSeed,
                GameTags.WaterSeed, GameTags.BackwallSeed, GameTags.LargeSeed })
                foreach (var prefab in Assets.GetPrefabsWithTag(category))
                    if (prefab.GetComponent<PlantableSeed>() != null && !__result.Contains(prefab.PrefabID()))
                        __result.Add(prefab.PrefabID());
        }

        [HarmonyPostfix, HarmonyPatch(typeof(MaterialSelectionPanel), nameof(MaterialSelectionPanel.Filter))]
        private static void Available(Tag _materialCategoryTag, ref MaterialSelectionPanel.SelectedElemInfo __result)
        {
            if (_materialCategoryTag != GameTags.Seed || ClusterManager.Instance?.activeWorld == null) return;
            var inventory = ClusterManager.Instance.activeWorld.worldInventory;
            foreach (Tag seed in MaterialSelector.GetValidMaterials(GameTags.Seed))
            {
                float amount = inventory.GetAmount(seed, includeRelatedWorlds: true);
                if (amount <= __result.kgAvailable) continue;
                __result.element = seed;
                __result.kgAvailable = amount;
            }
        }

        // Only these three construction paths require a primary element for the first ingredient.
        [HarmonyTranspiler, HarmonyPatch(typeof(BuildingDef), nameof(BuildingDef.Instantiate))]
        private static IEnumerable<CodeInstruction> Material(IEnumerable<CodeInstruction> instructions)
        {
            var lookup = AccessTools.Method(typeof(ElementLoader), nameof(ElementLoader.GetElement), new[] { typeof(Tag) });
            foreach (var op in instructions)
            {
                if (op.Calls(lookup)) op.operand = AccessTools.Method(typeof(SeedMaterials), nameof(Primary));
                yield return op;
            }
        }

        [HarmonyTranspiler, HarmonyPatch(typeof(BuildingDef), nameof(BuildingDef.Create))]
        private static IEnumerable<CodeInstruction> Create(IEnumerable<CodeInstruction> instructions) => Material(instructions);

        [HarmonyTranspiler, HarmonyPatch(typeof(Constructable), "OnSpawn")]
        private static IEnumerable<CodeInstruction> Order(IEnumerable<CodeInstruction> instructions) => Material(instructions);

        private static Element Primary(Tag tag)
        {
            var element = ElementLoader.GetElement(tag);
            if (element != null) return element;
            var prefab = Assets.TryGetPrefab(tag);
            return prefab != null && prefab.GetComponent<PlantableSeed>() != null ?
                prefab.GetComponent<PrimaryElement>().Element : null;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(BuildingDef), nameof(BuildingDef.Create))]
        private static void Before(BuildingDef __instance, Storage resource_storage, out List<string> __state)
        {
            __state = null;
            if (__instance.PrefabID != NaturalSite.Plant || resource_storage == null) return;
            var seed = resource_storage.items.FirstOrDefault(item => item != null && item.GetComponent<PlantableSeed>() != null);
            if (seed != null) __state = seed.GetComponent<MutantPlant>()?.MutationIDs;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(BuildingDef), nameof(BuildingDef.Create))]
        private static void After(BuildingDef __instance, IList<Tag> selected_elements, GameObject __result, List<string> __state)
        {
            if (__instance.PrefabID != NaturalSite.Plant) return;
            var site = __result.GetComponent<FinishSite>();
            site.seed = selected_elements[0];
            site.mutations = __state;
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    internal sealed class FinishSite : KMonoBehaviour, ISaveLoadable
    {
        [Serialize] internal Tag seed;
        [Serialize] internal List<string> mutations;

        private void LateUpdate()
        {
            // Scripts may run LateUpdate before the game has spawned the building and registered it.
            var inventory = BuildingInventory.Instance;
            var tag = this.PrefabID();
            if (inventory == null || inventory.BuildingCount(tag) == 0 ||
                !inventory.GetBuildings(tag).Contains(GetComponent<BuildingComplete>())) return;
            enabled = false;
            int cell = Grid.PosToCell(this);
            var material = GetComponent<PrimaryElement>();
            if (this.PrefabID() == NaturalSite.Plant)
                Sow(cell);
            else
            {
                float mass = GetComponent<Building>().Def.Mass[0];
                float amount = mass * (Active.DoubleMass ? 2 : 1);
                if (this.PrefabID() == NaturalSite.Wall && !BackwallManager.HasBackwall(cell))
                    SimMessages.SetBackwallData(cell, material.Element.idx, amount, material.Temperature);
                else if (this.PrefabID() == NaturalSite.Tile && !Grid.Solid[cell])
                    SimMessages.ReplaceAndDisplaceElement(cell, material.ElementID, CellEventLogger.Instance.SimCellOccupierOnSpawn,
                        amount, material.Temperature, material.DiseaseIdx, material.DiseaseCount);
                else
                    material.Element.substance.SpawnResource(transform.position, mass, material.Temperature,
                        material.DiseaseIdx, material.DiseaseCount);
            }
            Util.KDestroyGameObject(gameObject);
        }

        private void Sow(int cell)
        {
            var prefab = Assets.TryGetPrefab(seed);
            if (prefab == null) return;
            var planting = prefab.GetComponent<PlantableSeed>();
            bool wall = planting.requireBackWallPlantable;
            int ground = wall ? cell : planting.Direction == SingleEntityReceptacle.ReceptacleDirection.Bottom ?
                Grid.CellAbove(cell) : Grid.CellBelow(cell);
            var plant = Assets.GetPrefab(planting.PlantID);
            var position = Grid.CellToPosCBC(cell, Grid.SceneLayer.BuildingFront);
            bool valid = Grid.IsValidCell(ground) && !Grid.Solid[cell] && Grid.Objects[cell, (int)ObjectLayer.Plants] == null;
            var plot = valid && !wall && Grid.Solid[ground] ?
                Grid.Objects[ground, (int)ObjectLayer.Building]?.GetComponent<PlantablePlot>() : null;
            if (plot != null && plot.Occupant == null && plot.Direction == planting.Direction &&
                plot.possibleDepositObjectTags.Any(t => prefab.HasTag(t)))
            {
                plot.ForceDeposit(Spawn(prefab, position));
                return;
            }
            var soil = valid ? (wall ? BackwallManager.At(cell).Element : Grid.Element[ground]) : null;
            if (soil != null && soil.IsSolid && (wall || !Grid.Foundation[ground]) &&
                soil.hardness <= Active.Hardness && (!planting.replantGroundTag.IsValid || soil.HasTag(planting.replantGroundTag)) &&
                (plant.GetComponent<UprootedMonitor>()?.IsSuitableFoundation(cell) ?? true) &&
                (plant.GetComponent<EntombVulnerable>()?.IsCellSafe(cell) ?? true) &&
                (plant.GetComponent<OccupyArea>()?.CanOccupyArea(cell, ObjectLayer.Building) ?? true))
            {
                Spawn(plant, position);
                return;
            }
            var refund = Spawn(prefab, position);
            PopFXManager.Instance.SpawnFX(Assets.GetSprite("action_cancel"), PiStrings.InvalidSoil, refund.transform);
        }

        private GameObject Spawn(GameObject prefab, Vector3 pos)
        {
            var obj = GameUtil.KInstantiate(prefab, pos, Grid.SceneLayer.BuildingFront);
            if (mutations != null) obj.GetComponent<MutantPlant>()?.SetSubSpecies(mutations);
            obj.SetActive(true);
            return obj;
        }
    }
}
