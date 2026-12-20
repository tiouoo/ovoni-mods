using HarmonyLib;
using Klei.AI;
using UnityEngine;
using static Ovoni.Mods.PiTweak.PiOptions;

namespace Ovoni.Mods.PiTweak
{
    [HarmonyPatch]
    internal static class Facilities
    {
        [HarmonyPostfix, HarmonyPatch(typeof(GeneShuffler), nameof(GeneShuffler.RefreshSideScreen))]
        private static void Finish(GeneShuffler __instance)
        {
            if (Active.AutoGene && __instance.WorkComplete) __instance.SetWorkTime(0f);
        }

        [HarmonyPostfix, HarmonyPatch(typeof(WarpPortal), nameof(WarpPortal.RefreshSideScreen))]
        private static void Warp(WarpPortal __instance)
        {
            if (Active.AutoWarp && __instance.ReadyToWarp) __instance.StartWarpSequence();
        }

        [HarmonyPostfix, HarmonyPatch(typeof(Telepad), "OnPrefabInit")]
        private static void Pod(Telepad __instance)
        {
            if (Active.MiniPod) SetPod(__instance, true);
        }

        internal static void SetPod(Telepad pad, bool allow)
        {
            if (pad.PrefabID() == ExobaseHeadquartersConfig.ID)
                pad.GetComponent<Deconstructable>().allowDeconstruction = allow;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(BottleEmptier), "OnSpawn")]
        private static void Drainer(BottleEmptier __instance)
        {
            if (Active.LargeDrainer && __instance.PrefabID() == BottleEmptierConduitLiquidConfig.ID)
                __instance.GetComponent<Storage>().capacityKg = 1600f;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(HappinessMonitor), nameof(HappinessMonitor.InitializeStates))]
        private static void Scales(Effect ___miserableWildEffect, Effect ___miserableTameEffect)
        {
            if (!Active.DreckoScales) return;
            foreach (var effect in new[] { ___miserableWildEffect, ___miserableTameEffect })
            {
                effect.SelfModifiers.RemoveAll(m => m.AttributeId == Db.Get().Amounts.ScaleGrowth.deltaAttribute.Id);
                effect.description = PiStrings.Miserable;
            }
        }

        [HarmonyPostfix, HarmonyPatch(typeof(GameOptionsScreen), "SetSandboxModeActive")]
        private static void AllowSandbox(bool active, KButton ___sandboxButton)
        {
            if (!active || !Active.SandboxToggle) return;
            ___sandboxButton.isInteractable = true;
            ___sandboxButton.GetComponentInParent<CanvasGroup>().alpha = 1;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(GameOptionsScreen), "OnUnlockSandboxMode")]
        private static bool DisableSandbox(GameOptionsScreen __instance)
        {
            if (!Active.SandboxToggle || !SaveGame.Instance.sandboxEnabled) return true;
            Game.Instance.SandboxModeActive = false;
            SaveGame.Instance.sandboxEnabled = false;
            TopLeftControlScreen.Instance.UpdateSandboxToggleState();
            __instance.Deactivate();
            return false;
        }

        // Save a clean copy without changing the running colony or the active sandbox tools.
        [HarmonyPrefix, HarmonyPatch(typeof(SaveLoader), nameof(SaveLoader.Save), typeof(string), typeof(bool), typeof(bool))]
        private static void BeforeSave(out (bool Apply, bool Sandbox, bool Debug) __state)
        {
            __state = default;
            if (!Active.CleanSave || SaveGame.Instance == null || Game.Instance == null) return;
            __state = (true, SaveGame.Instance.sandboxEnabled, Game.Instance.debugWasUsed);
            SaveGame.Instance.sandboxEnabled = Game.Instance.debugWasUsed = false;
        }

        [HarmonyFinalizer, HarmonyPatch(typeof(SaveLoader), nameof(SaveLoader.Save), typeof(string), typeof(bool), typeof(bool))]
        private static void Restore((bool Apply, bool Sandbox, bool Debug) __state)
        {
            if (!__state.Apply) return;
            SaveGame.Instance.sandboxEnabled = __state.Sandbox;
            Game.Instance.debugWasUsed = __state.Debug;
        }
    }
}
