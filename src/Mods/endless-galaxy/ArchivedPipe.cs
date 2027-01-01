using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Links = UtilityConnections;

namespace Ovoni.Mods.EndlessGalaxy
{
    internal sealed class ArchivedPipe
    {
        internal readonly int Id;
        internal readonly int Index;
        internal readonly ConduitType Type;
        private readonly Links links;
        private readonly bool alerts;
        private readonly TerrainCell construction;
        private readonly int priority;
        private readonly double age;
        private readonly PipeContents contents;

        internal ArchivedPipe(WorldContainer world, Conduit pipe)
        {
            if (pipe == null || !pipe.isSpawned || !pipe.isActiveAndEnabled || !world.ContainsPoint(pipe.transform.position))
                throw new InvalidDataException("Unregistered pipe.");
            Type = pipe.type;
            alerts = PipeSupport.CheckComponents(pipe.gameObject);
            var prefab = PipeSupport.Prefab(Type, alerts);
            PipeSupport.Check(world, pipe, prefab);
            Id = pipe.GetComponent<KPrefabID>().InstanceID;
            var xy = Grid.CellToXY(pipe.Cell);
            Index = (xy.y - world.WorldOffset.y) * LocalTerrain.Width + xy.x - world.WorldOffset.x;
            links = pipe.GetComponent<KAnimGraphTileVisualizer>().Connections;
            var element = pipe.GetComponent<PrimaryElement>();
            construction = new TerrainCell(element.ElementID, element.Mass, element.Temperature);
            var setting = pipe.GetComponent<Prioritizable>().GetMasterPriority();
            if (setting.priority_class != PriorityScreen.PriorityClass.basic) throw new InvalidDataException("Unsupported pipe priority.");
            priority = setting.priority_value;
            float now = GameClock.Instance.GetTime();
            age = (double)now - pipe.GetComponent<BuildingComplete>().creationTime;
            contents = new PipeContents(pipe.GetFlowManager(), pipe.Cell);
            Validate(prefab, now);
        }

        internal void Write(BinaryWriter writer)
        {
            writer.Write(Id);
            writer.Write(Index);
            writer.Write((byte)Type);
            writer.Write((byte)links);
            writer.Write(alerts);
            writer.Write((int)construction.Element);
            writer.Write(construction.Mass);
            writer.Write(construction.Temperature);
            writer.Write(priority);
            writer.Write(age);
            contents.Write(writer);
        }

        internal ArchivedPipe(BinaryReader reader, float capturedAt)
        {
            Id = reader.ReadInt32();
            Index = reader.ReadInt32();
            Type = (ConduitType)reader.ReadByte();
            links = (Links)reader.ReadByte();
            byte flags = reader.ReadByte();
            if (flags > 1) throw new InvalidDataException($"Invalid pipe component flags {Id}.");
            alerts = flags == 1;
            construction = new TerrainCell((SimHashes)reader.ReadInt32(), reader.ReadSingle(), reader.ReadSingle());
            priority = reader.ReadInt32();
            age = reader.ReadDouble();
            Validate(PipeSupport.Prefab(Type, alerts), capturedAt);
            contents = new PipeContents(reader, Type);
        }

        private void Validate(GameObject prefab, float capturedAt)
        {
            if (Id < 0 || Id >= KPrefabID.NextUniqueID || Index < 0 || Index >= LocalTerrain.Width * LocalTerrain.Height)
                throw new InvalidDataException($"Invalid pipe identity or position {Id}.");
            const Links valid = Links.Left | Links.Right | Links.Up | Links.Down;
            if ((links & ~valid) != 0 || (Index % LocalTerrain.Width == 0 && (links & Links.Left) != 0) ||
                (Index % LocalTerrain.Width == LocalTerrain.Width - 1 && (links & Links.Right) != 0))
                throw new InvalidDataException($"Invalid pipe directions {Id}.");
            if (!BuildingSupport.ValidMaterial(prefab.GetComponent<BuildingComplete>().Def, construction))
                throw new InvalidDataException($"Invalid pipe material {Id}.");
            if (priority < 1 || priority > 9 || !(age >= 0 && age <= capturedAt))
                throw new InvalidDataException($"Invalid pipe settings or age {Id}.");
        }

