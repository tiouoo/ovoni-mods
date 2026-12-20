using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Klei.AI;
using static Ovoni.Mods.PiTweak.PiOptions;
using Text = Ovoni.Mods.PiTweak.PiStrings.UI.OVONIPITWEAK;

namespace Ovoni.Mods.PiTweak
{
    [HarmonyPatch]
    internal static class Duplicants
    {
        // Amounts are updated on worker threads. Register only the selected Duplicant instances
        // on the main thread and never call Unity from the batch update.
        private static readonly ConditionalWeakTable<AmountInstance, object> Locked = new();
        private static readonly object Marker = new();

        [HarmonyPostfix, HarmonyPatch(typeof(MinionIdentity), "OnSpawn")]
        private static void Spawn(MinionIdentity __instance)
        {
            var amounts = Db.Get().Amounts;
            void Lock(Amount amount, bool enabled, bool minimum = false)
            {
                if (!enabled || amount == null) return;
                var value = amount.Lookup(__instance);
                if (value == null) return;
                value.SetValue(minimum ? value.GetMin() : value.GetMax());
                Locked.GetValue(value, _ => Marker);
            }
            Lock(amounts.Calories, Active.Fed);
            Lock(amounts.Stamina, Active.Rested);
            Lock(amounts.Breath, Active.Breath);
            Lock(amounts.Stress, Active.Calm, true);
            Lock(amounts.BionicInternalBattery, Active.Charged);

            var nav = __instance.GetComponent<Navigator>();
            if (Active.Move > 0 && nav != null) nav.defaultSpeed *= 1f + Active.Move / 100f;
            var levels = __instance.GetComponent<AttributeLevels>();
            if (Active.Stats > 0 && levels != null)
                foreach (AttributeLevel level in levels)
                    level.attribute.Add(new AttributeModifier(level.attribute.Id, Active.Stats / 100f, Text.BONUS, true));
        }

        [HarmonyPrefix, HarmonyPatch(typeof(AmountInstance), nameof(AmountInstance.SetValue))]
        private static void Change(AmountInstance __instance, ref float value)
        {
            if (Locked.TryGetValue(__instance, out _)) value = __instance.value;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(AmountInstance), nameof(AmountInstance.GetDelta))]
        private static bool Delta(AmountInstance __instance) => !Locked.TryGetValue(__instance, out _);

        [HarmonyPrefix, HarmonyPatch(typeof(OxygenBreather), nameof(OxygenBreather.Sim200ms))]
        private static bool Oxygen(OxygenBreather __instance, ref bool ___hasAir)
        {
            if (!Active.Air || __instance.GetComponent<MinionIdentity>() == null) return true;
            bool air = __instance.GetCurrentGasProvider()?.HasOxygen() == true;
            if (___hasAir != air)
            {
                ___hasAir = air;
                __instance.Trigger((int)GameHashes.OxygenBreatherHasAirChanged, BoxedBools.Box(air));
            }
            return false;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(BionicBatteryMonitor.Instance), nameof(BionicBatteryMonitor.Instance.ConsumePower))]
        private static bool Drain() => !Active.Charged;

        [HarmonyPrefix, HarmonyPatch(typeof(Sicknesses), nameof(Sicknesses.Infect))]
        private static bool Infect(Sicknesses __instance) =>
            !Active.Healthy || __instance.GetComponent<MinionIdentity>() == null;

        [HarmonyPostfix, HarmonyPatch(typeof(Workable), nameof(Workable.GetEfficiencyMultiplier))]
        private static void Efficiency(WorkerBase worker, ref float __result)
        {
            if (Active.Work > 0 && worker != null && worker.GetComponent<MinionIdentity>() != null)
                __result *= 1f + Active.Work / 100f;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(MinionResume), nameof(MinionResume.AvailableSkillpoints), MethodType.Getter)]
        private static void Points(ref int __result)
        {
            if (Active.Skills) __result = Math.Max(999, __result);
        }

        [HarmonyPrefix, HarmonyPatch(typeof(ScaldingMonitor), nameof(ScaldingMonitor.TakeScaldDamage))]
        private static bool Heat(ScaldingMonitor.Instance smi) =>
            !Active.HeatSafe || smi.GetComponent<MinionIdentity>() == null;

        [HarmonyPrefix, HarmonyPatch(typeof(ScaldingMonitor), nameof(ScaldingMonitor.TakeColdDamage))]
        private static bool Cold(ScaldingMonitor.Instance smi) =>
            !Active.ColdSafe || smi.GetComponent<MinionIdentity>() == null;

        [ThreadStatic] private static int temperatureDamage;

        [HarmonyPrefix, HarmonyPatch(typeof(ScaldingMonitor.Instance), nameof(ScaldingMonitor.Instance.TemperatureDamage))]
        private static void EnterTemperature() => temperatureDamage++;

        [HarmonyFinalizer, HarmonyPatch(typeof(ScaldingMonitor.Instance), nameof(ScaldingMonitor.Instance.TemperatureDamage))]
        private static void ExitTemperature() => temperatureDamage--;

        [HarmonyPrefix, HarmonyPatch(typeof(Health), nameof(Health.Damage))]
        private static bool Injury(Health __instance) =>
            !Active.HarmSafe || temperatureDamage != 0 || __instance.State == Health.HealthState.Incapacitated ||
            __instance.GetComponent<MinionIdentity>() == null;

        [HarmonyPostfix, HarmonyPatch(typeof(Rottable.Instance), nameof(Rottable.Instance.RefreshModifiers))]
        private static void Spoil(Rottable.Instance __instance, AmountInstance ___rotAmountInstance)
        {
            // Rot continues via AmountInstance even between calls to Rottable.Rot.
            if (Active.Fresh && __instance.GetComponent<Edible>() != null)
                ___rotAmountInstance.deltaAttribute.ClearModifiers();
        }
    }
}
