using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Ovoni.UI;
using ProcGen;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Ovoni.UI.Widgets;
using Text = Ovoni.Mods.AsteroidEditor.EditorStrings.UI.OVONIASTEROIDEDITOR;

namespace Ovoni.Mods.AsteroidEditor
{
    public sealed class EditorScreen : KScreen
    {
        private const int Width = 784, Height = 598, Row = 52, Column = 367;
        private readonly List<(RectTransform rect, ProcGen.World world, TMP_Text count, Button minus, Button plus)> rows = new();
        private List<string> draft, defaults;
        private TMP_InputField total;
        private TMP_Text hint, empty;
        private RectTransform content;
        private Button decrease, increase;

        public override bool IsModal() => true;
        public override float GetSortKey() => MODAL_SCREEN_SORT_KEY;

        public override void OnKeyDown(KButtonEvent e)
        {
            if (e.TryConsume(Action.Escape)) Deactivate();
            e.Consumed = true;
        }

        [HarmonyPatch(typeof(ColonyDestinationSelectScreen), "OnSpawn")]
        private static class Entry
        {
            private static void Postfix(ColonyDestinationSelectScreen __instance, KButton ___backButton,
                DestinationSelectPanel ___destinationMapPanel)
            {
                if (!DlcManager.FeatureClusterSpaceEnabled()) return;
                var ui = new Widgets(___backButton.GetComponentInChildren<LocText>(true).font);
                var open = ui.Button(___backButton.transform.parent, "OvoniAsteroids", Text.OPEN, 0, 0, 126, 42, () =>
                {
                    var settings = CustomGameSettings.Instance;
                    var cluster = ___destinationMapPanel.SelectCluster(settings.GetCurrentClusterLayout().filePath,
                        settings.GetCurrentWorldgenSeed());
                    var screen = Dialog<EditorScreen>(__instance.transform.parent, "OvoniAsteroidEditor");
                    if (screen == null) return;
                    screen.Build(ui, cluster, __instance);
                    screen.Activate();
                });
                open.SetSiblingIndex(___backButton.transform.GetSiblingIndex() + 1);
                var size = open.gameObject.AddComponent<LayoutElement>();
                size.preferredWidth = 126;
                size.preferredHeight = 42;
            }
        }

        private void Build(Widgets ui, ColonyDestinationAsteroidBeltData cluster, ColonyDestinationSelectScreen owner)
        {
            var layout = cluster.Layout;
            defaults = ClusterPlan.Defaults(layout);
            draft = cluster.worlds.Select(w => w.filePath).ToList();
            var panel = ui.Window(transform, "Panel", Text.TITLE + " · " + Strings.Get(layout.name).String, Width, Height, Deactivate);
            ui.Label(panel, Text.TOTAL, Margin, TabTop, 120, 36, 16, true);
            decrease = ui.Button(panel, "Fewer", "−", 136, TabTop, 36, 36, () => Resize(draft.Count)).GetComponent<Button>();
            total = ui.Field(Box(panel, "Total", 178, TabTop, 72, 36), "", TMP_InputField.ContentType.IntegerNumber, 4);
            total.onEndEdit.AddListener(value => Resize(int.TryParse(value, out int count) ? count : draft.Count + 1));
            increase = ui.Button(panel, "More", "+", 256, TabTop, 36, 36, () => Resize(draft.Count + 2)).GetComponent<Button>();
            ui.Label(panel, Text.HOME + " · " + cluster.startWorldName, 304, TabTop, 211, 36).color = Mint;
            var search = ui.Search(panel, Text.SEARCH, 532, TabTop + 3, 239);
            search.onValueChanged.AddListener(Filter);

            var root = Box(panel, "List", Margin, 98, Width - Margin * 2, 414);
            var view = Stretch(root, "View", right: 18);
            Paint(view, Color.clear);
            view.gameObject.AddComponent<RectMask2D>();
            content = Strip(view, "Asteroids", 0, 0);
            var scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.horizontal = false;
            scroll.inertia = false;
            scroll.scrollSensitivity = Row * 2;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var track = Box(root, "Scrollbar", 746, 0, 12, 414);
            Round(Paint(track, InputColor), 6);
            var thumb = Paint(Stretch(Stretch(track, "Area", 2, 2, 2, 2), "Thumb"), Muted);
            Round(thumb, 4);
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = thumb.rectTransform;
            bar.targetGraphic = thumb;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            empty = ui.Label(view, Text.EMPTY, 0, 20, 740, 40, 17);
            var pool = cluster.worlds.Concat(defaults.Select(SettingsCache.worlds.GetWorldData))
                .Concat(ClusterPlan.Candidates(layout).OrderBy(w => w.filePath, System.StringComparer.Ordinal));
            var original = SettingsCache.clusterLayouts.GetClusterData(layout.filePath);
            foreach (var group in pool.GroupBy(w => w.filePath))
            {
                var slot = original.worldPlacements.Find(p => p.world == group.Key);
                AddRow(ui, group.First(), slot?.locationType == WorldPlacement.LocationType.InnerCluster);
            }

            hint = ui.Label(panel, "", Margin, 513, Width - 2 * Margin, 30, 14, true);
            ui.Button(panel, "Reset", Text.RESET, Margin, 549, 132, 36, () =>
            {
                draft = new List<string>(defaults);
                Refresh();
            });
            ui.Button(panel, "Cancel", Text.CANCEL, 521, 549, 116, 36, Deactivate);
            ui.Button(panel, "Apply", Text.APPLY, 647, 549, 124, 36, () =>
            {
                ClusterPlan.Save(layout, draft);
                owner.RefreshRowsAndDescriptions();
                Deactivate();
            }, true);
            Filter("");
            Refresh();
        }

