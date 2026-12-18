using System;
using Ovoni.Mods.DirectionalTransferArm;

namespace Ovoni.Common
{
    public sealed partial class OvoniMod
    {
        private const string ModId = "OvoniDirectionalTransferArm";
        private static Type LocalizationType => typeof(DirectionalTransferArmStrings.UI);
    }
}
