using System;
using System.Collections.Generic;
using Ovoni.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Text = Ovoni.Mods.DimensionalVault.VaultStrings.BUILDINGS;
using static Ovoni.UI.Widgets;

namespace Ovoni.Mods.DimensionalVault
{
    public sealed partial class VaultTerminal : KModalScreen
    {
        private readonly VaultOptions options = VaultOptions.Instance;
        private int columns, cellWidth, cellHeight;
        private int nameHeight;
        private bool HasStats => solid == null || solid.Output;
        private readonly List<VaultEntry> entries = new List<VaultEntry>();
        private readonly Dictionary<Tag, int> portIndices = new Dictionary<Tag, int>();
        private int knownStock, knownDiscoveries;
        private float nextRefresh;
        private readonly List<VaultEntry> visible = new List<VaultEntry>();
        private readonly HashSet<string> pinned = new HashSet<string>();
        private readonly List<Tile> tiles = new List<Tile>();
        private List<Image> tabs;
        private Widgets ui;
        private RectTransform panel, grid, editor, sortMenu, sortField;
        private TextMeshProUGUI sortLabel;
        private TMP_InputField search, amount;
        private Image direction;
        private TextMeshProUGUI empty, count, selection, unit, state;
        private VaultNetwork vault;
        private VaultLink link;
        private VaultSolidPort solid;
        private VaultPort pipe;
        private VaultGenerator power;
        private VaultEntry chosen;
        private VaultSort sort;
        private int category;
        private string query = "";
        private bool descending = true;
        private bool repeat;
        private bool invalidAmount;
        private Image mode;
        private RectTransform stop;
        private bool Overview { get; set; }

        internal static void Open(GameObject target = null) => ShowTerminal(target, false);

        internal static void ShowTerminal(GameObject target, bool pickNetwork)
        {
            var parent = GameScreenManager.Instance.ssOverlayCanvas.transform;
            if (parent.Find("DimensionalVaultTerminal") != null)
                return;
            var root = Stretch(parent, "DimensionalVaultTerminal");
            var screen = root.gameObject.AddComponent<VaultTerminal>();
            screen.pause = false;
            screen.Overview = target == null || pickNetwork;
            screen.link = target == null ? null : target.GetComponent<VaultLink>();
            screen.vault = screen.link?.Network ?? SaveGame.Instance.GetComponent<VaultInventory>().Current;
            if (!screen.Overview)
            {
                screen.solid = target.GetComponent<VaultSolidPort>();
                screen.pipe = target.GetComponent<VaultPort>();
                screen.power = target.GetComponent<VaultGenerator>();
                screen.sensor = target.GetComponent<VaultSensor>();
            }
            screen.Build(target == null ? Text.WINDOW.ToString() : target.GetComponent<KSelectable>().GetName());
            if (pickNetwork)
                screen.ToggleNetworks();
        }

