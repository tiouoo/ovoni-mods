// Adapted from Peter Han's Research Queue. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using PeterHan.ResearchQueue;
using UnityEngine;
using Text = Ovoni.Mods.ResearchQueue.QueueStrings.UI.OVONIRESEARCHQUEUE;

namespace Ovoni.Mods.ResearchQueue
{
    [HarmonyPatch]
    internal static class ResearchPatches
    {
        // GetResearchQueue returns a copy. Keep references to the existing TechInstances
        // so changing the active item never loses partial progress.
        internal static readonly AccessTools.FieldRef<Research, List<TechInstance>> LiveQueue =
            AccessTools.FieldRefAccess<Research, List<TechInstance>>("queuedTech");

        private static readonly AccessTools.FieldRef<KInputController, Modifier> Modifiers =
            AccessTools.FieldRefAccess<KInputController, Modifier>("mActiveModifiers");

        [HarmonyPostfix, HarmonyPatch(typeof(SaveGame), "OnPrefabInit")]
        private static void AddSaveData(SaveGame __instance) =>
            __instance.gameObject.AddOrGet<SavedResearchQueue>();

        [HarmonyPrefix, HarmonyPatch(typeof(Research), "AddTechToQueue")]
        private static bool Add(Research __instance, Tech tech, List<TechInstance> ___queuedTech)
        {
            QueueOrder.Append(__instance, ___queuedTech, tech);
            return false;
        }

        // Vanilla sorts the entire queue on every completion. Preserve the branch
        // labels on the call and consume the same two stack arguments.
        [HarmonyTranspiler, HarmonyPatch(typeof(Research), nameof(Research.SetActiveResearch))]
        private static IEnumerable<CodeInstruction> KeepOrder(IEnumerable<CodeInstruction> instructions)
        {
            var sort = AccessTools.Method(typeof(List<TechInstance>), "Sort", new[] { typeof(Comparison<TechInstance>) });
            bool found = false;
            foreach (var instruction in instructions)
            {
                if (instruction.Calls(sort))
                {
                    found = true;
                    instruction.opcode = OpCodes.Pop;
                    instruction.operand = null;
                    yield return instruction;
                    yield return new CodeInstruction(OpCodes.Pop);
                }
                else
                    yield return instruction;
            }
            if (!found)
                throw new InvalidOperationException("Research.SetActiveResearch no longer sorts queuedTech");
        }

        [HarmonyPrefix, HarmonyPatch(typeof(ResearchEntry), "OnResearchClicked")]
        private static bool Click(Tech ___targetTech)
        {
            var controller = Global.GetInputManager().GetDefaultController();
            if (DebugHandler.InstantBuildMode || controller == null || (Modifiers(controller) & Modifier.Shift) == 0)
                return true;
            var research = Research.Instance;
            var queue = LiveQueue(research);
            if (queue.Exists(item => item.tech == ___targetTech))
                QueueOrder.Remove(research, ___targetTech);
            else if (!___targetTech.IsComplete())
            {
                QueueOrder.Append(research, queue, ___targetTech);
                research.SetActiveResearch(research.GetTargetResearch()?.tech);
            }
            return false;
        }

        // Both vanilla cancellation paths clear the whole list before removing the target.
        [HarmonyPrefix, HarmonyPatch(typeof(ResearchEntry), "OnResearchCanceled")]
        private static bool CancelEntry(Tech ___targetTech)
        {
            QueueOrder.Remove(Research.Instance, ___targetTech);
            return false;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(Research), nameof(Research.CancelResearch))]
        private static bool Cancel(Research __instance, Tech tech)
        {
            QueueOrder.Remove(__instance, tech);
            return false;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(ResearchEntry), nameof(ResearchEntry.SetTech))]
        private static void Hint(Tech newTech, LocText ___researchName)
        {
            if (newTech != null && ___researchName.TryGetComponent(out ToolTip tip))
            {
                string hint = Text.ADD;
                string original = tip.GetMultiString(0) ?? "";
                if (!original.EndsWith(hint, StringComparison.Ordinal))
                    tip.SetSimpleTooltip(original + "\n\n" + hint);
            }
        }

        [HarmonyPostfix, HarmonyPatch(typeof(ResearchScreen), "OnSpawn")]
        private static void Initialize(ResearchScreen __instance, ResearchScreenSideBar ___sideBar,
            Dictionary<Tech, ResearchEntry> ___entryMap)
        {
            var panel = ___sideBar.gameObject.AddComponent<QueuePanel>();
            panel.Initialize(__instance, ___sideBar, ___entryMap);
        }

        [HarmonyPostfix, HarmonyPatch(typeof(ResearchScreen), "OnActiveResearchChanged")]
        private static void Changed(ResearchScreenSideBar ___sideBar, ref Tech ___currentResearch)
        {
            ___currentResearch = Research.Instance.GetTargetResearch()?.tech;
            if (___sideBar.TryGetComponent(out QueuePanel panel))
                panel.Refresh();
        }

        [HarmonyPostfix, HarmonyPatch(typeof(ResearchScreenSideBar), nameof(ResearchScreenSideBar.Show))]
        private static void Show(ResearchScreenSideBar __instance, bool show)
        {
            if (__instance.TryGetComponent(out QueuePanel panel))
                panel.Show(show);
        }

        // The sidebar can spawn after the screen. Bind here, including presets that clear the text.
        [HarmonyPostfix, HarmonyPatch(typeof(ResearchScreenSideBar), "PopulateFilterButtons")]
        private static void Presets(ResearchScreenSideBar __instance, Dictionary<string, GameObject> ___filterButtons)
        {
            foreach (var button in ___filterButtons.Values)
                button.GetComponent<MultiToggle>().onClick += () =>
                {
                    if (__instance.TryGetComponent(out QueuePanel panel))
                        panel.Select(false);
                };
        }

        [HarmonyPostfix, HarmonyPatch(typeof(ResearchScreenSideBar), "SetTextFilter")]
        private static void Search(ResearchScreenSideBar __instance, string newValue)
        {
            if (!string.IsNullOrEmpty(newValue) && __instance.TryGetComponent(out QueuePanel panel))
                panel.Select(false);
        }

        [HarmonyPostfix, HarmonyPatch(typeof(ResearchScreenSideBar), "SetCompletionFilter")]
        private static void Filter(ResearchScreenSideBar __instance, bool suppressUpdate)
        {
            if (!suppressUpdate && __instance.TryGetComponent(out QueuePanel panel))
                panel.Select(false);
        }
    }
}
