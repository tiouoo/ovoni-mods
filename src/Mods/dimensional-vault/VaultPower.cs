using System;
using System.Collections.Generic;
using HarmonyLib;
using KSerialization;
using UnityEngine;

namespace Ovoni.Mods.DimensionalVault
{
    public sealed partial class VaultInventory
    {
        internal readonly List<VaultGenerator> Generators = new List<VaultGenerator>();
        internal readonly List<VaultCharger> Chargers = new List<VaultCharger>();
    }

    // The circuit normally sorts the smallest loads first. Use a real consumer so that
    // partial generator and battery deliveries follow the game's distribution rules.
    [SkipSaveFileSerialization]
    public sealed class VaultCharger : KMonoBehaviour, IEnergyConsumer
    {
        internal VaultLink Link;
        private VaultInventory inventory;
        internal Operational Operational;
        public float WattsUsed { get; internal set; }
        public float WattsNeededWhenActive => WattsUsed;
        public int PowerSortOrder => 1000;
        public string Name => GetComponent<KSelectable>().GetName();
        public bool IsConnected => Game.Instance.circuitManager.GetCircuitID(this) != CircuitManager.INVALID_ID;
        public bool IsPowered { get; private set; }
        public int PowerCell { get; private set; }
        public bool IsVirtual => false;
        public object VirtualCircuitKey => null;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            Operational = GetComponent<Operational>();
            PowerCell = GetComponent<Building>().GetPowerInputCell();
            Link = GetComponent<VaultLink>();
            inventory = SaveGame.Instance.GetComponent<VaultInventory>();
            inventory.Chargers.Add(this);
            Game.Instance.circuitManager.Connect(this);
        }

        public void SetConnectionStatus(CircuitManager.ConnectionStatus status)
        {
            IsPowered = status == CircuitManager.ConnectionStatus.Powered;
        }

