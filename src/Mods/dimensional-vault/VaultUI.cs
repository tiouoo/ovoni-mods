using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Ovoni.Mods.DimensionalVault
{
    internal static class VaultUI
    {
        internal static readonly Color32 Ink = new Color32(33, 36, 50, 255);
        internal static readonly Color32 Slate = new Color32(66, 73, 96, 255);
        internal static readonly Color32 Accent = new Color32(179, 64, 117, 255);
        internal static readonly Color32 Selected = new Color32(32, 117, 119, 255);
        internal static readonly Color32 Muted = new Color32(197, 206, 226, 255);
        internal static readonly Color32 Gold = new Color32(255, 202, 117, 255);

        internal static RectTransform Box(Transform parent, string id, int x, int y, int width, int height)
        {
            var rect = (RectTransform)new GameObject(id, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, -y);
            return rect;
        }

        internal static Image Paint(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        internal static TextMeshProUGUI Label(Transform parent, string caption, int x, int y, int width, int height,
            int size = 15, bool left = false)
        {
            var text = Box(parent, "Label", x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = PinnedResourcesPanel.Instance.headerButton.GetComponentInChildren<LocText>(true).font;
            text.fontSize = text.fontSizeMax = size;
            text.fontSizeMin = 10;
            text.enableAutoSizing = true;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
            text.alignment = left ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Midline;
            text.text = caption;
            return text;
        }

        internal static RectTransform Button(Transform parent, string id, string text, int x, int y, int width,
            int height, UnityAction click, bool accent = false)
        {
            var rect = Box(parent, id, x, y, width, height);
            var image = Paint(rect, accent ? Accent : Slate);
            image.sprite = Assets.GetSprite("web_rounded");
            image.type = Image.Type.Sliced;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.colorMultiplier = 1.3f;
            colors.normalColor = colors.selectedColor = new Color(0.77f, 0.77f, 0.77f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = Color.gray;
            button.colors = colors;
            button.onClick.AddListener(click);
            if (text != null)
                Label(rect, text, 4, 0, width - 8, height);
            return rect;
        }

        internal static TMP_InputField Field(Transform parent, string id, string hint, int x, int y, int width, bool number)
        {
            var rect = Box(parent, id, x, y, width, 34);
            rect.gameObject.SetActive(false);
            var background = Paint(rect, new Color32(18, 21, 32, 255));
            var viewport = Box(rect, "Text", 8, 0, width - 16, 34);
            viewport.gameObject.AddComponent<RectMask2D>();
            var field = rect.gameObject.AddComponent<TMP_InputField>();
            field.targetGraphic = background;
            field.textViewport = viewport;
            field.textComponent = Label(viewport, "", 0, 0, width - 16, 34, 16, true);
            field.textComponent.enableAutoSizing = false;
            field.textComponent.overflowMode = TextOverflowModes.Overflow;
            field.placeholder = Label(viewport, hint, 0, 0, width - 16, 34, 15, true);
            field.placeholder.color = Muted;
            field.characterLimit = number ? 9 : 64;
            if (number)
                field.contentType = TMP_InputField.ContentType.DecimalNumber;
            rect.gameObject.SetActive(true);
            return field;
        }
    }
}
