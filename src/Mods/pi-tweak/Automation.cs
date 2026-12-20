using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;
using static Ovoni.Mods.PiTweak.PiOptions;

namespace Ovoni.Mods.PiTweak
{
    [HarmonyPatch]
    internal static class Automation
    {
        private static bool Elevated(IThresholdSwitch sensor) => Active.WideSensors &&
            sensor != null && sensor.RangeMax > 1 && !(sensor is LogicTemperatureSensor) &&
            !(sensor is ConduitTemperatureSensor);

        [HarmonyPostfix, HarmonyPatch(typeof(ThresholdSwitchSideScreen), nameof(ThresholdSwitchSideScreen.SetTarget))]
        private static void Sensor(IThresholdSwitch ___thresholdSwitch, KNumberInputField ___numberInput)
        {
            if (Elevated(___thresholdSwitch))
                ___numberInput.maxValue = Mathf.Max(999999, ___numberInput.maxValue);
        }

        [HarmonyPrefix, HarmonyPatch(typeof(ThresholdSwitchSideScreen), "UpdateThresholdValue")]
        private static bool Enter(ThresholdSwitchSideScreen __instance, IThresholdSwitch ___thresholdSwitch,
            NonLinearSlider ___thresholdSlider, float newValue)
        {
            var sensor = ___thresholdSwitch;
            if (!Elevated(sensor) || newValue <= sensor.RangeMax) return true;
            sensor.Threshold = newValue;
            ___thresholdSlider.SetValueWithoutNotify(___thresholdSlider.maxValue);
            Traverse.Create(__instance).Method("UpdateTargetThresholdLabel").GetValue();
            return false;
        }

        private static readonly ConditionalWeakTable<TimerSideScreen, System.Tuple<float, float>> Timers = new();

        [HarmonyPrefix, HarmonyPatch(typeof(TimerSideScreen), nameof(TimerSideScreen.SetTarget))]
        private static void Timer(TimerSideScreen __instance, ref float ___maxCycles, ref float ___maxSeconds)
        {
            if (Active.LongTimers)
            {
                if (!Timers.TryGetValue(__instance, out _))
                    Timers.Add(__instance, Tuple.Create(___maxCycles, ___maxSeconds));
                ___maxCycles = 100;
                ___maxSeconds = 60000;
            }
            else if (Timers.TryGetValue(__instance, out var prior))
            {
                ___maxCycles = prior.Item1;
                ___maxSeconds = prior.Item2;
                Timers.Remove(__instance);
            }
        }

        [HarmonyPostfix, HarmonyPatch(typeof(BaggableCritterCapacityTracker), "IUserControlledCapacity.get_MaxCapacity")]
        private static void Creatures(ref float __result)
        {
            if (Active.MoreCritters) __result = Mathf.Max(__result, 999999);
        }

        private static bool Red(Operational op) =>
            op.Flags.TryGetValue(LogicOperationalController.LogicOperationalFlag, out bool green) && !green;

        [HarmonyPostfix, HarmonyPatch(typeof(FilteredStorage), "IsFunctional")]
        private static void Accept(Storage ___storage, ref bool __result)
        {
            if (Active.LoaderGate && __result && ___storage.GetComponent<SolidConduitInbox>() != null &&
                Red(___storage.GetComponent<Operational>())) __result = false;
        }

        internal static void Refresh(SolidConduitInbox loader) =>
            Traverse.Create(loader).Field("filteredStorage").GetValue<FilteredStorage>()?.FilterChanged();

        [HarmonyPostfix, HarmonyPatch(typeof(LogicOperationalController), "OnLogicValueChanged")]
        private static void Signal(LogicOperationalController __instance)
        {
            if (!Active.LoaderGate) return;
            var loader = __instance.GetComponent<SolidConduitInbox>();
            if (loader != null) Refresh(loader);
        }

        // Ignore only the logic flag for this tick. All other operational requirements still apply.
        [HarmonyPrefix, HarmonyPatch(typeof(SolidConduitDispenser), "ConduitUpdate")]
        private static void Flush(SolidConduitDispenser __instance, Operational ___operational, out bool __state)
        {
            __state = false;
            if (!Active.LoaderFlush || __instance.alwaysDispense || ___operational == null ||
                !Red(___operational) || __instance.GetComponent<SolidConduitInbox>() == null) return;
            foreach (var pair in ___operational.Flags)
                if (!pair.Value && pair.Key != LogicOperationalController.LogicOperationalFlag) return;
            __state = __instance.alwaysDispense = true;
        }

        [HarmonyFinalizer, HarmonyPatch(typeof(SolidConduitDispenser), "ConduitUpdate")]
        private static void Restore(SolidConduitDispenser __instance, bool __state)
        {
            if (__state) __instance.alwaysDispense = false;
        }
    }
}