        protected override void OnCleanUp()
        {
            inventory?.Chargers.Remove(this);
            Game.Instance.circuitManager.Disconnect(this, true);
            base.OnCleanUp();
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class VaultGenerator : Generator
    {
        internal const int MaxWatts = 1000000;
        [Serialize] internal int Limit = MaxWatts;
        private VaultInventory inventory;
        private VaultLink link;
        internal float Offer;
        internal float Delivered;
        internal float RatedWatts => CircuitID == CircuitManager.INVALID_ID ? Limit :
            Mathf.Min(Limit, Game.Instance.circuitManager.GetMaxSafeWattageForCircuit(CircuitID));
        internal bool Ready => operational.IsOperational;
        public override float JoulesAvailable => inventory == null || !Ready ? 0 :
            (float)Math.Min(VaultPower.Available(CircuitID, Offer), link.Network.Joules);
        public override bool IsEmpty => JoulesAvailable <= 0;
        public override bool IsProducingPower() => Delivered > 0;

        protected override void OnSpawn()
        {
            link = GetComponent<VaultLink>();
            inventory = SaveGame.Instance.GetComponent<VaultInventory>();
            base.OnSpawn();
            inventory.Generators.Add(this);
            Subscribe((int)GameHashes.CopySettings, data =>
            {
                var other = ((GameObject)data).GetComponent<VaultGenerator>();
                if (other != null)
                    Limit = other.Limit;
            });
        }

        protected override void OnCleanUp()
        {
            inventory?.Generators.Remove(this);
            base.OnCleanUp();
        }

        public override void ApplyDeltaJoules(float delta, bool canOverPower = false)
        {
            if (delta < 0)
                ConsumeEnergy(-delta);
        }

        public override void ConsumeEnergy(float joules)
        {
            float used = Mathf.Clamp(joules, 0, JoulesAvailable);
            Offer -= used;
            VaultPower.Draw(CircuitID, used);
            link.Network.Joules = Math.Max(0, link.Network.Joules - used);
            Delivered += used;
        }
    }

    // Keep the power overlay from reporting the prefab's maximum as the current supply.
    [HarmonyPatch(typeof(Generator), nameof(Generator.WattageRating), MethodType.Getter)]
    internal static class VaultRating
    {
        private static void Postfix(Generator __instance, ref float __result)
        {
            if (__instance is VaultGenerator outlet && outlet.isActiveAndEnabled && Game.Instance != null)
                __result = outlet.RatedWatts;
        }
    }

    [HarmonyPatch(typeof(CircuitManager), nameof(CircuitManager.GetWattsGeneratedByCircuit))]
    internal static class VaultGeneration
    {
        private static void Postfix(CircuitManager __instance, ushort circuitID, ref float __result)
        {
            if (circuitID == CircuitManager.INVALID_ID)
                return;
            foreach (var generator in __instance.GetGeneratorsOnCircuit(circuitID))
                if (generator is VaultGenerator outlet && outlet.IsProducingPower())
                    __result += outlet.Delivered / VaultPower.Step - outlet.WattageRating;
        }
    }

    [HarmonyPatch(typeof(CircuitManager), nameof(CircuitManager.Sim200msLast))]
    internal static class VaultPower
    {
        // CircuitManager settles loads in fixed 200 ms slices, even when the frame dt varies.
        internal const float Step = 0.2f;
        private static readonly Dictionary<ushort, float> budgets = new Dictionary<ushort, float>();

        private static readonly Dictionary<ushort, (int Count, float Watts, double Received)> inputs = new();

        internal static float Available(ushort id, float offer) =>
            budgets.TryGetValue(id, out float budget) ? Mathf.Min(offer, budget) : 0;

        internal static void Draw(ushort id, float joules)
        {
            if (joules > 0) budgets[id] = Mathf.Max(0, budgets[id] - joules);
        }

        internal static void Charge(VaultCharger charger, float joules)
        {
            ushort id = Game.Instance.circuitManager.GetCircuitID(charger);
            if (!inputs.TryGetValue(id, out var group)) return;
            group.Received += joules;
            inputs[id] = group;
        }

        private static void Prefix(CircuitManager __instance, float dt, float ___elapsedTime, out VaultInventory __state)
        {
            __state = null;
            if (___elapsedTime + dt < Step || SaveGame.Instance == null)
                return;
            var vault = __state = SaveGame.Instance.GetComponent<VaultInventory>();
            if (vault == null)
                return;
            budgets.Clear();
            inputs.Clear();
            foreach (var charger in vault.Chargers)
            {
                charger.WattsUsed = 0;
                ushort id = __instance.GetCircuitID(charger);
                if (id == CircuitManager.INVALID_ID || !charger.Operational.IsOperational) continue;
                inputs.TryGetValue(id, out var group);
                group.Count++;
                inputs[id] = group;
            }
            foreach (var charger in vault.Chargers)
            {
                ushort id = __instance.GetCircuitID(charger);
                if (!charger.Operational.IsOperational || !inputs.TryGetValue(id, out var group)) continue;
                if (!budgets.ContainsKey(id))
                {
                    float watts = Rating(__instance, id);
                    foreach (var load in __instance.GetConsumersOnCircuit(id)) watts -= load.WattsUsed;
                    group.Watts = Mathf.Max(0, watts) / group.Count;
                    inputs[id] = group;
                    // No loopback from an outlet to a charger on the same circuit.
                    budgets[id] = 0;
                }
                charger.WattsUsed = group.Watts;
            }
            foreach (var source in vault.Generators)
            {
                source.Delivered = source.Offer = 0;
                ushort id = source.CircuitID;
                if (id == CircuitManager.INVALID_ID || !source.Ready)
                    continue;
                if (!budgets.TryGetValue(id, out float budget))
                {
                    budget = Rating(__instance, id) * Step;
                    foreach (var gen in __instance.GetGeneratorsOnCircuit(id))
                        if (!(gen is VaultGenerator))
                            budget -= gen.JoulesAvailable;
                    budgets[id] = budget = Mathf.Max(0, budget);
                }
                // The circuit shares one live ceiling. An empty network cannot reserve it.
                source.Offer = Mathf.Min(budget, source.Limit * Step);
            }
        }

        // Native consumers are served sequentially. Split even a partial delivery fairly.
        private static void Postfix(CircuitManager __instance, VaultInventory __state)
        {
            if (__state == null) return;
            foreach (var charger in __state.Chargers)
                if (charger.WattsUsed > 0 && inputs.TryGetValue(__instance.GetCircuitID(charger), out var group))
                    charger.Link.Network.Joules += group.Received / group.Count;
        }

        private static float Rating(CircuitManager manager, ushort id)
        {
            float watts = manager.GetMaxSafeWattageForCircuit(id);
            return float.IsInfinity(watts) ? 0 : watts;
        }
    }

    [HarmonyPatch]
    internal static class VaultChargePatch
    {
        private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(CircuitManager), "PowerFromGenerator");
            yield return AccessTools.Method(typeof(CircuitManager), "PowerFromBatteries");
        }

        private static void Prefix(float joules_needed, out float __state) => __state = joules_needed;

        private static void Postfix(IEnergyConsumer c, float __state, float __result)
        {
            if (c is VaultCharger port && __state > __result)
                VaultPower.Charge(port, __state - __result);
        }
    }
}
