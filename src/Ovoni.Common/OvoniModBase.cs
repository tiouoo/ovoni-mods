using System;
using HarmonyLib;
using KMod;

namespace Ovoni.Mods.DirectionalTransferArm
{
    /// <summary>
    /// Shared entry point for mods in this repository.
    /// </summary>
    public abstract class OvoniModBase : UserMod2
    {
        protected abstract Type LocalizationType { get; }

        protected virtual string ModId => GetType().Name;

        public override void OnLoad(Harmony harmony)
        {
            base.OnLoad(harmony);

            if (LocalizationType != null)
            {
                LocString.CreateLocStringKeys(LocalizationType, "STRINGS.");
            }

            harmony.PatchAll();
            ModLog.Info(ModId, "Loaded.");
        }
    }
}

