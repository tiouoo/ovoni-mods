using Ovoni.Mods.BetterWires;
using Ovoni.Options;

namespace Ovoni.Mods.PiTweak
{
    public sealed partial class PiOptions : WireSettings<PiOptions>
    {
        private const int MaxBoost = 1000, MaxCut = 99, MaxLight = 500;

        // Prefabs and simulation elements must agree for the whole game session.
        internal static PiOptions Active { get; } = (PiOptions)Instance.MemberwiseClone();

        private void RefreshFacilities(PiOptions previous)
        {
            if (LullabyPowerSaving != previous.LullabyPowerSaving)
                foreach (var incubator in UnityEngine.Object.FindObjectsByType<IncubatorStandby>(UnityEngine.FindObjectsSortMode.None))
                    incubator.Refresh();
            if (LoaderGate != previous.LoaderGate && !Managed(nameof(LoaderGate)))
                foreach (var loader in UnityEngine.Object.FindObjectsByType<SolidConduitInbox>(UnityEngine.FindObjectsSortMode.None))
                    Automation.Refresh(loader);
            if (MiniPod != previous.MiniPod && !Managed(nameof(MiniPod)))
                foreach (var pad in Components.Telepads.Items) Facilities.SetPod(pad, MiniPod);
            if (LargeDrainer != previous.LargeDrainer && !Managed(nameof(LargeDrainer)))
                foreach (var drainer in UnityEngine.Object.FindObjectsByType<BottleEmptier>(UnityEngine.FindObjectsSortMode.None))
                    if (drainer.PrefabID() == BottleEmptierConduitLiquidConfig.ID)
                    {
                        drainer.GetComponent<Storage>().capacityKg = LargeDrainer ? 1600f : 200f;
                        drainer.smi?.RefreshChore();
                    }
        }

        internal int Rating(Wire.WattageRating rating, bool bridge) =>
            Unlimited ? 1000000000 : Custom ? Capacity(rating, bridge) : 0;

        public bool SolarSafe { get; set; }
        public bool SolarHeat { get; set; }
        public bool SolarImpact { get; set; }
        public bool SolarClear { get; set; }
        public bool NoHeat { get; set; }
        public bool NoCold { get; set; }
        public bool NoCorrosion { get; set; }
        public bool NoImpact { get; set; }
        public bool NoEnvironment { get; set; }
        public bool DryBuildings { get; set; }
        public bool FastBuild { get; set; }
        public bool FastRemove { get; set; }
        public bool BackgroundLadder { get; set; }

        public bool LiquidPipe { get; set; }
        public bool GasPipe { get; set; }
        public bool PreventLiquidPipePhaseChange { get; set; }
        public bool PreventGasPipePhaseChange { get; set; }
        public bool RailSafe { get; set; }
        public bool BigPipes { get; set; }
        internal const int MaxPacket = 10000;
        private const int MinLiquid = 11, MinGas = 2;
        private int liquidPacket = MaxPacket, gasPacket = MaxPacket;

        [Option(MinLiquid, MaxPacket)]
        public int LiquidPacket
        {
            get => liquidPacket;
            set => liquidPacket = Clamp(value, MinLiquid, MaxPacket);
        }

        [Option(MinGas, MaxPacket)]
        public int GasPacket
        {
            get => gasPacket;
            set => gasPacket = Clamp(value, MinGas, MaxPacket);
        }

        public bool RocketFuelPort { get; set; }
        public bool BigRails { get; set; }
        public bool Fresh { get; set; }
        public bool BigStorage { get; set; }
        public bool BigLiquids { get; set; }
        public bool BigGases { get; set; }

        public bool Unlimited { get; set; }
        public bool Custom { get; set; }
        public bool BigBattery { get; set; }
        public bool NoLeak { get; set; }
        public bool FreePower { get; set; }
        public bool LullabyPowerSaving { get; set; }
        public bool FreeGenerator { get; set; }

        public bool SteamAwake { get; set; }
        public bool SteamFlow { get; set; }
        public bool SpringAwake { get; set; }
        public bool SpringFlow { get; set; }
        public bool VentAwake { get; set; }
        public bool VentFlow { get; set; }
        public bool VolcanoAwake { get; set; }
        public bool VolcanoFlow { get; set; }

        public bool Fed { get; set; }
        public bool Air { get; set; }
        public bool Charged { get; set; }
        public bool Rested { get; set; }
        public bool Calm { get; set; }
        public bool Healthy { get; set; }
        public bool Breath { get; set; }
        public bool HeatSafe { get; set; }
        public bool ColdSafe { get; set; }
        public bool HarmSafe { get; set; }

        private int stats;
        [Option(0, MaxBoost)]
        public int Stats
        {
            get => stats;
            set => stats = Clamp(value, 0, MaxBoost);
        }
        private int work;
        [Option(0, MaxBoost)]
        public int Work
        {
            get => work;
            set => work = Clamp(value, 0, MaxBoost);
        }
        private int move;
        [Option(0, MaxBoost)]
        public int Move
        {
            get => move;
            set => move = Clamp(value, 0, MaxBoost);
        }
        public bool Skills { get; set; }
        public bool Materials { get; set; }
        public bool Fuel { get; set; }
        public bool AutoAdvancedRefinery { get; set; }
        public bool AutoArcFurnace { get; set; }
        public bool AutoPlasmaFurnace { get; set; }
        public bool AutoMixingUnit { get; set; }
        public bool AutoAdvancedKiln { get; set; }
        public bool AutoCementMixer { get; set; }
        private int shorter;
        [Option(0, MaxCut)]
        public int Shorter
        {
            get => shorter;
            set => shorter = Clamp(value, 0, MaxCut);
        }
        public bool Instant { get; set; }
        private int output;
        [Option(0, MaxBoost)]
        public int Output
        {
            get => output;
            set => output = Clamp(value, 0, MaxBoost);
        }

        public bool Freeze { get; set; }
        public bool Evaporate { get; set; }
        public bool Boil { get; set; }
        public bool Condense { get; set; }
        public bool Liquefy { get; set; }
        public bool Terrain { get; set; }
        public bool Storm { get; set; }
        public bool NoEclipse { get; set; }
        public bool FixedSun { get; set; }
        private int sun = 100;
        [Option(0, MaxLight)]
        public int Sun
        {
            get => sun;
            set => sun = Clamp(value, 0, MaxLight);
        }

        public bool ResearchNow { get; set; }
        public bool ResearchFree { get; set; }
        public bool ResearchAuto { get; set; }
        public bool KeepPackage { get; set; }
        public bool PickPackage { get; set; }
        public bool Reroll { get; set; }
        public bool Shuffle { get; set; }
    }
}
