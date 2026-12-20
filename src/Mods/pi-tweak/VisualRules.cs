using HarmonyLib;
using UnityEngine;
using static Ovoni.Mods.PiTweak.PiOptions;

namespace Ovoni.Mods.PiTweak
{
    [HarmonyPatch]
    internal static class VisualRules
    {
        private static Color original;
        private static Vector3 speeds;

        [HarmonyPostfix, HarmonyPatch(typeof(Vignette), "OnSpawn")]
        private static void Spawn(Vignette __instance)
        {
            original = __instance.defaultColor;
            if (Active.NoVignette)
            {
                __instance.defaultColor = Color.clear;
                __instance.SetColor(Color.clear);
            }
        }

        internal static void RefreshVignette()
        {
            var vignette = Vignette.Instance;
            if (vignette == null) return;
            vignette.defaultColor = Active.NoVignette ? Color.clear : original;
            vignette.Refresh(null);
        }

        [HarmonyPostfix, HarmonyPatch(typeof(SpeedControlScreen), "OnSpawn")]
        private static void StartSpeed(SpeedControlScreen __instance)
        {
            speeds = new Vector3(__instance.normalSpeed, __instance.fastSpeed, __instance.ultraSpeed);
            if (Active.CustomSpeed) ApplySpeed(__instance);
        }

        internal static void ApplySpeed(SpeedControlScreen screen)
        {
            if (screen == null) return;
            screen.normalSpeed = Active.CustomSpeed ? Active.Speed1 : speeds.x;
            screen.fastSpeed = Active.CustomSpeed ? Active.Speed2 : speeds.y;
            screen.ultraSpeed = Active.CustomSpeed ? Active.Speed3 : speeds.z;
            screen.OnSpeedChange();
        }
    }
}
