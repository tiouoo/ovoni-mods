using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using Packet = ConduitFlow.ConduitContents;

namespace Ovoni.Mods.EndlessGalaxy
{
    // ConduitFlow.GetContents includes the live temperature and germ count, but not the growth accumulator.
    internal readonly struct PipeContents
    {
        private static readonly AccessTools.FieldRef<ConduitFlow.SOAInfo, List<HandleVector<int>.Handle>> DiseaseHandles =
            AccessTools.FieldRefAccess<ConduitFlow.SOAInfo, List<HandleVector<int>.Handle>>("diseaseHandles");
        private static readonly AccessTools.FieldRef<ConduitFlow.SOAInfo, List<HandleVector<int>.Handle>> TemperatureHandles =
            AccessTools.FieldRefAccess<ConduitFlow.SOAInfo, List<HandleVector<int>.Handle>>("temperatureHandles");
        private static readonly AccessTools.FieldRef<ConduitFlow, float> Capacity =
            AccessTools.FieldRefAccess<ConduitFlow, float>("MaxMass");

        private readonly TerrainCell material;
        private readonly string disease;
        private readonly int count;
        private readonly SimHashes allocatedElement;
        private readonly float allocatedMass;
        private readonly float remainder;

        private byte DiseaseIndex => disease.Length == 0 ? byte.MaxValue : Db.Get().Diseases.GetIndex(new HashedString(disease));
        private Packet Value => new Packet(material.Element, material.Mass, material.Temperature, DiseaseIndex, count);

        internal PipeContents(ConduitFlow flow, int cell)
        {
            var value = flow.GetContents(cell);
            int slot = flow.GetConduit(cell).idx;
            var data = flow.soaInfo.GetDiseaseData(slot);
            if ((value.diseaseIdx != byte.MaxValue && value.diseaseIdx >= Db.Get().Diseases.Count) ||
                data.elemIdx >= ElementLoader.elements.Count || ElementLoader.elements[data.elemIdx] == null)
                throw new InvalidDataException($"Unknown pipe disease or element at {cell}.");
            material = new TerrainCell(value.element, value.mass, value.temperature);
            disease = value.diseaseIdx == byte.MaxValue ? string.Empty : Db.Get().Diseases.resources[value.diseaseIdx].Id;
            count = value.diseaseCount;
            allocatedElement = ElementLoader.elements[data.elemIdx].id;
            allocatedMass = data.mass;
            remainder = data.accumulatedError;
            Validate(flow.conduitType);
            if (!value.Equals(Value) || !data.temperatureHandle.IsValid() || !data.temperatureHandle.Equals(TemperatureHandles(flow.soaInfo)[slot]) ||
                (count > 0 && !data.growthInfo.Equals(Db.Get().Diseases[value.diseaseIdx].elemGrowthInfo[ElementLoader.GetElementIndex(value.element)])))
                throw new InvalidDataException($"Unsettled pipe packet at {cell}.");
        }

        internal void Write(BinaryWriter writer)
        {
            writer.Write((int)material.Element);
            writer.Write(material.Mass);
            writer.Write(material.Temperature);
            writer.Write(disease);
            writer.Write(count);
            writer.Write((int)allocatedElement);
            writer.Write(allocatedMass);
            writer.Write(remainder);
        }

        internal PipeContents(BinaryReader reader, ConduitType type)
        {
            material = new TerrainCell((SimHashes)reader.ReadInt32(), reader.ReadSingle(), reader.ReadSingle());
            disease = reader.ReadString();
            count = reader.ReadInt32();
            allocatedElement = (SimHashes)reader.ReadInt32();
            allocatedMass = reader.ReadSingle();
            remainder = reader.ReadSingle();
            Validate(type);
        }

        private void Validate(ConduitType type)
        {
            float limit = type == ConduitType.Liquid ? ConduitFlow.MAX_LIQUID_MASS : ConduitFlow.MAX_GAS_MASS;
            if (Capacity(Conduit.GetFlowManager(type)) != limit || !ValidPhase(type, material.Element, material.Mass, limit) ||
                !ValidPhase(type, allocatedElement, allocatedMass, limit) || !(remainder > -1f && remainder < 1f))
                throw new InvalidDataException("Invalid pipe contents or capacity.");
            var element = ElementLoader.elementTable[(int)material.Element];
            if (element.IsVacuum ? material.Temperature != 0 || count != 0 :
                !(material.Temperature > 0 && material.Temperature <= 10000 &&
                material.Temperature > element.lowTemp && material.Temperature < element.highTemp))
                throw new InvalidDataException("Invalid pipe temperature or empty packet.");
            byte index = DiseaseIndex;
            if (disease.Length == 0 ? count != 0 : count <= 0 || index == byte.MaxValue || Db.Get().Diseases.resources[index].Id != disease)
                throw new InvalidDataException("Invalid pipe disease.");
        }

        private static bool ValidPhase(ConduitType type, SimHashes hash, float mass, float limit)
        {
            if (!ElementLoader.elementTable.TryGetValue((int)hash, out var element) || element == null || element.id != hash ||
                element.disabled || element.idx >= ElementLoader.elements.Count || ElementLoader.elements[element.idx] != element) return false;
            if (hash == SimHashes.Vacuum) return element.IsVacuum && mass == 0;
            return mass > 0 && mass <= limit && (type == ConduitType.Liquid ? element.IsLiquid : element.IsGas);
        }

        internal void Extract(ConduitFlow flow, int cell)
        {
            // Conduit.OnCleanUp dumps any remaining packet into the world.
            var packet = Value;
            if (!flow.RemoveElement(cell, packet.mass).Equals(packet) || !flow.GetContents(cell).Equals(Packet.Empty))
                throw new InvalidDataException($"Could not empty pipe at {cell}.");
        }

        internal void Restore(ConduitFlow flow, int cell)
        {
            if (!flow.HasConduit(cell) || !flow.GetContents(cell).Equals(Packet.Empty))
                throw new InvalidDataException($"Unready pipe at {cell}.");
            flow.SetContents(cell, Value);
            int slot = flow.GetConduit(cell).idx;
            var data = flow.soaInfo.GetDiseaseData(slot);
            // A fill updates the contents but leaves the mass and element from the last allocation in Data.
            data.elemIdx = ElementLoader.GetElementIndex(allocatedElement);
            data.mass = allocatedMass;
            data.accumulatedError = remainder;
            SetGrowth(flow, slot, data);
        }

        internal static void SetGrowth(ConduitFlow flow, int slot, ConduitDiseaseManager.Data data)
        {
            var table = flow.soaInfo;
            var current = table.GetDiseaseData(slot);
            data.temperatureHandle = TemperatureHandles(table)[slot];
            if (!current.temperatureHandle.Equals(data.temperatureHandle) || data.diseaseIdx != current.diseaseIdx ||
                current.diseaseCount != data.diseaseCount) throw new InvalidDataException("Changed pipe disease owner.");
            if (!data.Equals(current)) Game.Instance.conduitDiseaseManager.SetData(DiseaseHandles(table)[slot], data);
        }
    }
}
