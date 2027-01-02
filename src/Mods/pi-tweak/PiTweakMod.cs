using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KMod;
using Ovoni.Mods.BetterWires;
using Ovoni.Mods.PiTweak;

namespace Ovoni.Common
{
    public sealed partial class OvoniMod
    {
        private const string ModId = "OvoniPiTweak";
        private static Type LocalizationType => typeof(PiStrings.UI);

        partial void Configure()
        {
            _ = PiOptions.Active;
        }

        public override void OnAllModsLoaded(Harmony harmony, IReadOnlyList<Mod> mods)
        {
            var enabled = mods.Where(m => m.IsEnabledForActiveDlc()).ToList();
            if (enabled.Any(m => m.staticID == "OvoniBetterWires"))
                Log.Info("Better Wires detected. PiTweak owns wire settings");
            PiOptions.Detect(enabled);
            var ronivan = enabled.FirstOrDefault(m => m.staticID == "RonivansLegacy_ChemicalProcessing");
            IndustrialAutomation.Available = ronivan?.loaded_mod_data != null;
            if (ronivan?.loaded_mod_data?.dlls != null)
                RonivanPipes.Install(harmony, ronivan.loaded_mod_data.dlls);
            Pod.External = enabled.Any(m => m.staticID == "laz_yh.SelectLastCarePackage" || m.label.id == "3280056840");
            Pod.ExternalRefresh = enabled.Any(m => m.label.id == "1724518038" || m.label.id == "2317581286" ||
                m.label.id == "2856555858");
            if (PiOptions.Active.Custom || PiOptions.Active.Unlimited)
                WirePatch.Install(harmony, PiOptions.Active.Rating);
            PiStrings.Register(this);
        }
    }
}