        private void Build(string title)
        {
            if (Overview)
            {
                sort = vault.Sort;
                descending = vault.Descending;
            }
            // Leave the game's settings-menu backdrop untouched at the default.
            if (options.Dimmer != VaultOptions.DefaultDimmer)
            {
                var background = transform.Find("background").GetComponent<Image>();
                var tint = background.color;
                tint.a = options.Dimmer / 100f;
                background.color = tint;
            }
            bool compact = power != null || TemperatureEditor;
            int width = TemperatureEditor ? 570 : power != null ? 410 : options.WindowWidth;
            int height = compact ? 176 : options.WindowHeight;
            ui = new Widgets(PinnedResourcesPanel.Instance.headerButton.GetComponentInChildren<LocText>(true).font);
            int searchLeft = link == null ? 148 : 252;
            panel = ui.Window(transform, "Window", title, width, height, Deactivate,
                compact ? width - 244 : searchLeft - 2 * Margin - 6);
            if (TemperatureEditor)
            {
                BuildTemperatureEditor(width);
                BuildNetworks(width - 202);
                return;
            }
            if (power != null)
            {
                ui.Label(panel, Text.MAX_POWER, 20, 62, 180, 34, 16, true);
                amount = ui.Field(Box(panel, "Watts", 212, 64, 178, FieldHeight), "", TMP_InputField.ContentType.IntegerNumber, 9);
                amount.text = power.Limit.ToString();
                ui.Button(panel, "Auto", Text.AUTO_POWER, 20, 117, 174, 36, () =>
                {
                    power.Limit = VaultGenerator.MaxWatts;
                    Deactivate();
                });
                ui.Button(panel, "Apply", Text.APPLY, 212, 117, 178, 36, () =>
                {
                    if (int.TryParse(amount.text, out int watts) && watts >= 0 && watts <= VaultGenerator.MaxWatts)
                    {
                        power.Limit = watts;
                        Deactivate();
                    }
                    else
                        amount.text = power.Limit.ToString();
                }, true);
                BuildNetworks(width - 202);
                return;
            }

            int actions = Overview && !Transferring ? 40 : 0;
            int right = Transferring ? 214 : 376 + actions;
            search = ui.Search(panel, Text.SEARCH, searchLeft, FieldTop, width - searchLeft - right);
            search.onValueChanged.AddListener(value =>
            {
                query = value.Trim().ToLowerInvariant().Replace(" ", "").Replace("ü", "v");
                Refresh();
            });
            direction = IconButton(panel, "Direction", Glyph.Descending, width - 86, () =>
            {
                descending = !descending;
                Refresh();
            });

            if (actions > 0) BuildTransferButton(width - 126);
            var filters = Overview && VaultInventory.RadiationEnabled ?
                new[] { Text.VAULT_ALL, Text.POWER, Text.SOLID, Text.VAULT_LIQUID, Text.VAULT_GAS,
                    Text.PARTICLES, Text.PINNED, Text.AVAILABLE } :
                Overview ? new[] { Text.VAULT_ALL, Text.POWER, Text.SOLID, Text.VAULT_LIQUID,
                Text.VAULT_GAS, Text.PINNED, Text.AVAILABLE } :
                sensor != null ? new[] { Text.VAULT_ALL, Text.SOLID, Text.VAULT_LIQUID, Text.VAULT_GAS, Text.AVAILABLE } :
                new[] { Text.VAULT_ALL, Text.CONFIGURED, Text.AVAILABLE };
            if (Transferring)
            {
                Array.Resize(ref filters, filters.Length - 1);
                filters[filters.Length - 1] = Text.CONFIGURED;
            }
            int rowOffset = Transferring ? 42 : 0;
            var tabPanel = Transferring ? Box(panel, "Categories", 0, rowOffset, width, ListTop) : panel;
            count = ui.Label(tabPanel, "", width - Margin - 82, TabTop, 82, TabHeight);
            count.color = Muted;
            count.alignment = TextAlignmentOptions.MidlineRight;
            tabs = ui.Tabs(tabPanel, Array.ConvertAll(filters, item => item.ToString()),
                width - Margin - (Overview ? 100 : sensor != null ? 480 : 350), index =>
                {
                    category = index;
                    Refresh();
                });
            if (solid != null && solid.Output)
            {
                ui.Button(panel, "All", Text.ALL_ON, width - 337, TabTop, 108, TabHeight, () => { solid.SelectAll(true); Refresh(); });
                ui.Button(panel, "None", Text.ALL_OFF, width - 222, TabTop, 108, TabHeight, () => { solid.SelectAll(false); Refresh(); });
            }
            if (pipe != null)
                ui.Button(panel, "Reset", pipe.Output ? Text.VAULT_CLEAR : Text.VAULT_ALL, width - 248, TabTop, 134, TabHeight, () =>
                {
                    pipe.SetMaterial(GameTags.Void, VaultGerms.Legacy);
                    Deactivate();
                });

            int listTop = ListTop + rowOffset;
            int viewHeight = height - listTop - 12 - (solid != null || sensor != null || Transferring ? 82 : 0);
            int viewWidth = width - 2 * Margin;
            columns = (viewWidth - 6 + options.Gap) / (options.TileWidth + options.Gap);
            cellWidth = (viewWidth - 6 + options.Gap) / columns;
            nameHeight = options.ShowName ? 19 : 0;
            cellHeight = options.IconSize + options.AmountSize + 11 + options.Gap +
                nameHeight + (HasStats && options.ShowTemp ? 17 : 0) +
                (HasStats && options.ShowGerms ? 17 : 0);
            var view = Box(panel, "View", Margin, listTop, viewWidth, viewHeight);
            Paint(view, Color.clear);
            view.gameObject.AddComponent<RectMask2D>();
            grid = Box(view, "Grid", 0, 0, viewWidth, 0);
            var scroll = VaultScrollRect.Attach(view, grid);
            var bar = Box(view, "Scroll", viewWidth - 4, 0, 4, 0);
            Paint(bar, Muted).raycastTarget = false;
            scroll.onValueChanged.AddListener(pos =>
                bar.anchoredPosition = Vector2.down * (1 - pos.y) * (viewHeight - bar.sizeDelta.y));
            empty = ui.Label(view, Text.VAULT_EMPTY, 0, 0, viewWidth, viewHeight, 17);
            empty.color = Muted;
            if (solid != null)
                BuildEditor();
            if (sensor != null)
                BuildSensorEditor();
            BuildSortMenu(width - 204 - actions);
            if (Transferring) BuildTransferEditor(width, height);
            else BuildNetworks(width - 366 - actions);

            if (solid != null && solid.Output)
                solid.Account();
            ReadInventory();
            Refresh();
        }

