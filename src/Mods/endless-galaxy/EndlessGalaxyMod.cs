using System;
using Ovoni.Mods.EndlessGalaxy;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("GalaxyProbe")]

namespace Ovoni.Common
{
    public sealed partial class OvoniMod
    {
        private const string ModId = "OvoniEndlessGalaxy";
        private static Type LocalizationType => typeof(EndlessGalaxyStrings);
    }
}

namespace Ovoni.Mods.EndlessGalaxy
{
    internal static class EndlessGalaxyStrings
    {
    }
}
