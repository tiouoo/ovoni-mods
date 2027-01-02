using System;
using System.Collections.Generic;
using HarmonyLib;
using KMod;
using Ovoni.Mods.DimensionalVault;

namespace Ovoni.Common
{
    public sealed partial class OvoniMod
    {
        internal const string ModId = "OvoniDimensionalVault";
        private static Type LocalizationType => typeof(VaultStrings.BUILDINGS);

        partial void Configure() => VaultOptions.Menu.Register(this, categoryTabs: true);

        public override void OnAllModsLoaded(Harmony harmony, IReadOnlyList<Mod> mods)
        {
            foreach (var other in mods)
                if (other.staticID == "Joello.BuildLiquid" && other.IsEnabledForActiveDlc() &&
                    other.loaded_mod_data?.dlls != null)
                    VaultBuildLiquid.Install(harmony, other.loaded_mod_data.dlls);
        }
    }
}

namespace Ovoni.Mods.DimensionalVault
{
    [HarmonyPatch(typeof(GeneratedBuildings), nameof(GeneratedBuildings.LoadGeneratedBuildings))]
    internal static class VaultPlanPatch
    {
        private static void Prefix()
        {
            AddPort("Base", SolidInConfig.ID, StorageLockerConfig.ID, "storage");
            AddPort("Base", SolidOutConfig.ID, SolidInConfig.ID, "storage");
            AddPort("Base", LiquidDepositConfig.ID, SolidOutConfig.ID, "storage");
            AddPort("Base", LiquidWithdrawConfig.ID, LiquidDepositConfig.ID, "storage");
            AddPort("Base", GasDepositConfig.ID, LiquidWithdrawConfig.ID, "storage");
            AddPort("Base", GasWithdrawConfig.ID, GasDepositConfig.ID, "storage");
            AddPort("Automation", VaultSensorConfig.ID, LogicWattageSensorConfig.ID, "sensors");
            AddPort("Automation", VaultTemperatureSensorConfig.ID, VaultSensorConfig.ID, "sensors");
            AddPort("Power", PowerInConfig.ID, BatteryConfig.ID, "batteries");
            AddPort("Power", PowerOutConfig.ID, PowerInConfig.ID, "batteries");
            if (DlcManager.FeatureRadiationEnabled())
            {
                AddPort("HEP", RadboltCollectorConfig.ID, HighEnergyParticleSpawnerConfig.ID, "producers");
                AddPort("HEP", RadboltReceiverConfig.ID, HighEnergyParticleRedirectorConfig.ID, "transmissions");
                AddPort("HEP", RadboltEmitterConfig.ID, RadboltReceiverConfig.ID, "transmissions");
            }
            AddPort("HVAC", GasInConfig.ID, GasVentConfig.ID);
            AddPort("HVAC", GasOutConfig.ID, GasInConfig.ID);
            AddPort("Plumbing", LiquidInConfig.ID, LiquidVentConfig.ID);
            AddPort("Plumbing", LiquidOutConfig.ID, LiquidInConfig.ID);
            AddPort("Conveyance", RailInConfig.ID, SolidConduitOutboxConfig.ID, "conveyancestructures");
            AddPort("Conveyance", RailOutConfig.ID, RailInConfig.ID, "conveyancestructures");
        }

        private static void AddPort(string category, string id, string after, string section = "pipes")
        {
            TUNING.BUILDINGS.PLANSUBCATEGORYSORTING[id] = section;
            ModUtil.AddBuildingToPlanScreen(category, id, section, after);
        }
    }

    [HarmonyPatch(typeof(PlanBuildingToggle), nameof(PlanBuildingToggle.Config))]
    internal static class VaultMenuIcon
    {
        private static void Postfix(BuildingDef def, UnityEngine.UI.Image ___buildingIcon)
        {
            // Leave room below the grid icon for two lines of translated building names.
            if (def.PrefabID is SolidInConfig.ID or SolidOutConfig.ID or LiquidDepositConfig.ID or
                LiquidWithdrawConfig.ID or GasDepositConfig.ID or GasWithdrawConfig.ID or VaultSensorConfig.ID or
                VaultTemperatureSensorConfig.ID or RailInConfig.ID or RailOutConfig.ID or
                RadboltCollectorConfig.ID or RadboltReceiverConfig.ID or
                RadboltEmitterConfig.ID)
                ___buildingIcon.rectTransform.pivot = new UnityEngine.Vector2(0.5f, 0.27f);
        }
    }

    [HarmonyPatch(typeof(SaveGame), "OnPrefabInit")]
    internal static class VaultSavePatch
    {
        private static void Postfix(SaveGame __instance)
        {
            __instance.gameObject.AddOrGet<VaultInventory>();
            VaultStorage.Configure(__instance.gameObject.AddOrGet<VaultStorage>(), false);
        }
    }
}
