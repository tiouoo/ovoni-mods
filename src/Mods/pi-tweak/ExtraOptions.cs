using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Ovoni.Options;

namespace Ovoni.Mods.PiTweak
{
    public sealed partial class PiOptions
    {
        public bool NoVignette { get; set; }
        public bool CustomSpeed { get; set; }
        private int slow = 1, fast = 2, ultra = 3;
        [Option(1, 30)] public int Speed1 { get => slow; set => slow = Clamp(value, 1, 30); }
        [Option(1, 30)] public int Speed2 { get => fast; set => fast = Clamp(value, 1, 30); }
        [Option(1, 30)] public int Speed3 { get => ultra; set => ultra = Clamp(value, 1, 30); }

        // A matching active Workshop mod owns its feature. Keep the user's saved value intact.
        private static readonly Dictionary<string, string> Sources = new()
        {
            [nameof(NoVignette)] = "3460554894",
            [nameof(CustomSpeed)] = "2002421412"
        };

        private static readonly HashSet<string> Delegated = new();
        internal static bool Managed(string name) => Delegated.Contains(name);

        internal static void Detect(IEnumerable<KMod.Mod> enabled)
        {
            var ids = new HashSet<string>(enabled.Select(m => m.label.id));
            foreach (var pair in Sources)
                if (ids.Contains(pair.Value))
                {
                    Delegated.Add(pair.Key);
                    typeof(PiOptions).GetProperty(pair.Key).SetValue(Active, false);
                }
        }

        private static readonly HashSet<string> Live = new()
        {
            nameof(NoVignette), nameof(CustomSpeed), nameof(Speed1), nameof(Speed2), nameof(Speed3),
            nameof(SolarSafe), nameof(SolarImpact), nameof(SolarHeat), nameof(NoHeat), nameof(NoCold),
            nameof(NoCorrosion), nameof(NoImpact), nameof(NoEnvironment), nameof(LiquidPipe), nameof(GasPipe),
            nameof(RailSafe), nameof(Terrain), nameof(Storm), nameof(FreePower), nameof(Air), nameof(Healthy),
            nameof(Work), nameof(Skills), nameof(HeatSafe), nameof(ColdSafe), nameof(HarmSafe),
            nameof(Shorter), nameof(Instant), nameof(ResearchNow), nameof(FixedSun), nameof(Sun)
        };

        internal static bool IsLive(string name) => Live.Contains(name);

        protected override void OnSaved(PiOptions previous)
        {
            foreach (string name in Live)
            {
                if (Managed(name)) continue;
                PropertyInfo property = typeof(PiOptions).GetProperty(name);
                property.SetValue(Active, property.GetValue(this));
            }
            if (Game.Instance == null) return;
            if (NoVignette != previous.NoVignette && !Managed(nameof(NoVignette)))
                VisualRules.RefreshVignette();
            if (!Managed(nameof(CustomSpeed)) && (CustomSpeed != previous.CustomSpeed ||
                Speed1 != previous.Speed1 || Speed2 != previous.Speed2 || Speed3 != previous.Speed3))
                VisualRules.ApplySpeed(SpeedControlScreen.Instance);
        }
    }
}
