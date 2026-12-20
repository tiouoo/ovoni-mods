using Ovoni.Options;

namespace Ovoni.Mods.CameraZoom
{
    public sealed class ZoomOptions : OvoniOptions<ZoomOptions>
    {
        private const int NearMin = 200, NearMax = 10000;
        private const int FarMin = 0, FarMax = 100;
        private int maxZoomPercent = 2000;
        private int minZoomPercent;

        protected override void OnSaved(ZoomOptions previous)
        {
            if (Game.Instance != null && CameraController.Instance != null)
                ZoomPatch.ApplyLimits(CameraController.Instance);
        }

        [Option(NearMin, NearMax)]
        public int MaxZoomPercent
        {
            get => maxZoomPercent;
            set => maxZoomPercent = Clamp(value, NearMin, NearMax);
        }

        [Option(FarMin, FarMax)]
        public int MinZoomPercent
        {
            get => minZoomPercent;
            set => minZoomPercent = Clamp(value, FarMin, FarMax);
        }
    }
}
