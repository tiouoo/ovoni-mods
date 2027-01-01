using System.IO;
using ZoneType = ProcGen.SubWorld.ZoneType;

namespace Ovoni.Mods.EndlessGalaxy
{
    internal readonly struct ArchivedCell
    {
        internal readonly TerrainCell Material;
        internal readonly string Disease;
        internal readonly int Count;
        internal readonly byte Properties;
        internal readonly byte Visible;
        internal readonly byte Spawnable;
        internal readonly float Damage;
        internal readonly float Radiation;
        internal readonly int Light;
        internal readonly byte Exposure;
        internal readonly byte Strength;
        internal readonly byte Insulation;
        internal readonly ZoneType Zone;

        internal bool IsSolid => ElementLoader.elementTable[(int)Material.Element].IsSolid;

        internal ArchivedCell(int cell, float? radiation = null)
        {
            var element = Grid.Element[cell];
            if (element == null || element.idx != Grid.ElementIdx[cell])
                throw new InvalidDataException($"Unsynchronized element at {cell}.");
            if (BackwallManager.HasBackwall(cell)) throw new InvalidDataException($"Unsupported backwall at {cell}.");
            Material = new TerrainCell(element.id, Grid.Mass[cell], Grid.Temperature[cell]);
            byte index = Grid.DiseaseIdx[cell];
            if (index != byte.MaxValue && index >= Db.Get().Diseases.Count)
                throw new InvalidDataException($"Unknown disease at {cell}.");
            Disease = index == byte.MaxValue ? string.Empty : Db.Get().Diseases.resources[index].Id;
            Count = Grid.DiseaseCount[cell];
            Properties = Grid.Properties[cell];
            Visible = Grid.Visible[cell];
            Spawnable = Grid.Spawnable[cell];
            Damage = Grid.Damage[cell];
            Radiation = radiation ?? Grid.Radiation[cell];
            Light = Grid.LightCount[cell];
            Exposure = Grid.ExposedToSunlight[cell];
            Strength = Grid.StrengthInfo[cell];
            Insulation = Grid.Insulation[cell];
            Zone = World.Instance.zoneRenderData.worldZoneTypes[cell];
        }

        internal void Write(BinaryWriter writer)
        {
            writer.Write((int)Material.Element);
            writer.Write(Material.Mass);
            writer.Write(Material.Temperature);
            writer.Write(Disease);
            writer.Write(Count);
            writer.Write(Properties);
            writer.Write(Visible);
            writer.Write(Spawnable);
            writer.Write(Damage);
            writer.Write(Radiation);
            writer.Write(Light);
            writer.Write(Exposure);
            writer.Write(Strength);
            writer.Write(Insulation);
            writer.Write((int)Zone);
        }

        internal ArchivedCell(BinaryReader reader)
        {
            Material = new TerrainCell((SimHashes)reader.ReadInt32(), reader.ReadSingle(), reader.ReadSingle());
            Disease = reader.ReadString();
            Count = reader.ReadInt32();
            Properties = reader.ReadByte();
            Visible = reader.ReadByte();
            Spawnable = reader.ReadByte();
            Damage = reader.ReadSingle();
            Radiation = reader.ReadSingle();
            Light = reader.ReadInt32();
            Exposure = reader.ReadByte();
            Strength = reader.ReadByte();
            Insulation = reader.ReadByte();
            Zone = (ZoneType)reader.ReadInt32();
        }

        public override string ToString() =>
            $"{Material.Element} {Material.Mass:R}kg {Material.Temperature:R}K disease={Disease}/{Count} properties={Properties} " +
            $"visible={Visible} spawnable={Spawnable} damage={Damage:R} radiation={Radiation:R} light={Light} " +
            $"exposure={Exposure} strength={Strength} insulation={Insulation} zone={Zone}";

        internal void Validate(int index, ZoneType expectedZone)
        {
            if (!ElementLoader.elementTable.TryGetValue((int)Material.Element, out var element) || element == null ||
                element.disabled || element.id != Material.Element || element.idx >= ElementLoader.elements.Count ||
                ElementLoader.elements[element.idx] != element)
                throw new InvalidDataException($"Unavailable element {Material.Element} at local index {index}.");
            if (!(Material.Mass >= 0 && Material.Mass < float.PositiveInfinity &&
                Material.Temperature >= 0 && Material.Temperature <= 10000 && Damage >= 0 && Damage < float.PositiveInfinity &&
                Radiation >= Sim.MinRadiation && Radiation <= Sim.MaxRadiation) || Light < 0 || Zone != expectedZone ||
                (Material.Mass > 0 && (element.IsVacuum || Material.Temperature == 0)))
                throw new InvalidDataException($"Invalid planet cell at local index {index}.");
            if (Count < 0 || (Disease.Length == 0 ? Count != 0 : Db.Get().Diseases.GetIndex(new HashedString(Disease)) == byte.MaxValue))
                throw new InvalidDataException($"Invalid disease at local index {index}.");
        }
    }
}
