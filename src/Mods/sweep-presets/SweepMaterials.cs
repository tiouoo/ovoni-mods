using System;
using System.Collections.Generic;
using System.Linq;
using Ovoni.UI;
using PeterHan.PLib.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Text = Ovoni.Mods.SweepPresets.SweepStrings.UI.OVONISWEEPPRESETS;

namespace Ovoni.Mods.SweepPresets
{
    internal sealed partial class SweepPanel
    {
        private sealed class Group
        {
            internal Tag id;
            internal string name;
            internal List<Tag> items;
        }

        private readonly List<Group> groups = new List<Group>();
        private readonly HashSet<Tag> expanded = new HashSet<Tag>();
        private readonly HashSet<Tag> collapsedResults = new HashSet<Tag>();
        private readonly Dictionary<Tag, string> names = new Dictionary<Tag, string>();
        private readonly List<System.Action> checks = new List<System.Action>();
        private ScrollRect materials;
        private TMP_InputField search;
        private GameObject icons, selectAll;
        private TextMeshProUGUI count;

        private void Discover()
        {
            groups.Clear();
            names.Clear();
            var categories = GameTags.MaterialCategories.Concat(GameTags.CalorieCategories)
                .Concat(GameTags.UnitCategories).Concat(new[] { GameTags.Miscellaneous, GameTags.MiscPickupable });
            foreach (var tag in categories.Distinct())
            {
                if (!DiscoveredResources.Instance.TryGetDiscoveredResourcesFromTag(tag, out var items) || items.Count == 0)
                    continue;
                foreach (var item in items)
                    names[item] = item.ProperNameStripLink();
                groups.Add(new Group
                {
                    id = tag,
                    name = tag == GameTags.MiscPickupable ? Text.OTHER.text : tag.ProperNameStripLink(),
                    items = items.OrderBy(item => names[item]).ToList()
                });
            }
            groups.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.CurrentCulture));
        }

        private void BuildFilter(RectTransform parent)
        {
            var find = Widgets.Strip(parent, "Find", Widgets.FieldHeight + 4, Widgets.FieldHeight);
            search = Field(Widgets.Stretch(find, "Search"), Text.SEARCH);
            search.onValueChanged.AddListener(_ =>
            {
                collapsedResults.Clear();
                ShowMaterials(true);
            });
            var tools = Widgets.Strip(parent, "Tools", 68, 25);
            selectAll = Check(Widgets.Stretch(tools, "All", 0, 0, 127), Text.SELECT, () =>
            {
                if (PCheckBox.GetCheckState(selectAll) == PCheckBox.STATE_CHECKED)
                    Active.items.Clear();
                else
                    Active.items.UnionWith(names.Keys);
                Refresh();
            });
            count = Label(Widgets.Stretch(tools, "Count", 126, 0, 65), "", 13);
            count.color = Widgets.Muted;
            icons = Check(Side(tools, "Icons", 62, true), Text.ICONS, () =>
            {
                data.icons = !data.icons;
                ShowMaterials(false);
            });
            materials = List(Widgets.Stretch(parent, "Materials", 0, 95), Widgets.Ink);
        }

        private static GameObject Check(RectTransform slot, string caption, System.Action toggle,
            Sprite sprite = null, Color? tint = null)
        {
            var check = Mount(slot, new PCheckBox("Check")
            {
                Text = caption,
                TextStyle = PUITuning.Fonts.TextLightStyle,
                CheckSize = Vector2.one * 17,
                TextAlignment = TextAnchor.MiddleLeft,
                ComponentBackColor = Widgets.Ink,
                Sprite = sprite,
                SpriteTint = tint ?? Color.white,
                SpriteSize = Vector2.one * 21,
                OnChecked = (_, __) => toggle()
            });
            // Bound the game label to its row so long names cannot cover the count.
            var label = check.GetComponentInChildren<LocText>();
            var rect = label.rectTransform;
            rect.SetParent(check.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(sprite == null ? 25 : 49, 0);
            rect.offsetMax = Vector2.zero;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            return check;
        }

        private static int State(int selected, int total) => selected == 0 ? PCheckBox.STATE_UNCHECKED :
            selected == total ? PCheckBox.STATE_CHECKED : PCheckBox.STATE_PARTIAL;

        private void Refresh()
        {
            foreach (var check in checks)
                check();
            int selected = names.Keys.Count(Active.items.Contains);
            PCheckBox.SetCheckState(selectAll, State(selected, names.Count));
            PCheckBox.SetCheckState(icons, data.icons ? 1 : 0);
            count.text = $"{selected}/{names.Count}";
            UpdateCount(data.presets.IndexOf(Active));
        }

        private void ShowMaterials(bool reset)
        {
            if (Active == null)
                return;
            checks.Clear();
            foreach (Transform child in materials.content)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            string query = search.text.Trim();
            bool Matches(string name) => name.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0;
            float y = 0;
            foreach (var group in groups)
            {
                bool whole = Matches(group.name);
                if (!whole && !group.items.Any(item => Matches(names[item])))
                    continue;

                bool open = query.Length > 0 ? !collapsedResults.Contains(group.id) : expanded.Contains(group.id);
                AddCategory(group, y, open);
                y += 26;
                if (!open)
                    continue;
                foreach (var item in group.items)
                {
                    if (whole || Matches(names[item]))
                    {
                        AddItem(item, y);
                        y += 25;
                    }
                }
            }
            if (y == 0)
                Label(Widgets.Strip(materials.content, "Empty", 0, 64), Text.EMPTY).color = Widgets.Muted;
            Resize(materials, y);
            materials.StopMovement();
            if (reset)
                materials.content.anchoredPosition = Vector2.zero;
            Refresh();
        }

        private void AddCategory(Group group, float y, bool open)
        {
            var row = Widgets.Strip(materials.content, "Category", y, 24);
            var arrow = Mount(Widgets.Stretch(Side(row, "Expand", 21), "Arrow", 3, 5, 4, 5), new PToggle("Toggle")
            {
                Size = Vector2.one * 14,
                Color = PUITuning.Colors.ComponentDarkStyle,
                InitialState = open
            });
            arrow.GetComponent<KToggle>().onValueChanged += _ =>
            {
                var states = search.text.Trim().Length > 0 ? collapsedResults : expanded;
                if (!states.Add(group.id))
                    states.Remove(group.id);
                ShowMaterials(false);
            };
            var toggle = Check(Widgets.Stretch(row, "Toggle", 21, 0, 46), group.name, () =>
            {
                if (group.items.All(Active.items.Contains))
                    Active.items.ExceptWith(group.items);
                else
                    Active.items.UnionWith(group.items);
                Refresh();
            });
            var total = Label(Side(row, "Total", 46, true), "", 13);
            total.color = Widgets.Muted;
            checks.Add(() =>
            {
                int n = group.items.Count(Active.items.Contains);
                total.text = $"{n}/{group.items.Count}";
                PCheckBox.SetCheckState(toggle, State(n, group.items.Count));
            });
        }

        private void AddItem(Tag tag, float y)
        {
            var row = Widgets.Strip(materials.content, "Item", y, 24);
            var prefab = data.icons ? Assets.GetPrefab(tag) : null;
            var sprite = prefab == null ? null : Def.GetUISprite(prefab);
            var item = Check(Widgets.Stretch(row, "Select", 43), names[tag], () =>
            {
                if (!Active.items.Add(tag))
                    Active.items.Remove(tag);
                Refresh();
            }, sprite?.first, sprite?.second);
            checks.Add(() => PCheckBox.SetCheckState(item, Active.items.Contains(tag) ? 1 : 0));
        }
    }
}
