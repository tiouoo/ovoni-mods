using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using static Ovoni.Mods.EndlessGalaxy.AsteroidPlacement;
using ZoneType = ProcGen.SubWorld.ZoneType;

namespace Ovoni.Mods.EndlessGalaxy
{
    // The payload lives in the colony save. Grid offsets, world IDs and element indices are session-local.
    internal sealed class PlanetSnapshot
    {
        private const int StackDetailsVersion = 3;
        private const int LockerVersion = 4;
        private const int PipeVersion = 5;
        private const int DigestSize = 32;
        private const int CellCount = LocalTerrain.Width * LocalTerrain.Height;
        private readonly byte[] settings;
        internal readonly double Time;
        internal readonly float Sunlight;
        internal readonly float CosmicRadiation;
        internal readonly ArchivedCell[] Cells;
        internal readonly ArchivedStack[] Stacks;
        internal readonly ArchivedLocker[] Lockers;
        internal readonly ArchivedPipe[] Pipes;
        internal bool HasObjects => Stacks.Length != 0 || Lockers.Length != 0 || Pipes.Length != 0;

        internal static byte[] Capture(WorldContainer world)
        {
            if (!Game.IsOnMainThread() || !SpeedControlScreen.Instance.IsPaused)
                throw new InvalidOperationException("Capture requires a paused simulation on the main thread.");
            var catalog = PlanetCatalog.Current;
            var record = catalog.Find(world) ?? throw new InvalidDataException("Missing planet record.");
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            var items = Components.Pickupables.GetWorldItems(world.id);
            var stacks = items.Where(item => item.storage == null).Select(item => new ArchivedStack(world, item))
                .OrderBy(stack => stack.Id).ToArray();
            var lockers = new List<ArchivedLocker>();
            var pipes = new List<ArchivedPipe>();
            foreach (var building in Components.BuildingCompletes.GetWorldItems(world.id).OrderBy(b => b.GetComponent<KPrefabID>().InstanceID))
            {
                var locker = building.GetComponent<StorageLocker>();
                if (locker != null) lockers.Add(new ArchivedLocker(world, locker));
                else if (building.GetComponent<Conduit>() is Conduit pipe) pipes.Add(new ArchivedPipe(world, pipe));
                else throw new InvalidDataException($"Unsupported surface building {building.PrefabID()}.");
            }
            if (items.Count != stacks.Length + lockers.Count) throw new InvalidDataException("Unaccounted stored item.");
            int version = stacks.Length == 0 ? 1 : 2;
            if (stacks.Any(stack => stack.RequiresVersion3)) version = StackDetailsVersion;
            if (lockers.Count > 0) version = LockerVersion;
            if (pipes.Count > 0) version = PipeVersion;
            writer.Write(version);
            writer.Write(Identity(catalog.Colony, record));
            writer.Write(GameClock.Instance.GetTimeAsDouble());
            writer.Write(world.currentSunlightIntensity);
            writer.Write(world.currentCosmicIntensity);
            var metadata = Settings(world);
            writer.Write(metadata.Length);
            writer.Write(metadata);
            for (int i = 0; i < CellCount; i++)
            {
                int cell = GameCell(world.WorldOffset, i);
                if (Grid.WorldIdx[cell] != world.id) throw new InvalidDataException($"Wrong owner at {cell}.");
                if (FallingWater.instance.GetInfo(cell).Count != 0)
                    throw new InvalidDataException($"Liquid particles at {cell}.");
                new ArchivedCell(cell).Write(writer);
            }
            if (version >= 2)
            {
                writer.Write(stacks.Length);
                foreach (var stack in stacks) stack.Write(writer);
            }
            if (version >= LockerVersion)
            {
                writer.Write(lockers.Count);
                foreach (var locker in lockers) locker.Write(writer);
            }
            if (version >= PipeVersion)
            {
                writer.Write(pipes.Count);
                foreach (var pipe in pipes) pipe.Write(writer);
            }
            using var sha = SHA256.Create();
            writer.Write(sha.ComputeHash(stream.GetBuffer(), 0, (int)stream.Length));
            return stream.ToArray();
        }

