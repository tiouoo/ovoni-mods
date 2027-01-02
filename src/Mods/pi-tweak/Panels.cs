using System.Collections.Generic;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using static Ovoni.Mods.PiTweak.PiOptions;

namespace Ovoni.Mods.PiTweak
{
    [HarmonyPatch]
    internal static class Panels
    {
        private static readonly ConditionalWeakTable<PlanScreen, Dictionary<Bouncer, Vector3>> CategoryTargets = new();

        [HarmonyPostfix, HarmonyPatch(typeof(PlanScreen), "InitializeToggles")]
        private static void Categories(PlanScreen __instance, Dictionary<KToggle, Bouncer> ___toggleBouncers)
        {
            var targets = CategoryTargets.GetOrCreateValue(__instance);
            targets.Clear();
            foreach (var bouncer in ___toggleBouncers.Values)
                if (bouncer != null) targets[bouncer] = bouncer.bounceTarget;
            if (Active.AlignBuildCategories) RefreshCategories(__instance);
        }

        internal static void RefreshCategories(PlanScreen screen)
        {
            if (screen == null || !CategoryTargets.TryGetValue(screen, out var targets)) return;
            // Bouncer otherwise restores the world position captured before the grid finished layout.
            foreach (var pair in targets)
                if (pair.Key != null) pair.Key.bounceTarget = Active.AlignBuildCategories ? Vector3.zero : pair.Value;
            if (Active.AlignBuildCategories)
                LayoutRebuilder.MarkLayoutForRebuild((RectTransform)screen.transform);
        }

        // Retain the game's resolution cap. Only change the regular and subcategory row limits.
        [HarmonyTranspiler, HarmonyPatch(typeof(PlanScreen), nameof(PlanScreen.ConfigurePanelSize))]
        private static IEnumerable<CodeInstruction> Rows(IEnumerable<CodeInstruction> instructions)
        {
            foreach (var code in instructions)
            {
                yield return code;
                if (code.LoadsConstant(6) || code.LoadsConstant(12))
                    yield return CodeInstruction.Call(typeof(Panels), nameof(Count));
            }
        }

        private static int Count(int normal) => Active.TallMenu
            ? (normal == 12 ? 2 : 1) * Active.BuildRows : normal;

        // RefreshScale resets both the grid and the adjacent material panel, including
        // after a category, search, view mode or UI scale change. Use its fresh sizes.
        [HarmonyPostfix, HarmonyPatch(typeof(PlanScreen), "RefreshScale")]
        private static void BuildingGrid(PlanScreen __instance, bool ___useSubCategoryLayout,
            Dictionary<string, GridLayoutGroup> ___subCategoryGridCache, float ___buildGrid_bg_borderHeight)
        {
            if (___useSubCategoryLayout || !___subCategoryGridCache.TryGetValue(PlanScreen.DEFAULT_SUBCATEGORY_KEY, out var grid) ||
                grid == null) return;

            var root = __instance.buildingGroupsRoot;
            var details = __instance.ProductInfoScreen;
            var panel = (RectTransform)details.transform;
            float scale = Mathf.Max(0.01f, root.GetComponentInParent<Canvas>().rootCanvas.scaleFactor);
            float step = grid.cellSize.x + grid.spacing.x;
            float freeWidth = Screen.width / scale - panel.anchoredPosition.x - details.BGPanel.rect.width - 16f;
            int extra = Mathf.Clamp(Mathf.FloorToInt(freeWidth / step), 0, Mathf.Max(0, Active.BuildColumns - grid.constraintCount));
            grid.constraintCount += extra;
            var offset = Vector2.right * (extra * step);
            panel.anchoredPosition += offset;
            root.sizeDelta += offset;

            if (Managed(nameof(PiOptions.TallMenu))) return;
            int visible = 0;
            for (int i = 0; i < grid.transform.childCount; i++)
                if (grid.transform.GetChild(i).gameObject.activeSelf) visible++;

            int rows = (visible + grid.constraintCount - 1) / grid.constraintCount;
            float rowHeight = grid.cellSize.y + grid.spacing.y;
            // Keep the game's three-row screen margin in scaled canvas units.
            int fit = Mathf.Max(1, Mathf.FloorToInt(Screen.height / scale / rowHeight) - 3);
            int limit = Mathf.Min(Count(6), fit);
            const float searchHeight = 36f;
            float header = ___buildGrid_bg_borderHeight + searchHeight;
            root.sizeDelta = new Vector2(root.sizeDelta.x, header + Mathf.Clamp(rows, 1, limit) * rowHeight);
            var scroll = __instance.BuildingGroupContentsRect.GetComponent<ScrollRect>();
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            if (rows <= limit) scroll.content.anchoredPosition = new Vector2(scroll.content.anchoredPosition.x, 0);
        }

        private static float Available(RectTransform rect)
        {
            var canvas = rect.GetComponentInParent<Canvas>().rootCanvas;
            float scale = Mathf.Max(0.01f, canvas.scaleFactor);
            return (Screen.height / scale - 120) * Active.TableHeight / 100f;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(ScheduleScreen), "SetScreenHeight")]
        private static void Schedule(ScheduleScreen __instance)
        {
            if (!Active.TallSchedule) return;
            var layout = __instance.GetComponent<LayoutElement>();
            layout.preferredHeight = Mathf.Max(layout.preferredHeight, Available((RectTransform)__instance.transform));
        }

        private static readonly ConditionalWeakTable<TableScreen, System.Action> Restore = new();

        [HarmonyPostfix, HarmonyPatch(typeof(TableScreen), "OnShow")]
        private static void Tables(TableScreen __instance, bool show)
        {
            if (Restore.TryGetValue(__instance, out var restore))
            {
                restore();
                Restore.Remove(__instance);
            }
            if (!show || !(__instance is JobsTableScreen && Active.TallJobs ||
                __instance is VitalsTableScreen && Active.TallVitals ||
                __instance is ConsumablesTableScreen && Active.TallFood)) return;
            var panel = (RectTransform)__instance.transform;
            var fitter = panel.GetComponent<ContentSizeFitter>();
            if (fitter == null) return;
            var mode = fitter.verticalFit;
            float height = panel.rect.height;
            var layout = panel.GetComponent<VerticalLayoutGroup>();
            bool expand = layout.childForceExpandHeight;
            var body = __instance.scroll_content_transform;
            while (body.parent != panel) body = body.parent;
            var flex = body.gameObject.AddComponent<LayoutElement>();
            flex.layoutPriority = 100;
            flex.flexibleHeight = 1;
            var header = __instance.header_content_transform.gameObject.AddComponent<LayoutElement>();
            header.layoutPriority = 100;
            header.flexibleHeight = 0;
            layout.childForceExpandHeight = false;
            Restore.Add(__instance, () =>
            {
                layout.childForceExpandHeight = expand;
                flex.enabled = false;
                Object.Destroy(flex);
                header.enabled = false;
                Object.Destroy(header);
                fitter.verticalFit = mode;
                panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            });
            fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(height, Available(panel)));
        }
    }
}
