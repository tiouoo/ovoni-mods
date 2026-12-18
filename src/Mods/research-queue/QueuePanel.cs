using System.Collections.Generic;
using HarmonyLib;
using Ovoni.Common;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Text = Ovoni.Mods.ResearchQueue.QueueStrings.UI.OVONIRESEARCHQUEUE;

namespace Ovoni.Mods.ResearchQueue
{
    internal sealed partial class QueuePanel : MonoBehaviour
    {
        private static readonly Color Dark = new Color32(38, 42, 58, 255);
        private static readonly Color Normal = new Color32(61, 67, 87, 255);
        private static readonly Color Active = new Color32(64, 93, 127, 255);
        private static readonly Color Selected = new Color32(177, 68, 108, 255);
        private static readonly Color Accent = new Color32(101, 223, 213, 255);
        private static readonly AccessTools.FieldRef<ResearchEntry, LocText> Title =
            AccessTools.FieldRefAccess<ResearchEntry, LocText>("researchName");

        private ResearchScreen screen;
        private Dictionary<Tech, ResearchEntry> entries;
        private TMP_FontAsset font;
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

            font = sidebar.GetComponentInChildren<LocText>(true).font;
            tabs = Box(tree.parent, "QueueTabs");
            tabs.SetSiblingIndex(tree.GetSiblingIndex());
            var layout = tabs.gameObject.AddComponent<LayoutElement>();
            layout.flexibleWidth = 1;
            layout.minHeight = layout.preferredHeight = 36;
            categories = Button(tabs, "Categories", Text.CATEGORIES, () => Select(false));
            categories.rectTransform.anchorMax = new Vector2(0.5f, 1);
            categories.rectTransform.offsetMax = new Vector2(-2, -2);
            queueTab = Button(tabs, "Queue", "", () => Select(true));
            queueTab.rectTransform.anchorMin = new Vector2(0.5f, 0);
            queueTab.rectTransform.offsetMin = new Vector2(2, 2);
            count = queueTab.GetComponentInChildren<TextMeshProUGUI>();

            list = Box(tree.parent, "ResearchQueue");
            list.SetSiblingIndex(tree.GetSiblingIndex() + 1);
            var listLayout = list.gameObject.AddComponent<LayoutElement>();
            listLayout.flexibleWidth = listLayout.flexibleHeight = 1;
            list.gameObject.AddComponent<Image>().color = Dark;
            scroll = list.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 38;
            scroll.viewport = Box(list, "Viewport", 0, 0, 14, 0);
            scroll.viewport.gameObject.AddComponent<RectMask2D>();
            scroll.content = Strip(scroll.viewport, "Rows", 0, 0);
            var track = Box(list, "ScrollBar", -11, 0, 1, 0);
            track.anchorMin = Vector2.right;
            track.gameObject.AddComponent<Image>().color = Normal;
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = Box(track, "Thumb");
            bar.targetGraphic = bar.handleRect.gameObject.AddComponent<Image>();
            bar.targetGraphic.color = new Color32(155, 170, 196, 255);
            scroll.verticalScrollbar = bar;

            empty = Box(scroll.viewport, "Empty");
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
            categories.color = queue ? Normal : Selected;
            queueTab.color = queue ? Selected : Normal;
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
                var rect = Strip(scroll.content, tech.Id, y, 36);
                var background = rect.gameObject.AddComponent<Image>();
                background.color = i == 0 ? Active : Normal;
                var row = rect.gameObject.AddComponent<QueueRow>();
                row.Init(this, i, background);
                rows.Add(row);
                var header = Strip(rect, "Header", 0, 36);
                var numberBox = Box(header, "Number");
                numberBox.anchorMax = Vector2.up;
                numberBox.offsetMax = new Vector2(42, 0);
                var number = Label(numberBox, (i + 1).ToString(), 16);
                number.color = Accent;
                Label(Box(header, "Title", 42, 0, 40, 0), tech.Name, 17, TextAlignmentOptions.MidlineLeft);
                var remove = Button(header, "Remove", "×", () => QueueOrder.Remove(Research.Instance, tech));
                remove.rectTransform.anchorMin = Vector2.right;
                remove.rectTransform.offsetMin = new Vector2(-34, 3);
                remove.rectTransform.offsetMax = new Vector2(-4, -3);
                remove.color = new Color32(128, 65, 85, 255);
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
                    var icon = Strip(rect, item.Id, 36 + icons / columns * 30, 26);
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
                y += height + 3;
            }
            scroll.content.sizeDelta = new Vector2(0, y);
            scroll.StopMovement();
            dirty = false;
        }

        private static RectTransform Box(Transform parent, string name, float left = 0, float top = 0,
            float right = 0, float bottom = 0)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.gameObject.layer = parent.gameObject.layer;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
            return rect;
        }

        private static RectTransform Strip(Transform parent, string name, float y, float height)
        {
            var rect = Box(parent, name);
            rect.anchorMin = rect.pivot = Vector2.up;
            rect.sizeDelta = new Vector2(0, height);
            rect.anchoredPosition = Vector2.down * y;
            return rect;
        }

        private TextMeshProUGUI Label(RectTransform rect, string text, int size,
            TextAlignmentOptions alignment = TextAlignmentOptions.Midline)
        {
            var label = Box(rect, "Label").gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.fontSize = label.fontSizeMax = size;
            label.fontSizeMin = 11;
            label.enableAutoSizing = true;
            label.alignment = alignment;
            label.raycastTarget = false;
            label.text = text;
            return label;
        }

        private Image Button(RectTransform parent, string name, string caption, UnityAction click)
        {
            var rect = Box(parent, name, 2, 2, 2, 2);
            var image = rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(click);
            Label(rect, caption, 17);
            return image;
        }
    }
}