        internal static PlanetSnapshot Read(byte[] data, string colony, PlanetRecord record)
        {
            if (data == null || data.Length < DigestSize + sizeof(int)) throw new InvalidDataException("Missing planet snapshot.");
            int length = data.Length - DigestSize;
            using var stream = new MemoryStream(data, 0, length, false);
            using var reader = new BinaryReader(stream);
            int version = reader.ReadInt32();
            if (version < 1 || version > PipeVersion) throw new InvalidDataException($"Unsupported planet snapshot version {version}.");
            using var sha = SHA256.Create();
            if (!sha.ComputeHash(data, 0, length).SequenceEqual(data.Skip(length)))
                throw new InvalidDataException("Planet snapshot checksum mismatch.");
            var identity = Identity(colony, record);
            if (!reader.ReadBytes(identity.Length).SequenceEqual(identity))
                throw new InvalidDataException("Planet snapshot identity or dependency mismatch.");
            var snapshot = new PlanetSnapshot(reader, record, version);
            if (stream.Position != length) throw new InvalidDataException("Unexpected trailing planet data.");
            return snapshot;
        }

        private PlanetSnapshot(BinaryReader reader, PlanetRecord record, int version)
        {
            Time = reader.ReadDouble();
            Sunlight = reader.ReadSingle();
            CosmicRadiation = reader.ReadSingle();
            if (!(Time >= 0 && Time <= GameClock.Instance.GetTimeAsDouble() && Sunlight >= 0 && Sunlight < float.PositiveInfinity &&
                CosmicRadiation >= 0 && CosmicRadiation < float.PositiveInfinity))
                throw new InvalidDataException("Invalid snapshot time or lighting.");
            int size = reader.ReadInt32();
            if (size <= 0 || size > reader.BaseStream.Length - reader.BaseStream.Position)
                throw new InvalidDataException("Invalid world settings length.");
            settings = reader.ReadBytes(size);
            Cells = new ArchivedCell[CellCount];
            int zoneHeight = LocalTerrain.ZoneHeight(record.openSky);
            for (int i = 0; i < Cells.Length; i++)
            {
                Cells[i] = new ArchivedCell(reader);
                Cells[i].Validate(i, i / LocalTerrain.Width < zoneHeight ? ZoneType.Sandstone : ZoneType.Space);
            }
            Stacks = version == 1 ? Array.Empty<ArchivedStack>() : ReadStacks(reader, version);
            var ids = new HashSet<int>(Stacks.Select(stack => stack.Id));
            Lockers = version < LockerVersion ? Array.Empty<ArchivedLocker>() : ReadLockers(reader, version, ids);
            Pipes = version < PipeVersion ? Array.Empty<ArchivedPipe>() : ReadPipes(reader, ids);
        }

        private ArchivedStack[] ReadStacks(BinaryReader reader, int version)
        {
            int count = reader.ReadInt32();
            int minimum = version >= LockerVersion ? 0 : 1;
            if (count < minimum || count > CellCount) throw new InvalidDataException("Invalid planet stack count.");
            var stacks = new ArchivedStack[count];
            var occupied = new HashSet<int>();
            for (int i = 0; i < count; i++)
            {
                var stack = new ArchivedStack(reader, version >= StackDetailsVersion);
                if ((i > 0 && stack.Id <= stacks[i - 1].Id) || !occupied.Add(stack.CheckCell(Cells)))
                    throw new InvalidDataException($"Duplicate or unordered stack {stack.Id}.");
                stacks[i] = stack;
            }
            return stacks;
        }

        private ArchivedLocker[] ReadLockers(BinaryReader reader, int version, HashSet<int> ids)
        {
            int count = reader.ReadInt32();
            int minimum = version >= PipeVersion ? 0 : 1;
            if (count < minimum || count > CellCount / 2) throw new InvalidDataException("Invalid planet locker count.");
            var lockers = new ArchivedLocker[count];
            // Building and pickupable are separate layers. Both cells of a locker must be free of other buildings.
            var occupied = new HashSet<int>();
            for (int i = 0; i < count; i++)
            {
                // A frozen building cannot be older than the colony was when this snapshot was taken.
                var locker = new ArchivedLocker(reader, (float)Time);
                if ((i > 0 && locker.Id <= lockers[i - 1].Id) || !ids.Add(locker.Id) || !ids.Add(locker.Contents.Id))
                    throw new InvalidDataException($"Duplicate or unordered locker {locker.Id}.");
                int cell = locker.Index;
                int top = cell + LocalTerrain.Width;
                if (!occupied.Add(cell) || !occupied.Add(top) || Cells[cell].IsSolid || Cells[top].IsSolid ||
                    !Cells[cell - LocalTerrain.Width].IsSolid)
                    throw new InvalidDataException($"Invalid archived locker site {cell}.");
                lockers[i] = locker;
            }
            return lockers;
        }

