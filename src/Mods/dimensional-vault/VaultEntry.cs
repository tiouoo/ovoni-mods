using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using KSerialization;
using UnityEngine;
using Text = Ovoni.Mods.DimensionalVault.VaultStrings.BUILDINGS;

namespace Ovoni.Mods.DimensionalVault
{
    internal enum VaultKind { Energy, Solid, Liquid, Gas, Radbolts }
    internal enum VaultSort { Amount, Name, Type }

    internal sealed partial class VaultNetwork
    {
        [Serialize] internal VaultSort Sort;
        [Serialize] internal bool Descending = true;
        [Serialize] internal List<string> Pins = new List<string>();
        [Serialize] internal bool pinsByStrain;
        [Serialize] internal List<Tag> seenSolids = new List<Tag>();
        private readonly List<VaultEntry> entries = new List<VaultEntry>();
        private readonly Dictionary<Tag, VaultEntry> byVariant = new Dictionary<Tag, VaultEntry>();
        private readonly VaultEntry power = new VaultEntry();
        private VaultEntry particles;
        private float refreshAfter;

        internal List<VaultEntry> GetEntries(bool force = false)
        {
            float now = Time.unscaledTime;
            if (!force && entries.Count != 0 && now < refreshAfter)
                return entries;
            refreshAfter = now + 0.8f;
            if (entries.Count == 0)
            {
                entries.Add(power);
                if (VaultInventory.RadiationEnabled || Radbolts > 0)
                {
                    particles = new VaultEntry(RadboltCollectorConfig.ID, VaultKind.Radbolts);
                    entries.Add(particles);
                }
                for (int i = 0; i < seenSolids.Count; i++)
                {
                    var (tag, disease) = VaultGerms.Split(seenSolids[i]);
                    if (Assets.TryGetPrefab(tag) != null)
                        Entry(tag, VaultKind.Solid, disease == VaultGerms.Legacy ? "" : disease);
                }
            }
            power.UpdateBalance(Joules);
            particles?.UpdateBalance(Radbolts);
            foreach (var entry in byVariant.Values)
                entry.Reset();
            foreach (var pair in stocks)
            {
                var element = ElementLoader.FindElementByHash((SimHashes)pair.Key);
                if (element == null || element.disabled || (!element.IsLiquid && !element.IsGas))
                    continue;
                var kind = element.IsGas ? VaultKind.Gas : VaultKind.Liquid;
                foreach (var batch in pair.Value.Batches)
                {
                    var entry = Entry(element.tag, kind, batch.Disease);
                    if (batch.Mass <= 0)
                        continue;
                    if (batch.Strain != batch.Disease)
                        entry = Entry(element.tag, kind, batch.Strain);
                    entry.Add(batch.Mass, batch.Mass, batch.Temperature, batch.Germs);
                }
            }
            Count(Reserve);
            foreach (var port in Ports)
                if (port.Output)
                    Count(port.Store, port.Kind);
            foreach (var entry in byVariant.Values)
                entry.Finish();
            if (!pinsByStrain)
            {
                // Expand old whole-material pins once, preserving the sidebar order.
                for (int i = Pins.Count - 1; i >= 0; i--)
                {
                    string prefix = Pins[i] + "/";
                    var variants = entries.FindAll(e => e.Quantity > 0 && e.Key.StartsWith(prefix, StringComparison.Ordinal));
                    if (variants.Count == 0)
                        continue;
                    bool keep = entries.Exists(e => e.Key == Pins[i] && e.Quantity > 0);
                    if (!keep)
                        Pins.RemoveAt(i);
                    Pins.InsertRange(keep ? i + 1 : i, variants.ConvertAll(e => e.Key));
                }
                pinsByStrain = true;
            }
            return entries;
        }

        internal void NoticeSolid(Tag tag, string disease)
        {
            var key = disease.Length == 0 ? tag : VaultGerms.Key(tag, disease);
            if (!seenSolids.Contains(key))
                seenSolids.Add(key);
        }

