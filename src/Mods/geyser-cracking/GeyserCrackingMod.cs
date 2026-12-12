using System;
using System.Collections.Generic;
using HarmonyLib;
using KMod;
using Ovoni.Mods.GeyserCracking;
using PeterHan.PLib.Core;
using PeterHan.PLib.Options;

namespace Ovoni.Common
{
    public sealed partial class OvoniMod
    {
        private const string ModId = "OvoniGeyserCracking";
        private static Type LocalizationType => typeof(CrackingStrings.UI);

        partial void Configure()
        {
            PUtil.InitLibrary();
            new POptions().RegisterOptions(this, typeof(CrackingOptions));
        }

        public override void OnAllModsLoaded(Harmony harmony, IReadOnlyList<Mod> mods)
        {
            foreach (Mod other in mods)
            {
                if ((other.staticID == "2874440740.Steam" || other.staticID == "1730968929.Steam") &&
                    other.IsEnabledForActiveDlc())
                {
                    GeyserPatch.Disabled = true;
                    ModLog.Warning(ModId, "Cracking disabled. Disable the Workshop version and restart.");
                    break;
                }
            }
        }
    }
}