        private ArchivedPipe[] ReadPipes(BinaryReader reader, HashSet<int> ids)
        {
            if (reader.BaseStream.Length - reader.BaseStream.Position < sizeof(int))
                throw new InvalidDataException("Missing planet pipe count.");
            int count = reader.ReadInt32();
            if (count < 1 || count > CellCount * 2) throw new InvalidDataException("Invalid planet pipe count.");
            var pipes = new ArchivedPipe[count];
            for (int i = 0; i < count; i++) pipes[i] = new ArchivedPipe(reader, (float)Time);
            ArchivedPipe.CheckLayout(pipes, ids);
            return pipes;
        }

        internal void CheckAbsent(HashSet<int> reserved)
        {
            foreach (var stack in Stacks)
            {
                stack.CheckAbsent();
                if (!reserved.Add(stack.Id)) throw new InvalidDataException($"Duplicate archived stack {stack.Id}.");
            }
            foreach (var locker in Lockers)
            {
                locker.CheckAbsent();
                if (!reserved.Add(locker.Id) || !reserved.Add(locker.Contents.Id))
                    throw new InvalidDataException($"Duplicate archived locker or contents {locker.Id}.");
            }
            foreach (var pipe in Pipes)
            {
                pipe.CheckAbsent();
                if (!reserved.Add(pipe.Id)) throw new InvalidDataException($"Duplicate archived pipe {pipe.Id}.");
            }
        }

        internal void VerifySettings(WorldContainer world)
        {
            if (!settings.SequenceEqual(Settings(world))) throw new InvalidDataException("Changed planet settings.");
        }

        internal void Verify(WorldContainer world, List<(int cell, float amount)> missingRadiation = null)
        {
            VerifySettings(world);
            for (int i = 0; i < Cells.Length; i++)
            {
                int cell = GameCell(world.WorldOffset, i);
                // A fresh native grid can report zero radiation on load until the first positive update.
                // Only plan the missing value. The caller must validate all worlds before sending messages.
                float? pending = null;
                if (missingRadiation != null && Grid.Radiation[cell] == 0f && Cells[i].Radiation > 0f)
                {
                    pending = Cells[i].Radiation;
                    missingRadiation.Add((cell, pending.Value));
                }
                var actual = new ArchivedCell(cell, pending);
                if (Grid.WorldIdx[cell] != world.id || !Cells[i].Equals(actual))
                    throw new InvalidDataException($"Changed planet cell at local ({i % Size.x},{i / Size.x}) owner={Grid.WorldIdx[cell]}: " +
                        $"{Cells[i]} -> {actual}");
            }
        }

        private static byte[] Identity(string colony, PlanetRecord record)
        {
            if (record.width != Size.x || record.height != Size.y) throw new InvalidDataException("Unsupported planet dimensions.");
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            writer.Write(colony);
            writer.Write(record.location.r);
            writer.Write(record.location.q);
            writer.Write(record.seed);
            if (record.generationRules != 0) writer.Write(record.generationRules);
            writer.Write(record.width);
            writer.Write(record.height);
            writer.Write(record.name);
            writer.Write(record.template);
            writer.Write(record.openSky);
            writer.Write(record.discovered);
            writer.Write(record.visited);
            writer.Write(record.visitTime);
            writer.Write(record.traits.Length);
            foreach (string trait in record.traits) writer.Write(trait);
            var dlcs = SaveLoader.Instance.GameInfo.dlcIds.OrderBy(id => id, StringComparer.Ordinal).ToArray();
            writer.Write(dlcs.Length);
            foreach (string id in dlcs) writer.Write(id);
            return stream.ToArray();
        }

        private static byte[] Settings(WorldContainer world)
        {
            if (world.GetSeasonIds().Count != 0 || world.StoryTraitIds.Count != 0 || world.GeneratedBiomes.Count != 0 ||
                world.BiomesData.Count != 0 || world.IsRoverVisted)
                throw new InvalidDataException($"Unsupported environment in world {world.id}.");
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            writer.Write(world.DiscoveryTimestamp);
            writer.Write(world.IsSurfaceRevealed);
            writer.Write(world.HiddenYOffset);
            writer.Write(world.FullyEnclosedBorder);
            writer.Write(world.overrideName ?? string.Empty);
            writer.Write(world.sunlightFixedTrait ?? string.Empty);
            writer.Write(world.cosmicRadiationFixedTrait ?? string.Empty);
            writer.Write(world.northernLightFixedTrait ?? string.Empty);
            writer.Write(world.largeImpactorFragmentsFixedTrait ?? string.Empty);
            writer.Write(world.sunlight);
            writer.Write(world.cosmicRadiation);
            writer.Write(world.northernlights);
            writer.Write(world.largeImpactorFragments);
            return stream.ToArray();
        }
    }
}