        private void BuildSortMenu(int x)
        {
            const int width = 110;
            sortField = ui.Button(panel, "Sort", null, x, FieldTop, width, FieldHeight, () =>
                sortMenu.gameObject.SetActive(!sortMenu.gameObject.activeSelf));
            var face = sortField.GetComponent<Image>();
            face.color = InputColor;
            Round(face, 6);
            sortField.gameObject.AddComponent<ToolTip>().toolTip = Text.SORT_BY;
            sortLabel = ui.Label(sortField, "", 11, 0, width - 37, FieldHeight, 15, true);
            var arrow = Paint(Box(sortField, "Arrow", width - 25, 6, 18, 18), Muted);
            arrow.sprite = Assets.GetSprite("dash_arrow_down");
            arrow.raycastTarget = false;

            var labels = new[] { Text.SORT_QTY, Text.SORT_NAME, Text.SORT_TYPE };
            const int step = FieldHeight + 2;
            sortMenu = Box(panel, "SortMenu", x, FieldTop + FieldHeight + 4, width, 6 + labels.Length * step);
            Round(Paint(sortMenu, Menu), 7);
            for (int i = 0; i < labels.Length; i++)
            {
                var key = (VaultSort)i;
                ui.Button(sortMenu, key.ToString(), labels[i], 4, 4 + i * step, width - 8, FieldHeight, () =>
                {
                    if (key == VaultSort.Type && sort != key)
                        descending = true;
                    sort = key;
                    sortMenu.gameObject.SetActive(false);
                    Refresh();
                });
            }
            sortMenu.gameObject.SetActive(false);
        }

        internal void CloseOverview()
        {
            // A printable shortcut should still type into the search field.
            if (!Overview || networkMenu != null || (search != null && search.isFocused && !string.IsNullOrEmpty(Input.inputString)))
                return;
            Deactivate();
        }

        public override void OnKeyDown(KButtonEvent e)
        {
            if (networkMenu != null && e.TryConsume(Action.Escape))
                CloseNetworks();
            else if (sortMenu != null && sortMenu.gameObject.activeSelf && e.TryConsume(Action.Escape))
                sortMenu.gameObject.SetActive(false);
            else
                base.OnKeyDown(e);
        }