        private VaultEntry Entry(Tag tag, VaultKind kind, string disease)
        {
            Tag key = VaultGerms.Key(tag, disease);
            if (!byVariant.TryGetValue(key, out var entry))
            {
                entry = new VaultEntry(tag, kind, disease);
                byVariant.Add(key, entry);
                entries.Add(entry);
                if (kind == VaultKind.Solid)
                    NoticeSolid(tag, disease);
            }
            return entry;
        }

        private void Count(Storage store, VaultKind kind = VaultKind.Solid)
        {
            foreach (var item in store.items)
            {
                if (item == null || (store == Reserve && !Owns(item)))
                    continue;
                var element = item.GetComponent<PrimaryElement>();
                var entry = Entry(item.PrefabID(), kind, VaultGerms.Of(element));
                double units = kind == VaultKind.Solid ? element.Units : element.Mass;
                if (store != Reserve || !CanTransfer(item.GetComponent<Pickupable>()))
                {
                    entry.AddPending(units, element.DiseaseCount);
                    continue;
                }
                entry.Add(units, element.Mass, element.Temperature, element.DiseaseCount);
                var food = item.GetSMI<Rottable.Instance>();
                if (food != null)
                    entry.Freshness(food.RotConstitutionPercentage);
            }
        }

        internal IEnumerable<VaultEntry> Pinned()
        {
            if (Pins.Count == 0)
                yield break;
            GetEntries();
            foreach (string key in Pins)
            {
                var entry = entries.Find(e => e.Key == key);
                if (entry != null)
                    yield return entry;
            }
        }

        internal void MovePin(string from, string to)
        {
            int index = Pins.IndexOf(to);
            if (index >= 0 && Pins.Remove(from))
                Pins.Insert(index, from);
        }
    }

    internal sealed class VaultEntry
    {
        private static readonly Dictionary<char, string> pinyin = LoadPinyin();
        internal readonly Tag Tag;
        internal readonly VaultKind Kind;
        internal readonly string Key, Name, CardName, Disease;
        internal readonly Tag Variant;
        private readonly string search, category;
        internal double Available { get; private set; }
        internal double Pending { get; private set; }
        internal double Quantity => Available + Pending;
        internal string Amount { get; private set; }
        internal string Stats { get; private set; }
        private double mass, weighted;
        private float best, worst = 1;
        private bool food;
        private long germs;
        internal string GermCount => Kind is not (VaultKind.Energy or VaultKind.Radbolts) && Quantity > 0 ? string.Format(Text.GERMS, germs) : "";
        private string tooltip;
        internal bool Countable => Kind == VaultKind.Solid && Assets.IsTagCountable(Tag);

        internal VaultEntry() : this(PowerOutConfig.ID, VaultKind.Energy) { }

        internal VaultEntry(Tag tag, VaultKind kind, string disease = "")
        {
            Tag = tag;
            Kind = kind;
            Disease = disease;
            Variant = VaultGerms.Key(tag, disease);
            Key = kind + "/" + tag.Name + (disease.Length == 0 ? "" : "/" + disease);
            Name = kind switch
            {
                VaultKind.Energy => Text.POWER.ToString(),
                VaultKind.Radbolts => Text.RADBOLTS.ToString(),
                _ => VaultGerms.Name(tag, disease)
            };
            CardName = disease.Length == 0 ? Name : Name.Insert(Name.LastIndexOf('('), "\n");
            if (kind == VaultKind.Solid)
            {
                var prefab = Assets.TryGetPrefab(tag);
                if (prefab != null)
                    category = DiscoveredResources.GetCategoryForEntity(prefab.GetComponent<KPrefabID>()).Name;
            }
            var full = new StringBuilder();
            var initials = new StringBuilder();
            foreach (char c in Name)
            {
                if (!pinyin.TryGetValue(c, out var syllable))
                    syllable = c.ToString();
                full.Append(syllable);
                initials.Append(syllable[0]);
            }
            search = (Name + "|" + tag.Name + "|" + full + "|" + initials).ToLowerInvariant();
        }

        private static Dictionary<char, string> LoadPinyin()
        {
            var map = new Dictionary<char, string>();
            using (var file = new StreamReader(typeof(VaultEntry).Assembly.GetManifestResourceStream("Vault.Pinyin")))
            {
                string line;
                while ((line = file.ReadLine()) != null)
                {
                    int split = line.IndexOf(' ');
                    var syllable = line.Substring(0, split);
                    for (int i = split + 1; i < line.Length; i++)
                        map[line[i]] = syllable;
                }
            }
            map['纤'] = "xian";
            map['重'] = "zhong";
            map['长'] = "chang";
            map['绿'] = "lv";
            return map;
        }

