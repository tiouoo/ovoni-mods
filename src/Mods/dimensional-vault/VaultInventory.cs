using System;
using System.Collections.Generic;
using KSerialization;

namespace Ovoni.Mods.DimensionalVault
{
    // These types and serialized field names are part of the save format. Keep them stable across releases.
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed partial class VaultInventory : KMonoBehaviour
    {
        [Serialize] private Dictionary<int, FluidStock> stocks = new Dictionary<int, FluidStock>();

        private readonly InletGroup gasInputs = new InletGroup();
        private readonly InletGroup liquidInputs = new InletGroup();

        internal InletGroup Inputs(ConduitType type) => type == ConduitType.Gas ? gasInputs : liquidInputs;

        internal FluidStock GetStock(SimHashes element)
        {
            int key = (int)element;
            if (!stocks.TryGetValue(key, out FluidStock stock))
            {
                stock = new FluidStock();
                stocks.Add(key, stock);
            }
            return stock;
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    internal sealed class FluidStock
    {
        // One conduit packet can carry only one disease. Reuse batches even after draining them.
        [Serialize] private List<FluidBatch> batches = new List<FluidBatch>();
        internal IReadOnlyList<FluidBatch> Batches => batches;
        private int nextBatch;
        internal readonly OutletGroup Outlets;

        public FluidStock()
        {
            Outlets = new OutletGroup(this);
        }

        internal double Mass
        {
            get
            {
                double total = 0;
                foreach (FluidBatch batch in batches)
                    total += batch.Mass;
                return total;
            }
        }

        internal FluidBatch GetBatch(string disease)
        {
            foreach (FluidBatch batch in batches)
                if (batch.Disease == disease)
                    return batch;

            FluidBatch added = new FluidBatch { Disease = disease };
            batches.Add(added);
            return added;
        }

        internal FluidBatch NextBatch(out byte diseaseIndex)
        {
            for (int i = 0; i < batches.Count; i++)
            {
                nextBatch %= batches.Count;
                FluidBatch batch = batches[nextBatch++];
                if (batch.Mass <= 0)
                    continue;
                if (batch.Germs == 0)
                {
                    diseaseIndex = byte.MaxValue;
                    return batch;
                }
                diseaseIndex = Db.Get().Diseases.GetIndex(new HashedString(batch.Disease));
                if (diseaseIndex != byte.MaxValue)
                    return batch;
            }
            diseaseIndex = byte.MaxValue;
            return null;
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    internal sealed class FluidBatch
    {
        [Serialize] internal string Disease;
        [Serialize] internal double Mass;
        [Serialize] internal double Temperature;
        [Serialize] internal long Germs;

        internal void Deposit(float mass, float temperature, int germs)
        {
            Temperature = (Temperature * Mass + temperature * (double)mass) / (Mass + mass);
            Mass += mass;
            Germs += germs;
        }

        internal float PacketMass(float capacity)
        {
            float amount = (float)Math.Min(Mass, capacity);
            // A double-to-float cast may round up. Leave the remainder for the next packet.
            return amount > Mass ? (float)(Mass * (1.0 - 1.0 / 16777216)) : amount;
        }

        internal float FlowMass()
        {
            // Offer a proportional slice if the full batch's germs cannot fit in AddElement's int.
            double limit = Germs > MaxPacketGerms ? Mass * MaxPacketGerms / Germs : Mass;
            return PacketMass((float)Math.Min(float.MaxValue, limit));
        }

        // Largest float below Int32.MaxValue. ConduitFlow scales the count using float arithmetic.
        private const int MaxPacketGerms = 2147483520;

        internal int PacketGerms(float mass)
        {
            return (int)Math.Min(MaxPacketGerms, Math.Round(Germs * Math.Min(1, mass / Mass)));
        }

        internal void Withdraw(float requested, float accepted, int packetGerms)
        {
            Mass -= accepted;
            Germs -= Math.Min(Germs, (int)(accepted / requested * packetGerms));
        }
    }
}
