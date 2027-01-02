using HarmonyLib;
using KSerialization;
using Text = Ovoni.Mods.PiTweak.PiStrings.UI.OVONIPITWEAK;

namespace Ovoni.Mods.PiTweak
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class EruptionControl : KMonoBehaviour
    {
        // A lifetime of zero is a valid place to pause. Old saves start running.
        [Serialize] private double pausedLifetime = -1;
        internal bool Paused => pausedLifetime >= 0;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            Subscribe((int)GameHashes.RefreshUserMenu, _ => Game.Instance.userMenu.AddButton(gameObject,
                new KIconButtonMenu.ButtonInfo("action_building_disabled",
                    Paused ? Text.RESUME_ERUPTION : Text.PAUSE_ERUPTION, Toggle,
                    tooltipText: Paused ? Text.RESUME_TIP : Text.PAUSE_TIP)));
        }

        private void Toggle()
        {
            var geyser = GetComponent<Geyser>();
            if (!Paused)
            {
                pausedLifetime = geyser.GetCurrentLifeTimeAsDouble();
                StopEruption();
                return;
            }

            float shift = (float)(pausedLifetime - GameClock.Instance.GetTimeAsDouble());
            // StartSM schedules the first idle or dormant transition immediately.
            // Keep the clock frozen until that schedule has used the saved progress.
            geyser.smi.StartSM();
            pausedLifetime = -1;
            geyser.AlterTime(shift, shouldSurviveSaveLoad: true);
        }

        internal void StopEruption()
        {
            // Leaving the erupting state also stops geotuners and cancels scheduled transitions.
            GetComponent<Geyser>().smi.StopSM("Eruption paused");
            GetComponent<ElementEmitter>().SetEmitting(false);
            GetComponent<KBatchedAnimController>().Play("inactive", KAnim.PlayMode.Loop);
        }

        [HarmonyPatch]
        private static class Patches
        {
            [HarmonyPostfix, HarmonyPatch(typeof(Assets), nameof(Assets.AddPrefab))]
            private static void Attach(KPrefabID prefab)
            {
                if (prefab != null && prefab.GetComponent<Geyser>() != null)
                    prefab.gameObject.AddOrGet<EruptionControl>();
            }

            [HarmonyPrefix, HarmonyPatch(typeof(Geyser), nameof(Geyser.AlterTime))]
            private static bool AllowTimeChange(Geyser __instance) =>
                __instance.GetComponent<EruptionControl>()?.Paused != true;

            [HarmonyPostfix, HarmonyPatch(typeof(Geyser), nameof(Geyser.GetCurrentLifeTimeAsDouble))]
            private static void FreezeClock(Geyser __instance, ref double __result)
            {
                var control = __instance.GetComponent<EruptionControl>();
                if (control != null && control.Paused) __result = control.pausedLifetime;
            }
        }
    }
}
