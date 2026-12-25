using System;
using Ovoni.Mods.PlantAutoHarvest;

namespace Ovoni.Common
{
    public sealed partial class OvoniMod
    {
        private const string ModId = "OvoniPlantAutoHarvest";
        private static Type LocalizationType => typeof(HarvestStrings.UI);

        partial void Configure() => HarvestOptions.Register(this);
    }
}
