using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Ovoni.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static Ovoni.Common.OvoniLanguage;
using static Ovoni.UI.Widgets;

namespace Ovoni.Options
{
    internal interface IToggleShortcuts
    {
        KeyCode Shortcut(string property);
        void Bind(string property, KeyCode key);
    }

    public sealed partial class OptionsScreen : KScreen
    {
        internal sealed class Section
        {
            internal string Title;
            internal System.Func<object, bool> VisibleWhen;
        }

        internal sealed class Entry
        {
            internal PropertyInfo Property;
            internal string CheckName;
            internal System.Func<object, bool> ReadCheck;
            internal System.Action<object, bool> WriteCheck;

            internal string Name => CheckName ?? Property.Name;
            internal object Value(object settings) =>
                ReadCheck == null ? Property.GetValue(settings) : ReadCheck(settings);

            internal Section Section;
            internal string Title, Tooltip, Category;
            internal System.Func<bool, (string Label, string Tooltip)> ToggleText;
            internal OptionAttribute Range;
            internal bool Live;
            internal System.Func<object, bool> EnabledWhen;
        }

        private System.Action<KeyCode?> captureKey;

        internal static string KeyName(KeyCode key) => key == KeyCode.None ? "" : key == KeyCode.CapsLock ? "Caps Lock" : key.ToString();

        public override bool IsModal() => true;
        public override float GetSortKey() => MODAL_SCREEN_SORT_KEY;

