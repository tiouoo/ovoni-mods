using System.Collections.Generic;
using HarmonyLib;
using Ovoni.Common;
using Ovoni.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Text = Ovoni.Mods.ResearchQueue.QueueStrings.UI.OVONIRESEARCHQUEUE;

namespace Ovoni.Mods.ResearchQueue
{
    internal sealed partial class QueuePanel : MonoBehaviour
    {
        private static readonly AccessTools.FieldRef<ResearchEntry, LocText> Title =
            AccessTools.FieldRefAccess<ResearchEntry, LocText>("researchName");

        private ResearchScreen screen;
        private Dictionary<Tech, ResearchEntry> entries;
        private Widgets ui;
        private RectTransform tree, tabs, list, empty;
        private Image categories, queueTab;
        private TextMeshProUGUI count;
        private ScrollRect scroll;
        private bool selected, shown, dirty;
        private List<TechInstance> order = new List<TechInstance>();
        private readonly List<QueueRow> rows = new List<QueueRow>();

        internal void Initialize(ResearchScreen owner, ResearchScreenSideBar sidebar,
            Dictionary<Tech, ResearchEntry> map)
        {
            screen = owner;
            entries = map;
            var projects = Traverse.Create(sidebar).Field("projectsContainer").GetValue<GameObject>();
            var view = projects.GetComponentInParent<ScrollRect>(true);
            // The tree's horizontal group includes its external scrollbar. Leave both intact.
            tree = view != null ? view.transform.parent as RectTransform : null;
            if (tree == null || tree.parent.GetComponent<VerticalLayoutGroup>() == null)
            {
                OvoniMod.Log.Warning("Unrecognized research sidebar layout, queue tabs disabled");
                Refresh();
                return;
            }

            ui = new Widgets(sidebar.GetComponentInChildren<LocText>(true).font);
            tabs = Widgets.Stretch(tree.parent, "QueueTabs");
            tabs.SetSiblingIndex(tree.GetSiblingIndex());
            var layout = tabs.gameObject.AddComponent<LayoutElement>();
            layout.flexibleWidth = 1;
            layout.minHeight = layout.preferredHeight = Widgets.TabHeight + 4;
            categories = ui.AddButton(Widgets.Stretch(tabs, "Categories", 2, 2, 3, 2),
                Text.CATEGORIES, () => Select(false), Widgets.Selected, 7);
            categories.rectTransform.anchorMax = new Vector2(0.5f, 1);
            queueTab = ui.AddButton(Widgets.Stretch(tabs, "Queue", 3, 2, 2, 2),
                "", () => Select(true), Widgets.Inactive, 7);
            queueTab.rectTransform.anchorMin = new Vector2(0.5f, 0);
            count = queueTab.GetComponentInChildren<TextMeshProUGUI>();

            list = Widgets.Stretch(tree.parent, "ResearchQueue");
            list.SetSiblingIndex(tree.GetSiblingIndex() + 1);
            var listLayout = list.gameObject.AddComponent<LayoutElement>();
            listLayout.flexibleWidth = listLayout.flexibleHeight = 1;
            Widgets.Round(Widgets.Paint(list, Widgets.Ink), 6);
            scroll = list.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 38;
            scroll.viewport = Widgets.Stretch(list, "Viewport", 0, 0, 14, 0);
            scroll.viewport.gameObject.AddComponent<RectMask2D>();
            scroll.content = Widgets.Strip(scroll.viewport, "Rows", 0, 0);
            var track = Widgets.Stretch(list, "ScrollBar", -11, 0, 1, 0);
            track.anchorMin = Vector2.right;
            Widgets.Round(Widgets.Paint(track, Widgets.Slate));
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = Widgets.Stretch(track, "Thumb");
            bar.targetGraphic = Widgets.Paint(bar.handleRect, Widgets.Muted);
            Widgets.Round((Image)bar.targetGraphic);
            scroll.verticalScrollbar = bar;

            empty = Widgets.Stretch(scroll.viewport, "Empty");
            Label(empty, $"<size=120%>{Text.EMPTY.text}</size>\n\n{Text.START.text}\n{Text.ADD.text}", 17);
            Show(owner.IsScreenActive());
            Refresh();
        }

        internal void Show(bool visible)
        {
            if (tabs == null)
                return;
            shown = visible;
            tabs.gameObject.SetActive(shown);
            Select(selected);
        }

