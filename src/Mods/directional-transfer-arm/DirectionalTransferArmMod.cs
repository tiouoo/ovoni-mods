using System;
using Ovoni.Mods.DirectionalTransferArm;

namespace Ovoni.Common
{
    public sealed partial class OvoniMod
    {
        private const string ModId = "DirectionalTransferArm";
        private static Type LocalizationType => typeof(DirectionalTransferArmStrings.UI);
    }
}
