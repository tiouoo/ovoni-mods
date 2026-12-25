using System;
using System.Collections.Generic;
using KSerialization;

namespace Ovoni.Mods.RecipeStockControl
{
    internal enum Comparison { Below, AtLeast, Above, AtMost }

    [SerializationConfig(MemberSerialization.OptIn)]
    internal sealed class StockCondition
    {
        // A null list denotes a threshold. An empty group is an unfinished draft.
        [Serialize] internal List<StockCondition> Children;
        [Serialize] internal bool All;
        [Serialize] internal Tag Material;
        [Serialize] internal Comparison Comparison;
        [Serialize] internal float Value = 100;
        [Serialize] internal bool Tons;
        // Stop thresholds have unique IDs. A percentage start references one of them,
        // even when the same material appears in several different groups.
        [Serialize] internal int TargetId;

        internal static StockCondition Group(bool all) => new StockCondition
        {
            All = all, Children = new List<StockCondition>()
        };

        internal StockCondition Copy()
        {
            var copy = (StockCondition)MemberwiseClone();
            copy.Children = Children?.ConvertAll(child => child.Copy());
            return copy;
        }

        internal StockCondition FindTarget(Tag material, int id = 0)
        {
            if (Children == null)
                return Material == material && (id == 0 || TargetId == id) ? this : null;
            foreach (var child in Children)
            {
                var match = child.FindTarget(material, id);
                if (match != null) return match;
            }
            return null;
        }

        internal int MaxId()
        {
            if (Children == null) return TargetId;
            int max = 0;
            foreach (var child in Children) max = Math.Max(max, child.MaxId());
            return max;
        }

        // Preserve the absolute threshold when the linked stop is removed or reassigned.
        internal void Detach(StockCondition removed)
        {
            if (Children != null)
            {
                foreach (var child in Children) child.Detach(removed);
            }
            else if (TargetId != 0 && removed.FindTarget(Material, TargetId) is StockCondition target)
            {
                Value = RelativeTo(target);
                TargetId = 0;
            }
        }

        internal float RelativeTo(StockCondition target) => (float)((double)target.Value * Value / 100);

        internal bool Valid(StockCondition stops)
        {
            if (Children != null)
            {
                if (Children.Count == 0) return false;
                foreach (var child in Children)
                    if (child == null || !child.Valid(stops)) return false;
                return true;
            }
            if (!Material.IsValid || !StockLimit.IsMass(Value) ||
                Comparison < Comparison.Below || Comparison > Comparison.AtMost) return false;
            return stops == null || TargetId == 0 || (Value <= 100 && stops.FindTarget(Material, TargetId) != null);
        }

        internal bool Matches(Func<Tag, float> amount, StockCondition stops)
        {
            if (Children != null)
            {
                foreach (var child in Children)
                    if (child.Matches(amount, stops) != All) return !All;
                return All;
            }
            float threshold = stops != null && TargetId != 0 ? RelativeTo(stops.FindTarget(Material, TargetId)) : Value;
            float stock = amount(Material);
            switch (Comparison)
            {
                case Comparison.Below: return stock < threshold;
                case Comparison.AtLeast: return stock >= threshold;
                case Comparison.Above: return stock > threshold;
                case Comparison.AtMost: return stock <= threshold;
                default: return false;
            }
        }
    }
}
