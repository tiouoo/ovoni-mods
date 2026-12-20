using System.Collections.Generic;
using Ovoni.UI;
using PeterHan.PLib.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Text = Ovoni.Mods.SweepPresets.SweepStrings.UI.OVONISWEEPPRESETS;

namespace Ovoni.Mods.SweepPresets
{
    internal sealed partial class SweepPanel : KScreen
    {
        private const int Sidebar = 134;
        private const int DetailWidth = 262;
        private const int Step = 30;
        private const int ListTop = 32;
        private const int VisibleRows = 9;
        private SweepData data;
        private LayoutElement layout;
        private RectTransform side, detail, edit, confirm;
        private ScrollRect presets;
        private Image all;
        private TMP_InputField title;
        private readonly List<Image> rows = new List<Image>();

        internal SweepPreset Active => data.Active;

        internal static SweepPanel Create(ToolMenu menu, SweepData data)
        {
            var root = Widgets.Stretch(menu.transform, "SweepPresets");
            root.SetAsFirstSibling();
            root.gameObject.SetActive(false);
            root.gameObject.AddComponent<Canvas>();
            root.gameObject.AddComponent<GraphicRaycaster>();
            var panel = root.gameObject.AddComponent<SweepPanel>();
            panel.activateOnSpawn = panel.ConsumeMouseScroll = true;
            panel.data = data;
            panel.ui = new Widgets(menu.GetComponentInChildren<LocText>(true).font);
            panel.layout = root.gameObject.AddComponent<LayoutElement>();
            panel.Build(root);
            return panel;
        }

        private void Build(RectTransform root)
        {
            side = Side(root, "Sidebar", Sidebar);
            side.anchorMin = side.anchorMax = side.pivot = Vector2.up;
            side.anchoredPosition = Vector2.zero;
            var pinned = Widgets.Strip(side, "Pinned", 0, 30);
            all = Button(Widgets.Stretch(pinned, "All", 0, 0, 32), Text.ALL, () => Select(null));
            Button(Side(pinned, "Add", 30, true), "+", Add);
            presets = List(Widgets.Stretch(side, "Presets", 0, ListTop), Color.clear);

            detail = Side(root, "Details", DetailWidth, true);
            Widgets.Round(Widgets.Paint(detail, Widgets.Ink), 8);
            var content = Widgets.Stretch(detail, "Content", 5, 4, 5, 6);
            var top = Widgets.Strip(content, "Edit", 0, Widgets.FieldHeight);
            edit = Widgets.Stretch(top, "NameBar");
            title = Field(Widgets.Stretch(edit, "Name", 0, 0, 30), Text.NAME, true);
            var icon = Side((RectTransform)title.transform, "EditIcon", 25, true);
            var pencil = Widgets.Paint(Widgets.Stretch(icon, "Pencil", 4, 5, 4, 5), Color.white);
            pencil.sprite = PUITuning.Images.GetSpriteByName("icon_pencil");
            pencil.preserveAspect = true;
            pencil.raycastTarget = false;
            title.onEndEdit.AddListener(Rename);
            Button(Side(edit, "Delete", 28, true), "−", () => Confirm(true));
            confirm = Widgets.Stretch(top, "Confirm");
            Button(Widgets.Stretch(confirm, "Accept", 0, 0, 88), Text.CONFIRM, Remove, pink: true);
            Button(Side(confirm, "Cancel", 84, true), Text.CANCEL, () => Confirm(false));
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
            var rect = Widgets.Strip(presets.content, "Preset", index * Step, Step - 2);
            var row = Button(rect, null, () => Select(data.presets[index]));
            Label(Widgets.Stretch(row.rectTransform, "Name", 7, 0, 29), Caption(index), 15, true);
            Label(Side(row.rectTransform, "Count", 30, true), "", 13);
            rows.Add(row);
        }

        private void Select(SweepPreset preset)
        {
            data.Active = preset;
            Confirm(false);
            detail.gameObject.SetActive(preset != null);
            layout.minWidth = layout.preferredWidth = Sidebar + (preset == null ? 0 : DetailWidth + 3);
            int height = ListTop + Step * Mathf.Min(VisibleRows, rows.Count) - 2;
            side.sizeDelta = new Vector2(Sidebar, height);
            layout.minHeight = layout.preferredHeight = preset == null ? height : 300;
            presets.transform.parent.gameObject.SetActive(rows.Count > 0);
            Resize(presets, Mathf.Max(0, rows.Count * Step - 2));
            Highlight(all, preset == null);
            for (int i = 0; i < rows.Count; i++)
            {
                Highlight(rows[i], preset == data.presets[i]);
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
            int n = data.presets[index].items.Count;
            rows[index].transform.Find("Count/Label").GetComponent<TextMeshProUGUI>().text = n == 0 ? "" : n.ToString();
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
            Destroy(rows[last].transform.parent.gameObject);
            rows.RemoveAt(last);
            for (int i = index; i < rows.Count; i++)
                UpdateCaption(i);
            Select(null);
        }
    }
}
