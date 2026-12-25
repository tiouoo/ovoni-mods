using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Ovoni.UI.Widgets;

namespace Ovoni.Mods.RecipeStockControl
{
    public sealed partial class StockDialog : KScreen, IRender1000ms
    {
        private const int Width = 790;
        private const int RowWidth = Width - 2 * Margin - 20;
        private const int ViewHeight = 436;
        private const int ControlsTop = HeaderHeight + 6;
        private const int Footer = ControlsTop + ViewHeight + 42;
        private const int Height = Footer + 36 + Margin;
        private StockControl machine;
        private ComplexRecipe recipe;
        private StockRule draft;
        private RectTransform panel, controls, content;
        private TextMeshProUGUI status, intervalLabel, hint;
        private readonly List<(StockCondition target, TextMeshProUGUI label)> targets = new();
        private readonly List<(StockCondition node, bool start, TextMeshProUGUI label)> previews = new();
        private readonly Dictionary<Tag, float> amounts = new();
        private int interval;
        private List<Tag> materials;
        private StockCondition picking;
        private readonly List<(Tag material, TextMeshProUGUI label)> readings = new();

        public override bool IsModal() => true;

        public override void OnKeyDown(KButtonEvent e)
        {
            if (e.TryConsume(Action.Escape))
            {
                if (picking == null) Deactivate();
                else { picking = null; Draw(); }
            }
            e.Consumed = true;
        }

        internal static void Open(Transform parent, StockControl machine, ComplexRecipe recipe)
        {
            var dialog = Dialog<StockDialog>(parent, "OvoniStockDialog");
            if (dialog == null)
                return;
            dialog.machine = machine;
            dialog.recipe = recipe;
            var defaults = machine.Defaults(recipe, out dialog.materials);
            dialog.draft = machine.Find(recipe)?.Copy() ?? defaults;
            dialog.interval = StockMonitor.Instance.Interval;
            dialog.Build();
            dialog.Activate();
        }

        private void Build()
        {
            ui = CreateWidgets();
            panel = ui.Window(transform, "StockPanel", StockText.TITLE, Width, Height, Deactivate, 138);
            const int recipeLeft = 174, statusWidth = 110;
            const int statusLeft = Width - CloseOffset - statusWidth - 6;
            ui.Label(panel, recipe?.GetUIName(false) ?? machine.GetProperName(), recipeLeft, 0,
                statusLeft - recipeLeft - 8, HeaderHeight, 18, true);
            status = ui.Label(panel, "", statusLeft, 0, statusWidth, HeaderHeight, 16);
            status.color = Mint;
            Label(panel, StockText.SCAN, Margin, Footer + 3, 100, 15).color = Muted;
            Button(panel, "Slower", "-", 120, Footer + 3, 32, () => ChangeInterval(-1));
            intervalLabel = Label(panel, "", 154, Footer + 3, 60);
            Button(panel, "Faster", "+", 216, Footer + 3, 32, () => ChangeInterval(1));
            ChangeInterval(0);
            ui.Button(panel, "Reset", StockText.RESET, Width - Margin - 336, Footer, 100, 36, ResetDraft);
            ui.Button(panel, "Cancel", StockText.CANCEL, Width - Margin - 224, Footer, 100, 36, Deactivate);
            ui.Button(panel, "Apply", StockText.SAVE, Width - Margin - 112, Footer, 112, 36, Apply, true);
            Draw();
        }

        private void ChangeInterval(int delta)
        {
            interval = Mathf.Clamp(interval + delta, 1, 60);
            intervalLabel.text = $"{interval} {StockText.SEC}";
        }

        private void ResetDraft()
        {
            picking = null;
            draft = machine.Defaults(recipe);
            interval = 2;
            ChangeInterval(0);
            Draw();
        }

        private void Apply()
        {
            if (machine == null || !draft.Valid()) return;
            StockMonitor.Instance.Interval = interval;
            machine.Apply(recipe, draft);
            Deactivate();
        }

