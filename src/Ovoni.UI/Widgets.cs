using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ovoni.UI
{
    internal sealed class ClearSearch : MonoBehaviour, IPointerClickHandler
    {
        public void OnPointerClick(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Right)
                return;
            GetComponent<TMP_InputField>().text = "";
            data.Use();
        }
    }

    internal sealed partial class Widgets
    {
        private readonly TMP_FontAsset font;

        internal Widgets(TMP_FontAsset font) => this.font = font;

        internal const int Margin = 13, HeaderHeight = 42, FieldHeight = 30, TabHeight = 29;
        internal const int FieldTop = (HeaderHeight - FieldHeight) / 2;
        internal const int TabTop = HeaderHeight + 9, ListTop = TabTop + TabHeight + 8;
        internal const int HitSize = 36, IconSize = 20, CloseOffset = HitSize + 4;
        internal const int IconTop = (HeaderHeight - HitSize) / 2;
        internal static readonly Color32 Bar = new Color32(49, 55, 74, 255);
        internal static readonly Color32 InputColor = new Color32(18, 21, 32, 255);
        internal static readonly Color32 Inactive = new Color32(46, 52, 72, 255);
        internal static readonly Color32 Menu = new Color32(26, 30, 43, 255);
        internal static readonly Color32 Mint = new Color32(140, 212, 209, 255);
        internal static readonly Color32 Ink = new Color32(33, 36, 50, 255);
        internal static readonly Color32 Slate = new Color32(66, 73, 96, 255);
        internal static readonly Color32 Accent = new Color32(179, 64, 117, 255);
        internal static readonly Color32 Selected = new Color32(32, 117, 119, 255);
        internal static readonly Color32 Muted = new Color32(197, 206, 226, 255);
        internal static readonly Color32 Gold = new Color32(255, 202, 117, 255);

        internal static RectTransform Box(Transform parent, string id, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(id, typeof(RectTransform)).transform;
            rect.gameObject.layer = parent.gameObject.layer;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, -y);
            return rect;
        }

        internal static RectTransform Stretch(Transform parent, string id, float left = 0, float top = 0,
            float right = 0, float bottom = 0)
        {
            var rect = Box(parent, id, 0, 0, 0, 0);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = Vector2.one * 0.5f;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
            return rect;
        }

        internal static RectTransform Strip(Transform parent, string name, float y, float height)
        {
            var rect = Stretch(parent, name);
            rect.anchorMin = rect.pivot = Vector2.up;
            rect.sizeDelta = new Vector2(0, height);
            rect.anchoredPosition = Vector2.down * y;
            return rect;
        }

        internal static Image Paint(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private static Sprite corners;

        internal static void Round(Image image, float radius = 5f)
        {
            // Keep the antialiasing band near one screen pixel when slicing the corners.
            const int edge = 24, size = edge * 2 + 2;
            if (corners == null)
            {
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float dx = Mathf.Max(0, edge - Mathf.Min(x, size - 1 - x) - 0.5f);
                        float dy = Mathf.Max(0, edge - Mathf.Min(y, size - 1 - y) - 0.5f);
                        float coverage = Mathf.Clamp01(0.5f + (edge - Mathf.Sqrt(dx * dx + dy * dy)) / 4f);
                        pixels[y * size + x] = new Color32(255, 255, 255, (byte)(coverage * 255));
                    }
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                corners = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f,
                    100f, 0, SpriteMeshType.FullRect, Vector4.one * edge);
            }
            image.sprite = corners;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = edge / radius;
        }

        internal TextMeshProUGUI Label(Transform parent, string caption, int x, int y, int width, int height,
            int size = 15, bool left = false) =>
            Text(Box(parent, "Label", x, y, width, height), caption, size,
                left ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Midline);

        internal TextMeshProUGUI Text(RectTransform rect, string caption, int size = 15,
            TextAlignmentOptions alignment = TextAlignmentOptions.Midline)
        {
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = text.fontSizeMax = size;
            text.fontSizeMin = 10;
            text.enableAutoSizing = true;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
            text.alignment = alignment;
            text.text = caption;
            return text;
        }

        internal RectTransform Button(Transform parent, string id, string text, int x, int y, int width,
            int height, UnityAction click, bool accent = false)
        {
            var rect = Box(parent, id, x, y, width, height);
            AddButton(rect, text, click, accent ? Accent : Slate);
            return rect;
        }

        internal Image AddButton(RectTransform rect, string caption, UnityAction click, Color color, float radius = 5)
        {
            var image = Paint(rect, color);
            Round(image, radius);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.colorMultiplier = 1.3f;
            colors.normalColor = colors.selectedColor = new Color(0.77f, 0.77f, 0.77f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = Color.gray;
            button.colors = colors;
            button.onClick.AddListener(click);
            if (caption != null)
                Text(Stretch(rect, "Label", 4, 0, 4), caption);
            return image;
        }

        internal static Toggle Checkbox(RectTransform row)
        {
            var toggle = row.gameObject.AddComponent<Toggle>();
            var box = Paint(Box(row, "Box", 4, 8, 24, 24), Slate);
            Round(box, 5);
            toggle.targetGraphic = box;
            toggle.toggleTransition = Toggle.ToggleTransition.None;
            // Draw the tick from two strokes so it works with every game font.
            var tick = Box(box.transform, "Tick", 10, 18, 15, 3);
            tick.pivot = new Vector2(0, 0.5f);
            tick.localRotation = Quaternion.Euler(0, 0, 48);
            toggle.graphic = Paint(tick, Color.white);
            var tail = Box(tick, "Tail", 0, 0, 3, 9);
            tail.pivot = Vector2.zero;
            Paint(tail, Color.white);
            return toggle;
        }

        internal enum Glyph { Ascending, Descending, Close }
        private static readonly Sprite[] icons = new Sprite[3];

        internal static Sprite Icon(Glyph glyph)
        {
            if (icons[(int)glyph] == null)
            {
                using var stream = typeof(Widgets).Assembly.GetManifestResourceStream("Ovoni.UI.Icons");
                using var reader = new System.IO.BinaryReader(stream);
                // assets/render.cjs exports one bottom-up alpha channel, three square cells.
                int size = (int)Mathf.Sqrt(stream.Length / icons.Length);
                var texture = new Texture2D(size * icons.Length, size, TextureFormat.RGBA32, false);
                var pixels = new Color32[stream.Length];
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = new Color32(255, 255, 255, reader.ReadByte());
                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                for (int i = 0; i < icons.Length; i++)
                {
                    var rect = new Rect(i * size, 0, size, size);
                    icons[i] = Sprite.Create(texture, rect, Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect);
                    icons[i].name = ((Glyph)i).ToString();
                }
            }
            return icons[(int)glyph];
        }

        internal static Image IconButton(Transform parent, string id, Glyph glyph, int x, UnityAction click,
            int y = IconTop)
        {
            var rect = Box(parent, id, x, y, HitSize, HitSize);
            Paint(rect, Color.clear);
            const int inset = (HitSize - IconSize) / 2;
            var icon = Paint(Box(rect, "Icon", inset, inset, IconSize, IconSize), Color.white);
            icon.sprite = Icon(glyph);
            icon.raycastTarget = false;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = icon;
            var colors = button.colors;
            colors.normalColor = colors.selectedColor = new Color32(185, 197, 218, 255);
            colors.highlightedColor = Color.white;
            colors.pressedColor = Mint;
            button.colors = colors;
            button.onClick.AddListener(click);
            return icon;
        }

        internal TMP_InputField Search(Transform parent, string hint, int x, int y, int width)
        {
            var field = Field(Box(parent, "Search", x, y, width, FieldHeight), hint);
            field.gameObject.AddComponent<ClearSearch>();
            return field;
        }

        internal TMP_InputField Field(RectTransform rect, string hint,
            TMP_InputField.ContentType type = TMP_InputField.ContentType.Standard, int limit = 64) =>
            Field<TMP_InputField>(rect, hint, type, limit);

        internal T Field<T>(RectTransform rect, string hint, TMP_InputField.ContentType type, int limit)
            where T : TMP_InputField
        {
            rect.gameObject.SetActive(false);
            var background = Paint(rect, InputColor);
            Round(background, 6);
            var viewport = Stretch(rect, "Text", 10, 0, 10);
            viewport.gameObject.AddComponent<RectMask2D>();
            var field = rect.gameObject.AddComponent<T>();
            field.targetGraphic = background;
            field.textViewport = viewport;
            var alignment = type == TMP_InputField.ContentType.Standard
                ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Midline;
            field.textComponent = Text(Stretch(viewport, "Label"), "", 16, alignment);
            field.textComponent.enableAutoSizing = false;
            field.textComponent.overflowMode = TextOverflowModes.Overflow;
            if (!string.IsNullOrEmpty(hint))
            {
                field.placeholder = Text(Stretch(viewport, "Placeholder"), hint, 15, alignment);
                field.placeholder.color = Muted;
            }
            field.contentType = type;
            field.characterLimit = limit;
            rect.gameObject.SetActive(true);
            return field;
        }

        internal static T AddSlider<T>(RectTransform rect, int center, Color tint) where T : Slider
        {
            Paint(rect, Color.clear);
            int width = (int)rect.sizeDelta.x - 16;
            var track = Box(rect, "Track", 8, center - 3, width, 6);
            Round(Paint(track, Slate), 3);
            var fill = Box(track, "Fill", 0, 0, 0, 0);
            Round(Paint(fill, tint), 3);
            var area = Box(rect, "SlideArea", 8, center - 9, width, 18);
            var handle = Box(area, "Thumb", 0, 0, 8, 0);
            handle.pivot = Vector2.one * 0.5f;
            var thumb = Paint(handle, Color.white);
            Round(thumb, 5);
            var slider = rect.gameObject.AddComponent<T>();
            slider.targetGraphic = thumb;
            slider.fillRect = fill;
            slider.handleRect = handle;
            var colors = slider.colors;
            colors.selectedColor = colors.highlightedColor = Mint;
            slider.colors = colors;
            return slider;
        }
    }
}
