using System;
using System.Collections.Generic;
using KSerialization;
using TUNING;
using UnityEngine;
using Text = Ovoni.Mods.DimensionalVault.VaultStrings.BUILDINGS;

namespace Ovoni.Mods.DimensionalVault
{
    public sealed class VaultSensorConfig : VaultSensorConfigBase
    {
        public const string ID = "OvoniDimensionalVaultSensor";
        public VaultSensorConfig() : base(ID) { }
    }

    public sealed class VaultTemperatureSensorConfig : VaultSensorConfigBase
    {
        public const string ID = "OvoniDimensionalVaultTemperatureSensor";
        public VaultTemperatureSensorConfig() : base(ID) { }
    }

    public abstract class VaultSensorConfigBase : IBuildingConfig
    {
        private readonly string id;
        protected VaultSensorConfigBase(string id) => this.id = id;

        public override BuildingDef CreateBuildingDef()
        {
            var def = BuildingTemplates.CreateBuildingDef(id, 1, 1, id.ToLowerInvariant() + "_kanim",
                30, 30f, BUILDINGS.CONSTRUCTION_MASS_KG.TIER0, MATERIALS.REFINED_METALS, 1600f,
                BuildLocationRule.Anywhere, BUILDINGS.DECOR.NONE, NOISE_POLLUTION.NONE);
            def.Overheatable = def.Floodable = def.Entombable = false;
            def.AlwaysOperational = true;
            def.AudioCategory = "Metal";
            def.SceneLayer = Grid.SceneLayer.Building;
            def.ViewMode = OverlayModes.Logic.ID;
            def.LogicOutputPorts = new List<LogicPorts.Port>
            {
                LogicPorts.Port.OutputPort(LogicSwitch.PORT_ID, CellOffset.none,
                    id == VaultTemperatureSensorConfig.ID ? Text.TEMP_SIGNAL : Text.SIGNAL,
                    Text.SIGNAL_GREEN, Text.SIGNAL_RED, true, false)
            };
            GeneratedBuildings.RegisterWithOverlay(OverlayModes.Logic.HighlightItemIDs, id);
            return def;
        }

        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGet<VaultLink>();
            go.GetComponent<KPrefabID>().AddTag(GameTags.OverlayInFrontOfConduits);
            go.AddOrGet<CopyBuildingSettings>().copyGroupTag = id;
            go.AddOrGet<VaultSensor>();
        }
    }

    internal enum VaultComparison { Greater, Less, AtLeast, AtMost, Equal }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class VaultSensor : KMonoBehaviour
    {
        [Serialize] internal VaultKind Kind = VaultKind.Solid;
        [Serialize] internal Tag Item = Tag.Invalid;
        [Serialize] internal string Disease = VaultGerms.Legacy;
        [Serialize] internal VaultComparison Comparison;
        [Serialize] internal double Threshold;
        private VaultNetwork inventory;
        private int lastSignal = -1;
        internal bool IsTemperature { get; private set; }
        internal bool NeedsStock => !IsTemperature && Kind is not (VaultKind.Energy or VaultKind.Radbolts);

        internal static string TotalName(VaultKind kind) => kind switch
        {
            VaultKind.Radbolts => Text.RADBOLTS,
            VaultKind.Solid => Text.TOTAL_SOLID,
            VaultKind.Gas => Text.TOTAL_GAS,
            VaultKind.Liquid => Text.TOTAL_LIQUID,
            _ => Text.POWER
        };

        internal static string Unit(VaultKind kind, Tag item) => kind == VaultKind.Energy ? Text.JOULES :
            kind == VaultKind.Radbolts || kind == VaultKind.Solid && item.IsValid && Assets.IsTagCountable(item) ? Text.UNIT : Text.KG;

        internal static string Symbol(VaultComparison comparison) => comparison switch
        {
            VaultComparison.Greater => ">",
            VaultComparison.Less => "<",
            VaultComparison.AtLeast => ">=",
            VaultComparison.AtMost => "<=",
            _ => "="
        };

        internal string Summary => IsTemperature
            ? $"{inventory.TemperatureLabel}\n{Symbol(Comparison)} {Threshold:0.##} °C"
            : (Item.IsValid && Kind != VaultKind.Radbolts ? VaultGerms.Name(Item, Disease) : TotalName(Kind)) +
            $"\n{Symbol(Comparison)} {Threshold:R} {Unit(Kind, Item)}";

        protected override void OnSpawn()
        {
            base.OnSpawn();
            IsTemperature = gameObject.PrefabID() == VaultTemperatureSensorConfig.ID;
            inventory = GetComponent<VaultLink>().Network;
            inventory.RegisterSensor(this);
            Subscribe((int)GameHashes.CopySettings, Copy);
        }

        protected override void OnCleanUp()
        {
            if (inventory != null)
                inventory.Sensors.Remove(this);
            base.OnCleanUp();
        }

        internal void Reconnect(VaultNetwork network)
        {
            inventory.Sensors.Remove(this);
            inventory = network;
            inventory.Sensors.Add(this);
            Configure(Kind, Item, Comparison, Threshold, Disease);
        }

        private void Copy(object data)
        {
            var other = ((GameObject)data).GetComponent<VaultSensor>();
            if (other != null && other.IsTemperature == IsTemperature)
                Configure(other.Kind, other.Item, other.Comparison, other.Threshold, other.Disease);
        }

        internal void Configure(VaultKind kind, Tag item, VaultComparison comparison, double threshold, string disease)
        {
            Kind = kind;
            Item = item;
            Disease = disease;
            Comparison = comparison;
            Threshold = threshold;
            if (NeedsStock)
                inventory.SampleStock();
            UpdateSignal(IsTemperature ? inventory.TemperatureCelsius : double.NaN);
        }

        internal void UpdateSignal(double temperature)
        {
            // No thermal stock yields NaN, which fails all five comparisons.
            double value = IsTemperature ? temperature : inventory.Reading(Kind, Item, Disease);
            bool green = Comparison switch
            {
                VaultComparison.Greater => value > Threshold,
                VaultComparison.Less => value < Threshold,
                VaultComparison.AtLeast => value >= Threshold,
                VaultComparison.AtMost => value <= Threshold,
                VaultComparison.Equal => value == Threshold,
                _ => false
            };
            int signal = green ? 1 : 0;
            if (signal == lastSignal)
                return;
            lastSignal = signal;
            GetComponent<LogicPorts>().SendSignal(LogicSwitch.PORT_ID, signal);
            GetComponent<KBatchedAnimController>().Play(green ? "on" : "off", KAnim.PlayMode.Loop);
        }
    }

    internal sealed partial class VaultNetwork
    {
        internal readonly List<VaultSensor> Sensors = new List<VaultSensor>();
        private readonly Dictionary<Tag, double> quantities = new Dictionary<Tag, double>();
        private readonly double[] masses = new double[4];

        private bool refreshQueued;

        internal void RegisterSensor(VaultSensor sensor)
        {
            Sensors.Add(sensor);
            // Wait until saved withdrawal stations have also registered, even while paused.
            if (!refreshQueued)
            {
                refreshQueued = true;
                Game.Instance.OnSpawnComplete += RefreshSensors;
            }
        }

        public void Sim200ms(float dt) => RefreshSensors();

        private void RefreshSensors()
        {
            refreshQueued = false;
            // Each network needs at most one scan per measurement per tick.
            bool stock = false, heat = false;
            foreach (var sensor in Sensors)
            {
                stock |= sensor.NeedsStock;
                heat |= sensor.IsTemperature;
            }
            if (stock)
                SampleStock();
            double temperature = heat ? TemperatureCelsius : double.NaN;
            foreach (var sensor in Sensors)
                sensor.UpdateSignal(temperature);
        }

        internal double Reading(VaultKind kind, Tag item, string disease)
        {
            if (kind == VaultKind.Energy)
                return Joules;
            if (kind == VaultKind.Radbolts)
                return Radbolts;
            if (!item.IsValid)
                return masses[(int)kind];
            return quantities.TryGetValue(VaultGerms.Key(item, disease), out double amount) ? amount : 0;
        }

        internal void SampleStock()
        {
            quantities.Clear();
            Array.Clear(masses, 0, masses.Length);
            foreach (var pair in stocks)
            {
                double mass = pair.Value.Mass;
                if (mass <= 0)
                    continue;
                var element = ElementLoader.FindElementByHash((SimHashes)pair.Key);
                if (element == null || element.disabled)
                    continue;
                foreach (var batch in pair.Value.Batches)
                    if (batch.Mass > 0)
                        CountQuantity(element.tag, batch.Strain, batch.Mass);
                masses[(int)(element.IsGas ? VaultKind.Gas : VaultKind.Liquid)] += mass;
            }
            // A withdrawal only leaves the vault when picked up, not when staged.
            SampleStore(Reserve, VaultKind.Solid);
            foreach (var port in Ports)
                if (port.Output)
                    SampleStore(port.Store, port.Kind);
        }

        private void SampleStore(Storage store, VaultKind kind)
        {
            foreach (var item in store.items)
            {
                if (item == null || (store == Reserve && !Owns(item)))
                    continue;
                var element = item.GetComponent<PrimaryElement>();
                bool solid = kind == VaultKind.Solid;
                Tag tag = solid ? item.PrefabID() : element.Element.tag;
                masses[(int)kind] += element.Mass;
                double amount = solid && Assets.IsTagCountable(tag) ? element.Units : element.Mass;
                CountQuantity(tag, VaultGerms.Of(element), amount);
            }
        }

        private void CountQuantity(Tag tag, string disease, double amount)
        {
            // Original single-item sensors continue to read the sum across strains.
            quantities.TryGetValue(tag, out double prior);
            quantities[tag] = prior + amount;
            var key = VaultGerms.Key(tag, disease);
            quantities.TryGetValue(key, out prior);
            quantities[key] = prior + amount;
        }
    }
}
