using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static Ovoni.UI.Widgets;

namespace Ovoni.UI
{
    // Each section owns a fixed-height body. Only visible headers and expanded
    // bodies contribute to the scroll range. Children keep their draft state.
    internal sealed class FoldoutList
    {
        private const int Header = 32, Gap = 2, Gutter = 20;
        internal const int Indent = 40;
        private readonly Widgets ui;
        private readonly ScrollRect scroll;
        private readonly List<Foldout> sections = new();
        private readonly System.Action beforeToggle;
        internal readonly int Width;

        internal FoldoutList(Widgets ui, RectTransform root, System.Action beforeToggle = null)
        {
            this.ui = ui;
            this.beforeToggle = beforeToggle;
            Width = (int)root.rect.width - Gutter;
            var view = Stretch(root, "View", right: Gutter);
            Paint(root, Color.clear);
            view.gameObject.AddComponent<RectMask2D>();
            scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view;
            scroll.content = Strip(view, "Sections", 0, 0);
            scroll.horizontal = false;
            scroll.inertia = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 2 * (Header + Gap);

            var track = Stretch(root, "Scrollbar");
            track.anchorMin = Vector2.right;
            track.offsetMin = new Vector2(8 - Gutter, 0);
            Round(Paint(track, InputColor), 6);
            var thumb = Paint(Stretch(Stretch(track, "Area", 2, 2, 2, 2), "Thumb"), Muted);
            Round(thumb, 4);
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = thumb.rectTransform;
            bar.targetGraphic = thumb;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        }

        internal Foldout Add(string title, int bodyHeight, bool expanded = false)
        {
            var section = new Foldout(this, title, bodyHeight, expanded);
            sections.Add(section);
            float top = sections.Count == 1 ? 0 : scroll.content.rect.height + Gap;
            section.Root.anchoredPosition = Vector2.down * top;
            scroll.content.sizeDelta = new Vector2(0, top + section.Root.rect.height);
            return section;
        }

        private void Layout()
        {
            float y = 0;
            foreach (var section in sections)
            {
                if (!section.Root.gameObject.activeSelf) continue;
                section.Root.anchoredPosition = Vector2.down * y;
                y += section.Root.rect.height + Gap;
            }
            scroll.content.sizeDelta = new Vector2(0, Mathf.Max(0, y - Gap));
            SetOffset(scroll.content.anchoredPosition.y);
        }

        private void SetOffset(float y)
        {
            float limit = Mathf.Max(0, scroll.content.rect.height - scroll.viewport.rect.height);
            scroll.content.anchoredPosition = Vector2.up * Mathf.Clamp(y, 0, limit);
        }

        internal sealed class Foldout
        {
            internal readonly RectTransform Root, Body;
            private readonly FoldoutList list;
            private readonly TMPro.TextMeshProUGUI label;
            private readonly Image arrow;

            internal Foldout(FoldoutList list, string title, int bodyHeight, bool expanded)
            {
                this.list = list;
                int width = list.Width;
                Root = Strip(list.scroll.content, "Section", 0, Header);
                const int left = 30;
                var header = Box(Root, "Header", 0, 0, width, Header);
                Paint(header, Color.clear);
                label = list.ui.Label(header, title, left, 0, width - left, Header, 17, true);
                int textWidth = Mathf.Min(width - left, Mathf.CeilToInt(label.GetPreferredValues(title).x) + 4);
                label.rectTransform.sizeDelta = new Vector2(textWidth, Header);
                header.sizeDelta = new Vector2(left + textWidth, Header);
                arrow = Paint(Box(header, "Arrow", 14, Header / 2, 30, 30), Muted);
                arrow.rectTransform.pivot = Vector2.one * 0.5f;
                arrow.sprite = Assets.GetSprite("dash_arrow_down");
                arrow.raycastTarget = false;
                var button = header.gameObject.AddComponent<Button>();
                button.targetGraphic = arrow;
                var colors = button.colors;
                colors.highlightedColor = colors.pressedColor = Mint;
                button.colors = colors;
                button.onClick.AddListener(() =>
                {
                    list.beforeToggle?.Invoke();
                    Expand(!Body.gameObject.activeSelf);
                });
                Body = Strip(Root, "Body", Header, bodyHeight);
                SetOpen(expanded);
            }

            internal void Show(bool visible)
            {
                if (Root.gameObject.activeSelf == visible) return;
                Root.gameObject.SetActive(visible);
                Expand(false);
            }

            private void SetOpen(bool open)
            {
                Body.gameObject.SetActive(open);
                label.color = open ? Mint : Color.white;
                arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, open ? 0 : 90);
                Root.sizeDelta = new Vector2(0, Header + (open ? Body.rect.height : 0));
            }

            private void Expand(bool open)
            {
                SetOpen(open);
                list.Layout();
                if (open)
                {
                    // Keep the header on screen when opening the last visible section.
                    float top = -Root.anchoredPosition.y;
                    float min = top + Mathf.Min(Root.rect.height, Header + 100) - list.scroll.viewport.rect.height;
                    list.SetOffset(Mathf.Clamp(list.scroll.content.anchoredPosition.y, Mathf.Min(top, min), top));
                }
            }

            internal void Reveal(float offset)
            {
                Expand(true);
                list.SetOffset(-Root.anchoredPosition.y + offset);
            }
        }
    }
}
