using TUNING;
using UnityEngine;

namespace Ovoni.Mods.DimensionalVault
{
    public sealed class RailInConfig : VaultPortConfig
    {
        public const string ID = "OvoniDimensionalVaultRailIn";
        public RailInConfig() : base(ID, ConduitType.Solid, false) { }
    }

    public sealed class RailOutConfig : VaultPortConfig
    {
        public const string ID = "OvoniDimensionalVaultRailOut";
        public RailOutConfig() : base(ID, ConduitType.Solid, true) { }
    }

    public sealed class GasInConfig : VaultPortConfig
    {
        public const string ID = "OvoniDimensionalVaultGasIn";
        public GasInConfig() : base(ID, ConduitType.Gas, false) { }
    }

    public sealed class GasOutConfig : VaultPortConfig
    {
        public const string ID = "OvoniDimensionalVaultGasOut";
        public GasOutConfig() : base(ID, ConduitType.Gas, true) { }
    }

    public sealed class LiquidInConfig : VaultPortConfig
    {
        public const string ID = "OvoniDimensionalVaultLiquidIn";
        public LiquidInConfig() : base(ID, ConduitType.Liquid, false) { }
    }

    public sealed class LiquidOutConfig : VaultPortConfig
    {
        public const string ID = "OvoniDimensionalVaultLiquidOut";
        public LiquidOutConfig() : base(ID, ConduitType.Liquid, true) { }
    }

    public abstract class VaultPortConfig : IBuildingConfig
    {
        private readonly string id;
        private readonly ConduitType type;
        private readonly bool output;

        protected VaultPortConfig(string id, ConduitType type, bool output)
        {
            this.id = id;
            this.type = type;
            this.output = output;
        }

        public override BuildingDef CreateBuildingDef()
        {
            bool gas = type == ConduitType.Gas;
            bool rail = type == ConduitType.Solid;
            BuildingDef def = BuildingTemplates.CreateBuildingDef(id, 1, 1,
                id.ToLowerInvariant() + "_kanim", 30, 10f,
                BUILDINGS.CONSTRUCTION_MASS_KG.TIER1, MATERIALS.ALL_METALS, 1600f,
                BuildLocationRule.Conduit, BUILDINGS.DECOR.NONE, NOISE_POLLUTION.NONE);
            // Reserve just the pipe endpoint, like a bridge, leaving the building layer free.
            def.ObjectLayer = rail ? ObjectLayer.SolidConduitConnection :
                gas ? ObjectLayer.GasConduitConnection : ObjectLayer.LiquidConduitConnection;
            def.SceneLayer = rail ? Grid.SceneLayer.SolidConduitBridges :
                gas ? Grid.SceneLayer.GasConduitBridges : Grid.SceneLayer.LiquidConduitBridges;
            def.Entombable = false;
            def.Floodable = false;
            def.Overheatable = false;
            def.LogicInputPorts = LogicOperationalController.CreateSingleInputPortList(CellOffset.none);
            def.AudioCategory = "Metal";
            def.ViewMode = rail ? OverlayModes.SolidConveyor.ID :
                gas ? OverlayModes.GasConduits.ID : OverlayModes.LiquidConduits.ID;
            def.UtilityInputOffset = def.UtilityOutputOffset = new CellOffset(0, 0);
            if (output)
                def.OutputConduitType = type;
            else
                def.InputConduitType = type;
            GeneratedBuildings.RegisterWithOverlay(rail ? OverlayScreen.SolidConveyorIDs :
                gas ? OverlayScreen.GasVentIDs : OverlayScreen.LiquidVentIDs, id);
            return def;
        }

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag)
        {
            BuildingConfigManager.Instance.IgnoreDefaultKComponent(typeof(RequiresFoundation), prefab_tag);
        }

        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGet<VaultLink>();
            go.AddOrGet<CopyBuildingSettings>().copyGroupTag = id;
            go.GetComponent<KPrefabID>().AddTag(GameTags.OverlayInFrontOfConduits);
            if (output && type != ConduitType.Solid)
            {
                go.AddOrGet<Filterable>().filterElementState = type == ConduitType.Gas
                    ? Filterable.ElementState.Gas : Filterable.ElementState.Liquid;
            }
            else if (!output && type != ConduitType.Solid)
            {
                // BuildingLoader installs a second consumer for every input. Keep only the network endpoint.
                Object.DestroyImmediate(go.GetComponent<RequireInputs>());
                Object.DestroyImmediate(go.GetComponent<ConduitConsumer>());
            }
            go.AddOrGet<LogicOperationalController>();
            go.AddOrGet<VaultPort>();
        }
    }
}
