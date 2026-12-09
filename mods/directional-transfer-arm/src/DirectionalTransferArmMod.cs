using HarmonyLib;
using KMod;

namespace OniMods.DirectionalTransferArm
{
    public sealed class DirectionalTransferArmMod : UserMod2
    {
        public override void OnLoad(Harmony harmony)
        {
            base.OnLoad(harmony);
            LocString.CreateLocStringKeys(
                typeof(DirectionalTransferArmStrings.UI),
                "STRINGS.");
            harmony.PatchAll();
        }
    }
}
