using System;
using Ovoni.Common;

namespace Ovoni.DirectionalTransferArm
{
    public sealed class DirectionalTransferArmMod : OvoniModBase
    {
        protected override Type LocalizationType => typeof(DirectionalTransferArmStrings.UI);

        protected override string ModId => "DirectionalTransferArm";
    }
}