        // Slots belong to the pipe layer, not the building layer. A gas and a liquid pipe may share a cell.
        internal static void CheckLayout(ArchivedPipe[] pipes, HashSet<int> ids)
        {
            var sites = new Dictionary<(ConduitType, int), ArchivedPipe>();
            int last = -1;
            foreach (var pipe in pipes)
            {
                var key = (pipe.Type, pipe.Index);
                if (pipe.Id <= last || !ids.Add(pipe.Id) || sites.ContainsKey(key))
                    throw new InvalidDataException($"Duplicate or unordered pipe {pipe.Id}.");
                sites.Add(key, pipe);
                last = pipe.Id;
            }
            foreach (var pipe in pipes)
            foreach (var (link, _, offset) in PipeSupport.Directions)
                if ((pipe.links & link) != 0 && (!sites.TryGetValue((pipe.Type, pipe.Index + offset), out var neighbor) ||
                    (neighbor.links & link.InverseDirection()) == 0))
                    throw new InvalidDataException($"Unpaired pipe direction {pipe.Id} {link}.");
        }

        private float Created => (float)(GameClock.Instance.GetTime() - age);

        internal void Verify(WorldContainer world, Conduit pipe)
        {
            var actual = new ArchivedPipe(world, pipe);
            if (Id != actual.Id || Index != actual.Index || Type != actual.Type || links != actual.links || alerts != actual.alerts ||
                !construction.Equals(actual.construction) || priority != actual.priority || !contents.Equals(actual.contents) ||
                Created != pipe.GetComponent<BuildingComplete>().creationTime)
                throw new InvalidDataException($"Changed pipe {Id}.");
        }

        internal void CheckAbsent()
        {
            if (!ReferenceEquals(KPrefabIDTracker.Get().GetInstance(Id), null))
                throw new InvalidDataException($"Occupied pipe ID {Id}.");
        }

        internal void CheckDestination(WorldContainer world)
        {
            CheckAbsent();
            PipeSupport.Manager(Type);
            CheckVacancy(world);
        }

        // Ordinary saves may coincide with a rebuild on another world. Check the frozen cell itself.
        internal int CheckVacancy(WorldContainer world)
        {
            int cell = AsteroidPlacement.GameCell(world.WorldOffset, Index);
            var def = PipeSupport.Prefab(Type, alerts).GetComponent<BuildingComplete>().Def;
            PipeSupport.CheckSite(world, cell, def, null);
            var flow = Conduit.GetFlowManager(Type);
            var manager = Conduit.GetNetworkManager(Type);
            if (flow.HasConduit(cell) || !flow.GetContents(cell).Equals(ConduitFlow.ConduitContents.Empty) ||
                manager.GetConnections(cell, false) != 0 || manager.GetNetworkForCell(cell) != null || manager.GetEndpoint(cell) != null)
                throw new InvalidDataException($"Occupied pipe network at {cell}.");
            return cell;
        }

        internal void Remove(Conduit pipe)
        {
            contents.Extract(pipe.GetFlowManager(), pipe.Cell);
            Util.KDestroyGameObject(pipe.gameObject);
        }

        internal Conduit Create(WorldContainer world)
        {
            var prefab = PipeSupport.Prefab(Type, alerts);
            int cell = AsteroidPlacement.GameCell(world.WorldOffset, Index);
            var obj = BuildingSupport.Create(prefab, cell, Id, construction, priority, Created);
            obj.GetComponent<KAnimGraphTileVisualizer>().UpdateConnections(links);
            return obj.GetComponent<Conduit>();
        }

        internal void RestoreContents(WorldContainer world, Conduit pipe)
        {
            if (pipe == null || pipe.type != Type || pipe.Cell != AsteroidPlacement.GameCell(world.WorldOffset, Index) ||
                pipe.GetComponent<KPrefabID>().InstanceID != Id)
                throw new InvalidDataException($"Wrong pipe owner {Id}.");
            PipeSupport.Check(world, pipe, PipeSupport.Prefab(Type, alerts));
            contents.Restore(pipe.GetFlowManager(), pipe.Cell);
        }
    }
}
