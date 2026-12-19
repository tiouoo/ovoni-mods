using System.Linq;
using TUNING;
using UnityEngine;

namespace Ovoni.Mods.SweepBox
{
    public sealed class SweepBoxConfig : IBuildingConfig
    {
        public const string ID = "OvoniSweepBox";

        public override BuildingDef CreateBuildingDef()
        {
            var def = BuildingTemplates.CreateBuildingDef(ID, 1, 1, "ovonisweepbox_kanim", 30, 1f, new[] { 1f },
                MATERIALS.ANY_BUILDABLE, 9999f, BuildLocationRule.Anywhere, BUILDINGS.DECOR.NONE, NOISE_POLLUTION.NONE);
            def.SceneLayer = Grid.SceneLayer.Front;
            def.PreventBuildOverPlants = true;
            def.UseStructureTemperature = false;
            def.Floodable = false;
            def.Overheatable = false;
            def.Invincible = true;
            def.Repairable = false;
            def.Disinfectable = false;
            return def;
        }

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag)
        {
            BuildingConfigManager.Instance.IgnoreDefaultKComponent(typeof(RequiresFoundation), prefab_tag);
            Object.DestroyImmediate(go.GetComponent<Reconstructable>());
            Object.DestroyImmediate(go.GetComponent<Deconstructable>());
            Prioritizable.AddRef(go);
            go.AddOrGet<CopyBuildingSettings>().copyGroupTag = prefab_tag;
            go.AddOrGet<UserNameable>();
            go.AddOrGet<Notifier>();

            var storage = go.AddOrGet<Storage>();
            storage.capacityKg = SweepBox.DefaultTonnes * 1000f;
            storage.showInUI = true;
            storage.showCapacityStatusItem = true;
            storage.showCapacityAsMainStatus = true;
            storage.fetchCategory = Storage.FetchCategory.GeneralStorage;
            storage.storageFilters = STORAGEFILTERS.NOT_EDIBLE_SOLIDS.Union(STORAGEFILTERS.FOOD)
                .Union(STORAGEFILTERS.LIQUIDS).Union(STORAGEFILTERS.GASES)
                .Union(GameTags.MaterialBuildingElements)
                .Union(new[] { GameTags.Miscellaneous, GameTags.MiscPickupable }).ToList();
            go.AddOrGet<TreeFilterable>();
            go.AddOrGet<SweepBox>();
        }

        public override void DoPostConfigureComplete(GameObject go)
        {
            // The building needs nonzero physical mass, but its recipe consumes nothing.
            go.GetComponent<Building>().Def.CraftRecipe.Ingredients[0].amount = 0f;
            go.AddOrGetDef<StorageController.Def>();
        }
    }
}
