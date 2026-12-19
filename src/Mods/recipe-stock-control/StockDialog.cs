using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Ovoni.Mods.RecipeStockControl.StockWidgets;

namespace Ovoni.Mods.RecipeStockControl
{
    public sealed class StockDialog : KScreen, IRender1000ms
    {
        private const int Width = 716;
        private const int Height = 516;
        private StockControl machine;
        private ComplexRecipe recipe;
        private StockRule draft;
        private RectTransform panel, controls, content;
        private TextMeshProUGUI status, intervalLabel;
        private int interval;
        private readonly List<(StockLimit row, TextMeshProUGUI label)> readings =
            new List<(StockLimit, TextMeshProUGUI)>();

        public override bool IsModal() => true;

        public override void OnKeyDown(KButtonEvent e)
        {
            if (e.TryConsume(Action.Escape)) Deactivate();
            e.Consumed = true;
        }

        internal static void Open(Transform parent, StockControl machine, ComplexRecipe recipe)
        {
            var root = Box(parent, "OvoniStockDialog", 0, 0, 0, 0);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.gameObject.AddComponent<Image>().color = new Color32(0, 0, 0, 155);
            var dialog = root.gameObject.AddComponent<StockDialog>();
            dialog.machine = machine;
            dialog.recipe = recipe;
            dialog.draft = machine.Draft(recipe);
            dialog.interval = StockMonitor.Instance.Interval;
            dialog.Build(root);
            dialog.Activate();
        }

        private void Build(RectTransform root)
        {
            panel = Box(root, "StockPanel", 0, 0, Width, Height);
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one * 0.5f;
            panel.localScale = Vector3.one * Mathf.Min(1, (root.rect.width - 20) / Width, (root.rect.height - 20) / Height);
            Background(panel, new Color32(35, 40, 56, 255));
            Background(Box(panel, "Header", 0, 0, Width, 56), new Color32(51, 59, 80, 255));
            Label(panel, StockText.TITLE, 20, 12, 130, 20, TextAlignmentOptions.MidlineLeft).color = Mint;
            Label(panel, recipe?.GetUIName(false) ?? machine.GetProperName(), 156, 12, 394, 18, TextAlignmentOptions.MidlineLeft);
            status = Label(panel, "", 555, 12, 140);
            Label(panel, StockText.SCAN, 18, 464, 100, 15).color = Muted;
            Button(panel, "Slower", "-", 120, 464, 32, () => ChangeInterval(-1));
            intervalLabel = Label(panel, "", 154, 464, 60);
            Button(panel, "Faster", "+", 216, 464, 32, () => ChangeInterval(1));
            ChangeInterval(0);
            Button(panel, "Reset", StockText.RESET, 360, 464, 100, ResetDraft);
            Button(panel, "Cancel", StockText.CANCEL, 472, 464, 100, Deactivate);
            Button(panel, "Apply", StockText.SAVE, 584, 464, 112, Apply, true);
            Draw();
        }

        private void ChangeInterval(int delta)
        {
            interval = Mathf.Clamp(interval + delta, 1, 60);
            intervalLabel.text = $"{interval} {StockText.SEC}";
        }

