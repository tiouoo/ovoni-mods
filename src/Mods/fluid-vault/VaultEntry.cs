using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Ovoni.Mods.FluidVault
{
    public sealed partial class VaultInventory
    {
        // Both screens read the same per-save view. No UI work runs in the pipe callbacks.
        private readonly List<VaultEntry> entries = new List<VaultEntry>();
        private readonly Dictionary<int, VaultEntry> known = new Dictionary<int, VaultEntry>();
        private float refreshAfter;

        internal List<VaultEntry> GetEntries(bool force = false)
        {
            float now = Time.unscaledTime;
            if (!force && now < refreshAfter)
                return entries;
            refreshAfter = now + 0.8f;
            bool sort = false;
            foreach (KeyValuePair<int, FluidStock> pair in stocks)
            {
                // An outlet selection creates an empty stock. Only a deposit creates a persistent batch.
                if (pair.Value.Batches.Count == 0)
                    continue;
                if (!known.TryGetValue(pair.Key, out VaultEntry entry))
                {
                    Element element = ElementLoader.FindElementByHash((SimHashes)pair.Key);
                    if (element == null || element.disabled || (!element.IsLiquid && !element.IsGas))
                        continue;
                    entry = new VaultEntry(element, pair.Value);
                    known.Add(pair.Key, entry);
                    entries.Add(entry);
                    sort = true;
                }
                sort |= entry.Update();
            }
            if (sort)
                entries.Sort(VaultEntry.Compare);
            return entries;
        }
    }

    internal sealed class VaultEntry
    {
        private readonly FluidStock stock;
        internal readonly Element Element;
        internal readonly string Name;
        internal double Mass { get; private set; } = -1;
        private float temperature;
        private long germs;
        private string tooltip;
        internal string Amount { get; private set; }
        internal string Stats { get; private set; }

        internal VaultEntry(Element element, FluidStock stock)
        {
            Element = element;
            Name = element.tag.ProperNameStripLink();
            this.stock = stock;
        }

        internal static int Compare(VaultEntry a, VaultEntry b)
        {
            int order = b.Mass.CompareTo(a.Mass);
            return order != 0 ? order : ((int)a.Element.id).CompareTo((int)b.Element.id);
        }

        internal bool Matches(Filterable.ElementState state) => state == Filterable.ElementState.None ||
            (state == Filterable.ElementState.Gas ? Element.IsGas : Element.IsLiquid);

        internal bool Update()
        {
            double mass = 0, weighted = 0;
            long count = 0;
            var batches = stock.Batches;
            for (int i = 0; i < batches.Count; i++)
            {
                FluidBatch batch = batches[i];
                if (batch.Mass <= 0)
                    continue;
                mass += batch.Mass;
                weighted += batch.Mass * batch.Temperature;
                count += batch.Germs;
            }
            bool changed = mass != Mass;
            if (changed)
                Amount = GameUtil.GetFormattedMass((float)mass);
            float average = mass > 0 ? (float)(weighted / mass) : 0;
            if (Stats == null || average != temperature || count != germs || (Mass > 0) != (mass > 0))
                Stats = mass > 0 ? string.Format(VaultStrings.BUILDINGS.VAULT_STATS,
                    GameUtil.GetFormattedTemperature(average), count) : VaultStrings.BUILDINGS.VAULT_WAIT.ToString();
            Mass = mass;
            temperature = average;
            germs = count;
            tooltip = null;
            return changed;
        }

        internal string Tooltip()
        {
            if (tooltip != null)
                return tooltip;
            if (Mass <= 0)
                return tooltip = $"{Name}  {Amount}\n{VaultStrings.BUILDINGS.VAULT_WAIT}";
            var text = new StringBuilder(string.Format(VaultStrings.BUILDINGS.VAULT_DETAILS,
                Name, Amount, GameUtil.GetFormattedTemperature(temperature), germs));
            foreach (FluidBatch batch in stock.Batches)
            {
                if (batch.Mass <= 0 || batch.Germs == 0)
                    continue;
                byte index = Db.Get().Diseases.GetIndex(new HashedString(batch.Disease));
                string disease = index == byte.MaxValue ? batch.Disease : GameUtil.GetFormattedDiseaseName(index);
                text.AppendFormat("\n  {0}  {1:N0}", disease, batch.Germs);
            }
            return tooltip = text.ToString();
        }

        internal static void AttachTooltip(GameObject go, Func<string> getText)
        {
            ToolTip tip = go.AddOrGet<ToolTip>();
            tip.enabled = true;
            tip.OnToolTip = getText;
            tip.refreshWhileHovering = true;
            tip.toolTipPosition = ToolTip.TooltipPosition.Custom;
            tip.tooltipPivot = new Vector2(1, 0.5f);
            tip.parentPositionAnchor = new Vector2(0, 0.5f);
            tip.tooltipPositionOffset = new Vector2(-8, 0);
        }
    }
}
