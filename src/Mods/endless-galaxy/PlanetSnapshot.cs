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
        private const int DigestSize = 32;
        private const int CellCount = LocalTerrain.Width * LocalTerrain.Height;
        private readonly byte[] settings;
        internal readonly double Time;
        internal readonly float Sunlight;
        internal readonly float CosmicRadiation;
        internal readonly ArchivedCell[] Cells;
        internal readonly ArchivedStack[] Stacks;

        internal static byte[] Capture(WorldContainer world)
        {
            if (!Game.IsOnMainThread() || !SpeedControlScreen.Instance.IsPaused)
                throw new InvalidOperationException("Capture requires a paused simulation on the main thread.");
            var catalog = PlanetCatalog.Current;
            var record = catalog.Find(world) ?? throw new InvalidDataException("Missing planet record.");
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            var stacks = Components.Pickupables.GetWorldItems(world.id).Select(item => new ArchivedStack(world, item))
                .OrderBy(stack => stack.Id).ToArray();
            int version = stacks.Length == 0 ? 1 : 2;
            if (stacks.Any(stack => stack.RequiresVersion3)) version = StackDetailsVersion;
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
            if (stacks.Length > 0)
            {
                writer.Write(stacks.Length);
                foreach (var stack in stacks) stack.Write(writer);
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
            if (version < 1 || version > StackDetailsVersion) throw new InvalidDataException($"Unsupported planet snapshot version {version}.");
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
            if (!(Time >= 0 && Time < double.PositiveInfinity && Sunlight >= 0 && Sunlight < float.PositiveInfinity &&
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
        }

        private ArchivedStack[] ReadStacks(BinaryReader reader, int version)
        {
            int count = reader.ReadInt32();
            if (count < 1 || count > CellCount) throw new InvalidDataException("Invalid planet stack count.");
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

        internal void CheckAbsent(HashSet<int> reserved)
        {
            foreach (var stack in Stacks)
            {
                stack.CheckAbsent();
                if (!reserved.Add(stack.Id)) throw new InvalidDataException($"Duplicate archived stack {stack.Id}.");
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
