using System;
using System.Collections.Generic;
using KSerialization;

namespace Ovoni.Mods.RecipeStockControl
{
    internal enum StockState { Manual, Running, Full, Waiting, Low, Locked }

    [SerializationConfig(MemberSerialization.OptIn)]
    internal sealed class StockLimit
    {
        [Serialize] internal Tag Material;
        [Serialize] internal bool Start;
        [Serialize] internal bool Stop;
        [Serialize] internal bool Tons;
        [Serialize] internal bool Percent;
        [Serialize] internal float Below = 100;
        [Serialize] internal float Ratio = 80;
        [Serialize] internal float Target = 100;

        internal const float MaxMass = 1000000000;
        internal static bool IsMass(float value) => value >= 0 && value <= MaxMass;
        internal float Restart => Percent ? (float)((double)Target * Ratio / 100) : Below;
        internal StockLimit Copy() => (StockLimit)MemberwiseClone();
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    internal sealed class StockRule
    {
        [Serialize] internal string RecipeId;
        [Serialize] internal List<StockLimit> Products = new List<StockLimit>();
        [Serialize] internal List<StockLimit> Inputs = new List<StockLimit>();
        [Serialize] internal bool ControlProducts;
        [Serialize] internal bool Reserve;
        [Serialize] internal bool StartAll = true;
        [Serialize] internal bool StopAll;
        [Serialize] internal bool Demand;
        [Serialize] internal int ManualCount;
        internal StockState State;

        internal bool Enabled => ControlProducts || Reserve;

        internal StockRule Copy()
        {
            var copy = (StockRule)MemberwiseClone();
            copy.Products = Products.ConvertAll(row => row.Copy());
            copy.Inputs = Inputs.ConvertAll(row => row.Copy());
            return copy;
        }

        internal bool Valid()
        {
            if (Reserve && (!Inputs.Exists(row => row.Start) ||
                Inputs.Exists(row => row.Start && (!row.Material.IsValid || !StockLimit.IsMass(row.Below)))))
                return false;
            if (!ControlProducts) return true;
            bool hasStart = false, hasStop = false;
            foreach (StockLimit row in Products)
            {
                if ((row.Start || row.Stop) && !row.Material.IsValid) return false;
                if (row.Stop && !StockLimit.IsMass(row.Target)) return false;
                if (row.Start && !StockLimit.IsMass(row.Restart)) return false;
                if (row.Start && row.Percent && (!row.Stop || row.Ratio < 0 || row.Ratio > 100)) return false;
                hasStart |= row.Start;
                hasStop |= row.Stop;
            }
            return hasStart && hasStop;
        }

        // Demand is independent of ingredient availability. A temporary shortage must not
        // discard an outstanding order in the band between restart and stop.
        internal StockState Evaluate(Func<Tag, float> amount)
        {
            if (!Enabled) return StockState.Manual;
            if (!Valid()) return StockState.Locked;
            if (ControlProducts)
            {
                bool start = StartAll, stop = StopAll;
                foreach (StockLimit row in Products)
                {
                    if (!row.Start && !row.Stop) continue;
                    float stock = amount(row.Material);
                    if (row.Start)
                        start = StartAll ? start && stock < row.Restart : start || stock < row.Restart;
                    if (row.Stop)
                        stop = StopAll ? stop && stock >= row.Target : stop || stock >= row.Target;
                }
                if (stop) Demand = false;
                else if (start) Demand = true;
                if (!Demand) return stop ? StockState.Full : StockState.Waiting;
            }
            if (Reserve)
                foreach (StockLimit row in Inputs)
                    if (row.Start && amount(row.Material) <= row.Below)
                        return StockState.Low;
            return StockState.Running;
        }
    }
}
