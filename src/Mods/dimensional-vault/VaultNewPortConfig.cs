using TUNING;
using UnityEngine;

namespace Ovoni.Mods.DimensionalVault
{
    public sealed class SolidInConfig : VaultDeviceConfig
    {
        public const string ID = "OvoniDimensionalVaultSolidIn";
        public SolidInConfig() : base(ID, false, false) { }
    }

    public sealed class SolidOutConfig : VaultDeviceConfig
    {
        public const string ID = "OvoniDimensionalVaultSolidOut";
        public SolidOutConfig() : base(ID, false, true) { }
    }

    public sealed class LiquidDepositConfig : VaultDeviceConfig
    {
        public const string ID = "OvoniDimensionalVaultLiquidDeposit";
        public LiquidDepositConfig() : base(ID, false, false) { }
    }

    public sealed class LiquidWithdrawConfig : VaultDeviceConfig
    {
        public const string ID = "OvoniDimensionalVaultLiquidWithdraw";
        public LiquidWithdrawConfig() : base(ID, false, true) { }
    }

    public sealed class GasDepositConfig : VaultDeviceConfig
    {
        public const string ID = "OvoniDimensionalVaultGasDeposit";
        public GasDepositConfig() : base(ID, false, false) { }
    }

    public sealed class GasWithdrawConfig : VaultDeviceConfig
    {
        public const string ID = "OvoniDimensionalVaultGasWithdraw";
        public GasWithdrawConfig() : base(ID, false, true) { }
    }

    public sealed class PowerInConfig : VaultDeviceConfig
    {
        public const string ID = "OvoniDimensionalVaultPowerIn";
        public PowerInConfig() : base(ID, true, false) { }
    }

    public sealed class PowerOutConfig : VaultDeviceConfig
    {
        public const string ID = "OvoniDimensionalVaultPowerOut";
        public PowerOutConfig() : base(ID, true, true) { }
    }

    public abstract class VaultDeviceConfig : IBuildingConfig
    {
        private readonly string id;
        private readonly bool power, output;

        protected VaultDeviceConfig(string id, bool power, bool output)
        {
            this.id = id;
            this.power = power;
            this.output = output;
        }

        public override BuildingDef CreateBuildingDef()
        {
            var def = BuildingTemplates.CreateBuildingDef(id, 1, power ? 1 : 2,
                id.ToLowerInvariant() + "_kanim", 30, 10f, BUILDINGS.CONSTRUCTION_MASS_KG.TIER2,
                MATERIALS.ALL_METALS, 1600f, power ? BuildLocationRule.Conduit : BuildLocationRule.OnFloor,
                BUILDINGS.DECOR.NONE, NOISE_POLLUTION.NONE);
            def.AudioCategory = "Metal";
            def.Overheatable = def.Floodable = false;
            def.AddLogicPowerPort = false;
            def.LogicInputPorts = LogicOperationalController.CreateSingleInputPortList(new CellOffset(0, power ? 0 : 1));
            if (power)
            {
                // Conduit reserves only the endpoint. WireBridge would require a two-ended network link.
                def.ObjectLayer = ObjectLayer.WireConnectors;
                def.SceneLayer = Grid.SceneLayer.WireBridges;
                def.Entombable = false;
                GeneratedBuildings.RegisterWithOverlay(OverlayScreen.WireIDs, id);
                def.RequiresPowerInput = !output;
                def.RequiresPowerOutput = output;
                def.PowerInputOffset = def.PowerOutputOffset = CellOffset.none;
                def.ViewMode = OverlayModes.Power.ID;
                if (output)
                {
                    def.GeneratorWattageRating = VaultGenerator.MaxWatts;
                    def.GeneratorBaseCapacity = VaultGenerator.MaxWatts * VaultPower.Step;
                }
            }
            return def;
        }

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag)
        {
            if (power)
                BuildingConfigManager.Instance.IgnoreDefaultKComponent(typeof(RequiresFoundation), prefab_tag);
            if (!power)
            {
                Prioritizable.AddRef(go);
                VaultStorage.Configure(go.AddOrGet<VaultStorage>(), output);
                go.AddOrGet<CopyBuildingSettings>().copyGroupTag = id;
            }
            else if (output)
            {
                go.AddOrGet<VaultGenerator>();
                go.AddOrGet<CopyBuildingSettings>().copyGroupTag = id;
            }
        }

        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGet<VaultLink>();
            go.AddOrGet<LogicOperationalController>();
            if (!power)
            {
                go.AddOrGet<VaultSolidPort>();
                if (id is SolidInConfig.ID or SolidOutConfig.ID or LiquidDepositConfig.ID or LiquidWithdrawConfig.ID)
                {
                    go.AddOrGet<Automatable>().SetAutomationOnly(false);
                    // Unity doesn't clone the private KSerialization field. Initialize before
                    // loading saved settings so existing stations without it still allow dupes.
                    go.GetComponent<KPrefabID>().instantiateFn += station =>
                        station.GetComponent<Automatable>().SetAutomationOnly(false);
                }
            }
            else
            {
                go.GetComponent<KPrefabID>().AddTag(GameTags.OverlayInFrontOfConduits);
                if (!output)
                {
                    Object.DestroyImmediate(go.GetComponent<RequireInputs>());
                    Object.DestroyImmediate(go.GetComponent<EnergyConsumer>());
                    go.AddOrGet<VaultCharger>();
                }
            }
        }
    }
}