        private void ResetDraft()
        {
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

        private void Draw()
        {
            float offset = content == null ? 0 : content.anchoredPosition.y;
            if (controls != null)
            {
                controls.gameObject.SetActive(false);
                Destroy(controls.gameObject);
            }
            controls = Box(panel, "Controls", 0, 62, Width, 390);
            readings.Clear();
            var view = Box(controls, "View", 12, 0, Width - 24, 350);
            view.gameObject.AddComponent<Image>().color = Color.clear;
            view.gameObject.AddComponent<RectMask2D>();
            content = Box(view, "Rows", 0, 0, Width - 24, 0);
            var scroll = view.gameObject.AddComponent<KScrollRect>();
            scroll.viewport = view;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            int y = 6;
            if (draft.Products.Count > 0)
            {
                Switch("Products", StockText.PRODUCTS, draft.ControlProducts, y, () => draft.ControlProducts = !draft.ControlProducts);
                Label(content, StockText.START, 228, y, 124).color = Mint;
                Logic("StartLogic", 354, y, draft.StartAll, () => draft.StartAll = !draft.StartAll);
                Label(content, StockText.STOP, 438, y, 124).color = Orange;
                Logic("StopLogic", 564, y, draft.StopAll, () => draft.StopAll = !draft.StopAll);
                y += 40;
                var seen = new HashSet<Tag>();
                foreach (StockLimit row in draft.Products)
                {
                    ProductRow(row, y, seen.Add(row.Material));
                    y += 74;
                }
            }
            if (draft.Inputs.Count > 0)
            {
                y += 8;
                Switch("Reserve", StockText.INPUTS, draft.Reserve, y, () =>
                {
                    draft.Reserve = !draft.Reserve;
                    if (draft.Reserve && !draft.Inputs.Exists(r => r.Start)) draft.Inputs[0].Start = true;
                });
                if (draft.Reserve)
                {
                    Label(content, StockText.RESERVE, 228, y, 128).color = Mint;
                    Label(content, StockText.ALL, 354, y, 56).color = Muted;
                    y += 40;
                    foreach (StockLimit input in draft.Inputs)
                    {
                        var line = MaterialRow(input, y);
                        Threshold(line, input, true, true);
                        y += 74;
                    }
                }
                else y += 40;
            }
            content.sizeDelta = new Vector2(Width - 24, y);
            content.anchoredPosition = new Vector2(0, Mathf.Clamp(offset, 0, Mathf.Max(0, y - 350)));
            bool valid = draft.Valid();
            panel.Find("Apply").GetComponent<Button>().interactable = valid;
            if (!valid) Label(controls, StockText.ERROR, 16, 354, 684, 14).color = Orange;
            else if (draft.ControlProducts)
                Label(controls, StockText.WARNING, 16, 354, 684, 14).color = Muted;
            Render1000ms(0);
        }

        private void Switch(string name, string title, bool on, int y, System.Action click)
        {
            Label(content, title, 8, y, 116, 17, TextAlignmentOptions.MidlineLeft);
            Button(content, name, on ? StockText.ON : StockText.OFF, 132, y, 68, () => { click(); Draw(); }, on);
        }

        private void Logic(string name, int x, int y, bool all, System.Action click)
        {
            Button(content, name, all ? StockText.ALL : StockText.ANY, x, y, 56, () =>
            {
                click();
                draft.ControlProducts = true;
                Draw();
            }, all);
        }

        private RectTransform MaterialRow(StockLimit row, int y)
        {
            var line = Box(content, row.Material.Name, 4, y, Width - 32, 70);
            Background(line, new Color32(47, 54, 73, 255));
            var sprite = Def.GetUISprite(row.Material);
            var icon = Box(line, "Icon", 10, 17, 34, 34).gameObject.AddComponent<Image>();
            icon.sprite = sprite.first;
            icon.color = sprite.second;
            icon.preserveAspect = true;
            Label(line, row.Material.ProperNameStripLink(), 52, 4, 150, 16, TextAlignmentOptions.MidlineLeft);
            var stock = Label(line, "", 52, 31, 150, 14, TextAlignmentOptions.MidlineLeft);
            stock.color = Muted;
            readings.Add((row, stock));
            return line;
        }

        private void ProductRow(StockLimit row, int y, bool first)
        {
            var line = MaterialRow(row, y);
            Threshold(line, row, true, false);
            Threshold(line, row, false, false);
            Button(line, "Repeat", first ? "+" : "-", 642, 18, 32, () =>
            {
                if (first)
                {
                    var copy = row.Copy();
                    copy.Start = true;
                    copy.Stop = copy.Percent = false;
                    copy.Below = row.Restart;
                    draft.Products.Insert(draft.Products.IndexOf(row) + 1, copy);
                }
                else draft.Products.Remove(row);
                draft.ControlProducts = true;
                Draw();
            }, false, first ? StockText.ADD.ToString() : null);
        }

        private void Threshold(RectTransform line, StockLimit row, bool start, bool input)
        {
            int x = start ? 216 : 426;
            bool on = start ? row.Start : row.Stop;
            string sign = input ? ">" : start ? "<" : "≥";
            Button(line, start ? "Start" : "Stop", on ? sign : "+  " + sign, x, 7, on ? 32 : 182, () =>
            {
                if (start) row.Start = !row.Start;
                else
                {
                    row.Stop = !row.Stop;
                    if (!row.Stop && row.Percent) { row.Below = row.Restart; row.Percent = false; }
                }
                if (!input) draft.ControlProducts = true;
                Draw();
            }, on);
            if (!on) return;
            bool percent = start && row.Percent;
            float scale = row.Tons && !percent ? 1000 : 1;
            float value = percent ? row.Ratio : start ? row.Below : row.Target;
            Number(line, x + 36, value / scale, percent, row.Tons, start ? Mint : Orange, number =>
            {
                if (percent) row.Ratio = number;
                else if (start) row.Below = number * scale;
                else row.Target = number * scale;
            });
            bool relative = start && !input && row.Stop;
            Button(line, "Unit", percent ? StockText.RATIO : row.Tons ? StockText.TON : StockText.KG,
                x + 142, 7, 40, () =>
                {
                    if (relative) row.Percent = !row.Percent;
                    else row.Tons = !row.Tons;
                    Draw();
                }, percent, relative ? StockText.RELATIVE : StockText.UNIT);
        }

        public void Render1000ms(float dt)
        {
            if (machine == null) { Deactivate(); return; }
            var world = machine.GetMyWorld();
            if (world == null || world.worldInventory == null) return;
            foreach (var reading in readings)
            {
                float amount = StockMonitor.Instance.Amount(world, reading.row.Material);
                reading.label.text = GameUtil.GetFormattedMass(amount);
            }
            status.text = StockText.Badge(machine.Find(recipe)?.State ?? StockState.Manual);
        }
    }
}
