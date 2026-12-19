using System;
using Ovoni.Mods.NotificationControl;

namespace Ovoni.Common
{
    public sealed partial class OvoniMod
    {
        private const string ModId = "OvoniNotificationControl";
        private static Type LocalizationType => typeof(NotificationStrings.UI);

        partial void Configure()
        {
            NotificationOptions.BuildOptions().Register(this, categoryTabs: true);
        }
    }
}