        private void ReadInventory()
        {
            // Limit the local pickupable scan to the station's one-second cadence.
            nextRefresh = Time.unscaledTime + (HasStats ? 0.4f : 1f);
            var stock = vault.GetEntries(true);
            // The vault updates existing entries in place and appends newly stored types.
            for (; knownStock < stock.Count; knownStock++)
            {
                var entry = stock[knownStock];
                if (Overview)
                    entries.Add(entry);
                else if (sensor != null ? entry.Kind != VaultKind.Energy :
                    entry.Kind == (pipe != null ? pipe.Kind : solid.Kind))
                {
                    AddStock(entry);
                    if (entry.Disease.Length > 0)
                        AddVariant(VaultGerms.Key(entry.Tag, ""), entry.Kind);
                }
            }
            if (solid != null || sensor != null || (pipe != null && !pipe.Output))
                AddDiscovered();
            if (pipe != null && !pipe.Output && pipe.IncomingVariant() is Tag incoming)
                AddVariant(incoming, pipe.Kind);
            if (pipe != null && pipe.Output)
                for (int i = 0; i < pipe.OutputCount; i++)
                    AddVariant(pipe.OutputAt(i), pipe.Kind);
            if (solid != null)
                foreach (var key in solid.ConfiguredKeys)
                    AddVariant(key, solid.Kind);
            if (!HasStats)
                foreach (var entry in entries)
                {
                    entry.Reset();
                    entry.Add(solid.Available(entry.Variant), 0, 0, 0);
                    entry.Finish();
                }
            // Identical sprites must remain distinguishable even with hover-only names.
            if (nameHeight < 34 && entries.Exists(e => e.Disease.Length > 0))
            {
                cellHeight += 34 - nameHeight;
                nameHeight = 34;
                foreach (var tile in tiles)
                {
                    tile.Root.gameObject.SetActive(false);
                    Destroy(tile.Root.gameObject);
                }
                tiles.Clear();
            }
        }

        private void AddStock(VaultEntry entry)
        {
            if (!portIndices.TryGetValue(entry.Variant, out int index))
            {
                portIndices.Add(entry.Variant, entries.Count);
                entries.Add(HasStats ? entry : new VaultEntry(entry.Tag, entry.Kind, entry.Disease));
            }
            else if (HasStats)
            {
                // Replace a discovered but previously empty item without losing its draft.
                if (chosen == entries[index])
                    chosen = entry;
                entries[index] = entry;
            }
        }

        private void AddVariant(Tag key, VaultKind kind)
        {
            if (portIndices.ContainsKey(key))
                return;
            var (tag, disease) = VaultGerms.Split(key);
            if (disease == VaultGerms.Legacy || !VaultSolidPort.AcceptsKind(kind, tag))
                return;
            var entry = new VaultEntry(tag, kind, disease);
            entry.Finish();
            portIndices.Add(key, entries.Count);
            entries.Add(entry);
        }

        private void AddDiscovered()
        {
            var discovered = DiscoveredResources.Instance.GetDiscovered();
            if (knownDiscoveries == discovered.Count)
                return;
            knownDiscoveries = discovered.Count;
            foreach (var tag in discovered)
            {
                VaultKind kind;
                if (sensor != null)
                {
                    var element = ElementLoader.GetElement(tag);
                    kind = element != null && element.IsGas ? VaultKind.Gas :
                        element != null && element.IsLiquid ? VaultKind.Liquid : VaultKind.Solid;
                }
                else
                    kind = pipe == null ? solid.Kind : pipe.Kind;
                if (!VaultSolidPort.AcceptsKind(kind, tag))
                    continue;
                AddVariant(VaultGerms.Key(tag, ""), kind);
                if (solid != null && !solid.Output)
                    foreach (var key in solid.Variants(tag))
                        AddVariant(key, kind);
            }
        }

