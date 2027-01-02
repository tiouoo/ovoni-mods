using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using KSerialization;

namespace Ovoni.Mods.DimensionalVault
{
    // Existing station rules use plain prefab tags and cover every strain. New rules
    // use a private key, never passed to Assets or applied to a game object.
    internal static class VaultGerms
    {
        internal const string Legacy = "*";
        private static readonly Dictionary<(Tag, string), Tag> keys = new Dictionary<(Tag, string), Tag>();
        private static readonly Dictionary<Tag, (Tag, string)> parts = new Dictionary<Tag, (Tag, string)>();

        internal static Tag Key(Tag tag, string disease)
        {
            if (disease == Legacy)
                return tag;
            if (!keys.TryGetValue((tag, disease), out var key))
            {
                key = new Tag(tag.Name + "|" + disease);
                keys[(tag, disease)] = key;
                parts[key] = (tag, disease);
            }
            return key;
        }

        internal static (Tag Tag, string Disease) Split(Tag key)
        {
            if (parts.TryGetValue(key, out var pair))
                return pair;
            int separator = key.Name?.LastIndexOf('|') ?? -1;
            if (separator < 0)
                return (key, Legacy);
            return parts[key] = (new Tag(key.Name.Substring(0, separator)), key.Name.Substring(separator + 1));
        }

        internal static string Of(PrimaryElement item)
        {
            if (item.DiseaseCount <= 0)
                return "";
            byte index = item.DiseaseIdx;
            return index < Db.Get().Diseases.Count ? Db.Get().Diseases.resources[index].Id : "Unknown-" + index;
        }

        internal static Tag Key(Pickupable item) => Key(item.PrefabID(), Of(item.PrimaryElement));

        internal static bool Matches(string selected, string disease) => selected == Legacy || selected == disease;

        internal static Pickupable Take(Pickupable item, float mass)
        {
            var source = item.PrimaryElement;
            var packet = item.Take(mass);
            // The native splitter floors the germ count on small packets.
            if (packet != null && packet.PrimaryElement.DiseaseCount == 0 && source.DiseaseCount > 0)
            {
                packet.PrimaryElement.AddDisease(source.DiseaseIdx, 1, nameof(VaultPort));
                source.ModifyDiseaseCount(-1, nameof(VaultPort));
            }
            return packet;
        }

        internal static string Name(Tag tag, string disease)
        {
            string name = tag.ProperNameStripLink();
            if (string.IsNullOrEmpty(disease) || disease == Legacy)
                return name;
            byte index = Db.Get().Diseases.GetIndex(new HashedString(disease));
            string label = index == byte.MaxValue ? disease : Util.StripTextFormatting(GameUtil.GetFormattedDiseaseName(index));
            return name + "(" + label + ")";
        }
    }

    // These types and serialized field names are part of the save format. Keep them stable across releases.
    [SerializationConfig(MemberSerialization.OptIn)]
    internal sealed partial class VaultNetwork
    {
        [Serialize] internal Dictionary<int, FluidStock> stocks = new Dictionary<int, FluidStock>();

        private readonly InletGroup gasInputs = new InletGroup();
        private readonly InletGroup liquidInputs = new InletGroup();
        private readonly OutletGroup gasOutputs = new();
        private readonly OutletGroup liquidOutputs = new();

        internal InletGroup Inputs(ConduitType type) => type == ConduitType.Gas ? gasInputs : liquidInputs;
        internal OutletGroup Outputs(ConduitType type) => type == ConduitType.Gas ? gasOutputs : liquidOutputs;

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
                if (batch.Disease == disease) return batch;

            FluidBatch added = new FluidBatch { Disease = disease };
            batches.Add(added);
            return added;
        }

        // Once the last germ leaves, both the terminal and the next outlet must see
        // one clean temperature. Keep the empty strain slot for existing pins.
        internal void MergeCleanRemainder(FluidBatch batch)
        {
            if (batch.Germs != 0 || batch.Mass <= 0 || string.IsNullOrEmpty(batch.Disease)) return;
            GetBatch("").AddMass(batch.Mass, batch.Temperature);
            batch.Mass = 0;
        }

        [OnDeserialized]
        internal void RestoreBatches()
        {
            // Merging may append the first clean batch.
            for (int i = batches.Count - 1; i >= 0; i--) MergeCleanRemainder(batches[i]);
        }

        internal void Withdraw(FluidBatch batch, float mass, int germs)
        {
            batch.Mass -= mass;
            batch.Germs -= germs;
            if (germs > 0) MergeCleanRemainder(batch);
        }

        internal FluidBatch NextBatch(string filter, out byte diseaseIndex)
        {
            for (int i = 0; i < batches.Count; i++)
            {
                nextBatch %= batches.Count;
                FluidBatch batch = batches[nextBatch++];
                if (batch.Mass <= 0 || !VaultGerms.Matches(filter, batch.Strain))
                    continue;
                if (batch.TryDisease(out diseaseIndex))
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

        internal string Strain => Germs > 0 ? Disease : "";

        internal bool TryDisease(out byte index)
        {
            index = Germs == 0 ? byte.MaxValue : Db.Get().Diseases.GetIndex(new HashedString(Disease));
            return Germs == 0 || index != byte.MaxValue;
        }

        internal void Deposit(float mass, float temperature, int germs)
        {
            AddMass(mass, temperature);
            Germs += germs;
        }

        internal void AddMass(double mass, double temperature)
        {
            Temperature = (Temperature * Mass + temperature * mass) / (Mass + mass);
            Mass += mass;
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

        // Largest float below Int32.MaxValue.
        private const int MaxPacketGerms = 2147483520;

        internal int PacketGerms(float mass)
        {
            // A small split of contaminated stock must carry at least one of its germs.
            return Germs <= 0 ? 0 : (int)Math.Min(MaxPacketGerms,
                Math.Max(1, Math.Round(Germs * Math.Min(1, mass / Mass))));
        }
    }
}
