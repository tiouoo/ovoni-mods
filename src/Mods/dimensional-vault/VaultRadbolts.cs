using HarmonyLib;
using KSerialization;
using TUNING;
using UnityEngine;

namespace Ovoni.Mods.DimensionalVault
{
    public sealed partial class VaultInventory
    {

        internal static bool RadiationEnabled => DlcManager.FeatureRadiationEnabled() && Sim.IsRadiationEnabled();
        internal static string FormatRadbolts(double amount) => amount.ToString("#,0.000###");
    }

    public sealed class RadboltCollectorConfig : VaultRadboltConfig
    {
        public const string ID = "OvoniDimensionalVaultRadboltCollector";
        public RadboltCollectorConfig() : base(ID) { }
    }

    public sealed class RadboltReceiverConfig : VaultRadboltConfig
    {
        public const string ID = "OvoniDimensionalVaultRadboltReceiver";
        public RadboltReceiverConfig() : base(ID) { }
    }

    public sealed class RadboltEmitterConfig : VaultRadboltConfig
    {
        public const string ID = "OvoniDimensionalVaultRadboltEmitter";
        public RadboltEmitterConfig() : base(ID) { }
    }

    public abstract class VaultRadboltConfig : IBuildingConfig
    {
        private readonly string id;

        protected VaultRadboltConfig(string id) => this.id = id;
        public override string[] GetRequiredDlcIds() => DlcManager.EXPANSION1;

        public override BuildingDef CreateBuildingDef()
        {
            var def = BuildingTemplates.CreateBuildingDef(id, 1, 1, id.ToLowerInvariant() + "_kanim",
                30, 10f, BUILDINGS.CONSTRUCTION_MASS_KG.TIER2, MATERIALS.ALL_METALS, 1600f,
                BuildLocationRule.NotInTiles, BUILDINGS.DECOR.NONE, NOISE_POLLUTION.NONE);
            def.AudioCategory = "Metal";
            def.Overheatable = def.Floodable = false;
            def.ViewMode = OverlayModes.Radiation.ID;
            def.Deprecated = !Sim.IsRadiationEnabled();
            GeneratedBuildings.RegisterWithOverlay(OverlayScreen.RadiationIDs, id);
            def.AddLogicPowerPort = false;
            def.LogicInputPorts = LogicOperationalController.CreateSingleInputPortList(CellOffset.none);
            def.UseHighEnergyParticleInputPort = id == RadboltReceiverConfig.ID;
            def.UseHighEnergyParticleOutputPort = id == RadboltEmitterConfig.ID;
            def.HighEnergyParticleInputOffset = def.HighEnergyParticleOutputOffset = CellOffset.none;
            if (id == RadboltCollectorConfig.ID)
            {
                def.RequiresPowerInput = true;
                def.PowerInputOffset = CellOffset.none;
                def.EnergyConsumptionWhenActive = 480f;
                def.ExhaustKilowattsWhenActive = 1f;
                def.SelfHeatKilowattsWhenActive = 4f;
            }
            return def;
        }

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag)
        {
            BuildingConfigManager.Instance.IgnoreDefaultKComponent(typeof(RequiresFoundation), prefab_tag);
            if (id == RadboltEmitterConfig.ID)
                go.AddOrGet<CopyBuildingSettings>().copyGroupTag = id;
        }

        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGet<VaultLink>();
            go.AddOrGet<LogicOperationalController>();
            if (id == RadboltEmitterConfig.ID)
                go.AddOrGet<VaultRadboltEmitter>();
            else if (id == RadboltReceiverConfig.ID)
                go.AddOrGet<VaultRadboltReceiver>();
            else
                go.AddOrGet<VaultRadboltCollector>();
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public abstract class VaultRadboltDevice : KMonoBehaviour
    {
        private VaultLink link;
        internal VaultNetwork inventory => link.Network;
        [MyCmpReq] protected Operational operational;
        private bool? lit;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            link = GetComponent<VaultLink>();
            Subscribe((int)GameHashes.OperationalChanged, OnOperationalChanged);
            OnOperationalChanged(null);
        }

        private void OnOperationalChanged(object data) => SetRunning(operational.IsOperational && Ready);
        protected virtual bool Ready => true;

