using HarmonyLib;
using KMod;

namespace Ovoni.Common
{
    // KMod scans abstract types too. Compile exactly one UserMod2 per mod DLL.
    public sealed partial class OvoniMod : UserMod2
    {
        public override void OnLoad(Harmony harmony)
        {
            LocString.CreateLocStringKeys(LocalizationType, "STRINGS.");
            base.OnLoad(harmony);
            Configure();
            ModLog.Info(ModId, "Loaded.");
        }

        partial void Configure();
    }
}
