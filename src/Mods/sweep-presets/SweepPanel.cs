using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Text = Ovoni.Mods.SweepPresets.SweepStrings.UI.OVONISWEEPPRESETS;

namespace Ovoni.Mods.SweepPresets
{
    internal sealed partial class SweepPanel : KScreen
    {
        private const int Sidebar = 152;
        private const int DetailWidth = 276;
        private const int Step = 30;
        private const int ListTop = 62;
        private const int ListBottom = 32;
        private const int VisibleRows = 7;
        private SweepData data;
        private LayoutElement layout;
        private RectTransform side, detail, edit, confirm;
        private ScrollRect presets;
        private Image all;
        private KInputTextField title;
        private readonly List<Image> rows = new List<Image>();

        internal SweepPreset Active => data.Active;

        internal static SweepPanel Create(ToolMenu menu, SweepData data)
        {
            var root = Box(menu.transform, "SweepPresets");
            root.SetAsFirstSibling();
            root.gameObject.SetActive(false);
            root.gameObject.AddComponent<Canvas>();
            root.gameObject.AddComponent<GraphicRaycaster>();
            var panel = root.gameObject.AddComponent<SweepPanel>();
            panel.activateOnSpawn = panel.ConsumeMouseScroll = true;
            panel.data = data;
            panel.font = menu.GetComponentInChildren<LocText>(true).font;
            panel.layout = root.gameObject.AddComponent<LayoutElement>();
            panel.Build(root);
            return panel;
        }

        private void Build(RectTransform root)
        {
            side = Side(root, "Sidebar", Sidebar, true);
            side.anchorMax = Vector2.right;
            Fill(side, Dark);
            var header = Row(side, "Header", 0, 26);
            Fill(header, Surface);
            Label(header, Text.TITLE, 16).color = Accent;
            all = Button(Box(Row(side, "Pinned", 30, 28), "All", 4, 0, 4), Text.ALL, Selected,
                () => Select(null));
            presets = List(Box(side, "Presets", 4, ListTop, 4, ListBottom));
            var footer = Box(side, "Footer", 4, -ListBottom, 4, 4);
            footer.anchorMax = Vector2.right;
            Button(footer, Text.ADD, Teal, Add);

            detail = Side(root, "Details", DetailWidth);
            Fill(detail, Surface);
            var content = Box(detail, "Content", 5, 5, 5, 5);
            var top = Row(content, "Edit", 0, 26);
            edit = Box(top, "NameBar");
            Label(Side(edit, "Caption", 42), Text.NAME, 14).color = Muted;
            title = Field(Box(edit, "Name", 45, 0, 60), Text.NAME);
            title.onEndEdit.AddListener(Rename);
            Button(Side(edit, "Delete", 56, true), Text.DELETE, Selected, () => Confirm(true));
            confirm = Box(top, "Confirm");
            Button(Box(confirm, "Accept", 0, 0, 88), Text.CONFIRM, Selected, Remove);
            Button(Side(confirm, "Cancel", 84, true), Text.CANCEL, Normal, () => Confirm(false));
            BuildFilter(content);
            for (int i = 0; i < data.presets.Count; i++)
                AppendRow(i);
        }

        internal void Open()
        {
            Show();
            Discover();
            Select(Active);
        }

        private void Confirm(bool show)
        {
            edit.gameObject.SetActive(!show);
            confirm.gameObject.SetActive(show);
        }

        private string Caption(int index)
        {
            string name = data.presets[index].name;
            return string.IsNullOrWhiteSpace(name) ? string.Format(Text.PRESET.text, index + 1) : name;
        }

        private void AppendRow(int index)
        {
            var rect = Row(presets.content, "Preset", index * Step, Step - 2);
            var row = Click(rect, Normal, () => Select(data.presets[index]));
            Label(Box(rect, "Name", 6, 0, 30), Caption(index), 15, true);
            Label(Side(rect, "Count", 30, true), "", 13).color = Accent;
            rows.Add(row);
        }

        private void Select(SweepPreset preset)
        {
            data.Active = preset;
            Confirm(false);
            detail.gameObject.SetActive(preset != null);
            layout.minWidth = layout.preferredWidth = Sidebar + (preset == null ? 0 : DetailWidth + 3);
            int height = ListTop + ListBottom + Step * Mathf.Min(VisibleRows, rows.Count);
            side.sizeDelta = new Vector2(Sidebar, height);
            layout.minHeight = layout.preferredHeight = preset == null ? height : ListTop + ListBottom + Step * VisibleRows;
            presets.gameObject.SetActive(rows.Count > 0);
            presets.content.sizeDelta = Vector2.up * Mathf.Max(0, rows.Count * Step - 2);
            all.color = preset == null ? Selected : Normal;
            for (int i = 0; i < rows.Count; i++)
            {
                rows[i].color = preset == data.presets[i] ? Selected : Normal;
                UpdateCount(i);
            }
            if (preset == null)
                return;

            int index = data.presets.IndexOf(preset);
            title.SetTextWithoutNotify(Caption(index));
            search.SetTextWithoutNotify("");
            ShowMaterials(true);
        }

        private void UpdateCount(int index)
        {
            rows[index].transform.Find("Count/Label").GetComponent<TextMeshProUGUI>().text =
                data.presets[index].items.Count.ToString();
        }

        private void UpdateCaption(int index)
        {
            string caption = Caption(index);
            rows[index].transform.Find("Name/Label").GetComponent<TextMeshProUGUI>().text = caption;
        }

        private void Rename(string name)
        {
            if (Active == null)
                return;
            Active.name = name.Trim();
            int index = data.presets.IndexOf(Active);
            title.SetTextWithoutNotify(Caption(index));
            UpdateCaption(index);
        }

        private void Add()
        {
            var preset = new SweepPreset();
            data.presets.Add(preset);
            AppendRow(rows.Count);
            Select(preset);
            Canvas.ForceUpdateCanvases();
            presets.StopMovement();
            presets.verticalNormalizedPosition = 0;
        }

        private void Remove()
        {
            int index = data.presets.IndexOf(Active);
            if (index < 0)
                return;

            data.presets.RemoveAt(index);
            int last = rows.Count - 1;
            rows[last].gameObject.SetActive(false);
            Destroy(rows[last].gameObject);
            rows.RemoveAt(last);
            for (int i = index; i < rows.Count; i++)
                UpdateCaption(i);
            Select(null);
        }
    }
}