        private void AddRow(Widgets ui, ProcGen.World world, bool nearby)
        {
            var row = Box(content, world.filePath, 0, 0, Column, Row - 6);
            Round(Paint(row, Inactive));
            var icon = Paint(Box(row, "Icon", 6, 5, 36, 36), Color.white);
            icon.sprite = ColonyDestinationAsteroidBeltData.GetUISprite(world.asteroidIcon);
            icon.preserveAspect = true;
            ui.Label(row, world.GetProperName(), 51, 1, 188, 25, 16, true);
            var type = world.worldTags?.Contains("Mixing") == true ? Text.FRAGMENT : nearby ? Text.NEARBY : Text.DISTANT;
            string detail = $"{type} · {world.worldsize.x} × {world.worldsize.y}";
            ui.Label(row, detail, 51, 23, 188, 21, 13, true).color = Muted;
            var count = ui.Label(row, "", 279, 5, 46, 36, 17);
            var minus = ui.Button(row, "Remove", "−", 243, 5, 36, 36, () =>
            {
                draft.RemoveAt(draft.LastIndexOf(world.filePath));
                Refresh();
            }).GetComponent<Button>();
            var plus = ui.Button(row, "Add", "+", 325, 5, 36, 36, () =>
            {
                draft.Add(world.filePath);
                Refresh();
            }).GetComponent<Button>();
            rows.Add((row, world, count, minus, plus));
        }

        private void Filter(string query)
        {
            int shown = 0;
            foreach (var row in rows)
            {
                string name = row.world.GetProperName() + " " + row.world.filePath;
                bool visible = name.IndexOf(query.Trim(), System.StringComparison.OrdinalIgnoreCase) >= 0;
                row.rect.gameObject.SetActive(visible);
                if (!visible) continue;
                row.rect.anchoredPosition = new Vector2(shown % 2 * (Column + 6), -(shown / 2) * Row);
                shown++;
            }
            empty.gameObject.SetActive(shown == 0);
            content.sizeDelta = new Vector2(0, (shown + 1) / 2 * Row);
            content.anchoredPosition = Vector2.zero;
        }

        private void Resize(int count)
        {
            int target = Mathf.Clamp(count, 1, ClusterPlan.Capacity) - 1;
            if (draft.Count > target) draft.RemoveRange(target, draft.Count - target);
            if (draft.Count < target && rows.Count > 0)
            {
                var counts = rows.ToDictionary(row => row.world.filePath, row => draft.Count(p => p == row.world.filePath));
                while (draft.Count < target)
                {
                    int min = counts.Values.Min();
                    string next = rows.First(row => counts[row.world.filePath] == min).world.filePath;
                    draft.Add(next);
                    counts[next]++;
                }
            }
            Refresh();
        }

        private void Refresh()
        {
            total.SetTextWithoutNotify((draft.Count + 1).ToString());
            decrease.interactable = draft.Count > 0;
            increase.interactable = rows.Count > 0 && draft.Count + 1 < ClusterPlan.Capacity;
            foreach (var row in rows)
            {
                int count = draft.Count(p => p == row.world.filePath);
                row.count.text = count.ToString();
                row.minus.interactable = count > 0;
                row.plus.interactable = increase.interactable;
                row.rect.GetComponent<Image>().color = count > 0 ? Selected : Inactive;
            }
            hint.text = increase.interactable ? Text.HINT.ToString() : string.Format(Text.LIMIT, ClusterPlan.Capacity);
            hint.color = increase.interactable ? Muted : Gold;
        }
    }
}
