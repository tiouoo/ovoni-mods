using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static Ovoni.Common.OvoniLanguage;

namespace Ovoni.Options
{
    public sealed class OptionsScreen : KScreen
    {
        internal sealed class Entry
        {
            internal PropertyInfo Property;
            internal string Title, Tooltip, Category;
            internal System.Func<bool, (string Label, string Tooltip)> ToggleText;
            internal OptionAttribute Range;
        }

        private System.Action<KeyCode> captureKey;

        internal static string KeyName(KeyCode key) => key == KeyCode.CapsLock ? "Caps Lock" : key.ToString();

        public override bool IsModal() => true;
        public override float GetSortKey() => MODAL_SCREEN_SORT_KEY;

        public override void OnKeyDown(KButtonEvent e)
        {
            if (e.TryConsume(Action.Escape))
            {
                if (captureKey == null)
                    Deactivate();
                else
                    FinishCapture(KeyCode.None);
            }
            e.Consumed = true;
        }

        public override void ScreenUpdate(bool topLevel)
        {
            if (!topLevel || captureKey == null || !Input.anyKeyDown)
                return;
            foreach (KeyCode key in System.Enum.GetValues(typeof(KeyCode)))
                if (key > KeyCode.None && key <= KeyCode.ScrollLock && key != KeyCode.Escape && Input.GetKeyDown(key))
                {
                    FinishCapture(key);
                    return;
                }
        }

        private void FinishCapture(KeyCode key)
        {
            captureKey?.Invoke(key);
            captureKey = null;
        }

        private static readonly Color32 Accent = new Color32(85, 215, 205, 255);
        private const int Width = 740;

        internal static void AddButton(KButton browse, LocText font, UnityAction open)
        {
            var manage = (RectTransform)browse.transform;
            string caption = Current.Text("Options", ("zh", "选项"));
            var rect = ButtonAt(manage.parent, font, "OvoniOptions", caption, 0, 0, 100, open, true);
            rect.SetSiblingIndex(manage.GetSiblingIndex());

            // Use the game's sliced border and bevel, keeping our own button tint and events.
            Image background = browse.bgImage != null ? browse.bgImage : browse.GetComponent<Image>();
            if (background != null)
            {
                var image = rect.GetComponent<Image>();
                image.sprite = background.overrideSprite;
                image.type = background.type;
                image.pixelsPerUnitMultiplier = background.pixelsPerUnitMultiplier;
            }
            var label = rect.GetComponentInChildren<TextMeshProUGUI>();
            float width = Mathf.Max(68, Mathf.Ceil(label.GetPreferredValues(caption).x) + 36);
            float height = LayoutUtility.GetPreferredHeight(manage);
            if (height <= 0)
                height = manage.rect.height > 0 ? manage.rect.height : 40;
            rect.sizeDelta = new Vector2(width, height);
            var layout = rect.gameObject.AddComponent<LayoutElement>();
            layout.minWidth = layout.preferredWidth = width;
            layout.minHeight = layout.preferredHeight = height;
        }

        internal static OptionsScreen CreateDialog(Transform parent, LocText font, string title, out RectTransform panel)
        {
            var root = Box("OvoniDialog", parent, 0, 0, 0, 0);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.gameObject.AddComponent<Image>().color = new Color32(0, 0, 0, 180);
            var screen = root.gameObject.AddComponent<OptionsScreen>();
            panel = Box("Panel", root, 0, 0, Width, 0);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            panel.gameObject.AddComponent<Image>().color = new Color32(38, 42, 58, 255);
            Box("Header", panel, 0, 0, Width, 54).gameObject.AddComponent<Image>().color = new Color32(50, 56, 76, 255);
            Box("Accent", panel, 0, 0, 5, 54).gameObject.AddComponent<Image>().color = Accent;
            Label(panel, font, title, 24, 11, Width - 48, 21, TextAlignmentOptions.MidlineLeft);
            return screen;
        }

        internal static void Fit(RectTransform panel, int height)
        {
            var root = (RectTransform)panel.parent;
            panel.sizeDelta = new Vector2(Width, height);
            float scale = Mathf.Min(1, (root.rect.height - 20) / height, (root.rect.width - 20) / Width);
            panel.localScale = Vector3.one * scale;
        }

