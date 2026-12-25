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
        internal StockLimit Copy() => (StockLimit)MemberwiseClone();
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    internal sealed class StockRule
    {
        [Serialize] internal string RecipeId;
        // Retain the original field names for saves with paired product rows.
        [Serialize] internal List<StockLimit> Products = new List<StockLimit>();
        [Serialize] internal StockCondition Start;
        [Serialize] internal StockCondition Stop;
        [Serialize] internal List<StockLimit> Inputs = new List<StockLimit>();
        [Serialize] internal bool ControlProducts;
        [Serialize] internal bool Reserve;
        [Serialize] internal bool StartAll = true;
        [Serialize] internal bool StopAll;
        [Serialize] internal bool Demand;
        [Serialize] internal int ManualCount;
        internal StockState State;

        internal bool Enabled => ControlProducts || Reserve;

        internal void Upgrade()
        {
            if (Start != null && Stop != null) return;
            Start = StockCondition.Group(StartAll);
            Stop = StockCondition.Group(StopAll);
            foreach (var row in Products)
            {
                int id = Stop.Children.Count + 1;
                if (row.Stop)
                    Stop.Children.Add(new StockCondition
                    {
                        Material = row.Material, Tons = row.Tons, Comparison = Comparison.AtLeast,
                        Value = row.Target, TargetId = id
                    });
                if (row.Start)
                    Start.Children.Add(new StockCondition
                    {
                        Material = row.Material, Tons = row.Tons, Comparison = Comparison.Below,
                        Value = row.Percent ? row.Ratio : row.Below, TargetId = row.Percent ? id : 0
                    });
            }
            Products.Clear();
        }

        internal StockRule Copy()
        {
            Upgrade();
            var copy = (StockRule)MemberwiseClone();
            copy.Start = Start.Copy();
            copy.Stop = Stop.Copy();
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
            Upgrade();
            return Start.Children != null && Stop.Children != null && Stop.Valid(null) && Start.Valid(Stop);
        }

        // Demand is independent of ingredient availability. A temporary shortage must not
        // discard an outstanding order in the band between restart and stop.
        internal StockState Evaluate(Func<Tag, float> amount)
        {
            if (!Enabled) return StockState.Manual;
            if (!Valid()) return StockState.Locked;
            if (ControlProducts)
            {
                bool stop = Stop.Matches(amount, null);
                if (stop) Demand = false;
                else if (!Demand && Start.Matches(amount, Stop)) Demand = true;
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
