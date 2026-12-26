using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Text = Ovoni.Mods.DimensionalVault.VaultStrings.BUILDINGS;
using static Ovoni.UI.Widgets;

namespace Ovoni.Mods.DimensionalVault
{
    public sealed partial class VaultOutputScreen
    {
        private sealed class Group
        {
            internal string Name;
            internal List<VaultEntry> Items;
            internal bool Expanded;
        }

        private readonly List<Group> groups = new List<Group>();
        private readonly List<System.Action> checks = new List<System.Action>();
        private RectTransform modes, filter, sweep, list;
        private Image filterMode, exactMode, selectedOnly, collectButton, sweepButton;
        private TextMeshProUGUI count;
        private Image order;
        private TMP_InputField query;
        private VaultScrollRect scroll;
        private int knownCount, knownStock;
        private bool descending, selected;
        private VaultSolidPort displayed;

        private void BuildFilter()
        {
            modes = Box(body, "Modes", 0, 0, 256, 38);
            filterMode = ui.Button(modes, "Filter", Text.FILTER, 0, 4, 126, 32, () => ChangeMode(true)).GetComponent<Image>();
            exactMode = ui.Button(modes, "Exact", Text.EXACT, 130, 4, 126, 32, () => ChangeMode(false)).GetComponent<Image>();
            filter = Box(body, "Filter", 0, 40, 256, 344);
            sweep = Box(filter, "Delivery", 0, 0, 256, 30);
            collectButton = ui.Button(sweep, "Collect", Text.COLLECT, 0, 0, 126, 30, () => SetSweep(false)).GetComponent<Image>();
            sweepButton = ui.Button(sweep, "Sweep", Text.SWEEP, 130, 0, 126, 30, () => SetSweep(true)).GetComponent<Image>();
            query = ui.Search(filter, Text.SEARCH, 0, 36, 214);
            query.onValueChanged.AddListener(_ => RenderList(true));
            order = IconButton(filter, "Order", Glyph.Ascending, 220, () =>
            {
                descending = !descending;
                RenderList(true);
            }, 33);
            VaultEntry.AttachTooltip(order.transform.parent.gameObject, () => descending ? Text.DESC : Text.ASC);
            ui.Button(filter, "All", Text.ALL_ON, 0, 72, 76, 28, () => Apply(null, true));
            ui.Button(filter, "None", Text.ALL_OFF, 79, 72, 76, 28, () => Apply(null, false));
            selectedOnly = ui.Button(filter, "Selected", "", 158, 72, 98, 28, () =>
            {
                selected = !selected;
                RenderList(true);
            }).GetComponent<Image>();
            count = selectedOnly.GetComponentInChildren<TextMeshProUGUI>();
            var view = Box(filter, "View", 0, 104, 256, 230);
            Paint(view, Ink);
            view.gameObject.AddComponent<RectMask2D>();
            list = Box(view, "List", 0, 0, 256, 0);
            scroll = VaultScrollRect.Attach(view, list);
        }

        private void SetSweep(bool markedOnly)
        {
            if (solid.SweepOnly != markedOnly)
                solid.ToggleSweep();
            RefreshChecks();
        }

        private void ChangeMode(bool filtered)
        {
            solid.SetMode(filtered);
            ShowMode();
            Render1000ms(0);
        }

        private void ShowMode()
        {
            bool filtered = solid != null && solid.FilterMode;
            modes.gameObject.SetActive(solid != null);
            filter.gameObject.SetActive(filtered);
            summary.gameObject.SetActive(!filtered);
            action.transform.parent.gameObject.SetActive(!filtered);
            int offset = solid != null ? 40 : 0;
            summary.rectTransform.anchoredPosition = new Vector2(4, -8 - offset);
            ((RectTransform)action.transform.parent).anchoredPosition = new Vector2(165, -10 - offset);
            filterMode.color = filtered ? Selected : Slate;
            exactMode.color = filtered ? Slate : Selected;
            var layout = GetComponent<LayoutElement>();
            int height = filtered ? 380 : 56 + offset;
            networkRow.anchoredPosition = Vector2.down * height;
            bool showAverage = (pipe != null && pipe.Output) || (solid != null && solid.Output);
            averageLabel.gameObject.SetActive(showAverage);
            int networkHeight = showAverage ? 58 : 36;
            networkRow.sizeDelta = new Vector2(256, networkHeight);
            height += networkHeight;
            layout.minHeight = layout.preferredHeight = height;
            body.sizeDelta = new Vector2(256, height);
            if (!filtered)
            {
                displayed = null;
                return;
            }
            sweep.gameObject.SetActive(!solid.Output);
            filter.anchoredPosition = new Vector2(0, solid.Output ? -6 : -40);
            var view = (RectTransform)list.parent;
            view.sizeDelta = new Vector2(256, solid.Output ? 264 : 230);
            if (displayed != solid)
            {
                displayed = solid;
                selected = false;
                query.SetTextWithoutNotify("");
                LoadMaterials(true);
            }
        }