        internal static void ShowOptions<T>(Transform parentCanvas, LocText font, string title, List<Entry> entries,
            bool categoryTabs, ModsScreen restartMenu = null)
            where T : OvoniOptions<T>, new()
        {
            var screen = CreateDialog(parentCanvas, font, title, out var panel);
            var inputs = new Dictionary<Entry, TMP_InputField>();
            var toggles = new Dictionary<Entry, Button>();
            var keys = new Dictionary<Entry, TextMeshProUGUI>();
            var categories = entries.Select(entry => entry.Category).Distinct().ToList();
            bool tabs = categoryTabs && categories.Count > 1 && !categories.Contains(null);
            var pages = new List<RectTransform>();
            var tabLabels = new List<TextMeshProUGUI>();
            void SelectPage(int index)
            {
                screen.FinishCapture(KeyCode.None);
                for (int i = 0; i < pages.Count; i++)
                {
                    pages[i].gameObject.SetActive(i == index);
                    tabLabels[i].color = i == index ? Accent : Color.white;
                }
            }
            if (tabs)
            {
                int width = (Width - 40) / categories.Count;
                for (int i = 0; i < categories.Count; i++)
                {
                    int index = i;
                    var tab = ButtonAt(panel, font, "Tab" + i, categories[i], 24 + width * i, 66, width - 8, () => SelectPage(index));
                    tabLabels.Add(tab.GetComponentInChildren<TextMeshProUGUI>());
                    pages.Add(Box("Page" + i, panel, 0, 110, Width, 0));
                }
            }
            void SetToggle(Entry entry, bool value)
            {
                var button = toggles[entry];
                var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
                if (entry.ToggleText != null)
                {
                    var state = entry.ToggleText(value);
                    label.text = state.Label;
                    button.transform.parent.GetComponent<ToolTip>().toolTip = state.Tooltip;
                }
                else
                {
                    label.text = value ? Current.Text("On", ("zh", "开启")) : Current.Text("Off", ("zh", "关闭"));
                }
                var colors = button.colors;
                colors.normalColor = colors.selectedColor = value ? new Color32(19, 124, 129, 255) : new Color32(83, 91, 120, 255);
                button.colors = colors;
            }
            var draft = new T();
            void SetKey(Entry entry, KeyCode key)
            {
                entry.Property.SetValue(draft, key);
                keys[entry].text = KeyName(key);
            }
            string category = null;
            int y = 66;
            foreach (Entry entry in entries)
            {
                if (!tabs && entry.Category != category && entry.Category != null)
                {
                    Label(panel, font, entry.Category, 24, y, Width - 48, 16, TextAlignmentOptions.MidlineLeft).color = Accent;
                    y += 34;
                }
                category = entry.Category;
                var parent = tabs ? pages[categories.IndexOf(category)] : panel;
                int top = tabs ? parent.childCount * 52 : y;
                var row = Box(entry.Property.Name, parent, 24, top, Width - 48, 50);
                row.gameObject.AddComponent<Image>().color = Color.clear;
                row.gameObject.AddComponent<ToolTip>().toolTip = entry.Tooltip;
                bool toggle = entry.Property.PropertyType == typeof(bool);
                bool keyBinding = entry.Property.PropertyType == typeof(KeyCode);
                Label(row, font, entry.Title, 0, 9, keyBinding ? 460 : toggle ? 550 : 272, 16, TextAlignmentOptions.MidlineLeft);
                if (keyBinding)
                {
                    var button = ButtonAt(row, font, "Bind", "", 476, 7, 216, () =>
                    {
                        screen.FinishCapture(KeyCode.None);
                        keys[entry].text = Current.Text("Press a key (Esc cancels)", ("zh", "请按键 (Esc 取消)"));
                        screen.captureKey = key => SetKey(entry, key == KeyCode.None ? (KeyCode)entry.Property.GetValue(draft) : key);
                    });
                    keys.Add(entry, button.GetComponentInChildren<TextMeshProUGUI>());
                }
                else if (toggle)
                {
                    var button = ButtonAt(row, font, "Toggle", "", 572, 7, 120, () =>
                    {
                        bool value = !(bool)entry.Property.GetValue(draft);
                        entry.Property.SetValue(draft, value);
                        SetToggle(entry, value);
                    });
                    toggles.Add(entry, button.GetComponent<Button>());
                }
                else
                {
                    var field = NumberField(row, font);
                    inputs.Add(entry, field);
                    AddSlider(row, font, field, entry.Range);
                }
                y = tabs ? Mathf.Max(y, 110 + top + 52) : y + 52;
            }

            Fit(panel, y + 94);
            Box("Divider", panel, 24, y + 4, Width - 48, 1).gameObject.AddComponent<Image>().color = new Color32(69, 77, 100, 255);
            var message = Label(panel, font, "", 24, y + 6, Width - 48, 15);
            message.color = new Color32(255, 170, 160, 255);

            void Fill(T settings)
            {
                screen.FinishCapture(KeyCode.None);
                foreach (var entry in keys.Keys)
                    SetKey(entry, (KeyCode)entry.Property.GetValue(settings));
                foreach (var pair in inputs)
                    pair.Value.text = pair.Key.Property.GetValue(settings).ToString();
                foreach (var pair in toggles)
                {
                    bool value = (bool)pair.Key.Property.GetValue(settings);
                    pair.Key.Property.SetValue(draft, value);
                    SetToggle(pair.Key, value);
                }
                message.text = "";
            }

            void Save()
            {
                foreach (var pair in inputs)
                {
                    Entry entry = pair.Key;
                    if (!int.TryParse(pair.Value.text, out int value) || value < entry.Range.Min || value > entry.Range.Max)
                    {
                        if (tabs) SelectPage(categories.IndexOf(entry.Category));
                        message.text = $"{entry.Title}  ({entry.Range.Min} – {entry.Range.Max})";
                        pair.Value.ActivateInputField();
                        return;
                    }
                    entry.Property.SetValue(draft, value);
                }
                bool changed = entries.Any(e => !Equals(e.Property.GetValue(draft), e.Property.GetValue(OvoniOptions<T>.Instance)));
                if (!OvoniOptions<T>.Save(draft))
                {
                    message.text = Current.Text("Could not save settings. Check the game log", ("zh", "保存失败, 请检查游戏日志"));
                    return;
                }

                screen.Deactivate();
                if (restartMenu != null && changed)
                    PromptRestart(restartMenu, title);
            }

            Fill(OvoniOptions<T>.Instance);
            SelectPage(0);
            ButtonAt(panel, font, "Reset", Current.Text("Defaults", ("zh", "恢复默认值")), 24, y + 38, 150, () => Fill(new T()));
            ButtonAt(panel, font, "Cancel", Current.Text("Cancel", ("zh", "取消")), 464, y + 38, 120, screen.Deactivate);
            ButtonAt(panel, font, "Save", Current.Text("Save", ("zh", "保存")), 596, y + 38, 120, Save, true);
            screen.Activate();
        }