        internal void Select(bool queue)
        {
            if (tabs == null)
                return;
            selected = queue;
            categories.color = queue ? Widgets.Inactive : Widgets.Selected;
            queueTab.color = queue ? Widgets.Selected : Widgets.Inactive;
            tree.gameObject.SetActive(!queue);
            list.gameObject.SetActive(queue && shown);
            if (!list.gameObject.activeSelf)
                CancelDrag();
            else if (dirty)
                BuildRows();
        }

        internal void Refresh()
        {
            var previous = order;
            order = Research.Instance.GetResearchQueue();
            foreach (var item in previous)
            {
                if (entries.TryGetValue(item.tech, out var entry))
                {
                    Title(entry).SetText(item.tech.Name);
                    if (!order.Contains(item))
                        entry.QueueStateChanged(false);
                }
            }
            for (int i = 0; i < order.Count; i++)
            {
                var tech = order[i].tech;
                if (entries.TryGetValue(tech, out var entry))
                    Title(entry).SetText($"{tech.Name} [{i + 1}]");
            }
            if (tabs == null)
                return;
            count.text = string.Format(Text.QUEUE.text, order.Count);
            CancelDrag();
            dirty = true;
            if (list.gameObject.activeSelf)
                BuildRows();
        }

        private void BuildRows()
        {
            foreach (var row in rows)
            {
                row.gameObject.SetActive(false);
                Destroy(row.gameObject);
            }
            rows.Clear();
            empty.gameObject.SetActive(order.Count == 0);
            float y = 3;
            for (int i = 0; i < order.Count; i++)
            {
                var tech = order[i].tech;
                var rect = Widgets.Strip(scroll.content, tech.Id, y, 36);
                var background = Widgets.Paint(rect, i == 0 ? Widgets.Selected : Widgets.Slate);
                Widgets.Round(background, 6);
                var row = rect.gameObject.AddComponent<QueueRow>();
                row.Init(this, i, background);
                rows.Add(row);
                var header = Widgets.Strip(rect, "Header", 0, 36);
                var numberBox = Widgets.Stretch(header, "Number");
                numberBox.anchorMax = Vector2.up;
                numberBox.offsetMax = new Vector2(42, 0);
                var number = Label(numberBox, (i + 1).ToString(), 16);
                number.color = Widgets.Gold;
                Label(Widgets.Stretch(header, "Title", 42, 0, 40, 0), tech.Name, 17, TextAlignmentOptions.MidlineLeft);
                var remove = Widgets.IconButton(header, "Remove", Widgets.Glyph.Close, -Widgets.CloseOffset,
                    () => QueueOrder.Remove(Research.Instance, tech), 0).transform.parent as RectTransform;
                remove.anchorMin = remove.anchorMax = Vector2.one;
                remove.gameObject.AddComponent<ToolTip>().toolTip = Text.REMOVE;

                int icons = 0;
                const int columns = 11;
                foreach (var item in tech.unlockedItems)
                {
                    if (item == null || !Game.IsCorrectDlcActiveForCurrentSave(item))
                        continue;
                    var sprite = item.UISprite();
                    if (sprite == null)
                        continue;
                    var icon = Widgets.Strip(rect, item.Id, 36 + icons / columns * 30, 26);
                    icon.anchorMax = Vector2.up;
                    icon.sizeDelta = new Vector2(26, 26);
                    icon.anchoredPosition += Vector2.right * (42 + icons % columns * 31);
                    var image = icon.gameObject.AddComponent<Image>();
                    image.sprite = sprite;
                    image.preserveAspect = true;
                    icon.gameObject.AddComponent<ToolTip>().toolTip = item.Name;
                    icons++;
                }
                float height = 36 + (icons + columns - 1) / columns * 30;
                rect.sizeDelta = new Vector2(0, height);
                y += height + 4;
            }
            scroll.content.sizeDelta = new Vector2(0, y);
            scroll.StopMovement();
            dirty = false;
        }

        private TextMeshProUGUI Label(RectTransform rect, string text, int size,
            TextAlignmentOptions alignment = TextAlignmentOptions.Midline)
        {
            return ui.Text(Widgets.Stretch(rect, "Label"), text, size, alignment);
        }
    }
}