        private void LoadMaterials(bool reset = false)
        {
            var expanded = new HashSet<string>();
            if (!reset)
                foreach (var group in groups)
                    if (group.Expanded)
                        expanded.Add(group.Name);
            var tags = DiscoveredResources.Instance.GetDiscovered();
            knownCount = tags.Count;
            var items = new Dictionary<Tag, VaultEntry>();
            var stock = link.Network.GetEntries(true);
            knownStock = stock.Count;
            foreach (var entry in stock)
                if (entry.Kind == solid.Kind)
                {
                    items[entry.Variant] = entry;
                    if (entry.Disease.Length > 0)
                        AddVariant(VaultGerms.Key(entry.Tag, ""));
                }
            void AddVariant(Tag key)
            {
                var (tag, disease) = VaultGerms.Split(key);
                if (!items.ContainsKey(key) && disease != VaultGerms.Legacy && solid.Accepts(tag))
                    items.Add(key, new VaultEntry(tag, solid.Kind, disease));
            }
            foreach (var tag in tags)
            {
                if (!solid.Accepts(tag))
                    continue;
                AddVariant(VaultGerms.Key(tag, ""));
                foreach (var key in solid.Variants(tag))
                    AddVariant(key);
            }
            foreach (var key in solid.ConfiguredKeys)
                AddVariant(key);
            groups.Clear();
            foreach (var group in items.Values.GroupBy(e => DiscoveredResources.GetCategoryForEntity(
                Assets.GetPrefab(e.Tag).GetComponent<KPrefabID>())))
            {
                string name = group.Key.IsValid ? group.Key.ProperNameStripLink() : "";
                if (string.IsNullOrWhiteSpace(name) || group.Key == GameTags.MiscPickupable)
                    name = Text.OTHERS;
                groups.Add(new Group { Name = name, Expanded = expanded.Contains(name),
                    Items = group.OrderBy(e => e.Name).ToList() });
            }
            groups.Sort((a, b) => string.Compare(a.Name, b.Name, System.StringComparison.CurrentCulture));
            RenderList(reset);
        }

        private void Apply(IEnumerable<Tag> tags, bool enabled)
        {
            solid.SetFilter(tags, enabled);
            if (selected)
                RenderList(false);
            else
                RefreshChecks();
        }

        private void RefreshChecks()
        {
            if (solid == null || !solid.FilterMode)
                return;
            sweepButton.color = solid.SweepOnly ? Selected : Slate;
            collectButton.color = solid.SweepOnly ? Slate : Selected;
            int total = 0, on = 0;
            foreach (var group in groups)
            {
                total += group.Items.Count;
                on += group.Items.Count(e => solid.Allows(e.Variant));
            }
            count.text = $"{Text.CONFIGURED} {on}/{total}";
            selectedOnly.color = selected ? Selected : Slate;
            order.sprite = Icon(descending ? Glyph.Descending : Glyph.Ascending);
            foreach (var check in checks)
                check();
        }

        private void RenderList(bool reset)
        {
            if (solid == null || !solid.FilterMode)
                return;
            checks.Clear();
            foreach (Transform child in list)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            int y = 0;
            string search = query.text.Trim().ToLowerInvariant().Replace(" ", "").Replace("ü", "v");
            foreach (var group in descending ? groups.AsEnumerable().Reverse() : groups)
            {
                bool whole = group.Name.ToLowerInvariant().Contains(search);
                var matches = group.Items.Where(e => (whole || e.Matches(search)) &&
                    (!selected || solid.Allows(e.Variant))).ToList();
                if (matches.Count == 0)
                    continue;
                bool open = search.Length != 0 || selected || group.Expanded;
                var tags = matches.Select(e => e.Variant).ToList();
                ui.Button(list, "Expand", open ? "−" : "+", 0, y, 28, 27, () =>
                {
                    group.Expanded = !group.Expanded;
                    RenderList(false);
                }).GetComponent<Button>().interactable = search.Length == 0 && !selected;
                var row = ui.Button(list, "Group", "", 30, y, 226, 27, () => Apply(tags, !tags.All(solid.Allows)));
                var title = row.GetComponentInChildren<TextMeshProUGUI>();
                title.alignment = TextAlignmentOptions.MidlineLeft;
                checks.Add(() =>
                {
                    int n = tags.Count(solid.Allows);
                    title.text = $"  {group.Name}  {n}/{tags.Count}";
                    row.GetComponent<Image>().color = n == tags.Count ? Selected : Slate;
                });
                y += 29;
                if (!open)
                    continue;
                if (descending)
                    matches.Reverse();
                foreach (var entry in matches)
                {
                    var item = ui.Button(list, entry.Disease.Length == 0 ? entry.Tag.Name : entry.Variant.Name, null, 16, y, 240, 26,
                        () => Apply(new[] { entry.Variant }, !solid.Allows(entry.Variant)));
                    var sprite = Def.GetUISprite(entry.Tag);
                    var icon = Paint(Box(item, "Icon", 5, 2, 22, 22), sprite.second);
                    icon.sprite = sprite.first;
                    icon.preserveAspect = true;
                    ui.Label(item, entry.Name, 32, 0, 180, 26, 14, true);
                    var mark = ui.Label(item, "", 212, 0, 26, 26, 17);
                    checks.Add(() =>
                    {
                        bool on = solid.Allows(entry.Variant);
                        item.GetComponent<Image>().color = on ? Selected : Slate;
                        mark.text = on ? "✓" : "";
                    });
                    y += 28;
                }
            }
            if (y == 0)
                ui.Label(list, Text.VAULT_EMPTY, 0, 0, 256, 52);
            list.sizeDelta = new Vector2(256, y);
            scroll.StopMovement();
            float max = Mathf.Max(0, y - scroll.viewport.rect.height);
            list.anchoredPosition = Vector2.up * (reset ? 0 : Mathf.Clamp(list.anchoredPosition.y, 0, max));
            RefreshChecks();
        }
    }
}
