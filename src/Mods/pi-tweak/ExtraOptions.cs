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

        public bool AutoGene { get; set; }
        public bool AutoWarp { get; set; }
        public bool MiniPod { get; set; }
        public bool LargeDrainer { get; set; }
        public bool DreckoScales { get; set; }
        public bool SandboxToggle { get; set; }
        public bool CleanSave { get; set; }

        public bool WideSensors { get; set; }
        public bool LongTimers { get; set; }
        public bool MoreCritters { get; set; }
        public bool LoaderGate { get; set; }
        public bool LoaderFlush { get; set; }

        public bool DigWalls { get; set; }
        public bool DigNeutronium { get; set; }
        public bool DigFallen { get; set; }

        public bool NaturalTile { get; set; }
        public bool NaturalWall { get; set; }
        public bool WildPlant { get; set; }
        public bool DoubleMass { get; set; }
        private int naturalMass = 100, naturalTime = 3, plantTime = 5, hardness = 149;
        [Option(1, 2000)] public int NaturalMass { get => naturalMass; set => naturalMass = Clamp(value, 1, 2000); }
        [Option(1, 60)] public int NaturalTime { get => naturalTime; set => naturalTime = Clamp(value, 1, 60); }
        [Option(1, 60)] public int PlantTime { get => plantTime; set => plantTime = Clamp(value, 1, 60); }
        [Option(0, 255)] public int Hardness { get => hardness; set => hardness = Clamp(value, 0, 255); }

        public bool SmallJuicer { get; set; }
        public bool TubeLayers { get; set; }
        public bool TubeEntranceOverlap { get; set; }
        public bool MouldingOverlap { get; set; }
        public bool TubeTurns { get; set; }
        public bool DrywallCover { get; set; }
        public bool PlateCover { get; set; }

        public bool LiquidFrames { get; set; }
        public bool GasFrames { get; set; }
        public bool WireFrames { get; set; }
        public bool RefinedFrames { get; set; }

        public bool CleanFloor { get; set; }
        public bool NoInner { get; set; }
        public bool NoOuter { get; set; }
        public bool SortTrim { get; set; }

        public bool AlignBuildCategories { get; set; }
        public bool TallMenu { get; set; }
        public bool SplitPanel { get; set; }
        public bool TallVitals { get; set; }
        public bool TallFood { get; set; }
        public bool TallSchedule { get; set; }
        public bool TallJobs { get; set; }
        private int buildColumns = 3, buildRows = 8, tableHeight = 85;
        [Option(3, 12)] public int BuildColumns { get => buildColumns; set => buildColumns = Clamp(value, 3, 12); }
        [Option(4, 20)] public int BuildRows { get => buildRows; set => buildRows = Clamp(value, 4, 20); }
        [Option(40, 95)] public int TableHeight { get => tableHeight; set => tableHeight = Clamp(value, 40, 95); }

        // A matching active Workshop mod owns its feature. Keep the user's saved value intact.
        private static readonly Dictionary<string, string> Sources = new()
        {
            [nameof(NoVignette)] = "3460554894",
            [nameof(AutoGene)] = "2551341883",
            [nameof(AutoWarp)] = "2551341883",
            [nameof(MiniPod)] = "2603191165",
            [nameof(LargeDrainer)] = "3491359580",
            [nameof(DreckoScales)] = "3760439827",
            [nameof(SandboxToggle)] = "2549472747",
            [nameof(CleanSave)] = "2549472747",
            [nameof(WideSensors)] = "2277619848",
            [nameof(LongTimers)] = "2277619848",
            [nameof(MoreCritters)] = "2277619848",
            [nameof(LoaderGate)] = "3474301255",
            [nameof(LoaderFlush)] = "3474301255",
            [nameof(DigWalls)] = "3843274778",
            [nameof(DigNeutronium)] = "3843274778",
            [nameof(DigFallen)] = "3843274778",
            [nameof(NaturalTile)] = "3845182280",
            [nameof(NaturalWall)] = "3845182280",
            [nameof(WildPlant)] = "3845182280",
            [nameof(SmallJuicer)] = "3670726296",
            [nameof(TubeLayers)] = "3670726296",
            [nameof(TubeTurns)] = "3670726296",
            [nameof(DrywallCover)] = "1872105871",
            [nameof(PlateCover)] = "1872105871",
            [nameof(LiquidFrames)] = "3011189357",
            [nameof(GasFrames)] = "3011189357",
            [nameof(WireFrames)] = "3011189357",
            [nameof(RefinedFrames)] = "3011189357",
            [nameof(CleanFloor)] = "1937854017",
            [nameof(NoInner)] = "1937854017",
            [nameof(NoOuter)] = "1937854017",
            [nameof(SortTrim)] = "1937854017",
            [nameof(TallMenu)] = "1703611962",
            [nameof(SplitPanel)] = "3847957399",
            [nameof(TallVitals)] = "3406758275",
            [nameof(TallFood)] = "3406758275",
            [nameof(TallSchedule)] = "3406758275",
            [nameof(TallJobs)] = "3406758275",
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
            nameof(PreventLiquidPipePhaseChange), nameof(PreventGasPipePhaseChange),
            nameof(RailSafe), nameof(Terrain), nameof(Storm), nameof(FreePower), nameof(LullabyPowerSaving),
            nameof(Air), nameof(Healthy),
            nameof(Work), nameof(Skills), nameof(HeatSafe), nameof(ColdSafe), nameof(HarmSafe),
            nameof(AutoGene), nameof(AutoWarp), nameof(MiniPod), nameof(LargeDrainer), nameof(SandboxToggle), nameof(CleanSave),
            nameof(WideSensors), nameof(LongTimers), nameof(MoreCritters), nameof(LoaderGate), nameof(LoaderFlush),
            nameof(DigWalls), nameof(DigNeutronium), nameof(DigFallen),
            nameof(AlignBuildCategories), nameof(BuildColumns), nameof(TallMenu), nameof(BuildRows), nameof(SplitPanel),
            nameof(TallVitals), nameof(TallFood), nameof(TallSchedule), nameof(TallJobs), nameof(TableHeight),
            nameof(TubeTurns), nameof(Hardness), nameof(DoubleMass),
            nameof(Shorter), nameof(Instant), nameof(ResearchNow), nameof(NoEclipse), nameof(FixedSun), nameof(Sun)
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
            if (AlignBuildCategories != previous.AlignBuildCategories)
                Panels.RefreshCategories(PlanScreen.Instance);
            if (BuildColumns != previous.BuildColumns || TallMenu != previous.TallMenu || BuildRows != previous.BuildRows)
                PlanScreen.Instance?.ConfigurePanelSize();
            if (DigNeutronium != previous.DigNeutronium && !Managed(nameof(DigNeutronium)))
                Excavation.RefreshNeutronium();
            RefreshFacilities(previous);
            if (NoVignette != previous.NoVignette && !Managed(nameof(NoVignette)))
                VisualRules.RefreshVignette();
            if (!Managed(nameof(CustomSpeed)) && (CustomSpeed != previous.CustomSpeed ||
                Speed1 != previous.Speed1 || Speed2 != previous.Speed2 || Speed3 != previous.Speed3))
                VisualRules.ApplySpeed(SpeedControlScreen.Instance);
        }
    }
}
