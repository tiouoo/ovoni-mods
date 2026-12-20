using Ovoni.UI;
using PeterHan.PLib.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ovoni.Mods.SweepPresets
{
    internal sealed partial class SweepPanel
    {
        private Widgets ui;

        private static RectTransform Side(Transform parent, string id, float width, bool right = false)
        {
            var r = Widgets.Stretch(parent, id);
            r.anchorMin = right ? Vector2.right : Vector2.zero;
            r.anchorMax = right ? Vector2.one : Vector2.up;
            r.pivot = r.anchorMin;
            r.sizeDelta = Vector2.right * width;
            r.anchoredPosition = Vector2.zero;
            return r;
        }

        private TextMeshProUGUI Label(RectTransform rect, string caption, int size = 15, bool left = false)
        {
            var label = ui.Text(Widgets.Stretch(rect, "Label"), caption, size,
                left ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Midline);
            label.richText = false;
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

        private Image Button(RectTransform slot, string caption, UnityEngine.Events.UnityAction click, bool pink = false) =>
            ui.AddButton(Widgets.Stretch(slot, "Button"), caption, click, pink ? Widgets.Accent : Widgets.Slate);

        private static void Highlight(Image button, bool selected) =>
            button.color = selected ? Widgets.Selected : Widgets.Inactive;

        // PLib owns the in-tool keyboard focus and forwards text edits to the game.
        private static TMP_InputField Field(RectTransform slot, string hint, bool header = false)
        {
            var source = new PTextField("Field")
            {
                PlaceholderText = hint,
                BackColor = Color.clear,
                TextStyle = PUITuning.Fonts.TextLightStyle,
                PlaceholderStyle = PUITuning.Fonts.TextLightStyle,
                MaxLength = 64,
                TextAlignment = header ? TextAlignmentOptions.Midline : TextAlignmentOptions.MidlineLeft
            };
            var field = Mount(slot, source).GetComponent<TMP_InputField>();
            // PLib draws a white frame under the inset text area. Use one rounded surface.
            var background = field.GetComponent<Image>();
            background.color = Widgets.InputColor;
            Widgets.Round(background, 6);
            field.textComponent.fontSize = 16;
            field.textComponent.margin = new Vector4(10, 0, header ? 26 : 10, 0);
            var placeholder = (TMP_Text)field.placeholder;
            placeholder.fontSize = 15;
            placeholder.margin = field.textComponent.margin;
            placeholder.color = Widgets.Muted;
            if (!header)
                field.gameObject.AddComponent<ClearSearch>();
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