        private static void PromptRestart(ModsScreen menu, string title)
        {
            KMod.Manager.Dialog(menu.gameObject, title,
                Current.Text("Settings saved. Restart the game now to apply the changes?",
                    ("zh", "设置已保存, 重启游戏后生效. 现在重启吗?")),
                Current.Text("Restart", ("zh", "重启")), () =>
                {
                    Global.Instance.modManager.Save();
                    App.instance.Restart();
                }, Current.Text("Cancel", ("zh", "取消")), on_cancel: () => { });
        }

        private static void AddSlider(Transform row, LocText font, TMP_InputField field, OptionAttribute range)
        {
            var rect = Box("Slider", row, 286, 0, 270, 50);
            rect.gameObject.AddComponent<Image>().color = Color.clear;
            var track = Box("Track", rect, 8, 14, 254, 6);
            track.gameObject.AddComponent<Image>().color = new Color32(87, 96, 122, 255);
            var fill = Box("Fill", track, 0, 0, 0, 0);
            fill.gameObject.AddComponent<Image>().color = Accent;
            var area = Box("SlideArea", rect, 8, 7, 254, 20);
            var handle = Box("Thumb", area, 0, 0, 14, 0);
            handle.pivot = new Vector2(0.5f, 0.5f);
            var thumb = handle.gameObject.AddComponent<Image>();
            var slider = rect.gameObject.AddComponent<OptionSlider>();
            slider.targetGraphic = thumb;
            slider.fillRect = fill;
            slider.handleRect = handle;
            var colors = slider.colors;
            colors.selectedColor = colors.highlightedColor = Accent;
            slider.colors = colors;
            slider.Bind(field, range);
            var muted = new Color32(180, 189, 211, 255);
            Label(rect, font, range.Min.ToString(), 0, 19, 125, 13, TextAlignmentOptions.MidlineLeft).color = muted;
            Label(rect, font, range.Max.ToString(), 145, 19, 125, 13, TextAlignmentOptions.MidlineRight).color = muted;
        }

        private static TMP_InputField NumberField(Transform parent, LocText font)
        {
            var rect = Box("Value", parent, 572, 9, 120, 32);
            rect.gameObject.SetActive(false);
            var background = rect.gameObject.AddComponent<Image>();
            background.color = new Color32(18, 21, 32, 255);
            var viewport = Box("Viewport", rect, 4, 0, 112, 32);
            var field = rect.gameObject.AddComponent<TMP_InputField>();
            field.targetGraphic = background;
            field.textViewport = viewport;
            field.textComponent = Label(viewport, font, "", 0, 0, 112, 17);
            field.contentType = TMP_InputField.ContentType.IntegerNumber;
            field.characterLimit = 10;
            rect.gameObject.SetActive(true);
            return field;
        }

        internal static RectTransform ButtonAt(Transform parent, LocText font, string name, string caption,
            int x, int y, int width, UnityAction click, bool primary = false)
        {
            var rect = Box(name, parent, x, y, width, 36);
            var image = rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = colors.selectedColor = primary ? new Color32(19, 124, 129, 255) : new Color32(83, 91, 120, 255);
            colors.highlightedColor = primary ? new Color32(25, 149, 154, 255) : new Color32(119, 130, 166, 255);
            colors.pressedColor = new Color32(50, 56, 78, 255);
            button.colors = colors;
            button.onClick.AddListener(click);
            var text = Label(rect, font, caption, 0, 0, width, 16);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            return rect;
        }

        internal static TextMeshProUGUI Label(Transform parent, LocText font, string text, int x, int y, int width,
            int size, TextAlignmentOptions alignment = TextAlignmentOptions.Midline)
        {
            var label = Box("Label", parent, x, y, width, 32).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font.font;
            label.fontSizeMax = label.fontSize = size;
            label.fontSizeMin = 11;
            label.enableAutoSizing = true;
            label.alignment = alignment;
            label.raycastTarget = false;
            label.text = text;
            return label;
        }

        private static RectTransform Box(string name, Transform parent, int x, int y, int width, int height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, -y);
            return rect;
        }
    }
}
