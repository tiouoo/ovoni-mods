using System;
using Ovoni.Mods.EndlessGalaxy;
using static Ovoni.Common.OvoniLanguage;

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
        public static class UI
        {
            public static class OVONIENDLESSGALAXY
            {
                public static LocString ARCHIVED = Current.Text("Archived", ("zh", "已封存"));
                public static LocString RESTORE_FIRST = Current.Text("Restore this asteroid on the starmap first",
                    ("zh", "请先在星图中恢复这颗星球"));
            }
        }
    }
}
