using System;
using HarmonyLib;
using Ovoni.Mods.SweepBox;
using UnityEngine;

namespace Ovoni.Common
{
    public sealed partial class OvoniMod
    {
        internal const string ModId = "OvoniSweepBox";
        private static Type LocalizationType => typeof(SweepBoxStrings.BUILDINGS);
    }
}

namespace Ovoni.Mods.SweepBox
{
    [HarmonyPatch(typeof(GeneratedBuildings), nameof(GeneratedBuildings.LoadGeneratedBuildings))]
    internal static class SweepBoxPlan
    {
        private static void Prefix()
        {
            string storage = TUNING.BUILDINGS.PlanSubcategoryName.storage.ToString();
            TUNING.BUILDINGS.PLANSUBCATEGORYSORTING[SweepBoxConfig.ID] = storage;
            ModUtil.AddBuildingToPlanScreen("Base", SweepBoxConfig.ID, storage, StorageLockerConfig.ID);
        }
    }

    [HarmonyPatch(typeof(ProductInfoScreen), nameof(ProductInfoScreen.SetMaterials))]
    internal static class HideBoxMaterials
    {
        private static void Postfix(ProductInfoScreen __instance, BuildingDef def)
        {
            if (def.PrefabID == SweepBoxConfig.ID)
                __instance.materialSelectionPanel.gameObject.SetActive(false);
        }
    }

    [HarmonyPatch(typeof(ResourceRemainingDisplayScreen), nameof(ResourceRemainingDisplayScreen.GetString))]
    internal static class BoxCost
    {
        private static bool Prefix(Recipe ___currentRecipe, ref string __result)
        {
            if (___currentRecipe == null || ___currentRecipe.Result != SweepBoxConfig.ID) return true;
            __result = SweepBoxStrings.BUILDINGS.OVONISWEEPBOX_FREE;
            return false;
        }
    }

    // Native storage rounds grams to a signed int, which overflows above 2147.48 tonnes.
    [HarmonyPatch(typeof(Storage), nameof(Storage.MassStored))]
    internal static class LargeBoxMass
    {
        private static void Postfix(Storage __instance, ref float __result)
        {
            if ((__result < 0f || __result >= int.MaxValue / 1000f) && __instance.GetComponent<SweepBox>() != null)
                __result = __instance.ExactMassStored();
        }
    }

    // The normal placement tool allows plans inside rock because duplicants dig before building.
    [HarmonyPatch(typeof(BuildingDef), nameof(BuildingDef.IsValidPlaceLocation),
        new[] { typeof(GameObject), typeof(int), typeof(Orientation), typeof(bool), typeof(string), typeof(bool) },
        new[] { ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Out, ArgumentType.Normal })]
    internal static class BoxLocation
    {
        private static void Postfix(BuildingDef __instance, int cell, ref string fail_reason, ref bool __result)
        {
            if (__result && __instance.PrefabID == SweepBoxConfig.ID && Grid.Solid[cell])
            {
                __result = false;
                fail_reason = STRINGS.UI.TOOLTIPS.HELP_BUILDLOCATION_OCCUPIED;
            }
        }
    }

    // TryPlace has already validated the cell. Replace just the construction site with a finished box.
    [HarmonyPatch(typeof(BuildingDef), nameof(BuildingDef.Instantiate))]
    internal static class PlaceSweepBox
    {
        private static bool Prefix(BuildingDef __instance, Vector3 pos, Orientation orientation, ref GameObject __result)
        {
            if (__instance.PrefabID != SweepBoxConfig.ID) return true;
            int cell = Grid.PosToCell(pos);
            if (__instance.IsValidBuildLocation(null, pos, orientation) && !Grid.Solid[cell])
                __result = __instance.Build(cell, orientation, null, new[] { SimHashes.Vacuum.CreateTag() },
                    __instance.Temperature, false, GameClock.Instance.GetTime());
            return false;
        }
    }
}
