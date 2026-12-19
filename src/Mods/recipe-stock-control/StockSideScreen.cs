using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ovoni.Mods.RecipeStockControl
{
    [HarmonyPatch(typeof(DetailsScreen), "OnPrefabInit")]
    internal static class StockScreenPatch
    {
        private static void Postfix(DetailsScreen __instance, List<DetailsScreen.SideScreenRef> ___sideScreens)
        {
            const DetailsScreen.SidescreenTabTypes tab = DetailsScreen.SidescreenTabTypes.Config;
            var root = new GameObject("OvoniStock", typeof(RectTransform));
            root.SetActive(false);
            root.transform.SetParent(__instance.GetTabOfType(tab).bodyInstance.transform, false);
            var screen = root.AddComponent<StockSideScreen>();
            screen.ContentContainer = root;
            ___sideScreens.Add(new DetailsScreen.SideScreenRef
            {
                name = root.name, tab = tab, screenPrefab = screen, screenInstance = screen
            });
        }
    }

    [HarmonyPatch(typeof(SelectedRecipeQueueScreen), "RefreshQueueCountDisplay")]
    internal static class RecipeSelectionPatch
    {
        private static void Postfix(SelectedRecipeQueueScreen __instance, ComplexFabricator ___target)
        {
            var screen = StockSideScreen.Current;
            if (screen != null && ___target != null)
                screen.Select(__instance, ___target);
        }
    }

    [HarmonyPatch(typeof(ComplexFabricatorSideScreen), "RefreshQueueCountDisplay")]
    internal static class RecipeBadgePatch
    {
        private static void Postfix(GameObject entryGO, ComplexFabricator fabricator,
            Dictionary<GameObject, List<ComplexRecipe>> ___recipeCategoryToggleMap)
        {
            var control = fabricator.GetComponent<StockControl>();
            if (control == null || !___recipeCategoryToggleMap.TryGetValue(entryGO, out var recipes)) return;
            string badges = "";
            foreach (ComplexRecipe recipe in recipes)
            {
                StockRule rule = control.Find(recipe);
                if (rule?.Enabled != true) continue;
                string badge = StockText.Badge(rule.State);
                if (!badges.Contains(badge)) badges += badge;
            }
            LocText label = entryGO.GetComponentInChildren<LocText>();
            if (label != null) label.SetText((badges.Length == 0 ? "" : badges + " ") + recipes[0].GetUIName(false));
        }
    }

    public sealed class StockSideScreen : SideScreenContent, IRender200ms
    {
        internal static StockSideScreen Current { get; private set; }
        private static readonly System.Func<SelectedRecipeQueueScreen, ComplexRecipe> Selected =
            AccessTools.MethodDelegate<System.Func<SelectedRecipeQueueScreen, ComplexRecipe>>(
                AccessTools.Method(typeof(SelectedRecipeQueueScreen), "CalculateSelectedRecipe"));
        private static readonly System.Action<SelectedRecipeQueueScreen> RefreshCount =
            AccessTools.MethodDelegate<System.Action<SelectedRecipeQueueScreen>>(
                AccessTools.Method(typeof(SelectedRecipeQueueScreen), "RefreshQueueCountDisplay"));
        private SelectedRecipeQueueScreen selection;
        private StockControl machine;
        private ComplexRecipe recipe;
        private Button edit;
        private TextMeshProUGUI caption;
        private int count;

        public override int GetSideScreenSortOrder() => -10;
        public override string GetTitle() => StockText.TITLE;
        public override bool IsValidForTarget(GameObject target) => target != null && target.GetComponent<StockControl>() != null;

        public override void SetTarget(GameObject target)
        {
            Current = this;
            machine = target.GetComponent<StockControl>();
            selection = null;
            recipe = null;
            if (edit == null)
            {
                var layout = gameObject.AddOrGet<LayoutElement>();
                layout.minHeight = layout.preferredHeight = 42;
                layout.preferredWidth = 280;
                edit = StockWidgets.Button(transform, "Edit", "", 0, 0, 0, Open, true);
                var rect = (RectTransform)edit.transform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = new Vector2(6, 4);
                rect.offsetMax = new Vector2(-6, -4);
                caption = edit.GetComponentInChildren<TextMeshProUGUI>(true);
            }
            UpdateLabel();
        }

        public override void ClearTarget()
        {
            machine = null;
            selection = null;
            recipe = null;
        }

        internal void Select(SelectedRecipeQueueScreen panel, ComplexFabricator target)
        {
            if (machine == null || machine.Fabricator != target) return;
            selection = panel;
            recipe = Selected(panel);
            if (recipe != null) count = target.GetRecipeQueueCount(recipe);
            UpdateLabel();
        }

        public void Render200ms(float dt)
        {
            if (machine == null || !isActiveAndEnabled) return;
            if (selection == null || !selection.gameObject.activeInHierarchy) recipe = null;
            if (recipe != null && count != machine.Fabricator.GetRecipeQueueCount(recipe))
                RefreshCount(selection);
            UpdateLabel();
        }

        private void UpdateLabel()
        {
            bool missing = machine.Fabricator != null && recipe == null;
            edit.interactable = !missing;
            string value = missing ? StockText.PICK.ToString() :
                StockText.Badge(machine.Find(recipe)?.State ?? StockState.Manual);
            caption.text = $"{StockText.TITLE}    {value}";
        }

        private void Open()
        {
            if (machine != null && (machine.Fabricator == null || recipe != null))
                StockDialog.Open(GetComponentInParent<Canvas>().rootCanvas.transform, machine, recipe);
        }
    }
}