        private void LateUpdate()
        {
            if (vault == null || (!ReferenceEquals(link, null) && link == null))
            {
                Deactivate();
                return;
            }
            if (panel == null || !panel.gameObject.activeSelf) return;
            Fit(panel);
            if (TemperatureEditor && Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + 0.4f;
                UpdateSensorEditor();
            }
            // Never reorder a card between pointer down and click.
            if (grid != null && Time.unscaledTime >= nextRefresh && !Input.GetMouseButton(0))
            {
                ReadInventory();
                RefreshList(false);
            }
            if (networkMenu != null && (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)))
            {
                Vector2 mouse = KInputManager.GetMousePos();
                if (!RectTransformUtility.RectangleContainsScreenPoint(networkMenu, mouse) &&
                    !RectTransformUtility.RectangleContainsScreenPoint(networkField, mouse))
                    CloseNetworks();
            }
            if (sortMenu != null && sortMenu.gameObject.activeSelf && (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)))
            {
                Vector2 mouse = KInputManager.GetMousePos();
                if (!RectTransformUtility.RectangleContainsScreenPoint(sortMenu, mouse) &&
                    !RectTransformUtility.RectangleContainsScreenPoint(sortField, mouse))
                    sortMenu.gameObject.SetActive(false);
            }
        }

        private bool IsMarked(VaultEntry entry) => Transferring ? transfer.ContainsKey(entry) :
            Overview ? pinned.Contains(entry.Key) :
            sensor != null ? entry.Tag == sensorItem && entry.Kind == sensorKind && VaultGerms.Matches(sensorDisease, entry.Disease) :
            pipe != null ? pipe.IsSelected(entry.Tag, entry.Disease) : solid.Allows(entry.Variant);

        private bool Include(VaultEntry entry)
        {
            if (!entry.Matches(query))
                return false;
            if (category == 0)
                return true;
            if (Transferring)
                return category == tabs.Count - 1 ? IsMarked(entry) : (int)entry.Kind == category - 1;
            if (category == tabs.Count - 1)
                return entry.Available > 0;
            if (sensor != null)
                return (int)entry.Kind == category;
            if (category == tabs.Count - 2)
                return IsMarked(entry);
            return (int)entry.Kind == category - 1;
        }

        private void Refresh(bool reset = true)
        {
            for (int i = 0; i < tabs.Count; i++)
                tabs[i].color = i == category ? Selected : Inactive;
            sortLabel.text = sort == VaultSort.Name ? Text.SORT_NAME : sort == VaultSort.Type ? Text.SORT_TYPE : Text.SORT_QTY;
            for (int i = 0; i < sortMenu.childCount; i++)
                sortMenu.GetChild(i).GetComponent<Image>().color = i == (int)sort ? Selected : Inactive;
            if (Overview && !Transferring)
            {
                vault.Sort = sort;
                vault.Descending = descending;
            }
            direction.sprite = Icon(descending ? Glyph.Descending : Glyph.Ascending);
            RefreshList(reset);
        }

        private void RefreshList(bool reset)
        {
            if (Overview && !Transferring)
            {
                pinned.Clear();
                pinned.UnionWith(vault.Pins);
            }
            visible.Clear();
            int total = 0;
            foreach (var entry in entries)
            {
                if (Transferring && entry.Available <= 0 && !IsMarked(entry)) continue;
                total++;
                if (Include(entry)) visible.Add(entry);
            }
            visible.Sort((a, b) =>
            {
                int group = Overview ? pinned.Contains(b.Key).CompareTo(pinned.Contains(a.Key)) : 0;
                return group != 0 ? group : VaultEntry.Compare(a, b, sort, descending);
            });
            count.text = visible.Count + " / " + total;
            empty.gameObject.SetActive(visible.Count == 0);
            int lines = (visible.Count + columns - 1) / columns;
            grid.sizeDelta = new Vector2(grid.sizeDelta.x, Mathf.Max(0, lines * cellHeight - options.Gap));
            var bar = (RectTransform)grid.parent.Find("Scroll");
            float height = ((RectTransform)grid.parent).rect.height;
            bar.sizeDelta = new Vector2(4, grid.sizeDelta.y > height ? height * height / grid.sizeDelta.y : 0);
            if (reset)
                grid.anchoredPosition = Vector2.zero;
            else
                grid.anchoredPosition = Vector2.up * Mathf.Clamp(grid.anchoredPosition.y, 0, Mathf.Max(0, grid.sizeDelta.y - height));
            bar.anchoredPosition = Vector2.down * grid.anchoredPosition.y * height / Mathf.Max(height, grid.sizeDelta.y);
            for (int i = 0; i < visible.Count; i++)
            {
                if (tiles.Count <= i)
                    tiles.Add(new Tile(this, i));
                tiles[i].Show(visible[i], IsMarked(visible[i]), chosen == visible[i]);
            }
            for (int i = visible.Count; i < tiles.Count; i++)
                tiles[i].Root.gameObject.SetActive(false);
            if (Transferring) UpdateTransfer();
            if (sensor != null)
                UpdateSensorEditor();
            if (solid != null && chosen != null && !invalidAmount)
                UpdateEditor();
        }

        private void Pick(VaultEntry entry)
        {
            if (Transferring)
            {
                PickTransfer(entry);
                return;
            }
            if (pipe != null)
            {
                if (pipe.Output)
                {
                    pipe.ToggleOutput(entry.Tag, entry.Disease);
                    Refresh(false);
                }
                else
                {
                    pipe.SetMaterial(entry.Tag, entry.Disease);
                    Deactivate();
                }
                return;
            }
            if (sensor != null)
            {
                sensorKind = entry.Kind;
                sensorItem = entry.Tag;
                sensorDisease = entry.Disease;
            }
            else if (solid != null)
            {
                chosen = entry;
                invalidAmount = false;
                var rule = solid.Rule(entry.Variant);
                repeat = rule?.Repeat ?? false;
                amount.text = rule != null && rule.Batch > 0 ? rule.Batch.ToString("0.###") : "";
                editor.gameObject.SetActive(true);
            }
            else
            {
                if (!vault.Pins.Remove(entry.Key))
                    vault.Pins.Add(entry.Key);
                var hud = PinnedResourcesPanel.Instance.transform.parent.parent;
                hud.GetComponentInChildren<VaultPanel>(true)?.Render1000ms(0);
            }
            Refresh(false);
        }

        private void BuildEditor()
        {
            int offset = (options.WindowWidth - 872) / 2;
            editor = Box(panel, "Editor", 0, options.WindowHeight - 82, options.WindowWidth, 82);
            Round(Paint(editor, Bar), 8);
            selection = ui.Label(editor, "", 18, 8, 202, 32, 17, true);
            state = ui.Label(editor, "", 18, 40, 206, 28, 14, true);
            state.color = Gold;
            amount = ui.Field(Box(editor, "Amount", 234, 25, 106, FieldHeight), Text.QTY, TMP_InputField.ContentType.DecimalNumber, 9);
            amount.onValueChanged.AddListener(_ => invalidAmount = false);
            unit = ui.Label(editor, "", 342, 23, 50, 34);
            if (solid.Output)
            {
                ui.Button(editor, "Unlimited", Text.FREE, 402, 23, 106, 34, () => Save(true, -1));
                ui.Button(editor, "Limit", Text.LIMIT, 516, 23, 106, 34, () => Submit(false), true);
                ui.Button(editor, "Add", Text.PLUS, 630, 23, 106, 34, () => Submit(true));
            }
            else
            {
                mode = ui.Button(editor, "Mode", "", 402, 23, 150, 34, () =>
                {
                    repeat = !repeat;
                    UpdateEditor();
                }).GetComponent<Image>();
                ui.Button(editor, "Order", Text.ORDER, 562, 23, 174, 34, () => Submit(false), true);
            }
            stop = ui.Button(editor, "Stop", Text.STOP, 744, 23, 110, 34, () =>
                Save(false, solid.Rule(chosen.Variant)?.Left ?? -1));
            foreach (RectTransform control in editor)
                control.anchoredPosition += Vector2.right * offset;
            editor.gameObject.SetActive(false);
        }

        private void UpdateEditor()
        {
            var rule = solid.Rule(chosen.Variant);
            selection.text = chosen.Name;
            unit.text = chosen.Countable ? Text.UNIT : Text.KG;
            bool on = solid.Allows(chosen.Variant);
            stop.GetComponent<Button>().interactable = on;
            state.text = !on ? Text.VAULT_IDLE.ToString() :
                rule == null || rule.Left < 0 ? Text.FREE.ToString() :
                string.Format(Text.LEFT, chosen.Format(rule.Left));
            if (mode != null)
            {
                mode.color = repeat ? Selected : Slate;
                mode.GetComponentInChildren<TextMeshProUGUI>().text = repeat ? Text.REPEAT : Text.ONCE;
                if (!on)
                    state.text = string.Format(Text.LOCAL, chosen.Amount);
                else if (rule.Fetch == null && chosen.Quantity < rule.Left)
                    state.text += "  " + Text.WAIT;
            }
        }

        private void Submit(bool add)
        {
            float perUnit = FetchChore.GetMassPerUnit(chosen.Tag);
            if (!float.TryParse(amount.text, out float n) || !(n > 0) || float.IsInfinity(n) ||
                ((chosen.Countable || perUnit != 1f) && n != Mathf.Floor(n)) ||
                n * perUnit < PICKUPABLETUNING.MINIMUM_PICKABLE_AMOUNT)
            {
                invalidAmount = true;
                state.text = Text.INVALID;
                return;
            }
            if (add)
            {
                solid.Account();
                n += Mathf.Max(0, solid.Rule(chosen.Variant)?.Left ?? 0);
            }
            Save(true, n);
        }

        private void Save(bool enabled, float value)
        {
            solid.Configure(chosen.Variant, enabled, value, repeat);
            invalidAmount = false;
            Refresh(false);
        }

        private sealed class Tile
        {
            internal readonly RectTransform Root;
            private readonly Image icon, frame;
            private readonly TextMeshProUGUI name, value, temperature, germs;
            private VaultEntry current;
            private readonly VaultTerminal screen;

            internal Tile(VaultTerminal screen, int i)
            {
                this.screen = screen;
                var prefs = screen.options;
                int width = screen.cellWidth - prefs.Gap;
                Root = screen.ui.Button(screen.grid, "Item" + i, null, i % screen.columns * screen.cellWidth,
                    i / screen.columns * screen.cellHeight, width, screen.cellHeight - prefs.Gap,
                    () => screen.Pick(current));
                frame = Root.GetComponent<Image>();
                Round(frame, 6);
                int size = prefs.IconSize;
                icon = Paint(Box(Root, "Icon", (width - size) / 2, 4, size, size), Color.white);
                icon.preserveAspect = true;
                int y = size + 4;
                TextMeshProUGUI Line(int height, int font)
                {
                    var label = screen.ui.Label(Root, "", 2, y, width - 4, height, font);
                    y += height;
                    return label;
                }
                if (screen.nameHeight > 0)
                    name = Line(screen.nameHeight, 14);
                value = Line(prefs.AmountSize + 5, prefs.AmountSize);
                if (screen.HasStats && prefs.ShowTemp)
                    temperature = Line(17, 13);
                if (screen.HasStats && prefs.ShowGerms)
                    germs = Line(17, 13);
                // The game swaps live text without measuring it again. Leave room for more digits.
                var tip = VaultEntry.AttachTooltip(Root.gameObject, Tooltip);
                tip.SizingSetting = ToolTip.ToolTipSizeSetting.MaxWidthWrapContent;
                tip.WrapWidth = 220;
            }

            private string Tooltip()
            {
                string text = screen.HasStats ? current.Tooltip() :
                    current.Name + "\n" + string.Format(Text.LOCAL, current.DetailedAmount(current.Quantity));
                if (screen.Transferring) return text;
                if (screen.Overview)
                    return text + "\n" + (screen.IsMarked(current) ? Text.IS_PINNED : Text.NOT_PINNED);
                if (screen.pipe != null && screen.pipe.Output)
                    return text + "\n" + Text.OUTPUT_VARIANTS;
                if (screen.solid == null || !screen.IsMarked(current))
                    return text;
                var rule = screen.solid.Rule(current.Variant);
                if (rule == null || rule.Left < 0)
                    return text + "\n" + Text.FREE;
                if (!screen.solid.Output)
                    text += "\n" + (rule.Repeat ? Text.REPEAT : Text.ONCE);
                return text + "\n" + string.Format(Text.LEFT, current.DetailedAmount(rule.Left));
            }

            internal void Show(VaultEntry entry, bool marked, bool focused)
            {
                if (!Root.gameObject.activeSelf)
                    Root.gameObject.SetActive(true);
                if (current != entry)
                {
                    current = entry;
                    var sprite = Def.GetUISprite(entry.Tag);
                    icon.sprite = sprite.first;
                    icon.color = sprite.second;
                    if (name != null)
                        name.text = entry.CardName;
                }
                value.text = screen.Transferring ? screen.TransferAmount(entry) : entry.Amount;
                value.color = entry.Quantity > 0 ? Gold : Muted;
                if (temperature != null)
                    temperature.text = entry.Stats;
                if (germs != null)
                    germs.text = entry.GermCount;
                frame.color = focused ? Accent : marked ? Selected : Slate;
            }
        }
    }
}
