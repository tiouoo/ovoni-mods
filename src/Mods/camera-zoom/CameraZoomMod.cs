using System;
using Ovoni.Mods.CameraZoom;
using Ovoni.Options;
using Text = Ovoni.Mods.CameraZoom.ZoomStrings.UI.OVONICAMERAZOOM;

namespace Ovoni.Common
{
    public sealed partial class OvoniMod
    {
        private const string ModId = "OvoniCameraZoom";
        private static Type LocalizationType => typeof(ZoomStrings.UI);

        partial void Configure()
        {
            new OvoniOptionsBuilder<ZoomOptions>()
                .Add(nameof(ZoomOptions.MaxZoomPercent), Text.MAX_ZOOM, Text.MAX_ZOOM_TOOLTIP)
                .Add(nameof(ZoomOptions.MinZoomPercent), Text.MIN_ZOOM, Text.MIN_ZOOM_TOOLTIP)
                .Register(this);
        }
    }
}
