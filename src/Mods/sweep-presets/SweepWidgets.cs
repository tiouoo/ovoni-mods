using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Ovoni.Mods.SweepPresets
{
    internal sealed partial class SweepPanel
    {
        private static readonly Color Dark = new Color32(32, 36, 51, 250);
        private static readonly Color Surface = new Color32(47, 53, 71, 255);
        private static readonly Color Normal = new Color32(65, 73, 94, 255);
        private static readonly Color Selected = new Color32(164, 61, 102, 255);
        private static readonly Color Accent = new Color32(117, 228, 210, 255);
        private static readonly Color Teal = new Color32(39, 105, 111, 255);
        private static readonly Color Muted = new Color32(182, 196, 214, 255);
        private TMP_FontAsset font;

        private static RectTransform Box(Transform parent, string id, float left = 0, float top = 0,
            float right = 0, float bottom = 0)
        {
            var r = (RectTransform)new GameObject(id, typeof(RectTransform)).transform;
            r.gameObject.layer = parent.gameObject.layer;
            r.SetParent(parent, false);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(left, bottom);
            r.offsetMax = new Vector2(-right, -top);
            return r;
        }

        private static RectTransform Row(Transform parent, string id, float y, float height)
        {
            var r = Box(parent, id);
            r.anchorMin = r.pivot = Vector2.up;
            r.sizeDelta = new Vector2(0, height);
            r.anchoredPosition = Vector2.down * y;
            return r;
        }

        private static RectTransform Side(Transform parent, string id, float width, bool right = false)
        {
            var r = Box(parent, id);
            r.anchorMin = right ? Vector2.right : Vector2.zero;
            r.anchorMax = right ? Vector2.one : Vector2.up;
            r.pivot = r.anchorMin;
            r.sizeDelta = Vector2.right * width;
            r.anchoredPosition = Vector2.zero;
            return r;
        }

        private static Image Fill(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private TextMeshProUGUI Label(RectTransform rect, string caption, int size = 15, bool left = false)
        {
            var label = Box(rect, "Label").gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.fontSize = size;
            label.richText = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.alignment = left ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Midline;
            label.raycastTarget = false;
            label.text = caption;
            return label;
        }

        private static Image Click(RectTransform rect, Color color, UnityAction callback)
        {
            var image = Fill(rect, color);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(callback);
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.2f, 1.2f, 1.2f);
            colors.pressedColor = Color.gray;
            button.colors = colors;
            return image;
        }

        private Image Button(RectTransform rect, string caption, Color color, UnityAction callback)
        {
            var image = Click(rect, color, callback);
            Label(rect, caption);
            return image;
        }

        private TextMeshProUGUI CheckBox(RectTransform parent)
        {
            var border = Box(Side(parent, "Check", 24), "Outline", 4, 4, 4, 4);
            Fill(border, Muted).raycastTarget = false;
            var inside = Box(border, "Inside", 1, 1, 1, 1);
            Fill(inside, Dark).raycastTarget = false;
            var mark = Label(border, "", 14);
            mark.overflowMode = TextOverflowModes.Overflow;
            mark.color = Accent;
            return mark;
        }

        private KInputTextField Field(RectTransform rect, string hint)
        {
            rect.gameObject.SetActive(false);
            var field = rect.gameObject.AddComponent<KInputTextField>();
            field.targetGraphic = Fill(rect, Dark);
            var view = Box(rect, "TextArea", 5, 1, 5, 1);
            view.gameObject.AddComponent<RectMask2D>();
            field.textViewport = view;
            var placeholder = Label(view, hint, 15, true);
            placeholder.color = Muted;
            field.placeholder = placeholder;
            var value = Label(view, "", 15, true);
            value.overflowMode = TextOverflowModes.Overflow;
            field.textComponent = value;
            field.richText = false;
            field.lineType = TMP_InputField.LineType.SingleLine;
            field.characterLimit = 64;
            field.customCaretColor = true;
            field.caretColor = Accent;
            field.onFocus += () => SetIsEditing(true);
            field.onEndEdit.AddListener(_ => SetIsEditing(false));
            rect.gameObject.SetActive(true);
            return field;
        }

        private static ScrollRect List(RectTransform rect)
        {
            Fill(rect, Dark);
            var scroll = rect.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 38;
            scroll.viewport = Box(rect, "Viewport");
            scroll.viewport.gameObject.AddComponent<RectMask2D>();
            scroll.content = Row(scroll.viewport, "Rows", 0, 0);
            var track = Side(rect, "Scrollbar", 9, true);
            Fill(track, Surface);
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = Box(track, "Handle");
            bar.targetGraphic = Fill(bar.handleRect, Muted);
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
            scroll.verticalScrollbarSpacing = 3;
            return scroll;
        }
    }
}