        internal bool Matches(string query) => search.Contains(query);

        // Category tabs use the enum order independently of the terminal's type sort.
        private int TypeRank => Kind switch
        {
            VaultKind.Energy => 4,
            VaultKind.Radbolts => 3,
            VaultKind.Liquid => 2,
            VaultKind.Gas => 1,
            _ => 0
        };

        internal static int Compare(VaultEntry a, VaultEntry b, VaultSort sort, bool descending)
        {
            int result = sort == VaultSort.Amount ? a.Quantity.CompareTo(b.Quantity) :
                sort == VaultSort.Type ? a.TypeRank.CompareTo(b.TypeRank) : 0;
            if (result == 0 && sort == VaultSort.Type)
                result = string.CompareOrdinal(a.category, b.category);
            if (result == 0)
                result = string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
            if (result == 0)
                result = string.CompareOrdinal(a.Key, b.Key);
            return descending ? -result : result;
        }

        internal void Reset()
        {
            Available = Pending = mass = weighted = 0;
            best = 0;
            worst = 1;
            food = false;
            germs = 0;
            tooltip = null;
        }

        internal void AddPending(double units, long count)
        {
            Pending += units;
            germs += count;
        }

        internal void Add(double amount, double weight, double temperature, long count)
        {
            Available += amount;
            mass += weight;
            weighted += weight * temperature;
            germs += count;
        }

        internal void Freshness(float value)
        {
            food = true;
            worst = Mathf.Min(worst, value);
            best = Mathf.Max(best, value);
        }

        internal void UpdateBalance(double value)
        {
            Available = value;
            Amount = Kind == VaultKind.Radbolts ? VaultInventory.FormatRadbolts(value) :
                GameUtil.GetFormattedJoules((float)value);
            Stats = string.Empty;
            tooltip = null;
        }

        internal string Format(float value) => Countable ? GameUtil.GetFormattedUnits(value) :
            GameUtil.GetFormattedMass(value);

        internal string DetailedAmount(double value)
        {
            if (Kind == VaultKind.Energy)
                return $"{value:N3} {Text.JOULES}";
            if (Kind == VaultKind.Radbolts)
                return $"{value:N6} {Text.UNIT}";
            return Countable ? $"{value:#,0.######} {Text.UNIT}" : $"{value:N6} {Text.KG}";
        }

        internal void Finish()
        {
            Amount = Format((float)Quantity);
            Stats = mass > 0 ? GameUtil.GetFormattedTemperature((float)(weighted / mass)) : "–";
        }

        internal string Tooltip()
        {
            if (tooltip != null)
                return tooltip;
            if (Kind is VaultKind.Energy or VaultKind.Radbolts)
                return tooltip = Name + "  " + DetailedAmount(Quantity);
            if (Quantity <= 0)
                return tooltip = Name + "\n" + Text.VAULT_WAIT;
            var text = new StringBuilder(string.Format(Text.VAULT_DETAILS, Name, DetailedAmount(Quantity), Stats, germs));
            if (Pending > 0)
                text.Append("\n").AppendFormat(Text.STOCK_SPLIT, DetailedAmount(Available), DetailedAmount(Pending));
            if (food)
                text.Append("\n").AppendFormat(Text.FRESH, worst, best);
            return tooltip = text.ToString();
        }

        internal static ToolTip AttachTooltip(GameObject go, Func<string> getText)
        {
            ToolTip tip = go.AddOrGet<ToolTip>();
            tip.enabled = true;
            tip.OnToolTip = getText;
            tip.refreshWhileHovering = true;
            tip.toolTipPosition = ToolTip.TooltipPosition.Custom;
            tip.tooltipPivot = new Vector2(1, 0.5f);
            tip.parentPositionAnchor = new Vector2(0, 0.5f);
            tip.tooltipPositionOffset = new Vector2(-8, 0);
            return tip;
        }
    }
}