        public override void OnKeyDown(KButtonEvent e)
        {
            if (e.TryConsume(Action.Escape))
            {
                if (captureKey != null)
                    FinishCapture(KeyCode.None);
                else if (dropdown != null && dropdown.activeSelf)
                    dropdown.SetActive(false);
                else
                    Deactivate();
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

        private void FinishCapture(KeyCode? key = null)
        {
            captureKey?.Invoke(key);
            captureKey = null;
        }

        private const int RowHeight = 40, ControlTop = (RowHeight - FieldHeight) / 2;

        internal static void AddButton(KButton browse, LocText font, UnityAction open)
        {
            var manage = (RectTransform)browse.transform;
            string caption = Current.Text("Options", ("zh", "选项"));
            // Preserve the original mod-list entry beside the game's subscription button.
            var rect = Box(manage.parent, "OvoniOptions", 0, 0, 100, 36);
            var image = rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = colors.selectedColor = new Color32(19, 124, 129, 255);
            colors.highlightedColor = new Color32(25, 149, 154, 255);
            colors.pressedColor = new Color32(50, 56, 78, 255);
            button.colors = colors;
            button.onClick.AddListener(open);
            var label = Box(rect, "Label", 0, 0, 100, 32).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font.font;
            label.fontSizeMax = label.fontSize = 16;
            label.fontSizeMin = 11;
            label.enableAutoSizing = true;
            label.alignment = TextAlignmentOptions.Midline;
            label.raycastTarget = false;
            label.text = caption;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            rect.SetSiblingIndex(manage.GetSiblingIndex());

            // Use the game's sliced border and bevel, keeping our own button tint and events.
            Image background = browse.bgImage != null ? browse.bgImage : browse.GetComponent<Image>();
            if (background != null)
            {
                image.sprite = background.overrideSprite;
                image.type = background.type;
                image.pixelsPerUnitMultiplier = background.pixelsPerUnitMultiplier;
            }
            float width = Mathf.Max(68, Mathf.Ceil(label.GetPreferredValues(caption).x) + 36);
            float height = LayoutUtility.GetPreferredHeight(manage);
            if (height <= 0)
                height = manage.rect.height > 0 ? manage.rect.height : 40;
            rect.sizeDelta = new Vector2(width, height);
            var layout = rect.gameObject.AddComponent<LayoutElement>();
            layout.minWidth = layout.preferredWidth = width;
            layout.minHeight = layout.preferredHeight = height;
        }

        internal static void ShowOptions<T>(Transform parentCanvas, LocText font, string title, List<Entry> entries,
            bool categoryTabs, ModsScreen menu = null, Transform pausePanel = null,
            bool requiresRestart = false, bool requiresReload = false, string disabledMessage = null)
            where T : OvoniOptions<T>, new()
        {
            var ui = new Widgets(font.font);
            var screen = Dialog<OptionsScreen>(parentCanvas, "OvoniDialog");
            if (screen == null)
                return;
            bool grouped = entries.Count > 0 && entries[0].Section != null;
            const int width = MinWidth, available = width - 2 * Margin;
            const int footer = MinHeight - Margin - 36;
            const int divider = footer - 36;
            bool showHint = Game.Instance != null && (requiresReload || requiresRestart);
            int hintHeight = showHint ? 30 : 0;
            // The footer already offers Cancel. Esc also discards the draft.
            var panel = ui.Window(screen.transform, "Panel", title, width, MinHeight,
                titleWidth: width - 3 * Margin - SwitchWidth - 10);
            screen.ConsumeMouseScroll = true;
            if (!string.IsNullOrEmpty(disabledMessage))
            {
                var notice = ui.Label(panel, disabledMessage, Margin, TabTop, available, 52, 16, true);
                SpanWidth(notice.rectTransform);
                notice.color = Gold;
                var close = ui.Button(panel, "Cancel", Current.Text("Close", ("zh", "关闭")), width - Margin - 120,
                    footer, 120, 36, screen.Deactivate);
                PinRight(close);
                PinBottom(close);
                screen.BuildNavigation(ui, panel, font, menu, pausePanel, () => false);
                screen.Activate();
                return;
            }
            var conditional = new Dictionary<Entry, CanvasGroup>();
            var inputs = new Dictionary<Entry, TMP_InputField>();
            var checks = new Dictionary<Entry, Toggle>();
            var toggles = new Dictionary<Entry, Button>();
            var keys = new Dictionary<Entry, TextMeshProUGUI>();
            var categories = entries.Select(entry => entry.Category).Distinct().ToList();
            var sections = new Dictionary<Section, FoldoutList.Foldout>();
            int rowWidth = available;
            if (grouped)
            {
                var list = new FoldoutList(ui, Stretch(panel, "Options", Margin, TabTop, Margin, MinHeight - divider + hintHeight + 6),
                    () => screen.FinishCapture());
                rowWidth = list.Width - FoldoutList.Indent - 4;
                var groups = entries.ToLookup(entry => entry.Section);
                foreach (var group in groups)
                    sections.Add(group.Key, list.Add(group.Key.Title, group.Count() * RowHeight, expanded: groups.Count <= 3));
            }
            bool tabs = !grouped && categoryTabs && categories.Count > 1 && !categories.Contains(null);
            var pages = new List<RectTransform>();
            List<Image> tabImages = null;
            void SelectPage(int index)
            {
                screen.FinishCapture();
                for (int i = 0; i < pages.Count; i++)
                {
                    pages[i].gameObject.SetActive(i == index);
                    tabImages[i].color = i == index ? Selected : Inactive;
                }
            }
            if (tabs)
            {
                tabImages = ui.Tabs(panel, categories, available, SelectPage);
                for (int i = 0; i < categories.Count; i++)
                    pages.Add(Strip(panel, "Page" + i, ListTop, 0));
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
                    label.text = ToggleText.State(value);
                }
                button.image.color = value ? Selected : Inactive;
            }
            var draft = OvoniOptions<T>.Instance.CreateDraft();
            void RefreshAvailability()
            {
                // A single checkbox can change the whole group. Refresh without firing callbacks.
                foreach (var pair in checks)
                {
                    bool value = pair.Key.ReadCheck(draft);
                    pair.Value.SetIsOnWithoutNotify(value);
                    pair.Value.graphic.gameObject.SetActive(value);
                    pair.Value.targetGraphic.color = value ? Selected : Slate;
                }
                foreach (var pair in sections)
                    pair.Value.Show(pair.Key.VisibleWhen?.Invoke(draft) != false);
                foreach (var pair in conditional)
                {
                    bool enabled = pair.Key.EnabledWhen(draft);
                    pair.Value.interactable = enabled;
                    pair.Value.alpha = enabled ? 1f : 0.45f;
                }
            }

            var shortcuts = draft as IToggleShortcuts;
            TextMeshProUGUI message = null;
            KeyCode GetKey(T settings, Entry entry) => entry.Property.PropertyType == typeof(KeyCode)
                ? (KeyCode)entry.Property.GetValue(settings)
                : ((IToggleShortcuts)settings).Shortcut(entry.Property.Name);

            void SetKey(Entry entry, KeyCode key)
            {
                if (entry.Property.PropertyType == typeof(KeyCode))
                    entry.Property.SetValue(draft, key);
                else
                    shortcuts.Bind(entry.Property.Name, key);
                keys[entry].text = KeyName(key);
            }

            void Capture(Entry entry)
            {
                screen.FinishCapture();
                message.text = "";
                keys[entry].text = Current.Text("Press key (Esc clears)", ("zh", "请按键 (Esc 清空)"));
                screen.captureKey = key =>
                {
                    keys[entry].text = KeyName(GetKey(draft, entry));
                    if (!key.HasValue)
                        return;
                    if (key.Value != KeyCode.None)
                        foreach (var other in keys.Keys)
                            if (other != entry && GetKey(draft, other) == key.Value)
                            {
                                message.text = string.Format(Current.Text("{0} is assigned to {1}",
                                    ("zh", "{0} 已分配给 {1}")), KeyName(key.Value), other.Title);
                                return;
                            }
                    SetKey(entry, key.Value);
                };
            }
            string category = null;
            int y = TabTop;
            foreach (Entry entry in entries)
            {
                if (!grouped && !tabs && entry.Category != category && entry.Category != null)
                {
                    var heading = ui.Label(panel, entry.Category, Margin, y, available, 30, 16, true);
                    SpanWidth(heading.rectTransform);
                    heading.color = Mint;
                    y += 34;
                }
                category = entry.Category;
                var parent = grouped ? sections[entry.Section].Body : tabs ? pages[categories.IndexOf(category)] : panel;
                int top = grouped || tabs ? parent.childCount * RowHeight : y;
                if (!grouped && !tabs) y += RowHeight;
                var row = Box(parent, entry.Name, grouped ? FoldoutList.Indent : Margin, top, rowWidth, RowHeight);
                SpanWidth(row);
                row.gameObject.AddComponent<Image>().color = Color.clear;
                row.gameObject.AddComponent<ToolTip>().toolTip = entry.Tooltip;
                if (entry.EnabledWhen != null)
                    conditional.Add(entry, row.gameObject.AddComponent<CanvasGroup>());
                if (entry.ReadCheck != null)
                {
                    SpanWidth(ui.Label(row, entry.Title, 40, 0, rowWidth - 44, RowHeight, 16, true).rectTransform);
                    var check = Checkbox(row);
                    check.onValueChanged.AddListener(value =>
                    {
                        screen.FinishCapture();
                        entry.WriteCheck(draft, value);
                        RefreshAvailability();
                    });
                    checks.Add(entry, check);
                    continue;
                }
                bool toggle = entry.Property.PropertyType == typeof(bool);
                bool keyBinding = entry.Property.PropertyType == typeof(KeyCode);
                bool shortcut = toggle && shortcuts != null;
                int controls = shortcut ? 420 : keyBinding ? 232 : toggle ? 136 : 420;
                SpanWidth(ui.Label(row, entry.Title, 0, 0, rowWidth - controls, RowHeight, 16, true).rectTransform);
                if (keyBinding || shortcut)
                {
                    if (shortcut)
                    {
                        var caption = ui.Label(row, Current.Text("Shortcut", ("zh", "快捷键")), rowWidth - 406, 0, 80, RowHeight);
                        PinRight(caption.rectTransform);
                        caption.color = Muted;
                    }
                    var bind = ui.Button(row, "Bind", "", rowWidth - (shortcut ? 322 : 216), ControlTop,
                        shortcut ? 188 : 216, FieldHeight, () => Capture(entry));
                    PinRight(bind);
                    bind.gameObject.AddComponent<ToolTip>().toolTip = Current.Text("Click and press a key. Esc clears it",
                        ("zh", "点击后按键, Esc 清空快捷键"));
                    keys.Add(entry, bind.GetComponentInChildren<TextMeshProUGUI>());
                }
                if (toggle)
                {
                    var button = ui.Button(row, "Toggle", "", rowWidth - 120, ControlTop, 120, FieldHeight, () =>
                    {
                        screen.FinishCapture();
                        bool value = !(bool)entry.Property.GetValue(draft);
                        entry.Property.SetValue(draft, value);
                        SetToggle(entry, value);
                        RefreshAvailability();
                    });
                    PinRight(button);
                    toggles.Add(entry, button.GetComponent<Button>());
                }
                else if (!keyBinding)
                {
                    var slot = Box(row, "Value", rowWidth - 120, ControlTop, 120, FieldHeight);
                    PinRight(slot);
                    var field = grouped
                        ? ui.Field<OptionInput>(slot, "", TMP_InputField.ContentType.IntegerNumber, 10)
                        : ui.Field(slot, "", TMP_InputField.ContentType.IntegerNumber, 10);
                    inputs.Add(entry, field);
                    SliderRow(ui, row, field, entry.Range, rowWidth);
                }
            }

            if (showHint)
            {
                string hint = entries.Any(e => e.Live)
                    ? Current.Text("Settings marked * require a game restart. Other settings apply on save",
                        ("zh", "带 * 的选项需重启游戏, 其余选项保存后生效"))
                    : requiresRestart
                    ? Current.Text("Restart the game to apply this mod's settings", ("zh", "此模组的选项需重启游戏后生效"))
                    : Current.Text("Reload your save to apply this mod's settings", ("zh", "此模组的选项需重新载入存档后生效"));
                var note = ui.Label(panel, hint, Margin, divider - hintHeight, available, hintHeight, 15, true);
                SpanWidth(note.rectTransform);
                PinBottom(note.rectTransform);
                note.color = Gold;
            }
            var line = Box(panel, "Divider", Margin, divider + 2, available, 1);
            SpanWidth(line);
            PinBottom(line);
            Paint(line, Slate);
            message = ui.Label(panel, "", Margin, divider + 4, available, 30);
            SpanWidth(message.rectTransform);
            PinBottom(message.rectTransform);
            message.color = new Color32(255, 170, 160, 255);

            void Fill(T settings)
            {
                screen.FinishCapture();
                foreach (var entry in entries)
                    if (entry.ReadCheck != null)
                        entry.WriteCheck(draft, entry.ReadCheck(settings));
                foreach (var entry in keys.Keys)
                    SetKey(entry, GetKey(settings, entry));
                foreach (var pair in inputs)
                    pair.Value.text = pair.Key.Property.GetValue(settings).ToString();
                foreach (var pair in toggles)
                {
                    bool value = (bool)pair.Key.Property.GetValue(settings);
                    pair.Key.Property.SetValue(draft, value);
                    SetToggle(pair.Key, value);
                }
                RefreshAvailability();
                message.text = "";
            }

            void Save()
            {
                foreach (var pair in inputs)
                {
                    Entry entry = pair.Key;
                    if (!int.TryParse(pair.Value.text, out int value) || value < entry.Range.Min || value > entry.Range.Max)
                    {
                        if (entry.EnabledWhen?.Invoke(draft) == false || entry.Section?.VisibleWhen?.Invoke(draft) == false)
                        {
                            entry.Property.SetValue(draft, entry.Property.GetValue(OvoniOptions<T>.Instance));
                            continue;
                        }
                        if (tabs) SelectPage(categories.IndexOf(entry.Category));
                        if (grouped)
                            sections[entry.Section].Reveal(-((RectTransform)pair.Value.transform.parent).anchoredPosition.y);
                        message.text = $"{entry.Title}  ({entry.Range.Min} – {entry.Range.Max})";
                        pair.Value.ActivateInputField();
                        return;
                    }
                    entry.Property.SetValue(draft, value);
                }
                bool changed = entries.Any(e => !e.Live &&
                    !Equals(e.Value(draft), e.Value(OvoniOptions<T>.Instance)));
                if (!OvoniOptions<T>.Save(draft))
                {
                    message.text = Current.Text("Could not save settings. Check the game log", ("zh", "保存失败, 请检查游戏日志"));
                    return;
                }

                screen.Deactivate();
                if (requiresRestart && changed && Game.Instance == null)
                    PromptRestart(menu != null ? menu.gameObject : MainMenu.Instance.gameObject, title);
            }

            Fill(OvoniOptions<T>.Instance);
            SelectPage(0);
            var resetButton = ui.Button(panel, "Reset", Current.Text("Defaults", ("zh", "恢复默认值")), Margin, footer, 150, 36, () => Fill(new T()));
            PinBottom(resetButton);
            var cancelButton = ui.Button(panel, "Cancel", Current.Text("Cancel", ("zh", "取消")), width - Margin - 252, footer, 120, 36, screen.Deactivate);
            PinRight(cancelButton);
            PinBottom(cancelButton);
            var saveButton = ui.Button(panel, "Save", Current.Text("Save", ("zh", "保存")), width - Margin - 120, footer, 120, 36, Save, true);
            PinRight(saveButton);
            PinBottom(saveButton);
            bool Edited() => entries.Any(e => inputs.TryGetValue(e, out var input)
                ? input.text != e.Property.GetValue(OvoniOptions<T>.Instance).ToString()
                : !Equals(e.Value(draft), e.Value(OvoniOptions<T>.Instance))) ||
                keys.Keys.Any(e => GetKey(draft, e) != GetKey(OvoniOptions<T>.Instance, e));
            screen.BuildNavigation(ui, panel, font, menu, pausePanel, Edited);
            screen.Activate();
        }

        private static void PromptRestart(GameObject menu, string title)
        {
            KMod.Manager.Dialog(menu, title,
                Current.Text("Settings saved. Restart the game now to apply the changes?",
                    ("zh", "设置已保存, 重启游戏后生效. 现在重启吗?")),
                Current.Text("Restart", ("zh", "重启")), () =>
                {
                    Global.Instance.modManager.Save();
                    App.instance.Restart();
                }, Current.Text("Cancel", ("zh", "取消")), on_cancel: () => { });
        }

        private static void SliderRow(Widgets ui, Transform row, TMP_InputField field, OptionAttribute range, int rowWidth)
        {
            var rect = Box(row, "Slider", rowWidth - 406, 0, 270, RowHeight);
            PinRight(rect);
            AddSlider<OptionSlider>(rect, 12, Selected).Bind(field, range);
            ui.Label(rect, range.Min.ToString(), 0, 21, 125, 18, 13, true).color = Muted;
            var maximum = ui.Label(rect, range.Max.ToString(), 145, 21, 125, 18, 13);
            maximum.alignment = TextAlignmentOptions.MidlineRight;
            maximum.color = Muted;
        }
    }
}
