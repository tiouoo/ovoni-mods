using HarmonyLib;
using KMod;

namespace Ovoni.Common
{
    // KMod scans abstract types too. Compile exactly one UserMod2 per mod DLL.
    public sealed partial class OvoniMod : UserMod2
    {
        internal static OvoniLogger Log { get; } = new OvoniLogger(ModId);

        public override void OnLoad(Harmony harmony)
        {
            LocString.CreateLocStringKeys(LocalizationType, "STRINGS.");
            base.OnLoad(harmony);
            Configure();
            Log.Info("Loaded");
        }

        partial void Configure();
    }
}
