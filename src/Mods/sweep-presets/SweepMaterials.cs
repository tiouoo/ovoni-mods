using System;
using System.Collections.Generic;
using System.Linq;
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
        private KInputTextField search;
        private Image icons;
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
            var find = Row(parent, "Find", 30, 26);
            search = Field(Box(find, "Search", 0, 0, 30), Text.SEARCH);
            search.onValueChanged.AddListener(_ =>
            {
                collapsedResults.Clear();
                ShowMaterials(true);
            });
            Button(Side(find, "Reset", 26, true), "×", Normal, () => search.text = "");
            var tools = Row(parent, "Tools", 60, 25);
            var actions = Side(tools, "Actions", 116);
            Button(Side(actions, "Select", 64), Text.SELECT, Teal, () =>
            {
                Active.items.UnionWith(names.Keys);
                Refresh();
            });
            Button(Side(actions, "Clear", 49, true), Text.CLEAR, Normal, () =>
            {
                Active.items.Clear();
                Refresh();
            });
            count = Label(Box(tools, "Count", 116, 0, 47), "", 13);
            count.color = Accent;
            icons = Button(Side(tools, "Icons", 47, true), Text.ICONS, Normal, () =>
            {
                data.icons = !data.icons;
                ShowMaterials(false);
            });
            materials = List(Box(parent, "Materials", 0, 89));
        }

        private void Refresh()
        {
            foreach (var check in checks)
                check();
            count.text = string.Format(Text.COUNT.text, Active.items.Count);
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
            icons.color = data.icons ? Teal : Normal;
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
                Label(Row(materials.content, "Empty", 0, 64), Text.EMPTY).color = Muted;
            materials.content.sizeDelta = Vector2.up * y;
            materials.StopMovement();
            if (reset)
                materials.content.anchoredPosition = Vector2.zero;
            Refresh();
        }

        private void AddCategory(Group group, float y, bool open)
        {
            var row = Row(materials.content, "Category", y, 24);
            var toggle = Click(Side(row, "Toggle", 24), Normal, () =>
            {
                if (group.items.All(Active.items.Contains))
                    Active.items.ExceptWith(group.items);
                else
                    Active.items.UnionWith(group.items);
                Refresh();
            });
            var mark = CheckBox(toggle.rectTransform);
            var heading = Box(row, "Expand", 26);
            Click(heading, Normal, () =>
            {
                var states = search.text.Trim().Length > 0 ? collapsedResults : expanded;
                if (!states.Add(group.id))
                    states.Remove(group.id);
                ShowMaterials(false);
            });
            Label(Box(heading, "Title", 6, 0, 68), group.name, 15, true);
            Label(Side(heading, "Arrow", 24, true), open ? "−" : "+", 18);
            var total = Label(Box(Side(heading, "Total", 74, true), "Value", 0, 0, 24), "", 14);
            total.color = Muted;
            checks.Add(() =>
            {
                int n = group.items.Count(Active.items.Contains);
                total.text = $"{n}/{group.items.Count}";
                toggle.color = n == 0 ? Normal : Teal;
                mark.text = n == 0 ? "" : n == group.items.Count ? "✓" : "−";
            });
        }

        private void AddItem(Tag tag, float y)
        {
            var row = Row(materials.content, "Item", y, 24);
            var button = Click(Box(row, "Select", 12), Surface, () =>
            {
                if (!Active.items.Add(tag))
                    Active.items.Remove(tag);
                Refresh();
            });
            var mark = CheckBox(button.rectTransform);
            var prefab = data.icons ? Assets.GetPrefab(tag) : null;
            var sprite = prefab == null ? null : Def.GetUISprite(prefab);
            if (sprite?.first != null)
            {
                var icon = Fill(Box(Side(button.rectTransform, "Icon", 46), "Sprite", 24, 2, 2, 2), sprite.second);
                icon.sprite = sprite.first;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
            }
            Label(Box(button.rectTransform, "Name", data.icons ? 50 : 26, 0, 5), names[tag], 15, true);
            checks.Add(() =>
            {
                bool selected = Active.items.Contains(tag);
                button.color = selected ? Teal : Surface;
                mark.text = selected ? "✓" : "";
            });
        }
    }
}
