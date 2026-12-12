using System;

namespace Ovoni.Mods.DirectionalTransferArm
{
    public sealed class DirectionalTransferArmMod : OvoniModBase
    {
        protected override Type LocalizationType => typeof(DirectionalTransferArmStrings.UI);

        protected override string ModId => "DirectionalTransferArm";
    }
}

