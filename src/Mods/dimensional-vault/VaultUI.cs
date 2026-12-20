using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ovoni.Mods.DimensionalVault
{
    public sealed class VaultClearSearch : MonoBehaviour, IPointerClickHandler
    {
        public void OnPointerClick(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Right)
                return;
            GetComponent<TMP_InputField>().text = "";
            data.Use();
        }
    }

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
            Round(image);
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

        internal enum Glyph { Ascending, Descending, Close }
        private static readonly Sprite[] icons = new Sprite[3];

        internal static Sprite Icon(Glyph glyph)
        {
            if (icons[(int)glyph] == null)
            {
                using var stream = typeof(VaultUI).Assembly.GetManifestResourceStream("Vault.TerminalIcons");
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

        internal static Image IconButton(Transform parent, string id, Glyph glyph, int x, int size, UnityAction click)
        {
            var rect = Box(parent, id, x, 3, 36, 36);
            Paint(rect, Color.clear);
            int inset = (36 - size) / 2;
            var icon = Paint(Box(rect, "Icon", inset, inset, size, size), Color.white);
            icon.sprite = Icon(glyph);
            icon.raycastTarget = false;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = icon;
            var colors = button.colors;
            colors.normalColor = colors.selectedColor = new Color32(185, 197, 218, 255);
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color32(140, 212, 209, 255);
            button.colors = colors;
            button.onClick.AddListener(click);
            return icon;
        }

        internal static TMP_InputField Field(Transform parent, string id, string hint, int x, int y, int width, bool number,
            int height = 34)
        {
            var rect = Box(parent, id, x, y, width, height);
            rect.gameObject.SetActive(false);
            var background = Paint(rect, new Color32(18, 21, 32, 255));
            Round(background, 6);
            var viewport = Box(rect, "Text", 10, 0, width - 20, height);
            viewport.gameObject.AddComponent<RectMask2D>();
            var field = rect.gameObject.AddComponent<TMP_InputField>();
            field.targetGraphic = background;
            field.textViewport = viewport;
            field.textComponent = Label(viewport, "", 0, 0, width - 20, height, 16, true);
            field.textComponent.enableAutoSizing = false;
            field.textComponent.overflowMode = TextOverflowModes.Overflow;
            field.placeholder = Label(viewport, hint, 0, 0, width - 20, height, 15, true);
            field.placeholder.color = Muted;
            field.characterLimit = number ? 9 : 64;
            if (number)
                field.contentType = TMP_InputField.ContentType.DecimalNumber;
            rect.gameObject.SetActive(true);
            return field;
        }
    }
}