        protected void SetRunning(bool active)
        {
            if (lit == active)
                return;
            lit = active;
            operational.SetActive(active);
            GetComponent<KBatchedAnimController>().Play(active ? "on" : "off", KAnim.PlayMode.Loop);
        }
    }

    public sealed class VaultRadboltReceiver : VaultRadboltDevice
    {
        protected override void OnSpawn()
        {
            base.OnSpawn();
            GetComponent<HighEnergyParticlePort>().onParticleCapture += Capture;
        }

        protected override void OnCleanUp()
        {
            GetComponent<HighEnergyParticlePort>().onParticleCapture -= Capture;
            base.OnCleanUp();
        }

        // The native port checks automation, then the game retires the captured projectile.
        private void Capture(HighEnergyParticle particle)
        {
            if (particle.payload > 0 && !float.IsInfinity(particle.payload))
                inventory.Radbolts += particle.payload;
        }
    }

    public sealed class VaultRadboltCollector : VaultRadboltDevice, ISim200ms
    {
        [MyCmpReq] private EnergyConsumer consumer = null;
        protected override bool Ready => Grid.Radiation[Grid.PosToCell(this)] > 0;
        internal double PerCycle { get; private set; }

        public void Sim200ms(float dt)
        {
            // Match the generator's per-cell yield and variable power draw, without a launch buffer.
            double rads = Mathf.Max(0, Grid.Radiation[Grid.PosToCell(this)]);
            consumer.BaseWattageRating = Mathf.Clamp((float)(rads / 600 * 286), 60f, 480f);
            PerCycle = operational.IsOperational ? rads / 10 : 0;
            SetRunning(PerCycle > 0);
            inventory.Radbolts += PerCycle * dt / 600;
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class VaultRadboltEmitter : VaultRadboltDevice, ISim200ms, IHighEnergyParticleDirection, ISingleSliderControl
    {
        [Serialize] private EightDirection direction;
        [Serialize] private int amount;
        [Serialize] private float cooldown;
        protected override bool Ready => amount > 0;

        public EightDirection Direction
        {
            get => direction;
            set
            {
                direction = value;
                var anim = GetComponent<KBatchedAnimController>();
                anim.Pivot = new Vector3(0, 0.5f, 0);
                anim.Rotation = EightDirectionUtil.GetAngle(value);
            }
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            Direction = direction;
            Subscribe((int)GameHashes.CopySettings, Copy);
        }

        private void Copy(object data)
        {
            var source = ((GameObject)data).GetComponent<VaultRadboltEmitter>();
            if (source == null)
                return;
            Direction = source.Direction;
            SetSliderValue(source.amount, 0);
        }

        public void Sim200ms(float dt)
        {
            cooldown = Mathf.Max(0, cooldown - dt);
            if (!operational.IsOperational || !Ready || cooldown > 0 || inventory.Radbolts < amount)
                return;
            int cell = GetComponent<Building>().GetHighEnergyParticleOutputCell();
            var bolt = GameUtil.KInstantiate(Assets.GetPrefab(HighEnergyParticleConfig.ID),
                Grid.CellToPosCCC(cell, Grid.SceneLayer.FXFront2), Grid.SceneLayer.FXFront2);
            if (bolt == null)
                return;
            bolt.SetActive(true);
            var particle = bolt.GetComponent<HighEnergyParticle>();
            particle.payload = amount;
            particle.SetDirection(direction);
            inventory.Radbolts -= amount;
            cooldown = HighEnergyParticleSpawnerConfig.MIN_LAUNCH_INTERVAL;
        }

        public string SliderTitleKey => "STRINGS.UI.UISIDESCREENS.RADBOLTTHRESHOLDSIDESCREEN.TITLE";
        public string SliderUnits => VaultStrings.BUILDINGS.UNIT;
        public int SliderDecimalPlaces(int index) => 0;
        public float GetSliderMin(int index) => 0;
        public float GetSliderMax(int index) => HighEnergyParticleSpawnerConfig.MAX_SLIDER;
        public float GetSliderValue(int index) => amount;
        public void SetSliderValue(float value, int index)
        {
            amount = Mathf.Clamp(Mathf.RoundToInt(value), 0, HighEnergyParticleSpawnerConfig.MAX_SLIDER);
            SetRunning(operational.IsOperational && Ready);
        }
        public string GetSliderTooltipKey(int index) => "STRINGS.UI.UISIDESCREENS.RADBOLTTHRESHOLDSIDESCREEN.TOOLTIP";
        public string GetSliderTooltip(int index) => string.Format(Strings.Get(GetSliderTooltipKey(index)), amount);
    }

    // The vanilla direction selector restricts its interface to a list of known components.
    [HarmonyPatch(typeof(HighEnergyParticleDirectionSideScreen), nameof(HighEnergyParticleDirectionSideScreen.IsValidForTarget))]
    internal static class VaultDirectionSelector
    {
        private static void Postfix(GameObject target, ref bool __result)
        {
            if (!__result && target.GetComponent<VaultRadboltEmitter>() != null)
                __result = true;
        }
    }
}