        private void Draw(StockCondition reveal = null)
        {
            float offset = content == null ? 0 : content.anchoredPosition.y;
            if (controls != null)
            {
                controls.gameObject.SetActive(false);
                Destroy(controls.gameObject);
            }
            controls = Box(panel, "Controls", Margin, ControlsTop, Width - 2 * Margin, ViewHeight);
            readings.Clear();
            targets.Clear();
            previews.Clear();
            var view = Box(controls, "View", 0, 0, RowWidth, ViewHeight);
            Paint(view, Color.clear);
            view.gameObject.AddComponent<RectMask2D>();
            content = Box(view, "Rows", 0, 0, RowWidth, 0);
            var scroll = controls.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.inertia = false;
            scroll.scrollSensitivity = 60;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var track = Stretch(controls, "Scrollbar", RowWidth + 8);
            Round(Paint(track, InputColor), 6);
            var thumb = Paint(Stretch(Stretch(track, "Area", 2, 2, 2, 2), "Thumb"), Muted);
            Round(thumb, 4);
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = thumb.rectTransform;
            bar.targetGraphic = thumb;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            int y = 4;
            if (materials.Count > 0)
            {
                Switch("Products", StockText.PRODUCTS, draft.ControlProducts, y, () => draft.ControlProducts = !draft.ControlProducts);
                y += 42;
                y = GroupRow(draft.Start, null, true, "", 0, y, reveal, ref offset) + 10;
                y = GroupRow(draft.Stop, null, false, "", 0, y, reveal, ref offset) + 10;
            }
            if (draft.Inputs.Count > 0)
            {
                Switch("Reserve", StockText.INPUTS, draft.Reserve, y, () =>
                {
                    draft.Reserve = !draft.Reserve;
                    if (draft.Reserve && !draft.Inputs.Exists(r => r.Start)) draft.Inputs[0].Start = true;
                });
                if (draft.Reserve)
                {
                    Label(content, StockText.RESERVE, 228, y, 128).color = Mint;
                    Label(content, StockText.ALL, 360, y, 96).color = Muted;
                    y += 40;
                    foreach (StockLimit input in draft.Inputs)
                    {
                        ReserveRow(input, y);
                        y += 74;
                    }
                }
                else y += 40;
            }
            content.sizeDelta = new Vector2(RowWidth, y);
            content.anchoredPosition = new Vector2(0, Mathf.Clamp(offset, 0, Mathf.Max(0, y - ViewHeight)));
            hint = Label(controls, "", 0, ViewHeight + 5, RowWidth, 14);
            ValidateDraft();
            Render1000ms(0);
        }

        private void ValidateDraft()
        {
            bool valid = draft.Valid();
            panel.Find("Apply").GetComponent<Button>().interactable = valid;
            hint.text = !valid ? StockText.ERROR.ToString() : draft.ControlProducts ? StockText.WARNING.ToString() : "";
            hint.color = valid ? Muted : Gold;
        }

        private void Switch(string name, string title, bool on, int y, System.Action click)
        {
            Label(content, title, 8, y, 116, 17, TextAlignmentOptions.MidlineLeft);
            Button(content, name, on ? StockText.ON : StockText.OFF, 132, y, 68, () => { click(); Draw(); }, on);
        }

        private RectTransform MaterialRow(string name, Tag material, int x, int y, bool selectable)
        {
            var line = Box(content, name, x, y, RowWidth - x, 70);
            Round(Paint(line, Inactive), 6);
            var sprite = Def.GetUISprite(material);
            var icon = Box(line, "Icon", 10, 17, 34, 34).gameObject.AddComponent<Image>();
            icon.sprite = sprite.first;
            icon.color = sprite.second;
            icon.preserveAspect = true;
            if (!selectable)
                Label(line, material.ProperNameStripLink(), 52, 4, 170, 16, TextAlignmentOptions.MidlineLeft);
            var stock = Label(line, "", 56, 35, 170, 14, TextAlignmentOptions.MidlineLeft);
            stock.color = Muted;
            readings.Add((material, stock));
            return line;
        }

        private void ReserveRow(StockLimit input, int y)
        {
            var line = MaterialRow(input.Material.Name, input.Material, 0, y, false);
            Button(line, "Start", input.Start ? ">" : "+  >", 236, 7, input.Start ? 32 : 182, () =>
            {
                input.Start = !input.Start;
                Draw();
            }, input.Start);
            if (!input.Start) return;
            float scale = input.Tons ? 1000 : 1;
            Number(line, 272, input.Below / scale, false, input.Tons, Mint, number => input.Below = number * scale);
            Button(line, "Unit", input.Tons ? StockText.TON : StockText.KG, 378, 7, 40,
                () => { input.Tons = !input.Tons; Draw(); }, false, StockText.UNIT);
        }

        public void Render1000ms(float dt)
        {
            if (machine == null) { Deactivate(); return; }
            var world = machine.GetMyWorld();
            if (world == null || world.worldInventory == null) return;
            amounts.Clear();
            foreach (var reading in readings)
            {
                if (!amounts.TryGetValue(reading.material, out float amount))
                    amounts.Add(reading.material, amount = StockMonitor.Instance.Amount(world, reading.material));
                reading.label.text = GameUtil.GetFormattedMass(amount);
            }
            RefreshPreview();
            status.text = StockText.Badge(machine.Find(recipe)?.State ?? StockState.Manual);
        }

        // Preview the draft against one inventory snapshot without updating production demand.
        private void RefreshPreview()
        {
            foreach (var link in targets)
                link.label.text = string.Format(StockText.TARGET, Format(link.target.Value));
            float Amount(Tag tag) => amounts.TryGetValue(tag, out float value) ? value : 0;
            foreach (var preview in previews)
            {
                var stops = preview.start ? draft.Stop : null;
                bool valid = preview.node.Valid(stops);
                bool met = valid && preview.node.Matches(Amount, stops);
                preview.label.text = !valid ? StockText.INCOMPLETE : met ? StockText.MET : StockText.UNMET;
                preview.label.color = !valid ? Gold : met ? Mint : Muted;
            }
        }
    }
}
