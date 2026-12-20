using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Ovoni.UI;
using UnityEngine;
using UnityEngine.UI;
using static Ovoni.Common.OvoniLanguage;
using static Ovoni.UI.Widgets;
using OpenPage = System.Action<UnityEngine.Transform, LocText, ModsScreen, UnityEngine.Transform>;

namespace Ovoni.Options
{
    internal static partial class OptionsMenu
    {
        // The shared sources are compiled into separate DLLs. Only framework and game
        // types can cross that boundary. The owner keeps its own entries and save logic.
        internal static readonly SortedDictionary<string, (string Title, OpenPage Open)> Pages = GetPages();

        private static SortedDictionary<string, (string, OpenPage)> GetPages()
        {
            const string key = "Ovoni.Options.Pages.v1";
            var domain = AppDomain.CurrentDomain;
            if (domain.GetData(key) is SortedDictionary<string, (string, OpenPage)> pages)
                return pages;

            pages = new SortedDictionary<string, (string, OpenPage)>(StringComparer.Ordinal);
            domain.SetData(key, pages);
            return pages;
        }
    }

    [HarmonyPatch(typeof(PauseScreen), "ConfigureButtonInfos")]
    internal static class PauseOptions
    {
        // RefreshButtons instantiates the same native prefab for every entry, including
        // ours. ConfigureButtonInfos runs again on show and after a successful save.
        private static void Postfix(PauseScreen __instance, ref IList<KButtonMenu.ButtonInfo> ___buttons,
            LocText ___title, GameObject ___panelRoot)
        {
            var pages = OptionsMenu.Pages;
            if (pages.Count == 0 || pages.First().Key != OptionsMenu.OwnerId)
                return;

            var buttons = new List<KButtonMenu.ButtonInfo>(___buttons);
            string caption = Current.Text("Ovoni Options", ("zh", "Ovoni 选项"));
            int index = buttons.FindIndex(b => b.text == STRINGS.UI.FRONTEND.PAUSE_SCREEN.OPTIONS.ToString());
            if (index < 0 || buttons.Exists(b => b.text == caption))
                return;

            // panelRoot can be just the button column. Hide its whole layout, leaving
            // the PauseScreen background and pause state intact.
            var layout = ___panelRoot.transform;
            while (layout.parent != null && layout.parent != __instance.transform && layout != __instance.transform)
                layout = layout.parent;
            buttons.Insert(index + 1, new KButtonMenu.ButtonInfo(caption, Action.NumActions, () =>
                pages.First().Value.Open(__instance.transform.parent, ___title, null, layout)));
            ___buttons = buttons;
        }
    }

    public sealed partial class OptionsScreen
    {
        private const int SwitchWidth = 176;
        private GameObject dropdown;
        private RectTransform optionsPanel;
        private RectTransform dismiss;
        private Transform pauseRoot;
        private Vector3 pauseScale;

        protected override void OnDeactivate()
        {
            if (pauseRoot != null)
                pauseRoot.localScale = pauseScale;
            base.OnDeactivate();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (optionsPanel == null) return;
            Fit(optionsPanel);
            if (dismiss == null) return;
            var size = ((RectTransform)transform).rect.size / Mathf.Max(0.01f, optionsPanel.localScale.x);
            dismiss.offsetMin = -size;
            dismiss.offsetMax = size;
        }

        private void BuildNavigation(Widgets ui, RectTransform panel, LocText font, ModsScreen menu,
            Transform pausePanel, Func<bool> edited)
        {
            if (pausePanel != null)
            {
                // Match KModalButtonMenu's child-screen behavior without unpausing or
                // stacking a second dark backdrop over the native one.
                pauseRoot = pausePanel;
                pauseScale = pauseRoot.localScale;
                pauseRoot.localScale = Vector3.zero;
                GetComponent<Image>().color = Color.clear;
            }

            optionsPanel = panel;
            int right = (int)panel.rect.width - Margin;
            const int menuWidth = 316, step = FieldHeight + 2;
            var pages = OptionsMenu.Pages;
            if (pages.Count == 0)
            {
                Fit(panel);
                return;
            }

            // The transparent layer consumes outside clicks, including clicks on fields.
            var layer = Stretch(panel, "ModDropdown");
            dropdown = layer.gameObject;
            dismiss = Stretch(layer, "Dismiss");
            OnRectTransformDimensionsChange();
            Paint(dismiss, Color.clear);
            dismiss.gameObject.AddComponent<Button>().onClick.AddListener(() => dropdown.SetActive(false));

            int height = 6 + Mathf.Min(6, pages.Count) * step;
            var list = Box(layer, "List", right - menuWidth, FieldTop + FieldHeight + 4, menuWidth, height);
            Round(Paint(list, Widgets.Menu), 7);
            var view = Box(list, "View", 4, 4, menuWidth - 8, height - 8);
            var content = Box(view, "Pages", 0, 0, menuWidth - 8, pages.Count * step - 2);
            if (pages.Count > 6)
            {
                view.gameObject.AddComponent<RectMask2D>();
                var scroll = view.gameObject.AddComponent<ScrollRect>();
                scroll.viewport = view;
                scroll.content = content;
                scroll.horizontal = false;
                scroll.scrollSensitivity = step;
                scroll.movementType = ScrollRect.MovementType.Clamped;
            }
            int i = 0;
            foreach (var page in pages)
            {
                bool current = page.Key == OptionsMenu.OwnerId;
                var row = Box(content, page.Key, 0, i++ * step, menuWidth - 8, FieldHeight);
                ui.AddButton(row, page.Value.Title, () =>
                {
                    dropdown.SetActive(false);
                    if (current) return;
                    var parent = transform.parent;
                    Deactivate();
                    page.Value.Open(parent, font, menu, pausePanel);
                }, current ? Selected : Inactive);
            }
            var warning = ui.Label(list, Current.Text("Switching discards unsaved changes",
                ("zh", "切换将放弃本页未保存的修改")), 4, height, menuWidth - 8, FieldHeight);
            warning.color = Gold;
            dropdown.SetActive(false);

            var field = Box(panel, "SwitchMod", right - SwitchWidth, FieldTop, SwitchWidth, FieldHeight);
            ui.AddButton(field, null, () =>
            {
                FinishCapture(KeyCode.None);
                bool warn = pages.Count > 1 && edited();
                warning.gameObject.SetActive(warn);
                list.sizeDelta = new Vector2(menuWidth, height + (warn ? FieldHeight : 0));
                dropdown.SetActive(!dropdown.activeSelf);
            }, InputColor, 6);
            ui.Label(field, Current.Text("Switch mod", ("zh", "切换模组")), 11, 0, SwitchWidth - 37, FieldHeight, 15, true);
            var arrow = Paint(Box(field, "Arrow", SwitchWidth - 25, 6, 18, 18), Muted);
            arrow.sprite = Assets.GetSprite("dash_arrow_down");
            arrow.raycastTarget = false;
        }
    }
}
