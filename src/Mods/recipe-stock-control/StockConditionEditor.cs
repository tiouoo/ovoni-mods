using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Ovoni.UI.Widgets;

namespace Ovoni.Mods.RecipeStockControl
{
    public sealed partial class StockDialog
    {
        // Keep controls aligned at deeper levels. Numbered paths continue beyond the indentation.
        private const int Indent = 16, MaxIndent = 6;

        private void Changed(StockCondition reveal = null)
        {
            draft.ControlProducts = true;
            picking = null;
            Draw(reveal);
        }

        private void Add(StockCondition group, bool start, bool nested)
        {
            Tag material = materials.Find(tag => group.FindTarget(tag) == null);
            if (!material.IsValid) material = materials[0];
            var condition = new StockCondition
            {
                Material = material,
                Comparison = start ? Comparison.Below : Comparison.AtLeast,
                TargetId = start ? 0 : draft.Stop.MaxId() + 1
            };
            if (nested)
            {
                var subgroup = StockCondition.Group(!group.All);
                group.Children.Add(subgroup);
                group = subgroup;
            }
            group.Children.Add(condition);
            Changed(condition);
        }

        private void RemoveButton(RectTransform line, StockCondition parent, StockCondition node, bool start, int y)
        {
            Button(line, "Remove", StockText.REMOVE, (int)line.rect.width - 74, y, 66, () =>
            {
                if (!start) draft.Start.Detach(node);
                parent.Children.Remove(node);
                Changed();
            });
        }

        private int GroupRow(StockCondition group, StockCondition parent, bool start, string path,
            int depth, int y, StockCondition reveal, ref float offset)
        {
            int x = Mathf.Min(depth, MaxIndent) * Indent;
            string name = start ? "Start" : "Stop";
            var header = Box(content, name + path, x, y, RowWidth - x, 38);
            Round(Paint(header, Bar), 6);
            string title = parent == null ? (start ? StockText.START : StockText.STOP).ToString() :
                string.Format(StockText.GROUP, path);
            Color tint = start ? Mint : Gold;
            Label(header, title, 12, 4, 136, 17, TextAlignmentOptions.MidlineLeft).color = tint;
            Button(header, "Logic", group.All ? StockText.ALL : StockText.ANY, 154, 4, 104, () =>
            {
                group.All = !group.All;
                Changed();
            }, group.All);
            previews.Add((group, start, Label(header, "", 262, 4, Mathf.Min(98, RowWidth - x - 584), 14)));
            Button(header, "Add", StockText.ADD, RowWidth - x - 318, 4, 112, () => Add(group, start, false));
            Button(header, "Group", StockText.ADD_GROUP, RowWidth - x - 196, 4, 112, () => Add(group, start, true));
            if (parent != null) RemoveButton(header, parent, group, start, 4);
            y += 42;
            int top = y;
            int childX = Mathf.Min(depth + 1, MaxIndent) * Indent;
            for (int i = 0; i < group.Children.Count; i++)
            {
                var child = group.Children[i];
                string childPath = (parent == null ? "" : path + ".") + (i + 1);
                if (child.Children != null)
                    y = GroupRow(child, group, start, childPath, depth + 1, y, reveal, ref offset);
                else
                {
                    int rowTop = y;
                    y = ConditionRow(name + childPath, group, child, start, childX, y);
                    if (child == reveal)
                        offset = Mathf.Clamp(offset, Mathf.Min(rowTop, y - ViewHeight), rowTop);
                }
            }
            if (y > top && depth < MaxIndent)
                Paint(Box(content, "Guide", x + 7, top, 2, y - top - 4), tint).raycastTarget = false;
            return y + 4;
        }

        private int ConditionRow(string name, StockCondition parent, StockCondition node, bool start, int x, int y)
        {
            var line = MaterialRow(name, node.Material, x, y, materials.Count > 1);
            if (materials.Count > 1)
                Button(line, "Material", node.Material.ProperNameStripLink(), 52, 6, 170, () =>
                {
                    picking = picking == node ? null : node;
                    Draw(node);
                }, picking == node, StockText.MATERIAL);

            LocString comparison = node.Comparison switch
            {
                Comparison.Below => StockText.BELOW,
                Comparison.AtLeast => StockText.AT_LEAST,
                Comparison.Above => StockText.ABOVE,
                _ => StockText.AT_MOST
            };
            Button(line, "Comparison", comparison, 236, 7, 96, () =>
            {
                node.Comparison = node.Comparison == Comparison.AtMost ? Comparison.Below : node.Comparison + 1;
                Changed();
            }, false, StockText.COMPARE);
            var target = start ? draft.Stop.FindTarget(node.Material, node.TargetId) : null;
            bool percent = start && node.TargetId != 0;
            float scale = node.Tons && !percent ? 1000 : 1;
            Number(line, 340, node.Value / scale, percent, node.Tons, start ? Mint : Gold, value =>
            {
                node.Value = value * scale;
                RefreshPreview();
                // Keep the active slider alive for the rest of the drag.
                if (draft.ControlProducts) return;
                draft.ControlProducts = true;
                var toggle = content.Find("Products");
                toggle.GetComponent<Image>().color = Selected;
                toggle.GetComponentInChildren<TextMeshProUGUI>().text = StockText.ON;
                ValidateDraft();
            });
            Button(line, "Unit", percent ? StockText.RATIO : node.Tons ? StockText.TON : StockText.KG,
                450, 7, 48, () =>
                {
                    if (percent)
                    {
                        node.Value = target == null ? 100 : node.RelativeTo(target);
                        node.TargetId = 0;
                        node.Tons = false;
                    }
                    else if (node.Tons && target != null)
                    {
                        node.TargetId = target.TargetId;
                        node.Value = 80;
                    }
                    else node.Tons = !node.Tons;
                    Changed();
                }, percent, target != null ? StockText.RELATIVE : StockText.UNIT);
            if (percent && target != null)
            {
                var label = Label(line, "", 212, 37, 98, 13);
                label.color = Muted;
                targets.Add((target, label));
            }
            previews.Add((node, start, Label(line, "", 502, 7, Mathf.Min(108, RowWidth - x - 580), 14)));
            RemoveButton(line, parent, node, start, 19);
            y += 74;
            if (picking != node) return y;
            int columns = (RowWidth - x) / 176;
            for (int i = 0; i < materials.Count; i++)
            {
                Tag tag = materials[i];
                Button(content, name + "Choice" + i, tag.ProperNameStripLink(),
                    x + i % columns * 176, y + i / columns * 36, 170, () =>
                    {
                        if (tag != node.Material)
                        {
                            if (!start) draft.Start.Detach(node);
                            else if (percent && target != null) node.Detach(target);
                            node.Material = tag;
                        }
                        Changed(node);
                    }, tag == node.Material);
            }
            return y + (materials.Count + columns - 1) / columns * 36;
        }
    }
}
