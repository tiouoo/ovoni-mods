using System;
using Ovoni.UI;
using UnityEngine;
using UnityEngine.UI;
using static Ovoni.Common.OvoniLanguage;
using static Ovoni.UI.Widgets;

namespace Ovoni.Options
{
    public sealed partial class OptionsScreen
    {
        // Lay out controls once at the smallest supported size. Anchors reflow the
        // existing controls on resize, preserving focus, drafts and open sections.
        private const int MinWidth = 820, MinHeight = 620;
        private const int SwitchWidth = 176;

        private static void SpanWidth(RectTransform rect)
        {
            rect.anchorMax = Vector2.one;
            rect.sizeDelta -= Vector2.right * ((RectTransform)rect.parent).rect.width;
        }

        private static void PinRight(RectTransform rect)
        {
            rect.anchorMin = rect.anchorMax = Vector2.one;
            rect.anchoredPosition -= Vector2.right * ((RectTransform)rect.parent).rect.width;
        }

        private static void PinBottom(RectTransform rect)
        {
            rect.anchorMin = new Vector2(rect.anchorMin.x, 0);
            rect.anchorMax = new Vector2(rect.anchorMax.x, 0);
            rect.anchoredPosition += Vector2.up * ((RectTransform)rect.parent).rect.height;
        }

        private GameObject dropdown;
        private RectTransform optionsPanel;
        private RectTransform dismiss;
        private System.Action layoutDropdown;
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
            var canvas = ((RectTransform)transform).rect.size;
            if (canvas.x <= 0 || canvas.y <= 0) return;
            var target = canvas * 0.94f;
            float scale = Mathf.Min(1f, Mathf.Min(target.x / MinWidth, target.y / MinHeight));
            optionsPanel.sizeDelta = target / scale;
            optionsPanel.localScale = Vector3.one * scale;
            if (dismiss == null) return;
            var size = canvas / scale;
            dismiss.offsetMin = -size;
            dismiss.offsetMax = size;
            if (dropdown.activeSelf) layoutDropdown?.Invoke();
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
            SpanWidth((RectTransform)panel.Find("Bar"));
            SpanWidth((RectTransform)panel.Find("Label"));
            const int top = FieldTop + FieldHeight + 4, step = FieldHeight + 2;
            const int padding = 4, gutter = 22;
            var pages = OptionsMenu.Pages;
            if (pages.Count == 0)
            {
                OnRectTransformDimensionsChange();
                return;
            }

            // The transparent layer consumes outside clicks, including clicks on fields.
            var layer = Stretch(panel, "ModDropdown");
            dropdown = layer.gameObject;
            dismiss = Stretch(layer, "Dismiss");
            Paint(dismiss, Color.clear);
            dismiss.gameObject.AddComponent<Button>().onClick.AddListener(() => dropdown.SetActive(false));

            var list = Box(layer, "List", -Margin, top, 0, 0);
            list.anchorMin = list.anchorMax = list.pivot = Vector2.one;
            Round(Paint(list, Widgets.Menu), 7);
            var view = Box(list, "View", padding, padding, 0, 0);
            view.gameObject.AddComponent<RectMask2D>();
            var content = Strip(view, "Pages", 0, pages.Count * step - 2);
            var scroll = list.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.inertia = false;
            scroll.scrollSensitivity = step;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            var track = Box(list, "Scrollbar", 0, padding, 16, 0);
            // Keep the full drag target while drawing a slimmer rail and thumb.
            Paint(track, Color.clear);
            Round(Paint(Stretch(track, "Rail", 3.5f, 0, 3.5f), InputColor), 4);
            var handle = Stretch(Stretch(track, "Area", 1, 1, 1, 1), "Handle");
            Paint(handle, Color.clear);
            var thumb = Paint(Stretch(handle, "Thumb", 3.5f, 0, 3.5f), Mint);
            Round(thumb, 3.5f);
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = handle;
            bar.targetGraphic = thumb;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            int i = 0, selected = 0, preferredWidth = 316;
            foreach (var page in pages)
            {
                bool current = page.Key == OptionsMenu.OwnerId;
                if (current) selected = i;
                var row = Strip(content, page.Key, i++ * step, FieldHeight);
                ui.AddButton(row, page.Value.Title, () =>
                {
                    dropdown.SetActive(false);
                    OptionsMenu.Select(page.Key);
                    if (current) return;
                    var parent = transform.parent;
                    Deactivate();
                    page.Value.Open(parent, font, menu, pausePanel);
                }, current ? Selected : Inactive);
                var label = row.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
                preferredWidth = Mathf.Max(preferredWidth, Mathf.CeilToInt(label.GetPreferredValues(page.Value.Title).x) + 28);
            }
            var warning = ui.Label(list, Current.Text("Switching discards unsaved changes",
                ("zh", "切换将放弃本页未保存的修改")), padding, 0, 0, FieldHeight);
            warning.color = Gold;

            // The panel is centered and scaled. A short panel can still use the space
            // below it, right down to the screen margin. Keep only whole rows visible.
            layoutDropdown = () =>
            {
                float scale = Mathf.Max(0.01f, panel.localScale.y);
                float below = (((RectTransform)transform).rect.height / 2 - 10) / scale + panel.rect.height / 2 - top;
                int hint = warning.gameObject.activeSelf ? FieldHeight : 0;
                int rows = Mathf.Clamp(Mathf.FloorToInt((below - hint - 2 * padding + 2) / step), 1, content.childCount);
                int height = rows * step - 2;
                bool overflow = rows < content.childCount;
                int extra = overflow ? gutter : 0;
                int width = Mathf.Min((int)panel.rect.width - 2 * Margin, preferredWidth + extra);
                list.sizeDelta = new Vector2(width, height + 2 * padding + hint);
                view.sizeDelta = new Vector2(width - 2 * padding - extra, height);
                track.anchoredPosition = new Vector2(width - padding - track.rect.width, -padding);
                track.sizeDelta = new Vector2(track.rect.width, height);
                track.gameObject.SetActive(overflow);
                warning.rectTransform.anchoredPosition = new Vector2(padding, -height - 2 * padding);
                warning.rectTransform.sizeDelta = new Vector2(width - 2 * padding, FieldHeight);
                float offset = Mathf.Clamp(content.anchoredPosition.y, 0, (content.childCount - rows) * step);
                content.anchoredPosition = Vector2.up * offset;
            };
            dropdown.SetActive(false);

            var field = Box(panel, "SwitchMod", -Margin - SwitchWidth, FieldTop, SwitchWidth, FieldHeight);
            field.anchorMin = field.anchorMax = Vector2.one;
            ui.AddButton(field, null, () =>
            {
                FinishCapture();
                if (dropdown.activeSelf)
                {
                    dropdown.SetActive(false);
                    return;
                }
                warning.gameObject.SetActive(content.childCount > 1 && edited());
                layoutDropdown();
                content.anchoredPosition = Vector2.up * Mathf.Max(0, selected * step + FieldHeight - view.rect.height);
                dropdown.SetActive(true);
            }, InputColor, 6);
            ui.Label(field, Current.Text("Switch mod", ("zh", "切换模组")), 11, 0, SwitchWidth - 37, FieldHeight, 15, true);
            var arrow = Paint(Box(field, "Arrow", SwitchWidth - 25, 6, 18, 18), Muted);
            arrow.sprite = Assets.GetSprite("dash_arrow_down");
            arrow.raycastTarget = false;
            OnRectTransformDimensionsChange();
        }
    }
}
