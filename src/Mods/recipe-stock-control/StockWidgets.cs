using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Ovoni.Mods.RecipeStockControl
{
    internal static class StockWidgets
    {
        internal static readonly Color32 Mint = new Color32(105, 230, 198, 255);
        internal static readonly Color32 Orange = new Color32(255, 191, 118, 255);
        internal static readonly Color32 Muted = new Color32(181, 193, 217, 255);

        internal static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x, -y);
            return rect;
        }

        internal static Image Background(RectTransform rect, Color color)
        {
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = Assets.GetSprite("web_rounded");
            image.type = Image.Type.Sliced;
            image.color = color;
            return image;
        }

        internal static TextMeshProUGUI Label(Transform parent, string text, float x, float y, float w,
            int size = 16, TextAlignmentOptions alignment = TextAlignmentOptions.Midline)
        {
            var label = Box(parent, "Label", x, y, w, 32).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = Localization.FontAsset ?? PinnedResourcesPanel.Instance.headerButton.GetComponentInChildren<LocText>(true).font;
            label.alignment = alignment;
            label.enableAutoSizing = true;
            label.fontSizeMin = 11;
            label.fontSize = label.fontSizeMax = size;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.text = text;
            return label;
        }

        internal static Button Button(Transform parent, string name, string text, int x, int y,
            int w, UnityAction click, bool active = false, string tip = null)
        {
            var rect = Box(parent, name, x, y, w, 32);
            var image = Background(rect, Color.white);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = colors.selectedColor = active ? new Color32(25, 120, 120, 255) : new Color32(76, 86, 112, 255);
            colors.highlightedColor = active ? new Color32(31, 151, 147, 255) : new Color32(107, 125, 158, 255);
            colors.pressedColor = new Color32(42, 48, 66, 255);
            colors.disabledColor = new Color32(53, 60, 79, 255);
            button.colors = colors;
            button.onClick.AddListener(click);
            var label = Label(rect, text, 0, 0, w).rectTransform;
            label.anchorMin = Vector2.zero;
            label.anchorMax = Vector2.one;
            label.offsetMin = new Vector2(3, 0);
            label.offsetMax = new Vector2(-3, 0);
            if (tip != null) rect.gameObject.AddComponent<ToolTip>().toolTip = tip;
            return button;
        }

        internal static string Format(float value) => value.ToString("0.######", CultureInfo.InvariantCulture);

        internal static void Number(Transform parent, int x, float value, bool percent, bool tons,
            Color tint, Action<float> change)
        {
            var rect = Box(parent, "Value", x, 7, 102, 32);
            rect.gameObject.SetActive(false);
            var background = Background(rect, new Color32(23, 27, 41, 255));
            var field = rect.gameObject.AddComponent<TMP_InputField>();
            field.targetGraphic = background;
            field.textViewport = Box(rect, "Text", 4, 0, 94, 32);
            field.textComponent = Label(field.textViewport, "", 0, 0, 94, 17);
            field.contentType = TMP_InputField.ContentType.DecimalNumber;
            field.characterLimit = 13;
            field.text = Format(value);
            rect.gameObject.SetActive(true);

            var sliderRect = Box(parent, "Slider", x - 29, 41, 172, 24);
            sliderRect.gameObject.AddComponent<Image>().color = Color.clear;
            var track = Box(sliderRect, "Track", 7, 10, 158, 4);
            track.gameObject.AddComponent<Image>().color = new Color32(91, 103, 132, 255);
            var fill = Box(track, "Fill", 0, 0, 0, 0);
            fill.gameObject.AddComponent<Image>().color = tint;
            var area = Box(sliderRect, "Area", 7, 5, 158, 14);
            var handle = Box(area, "Handle", 0, 0, 14, 0);
            handle.pivot = Vector2.one * 0.5f;
            var slider = sliderRect.gameObject.AddComponent<Slider>();
            slider.targetGraphic = Background(handle, tint);
            slider.handleRect = handle;
            slider.fillRect = fill;
            float maximum = percent ? 100f : StockLimit.MaxMass / (tons ? 1000 : 1);
            void Set(float number)
            {
                value = Mathf.Clamp(number, 0, maximum);
                slider.maxValue = percent ? 100 : Mathf.Min(maximum, Mathf.Max(tons ? 10 : 1000, value * 2));
                slider.SetValueWithoutNotify(value);
                field.text = Format(value);
            }
            Set(value);
            field.onEndEdit.AddListener(input =>
            {
                if (float.TryParse(input.Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture, out float number))
                {
                    Set(number);
                    change(value);
                }
                else field.text = Format(value);
            });
            slider.onValueChanged.AddListener(number =>
            {
                value = tons && !percent ? Mathf.Round(number * 1000) / 1000 : Mathf.Round(number);
                field.text = Format(value);
                change(value);
            });
        }
    }
}
