using System.Collections.Generic;
using HarmonyLib;
using Klei.AI;
using UnityEngine;

namespace Ovoni.Mods.PiTweak
{
    [HarmonyPatch]
    internal sealed class IncubatorStandby : KMonoBehaviour
    {
        private EggIncubator incubator;
        private Effects eggEffects;
        private int added, removed;
        private bool standby;

        [HarmonyPostfix, HarmonyPatch(typeof(EggIncubatorConfig), nameof(EggIncubatorConfig.DoPostConfigureComplete))]
        private static void Attach(GameObject go) => go.AddOrGet<IncubatorStandby>();

        protected override void OnSpawn()
        {
            base.OnSpawn();
            incubator = GetComponent<EggIncubator>();
            Subscribe((int)GameHashes.OccupantChanged, WatchEgg);
            Subscribe((int)GameHashes.OperationalChanged, Refresh);
            WatchEgg(null);
        }

        private void WatchEgg(object _)
        {
            if (eggEffects != null)
            {
                Unsubscribe(eggEffects.gameObject, ref added);
                Unsubscribe(eggEffects.gameObject, ref removed);
            }
            var egg = incubator.Occupant;
            eggEffects = egg != null && egg.HasTag(GameTags.Egg) ? egg.GetComponent<Effects>() : null;
            if (eggEffects != null)
            {
                added = Subscribe(egg, (int)GameHashes.EffectAdded, Refresh);
                removed = Subscribe(egg, (int)GameHashes.EffectRemoved, Refresh);
            }
            Refresh();
        }

        internal void Refresh(object _ = null)
        {
            bool sleep = PiOptions.Active.LullabyPowerSaving && eggEffects != null && eggEffects.HasEffect("EggSong");
            if (!sleep && !standby) return;
            standby = sleep;
            // SetActive updates both heat paths and power draw. Keep IsOperational available
            // for the next singing chore and respect manual, logic and power restrictions.
            var op = incubator.operational;
            op.SetActive(!standby && op.IsOperational && incubator.Occupant != null);
        }

        // Only change the overlay label. Circuit planning still needs the full rated load.
        [HarmonyTranspiler, HarmonyPatch(typeof(OverlayModes.Power), "UpdatePowerLabels")]
        private static IEnumerable<CodeInstruction> PowerLabels(IEnumerable<CodeInstruction> instructions) =>
            instructions.MethodReplacer(AccessTools.PropertyGetter(typeof(IEnergyConsumer), nameof(IEnergyConsumer.WattsNeededWhenActive)),
                AccessTools.Method(typeof(IncubatorStandby), nameof(LabelWatts)));

        private static float LabelWatts(IEnergyConsumer consumer)
        {
            if (PiOptions.Active.LullabyPowerSaving && consumer is EnergyConsumer building &&
                building.TryGetComponent<IncubatorStandby>(out _))
                return consumer.WattsUsed;
            return consumer.WattsNeededWhenActive;
        }
    }
}
