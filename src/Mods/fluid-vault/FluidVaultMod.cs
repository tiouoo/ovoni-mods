using System;
using HarmonyLib;
using Ovoni.Mods.FluidVault;

namespace Ovoni.Common
{
    public sealed partial class OvoniMod
    {
        internal const string ModId = "OvoniFluidVault";
        private static Type LocalizationType => typeof(VaultStrings.BUILDINGS);
    }
}

namespace Ovoni.Mods.FluidVault
{
    [HarmonyPatch(typeof(GeneratedBuildings), nameof(GeneratedBuildings.LoadGeneratedBuildings))]
    internal static class VaultPlanPatch
    {
        private static void Prefix()
        {
            AddPort("HVAC", GasInConfig.ID, GasVentConfig.ID);
            AddPort("HVAC", GasOutConfig.ID, GasInConfig.ID);
            AddPort("Plumbing", LiquidInConfig.ID, LiquidVentConfig.ID);
            AddPort("Plumbing", LiquidOutConfig.ID, LiquidInConfig.ID);
        }

        private static void AddPort(string category, string id, string after)
        {
            string pipes = TUNING.BUILDINGS.PlanSubcategoryName.pipes.ToString();
            TUNING.BUILDINGS.PLANSUBCATEGORYSORTING[id] = pipes;
            ModUtil.AddBuildingToPlanScreen(category, id, pipes, after);
        }
    }

    [HarmonyPatch(typeof(SaveGame), "OnPrefabInit")]
    internal static class VaultSavePatch
    {
        private static void Postfix(SaveGame __instance)
        {
            __instance.gameObject.AddOrGet<VaultInventory>();
        }
    }
}
