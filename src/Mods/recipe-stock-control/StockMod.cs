using System;
using System.IO;
using HarmonyLib;
using Ovoni.Mods.RecipeStockControl;
using UnityEngine;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("StockProbe")]

namespace Ovoni.Common
{
    public sealed partial class OvoniMod
    {
        private const string ModId = "OvoniRecipeStockControl";
        private static Type LocalizationType => typeof(StockText);

        partial void Configure()
        {
            string file = Path.Combine(path, "translations", Localization.GetCurrentLanguageCode() + ".po");
            if (!File.Exists(file)) return;
            try
            {
                string parameters = "", links = "", counts = "";
                Localization.OverloadStrings(Localization.LoadStringsFile(file, false), "STRINGS.StockText",
                    LocalizationType, ref parameters, ref links, ref counts);
                if (parameters.Length + links.Length + counts.Length > 0)
                    Log.Warning(parameters + links + counts);
            }
            catch (Exception error) { Log.Warning(error.Message); }
        }
    }
}

namespace Ovoni.Mods.RecipeStockControl
{
    [HarmonyPatch(typeof(SaveGame), "OnPrefabInit")]
    internal static class StockSavePatch
    {
        private static void Postfix(SaveGame __instance) => __instance.gameObject.AddOrGet<StockMonitor>();
    }

    [HarmonyPatch(typeof(Assets), nameof(Assets.AddBuildingDef))]
    internal static class StockBuildingPatch
    {
        private static void Postfix(BuildingDef def)
        {
            GameObject go = def.BuildingComplete;
            if (go == null) return;
            if (go.GetComponent<Reservoir>() != null)
                go.AddOrGet<StockTank>();
            if (go.GetComponent<ComplexFabricator>() != null ||
                (go.GetComponent<Operational>() != null && (go.GetComponent<ElementConverter>() != null ||
                 go.GetComponent<EnergyGenerator>() != null)))
            {
                go.AddOrGet<CopyBuildingSettings>();
                go.AddOrGet<StockControl>();
            }
        }
    }
}
