using System;
using System.Collections.Generic;
using HarmonyLib;
using KMod;
using Ovoni.Mods.AsteroidEditor;

namespace Ovoni.Common
{
    public sealed partial class OvoniMod
    {
        private const string ModId = "OvoniAsteroidEditor";
        private static Type LocalizationType => typeof(EditorStrings.UI);

        public override void OnAllModsLoaded(Harmony harmony, IReadOnlyList<Mod> mods) =>
            TraitPreview.Connect(harmony);
    }
}
