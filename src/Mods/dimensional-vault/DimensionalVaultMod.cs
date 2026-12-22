using System;
using HarmonyLib;
using Ovoni.Mods.DimensionalVault;

namespace Ovoni.Common
{
    public sealed partial class OvoniMod
    {
        internal const string ModId = "OvoniDimensionalVault";
        private static Type LocalizationType => typeof(VaultStrings.BUILDINGS);

        partial void Configure() => VaultOptions.Menu.Register(this, categoryTabs: true);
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
            AddPort("Power", PowerInConfig.ID, BatteryConfig.ID, "batteries");
            AddPort("Power", PowerOutConfig.ID, PowerInConfig.ID, "batteries");
            AddPort("HVAC", GasInConfig.ID, GasVentConfig.ID);
            AddPort("HVAC", GasOutConfig.ID, GasInConfig.ID);
            AddPort("Plumbing", LiquidInConfig.ID, LiquidVentConfig.ID);
            AddPort("Plumbing", LiquidOutConfig.ID, LiquidInConfig.ID);
        }

        private static void AddPort(string category, string id, string after, string section = "pipes")
        {
            TUNING.BUILDINGS.PLANSUBCATEGORYSORTING[id] = section;
            ModUtil.AddBuildingToPlanScreen(category, id, section, after);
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
