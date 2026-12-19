using PeterHan.PLib.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ovoni.Mods.SweepPresets
{
    internal sealed partial class SweepPanel
    {
        private static Color Paper => PUITuning.Colors.BackgroundLight;
        private static Color Ink => PUITuning.Colors.ComponentLightStyle.activeColor;
        private TMP_FontAsset font;

        private static RectTransform Box(Transform parent, string id, float left = 0, float top = 0,
            float right = 0, float bottom = 0)
        {
            var r = (RectTransform)PUIElements.CreateUI(parent.gameObject, id).transform;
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

        private static GameObject Mount(RectTransform slot, IUIComponent control)
        {
            var go = control.Build();
            var rect = (RectTransform)go.transform;
            rect.SetParent(slot, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return go;
        }

        private static void Frame(RectTransform rect, Color color)
        {
            var image = Fill(rect, color);
            image.sprite = PUITuning.Images.BoxBorder;
            image.type = Image.Type.Sliced;
        }

        private static KImage Button(RectTransform slot, string caption, System.Action click,
            Sprite sprite = null, bool pink = false)
        {
            var go = Mount(slot, new PButton("Button")
            {
                Text = sprite == null ? caption : null,
                Sprite = sprite,
                SpriteSize = Vector2.one * 16,
                Margin = new RectOffset(2, 2, 1, 1),
                Color = pink ? PUITuning.Colors.ButtonPinkStyle : PUITuning.Colors.ButtonBlueStyle,
                OnClick = _ => click()
            });
            return go.GetComponent<KImage>();
        }

        private static void Highlight(KImage button, bool selected)
        {
            button.colorStyleSetting = selected ? PUITuning.Colors.ButtonPinkStyle : PUITuning.Colors.ButtonBlueStyle;
            button.ApplyColorStyleSetting();
        }

        private static TMP_InputField Field(RectTransform slot, string hint, bool header = false)
        {
            var source = new PTextField("Field")
            {
                PlaceholderText = hint,
                MaxLength = 64,
                TextAlignment = header ? TextAlignmentOptions.Midline : TextAlignmentOptions.MidlineLeft
            };
            if (header)
                source.SetKleiPinkStyle();
            var field = Mount(slot, source).GetComponent<TMP_InputField>();
            field.textComponent.fontSize = 15;
            field.textComponent.margin = new Vector4(5, 0, 5, 0);
            var placeholder = (TMP_Text)field.placeholder;
            placeholder.fontSize = 15;
            placeholder.margin = field.textComponent.margin;
            placeholder.color = header ? Color.white : Color.gray;
            return field;
        }

        private static ScrollRect List(RectTransform slot, Color background)
        {
            var scroll = Mount(slot, new PScrollPane("Scroll")
            {
                Child = new PSpacer { FlexSize = Vector2.right },
                ScrollVertical = true,
                AlwaysShowVertical = false,
                TrackSize = 9,
                BackColor = background
            }).GetComponent<KScrollRect>();
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.content.pivot = Vector2.up;
            return scroll;
        }

        private static void Resize(ScrollRect scroll, float height)
        {
            scroll.content.GetComponent<LayoutElement>().preferredHeight = height;
            scroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        }
    }
}
