using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using KSerialization;
using Ovoni.Common;
using static Ovoni.Mods.EndlessGalaxy.AsteroidPlacement;

namespace Ovoni.Mods.EndlessGalaxy
{
    [SerializationConfig(MemberSerialization.OptIn)]
    internal sealed class PlanetRecord
    {
        [Serialize] internal AxialI location;
        [Serialize] internal string name;
        [Serialize] internal string template;
        [Serialize] internal string[] traits;
        [Serialize] internal int width;
        [Serialize] internal int height;
        [Serialize] internal int seed;
        [Serialize] internal int generationRules;
        [Serialize] internal bool openSky;
        [Serialize] internal bool discovered;
        [Serialize] internal bool visited;
        [Serialize] internal float visitTime;
        [Serialize] internal bool archived;
        [Serialize] internal byte[] snapshot;
        [Serialize] internal byte[] releasedSurface;
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    internal sealed partial class PlanetCatalog : KMonoBehaviour, ISaveLoadable
    {
        private const int CurrentVersion = 4;
        [Serialize] private int version;
        [Serialize] private string colony;
        [Serialize] private int clusterSeed;
        [Serialize] private List<PlanetRecord> planets = new List<PlanetRecord>();

        // World IDs, object references and offsets are valid only in the current simulation.
        private readonly Dictionary<AxialI, WorldContainer> byLocation = new Dictionary<AxialI, WorldContainer>();
        private readonly Dictionary<int, PlanetRecord> byId = new Dictionary<int, PlanetRecord>();
        private readonly List<WorldContainer> unboundOnLoad = new List<WorldContainer>();
        private bool initialized;
        internal string LoadError { get; private set; }

        internal static PlanetCatalog Current => SaveGame.Instance == null ? null : SaveGame.Instance.GetComponent<PlanetCatalog>();
        internal int Count => planets.Count;
        internal string Colony => colony;
        internal bool Migrated { get; private set; }

        [HarmonyPatch(typeof(SaveGame), "OnPrefabInit")]
        private static class Attach
        {
            private static void Postfix(SaveGame __instance) => __instance.gameObject.AddOrGet<PlanetCatalog>();
        }

        // The save manager creates objects in root order. StepTheSim and DefineWorldOffsets expect ID order.
        [HarmonyPatch(typeof(ClusterManager), nameof(ClusterManager.InitializeWorldGrid))]
        private static class RestoreOrder
        {
            private static void Prefix(ClusterManager __instance)
            {
                var worlds = __instance.WorldContainers;
                if (!worlds.Any(w => w.HasTag(GeneratedAsteroid.Marker))) return;
                // Instantiation registered these starmap roots before their IDs were deserialized.
                for (int i = worlds.Count - 1; i >= 0; i--)
                {
                    var world = worlds[i];
                    if (world.id != -1 || !world.HasTag(GeneratedAsteroid.Marker)) continue;
                    worlds.RemoveAt(i);
                    Current.unboundOnLoad.Add(world);
                    InventoryEvents.Detach(world.worldInventory);
                }
                var ordered = new WorldContainer[worlds.Count];
                foreach (var world in worlds)
                {
                    if (world.id < 0 || world.id >= ordered.Length || ordered[world.id] != null) return;
                    ordered[world.id] = world;
                }
                for (int i = 0; i < worlds.Count; i++) worlds[i] = ordered[i];
            }
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            Game.Instance.OnSpawnComplete += () =>
            {
                if (!initialized) RebuildBindings();
            };
        }

        internal void RebuildBindings()
        {
            if (restoring != null || Pending != null || transfer != null || Moving != null || released.Count != 0 || RecoveryRequired)
                throw new InvalidOperationException("Busy planet catalog.");
            byLocation.Clear();
            byId.Clear();
            refreshRows = frozen.Count > 0;
            frozen.Clear();
            LoadError = null;
            initialized = true;
            try
            {
                Restore();
                if (frozen.Count > 0)
                {
                    refreshRows = true;
                    BeginReadback();
                }
            }
            catch (Exception failure)
            {
                RejectLoad(failure);
            }
        }

        private void RejectLoad(Exception failure)
        {
            byLocation.Clear();
            byId.Clear();
            foreach (var world in GeneratedWorlds().Concat(unboundOnLoad))
                if (!world.IsStartWorld && !world.IsModuleInterior) frozen.Add(world);
            refreshRows = true;
            LoadError = failure.Message;
            OvoniMod.Log.Warning($"Planet catalog unavailable: {failure}");
        }

        internal void CheckReady()
        {
            if (!initialized) RebuildBindings();
            if (LoadError != null) throw new InvalidDataException(LoadError);
        }

        private void Restore()
        {
            LoadReleasedRoots();
            var worlds = GeneratedWorlds();
            if (version == 0 && colony == null && planets != null && planets.Count == 0)
            {
                if (worlds.Length == 0) return;
                if (worlds.Length != 1) throw new InvalidDataException("Ambiguous legacy asteroids.");
                Register(worlds[0], 0);
                Migrated = true;
                return;
            }
            foreach (var binding in ReadBindings(worlds))
            {
                Bind(binding.record, binding.world);
                if (binding.record.archived) frozen.Add(binding.world);
            }
            version = CurrentVersion;
        }

        private WorldContainer[] GeneratedWorlds() =>
            ClusterManager.Instance.WorldContainers.Where(w => w.HasTag(GeneratedAsteroid.Marker)).Concat(released.Keys).ToArray();

        internal void ValidateBindings()
        {
            if (!initialized || LoadError != null) throw new InvalidDataException(LoadError ?? "Planet catalog not loaded.");
            var worlds = GeneratedWorlds();
            if (byId.Count + released.Count != worlds.Length || byLocation.Count != worlds.Length)
                throw new InvalidDataException("Planet index count mismatch.");
            foreach (var binding in ReadBindings(worlds))
                if (Find(binding.world) != binding.record || frozen.Contains(binding.world) != binding.record.archived)
                    throw new InvalidDataException($"Stale planet binding for world {binding.world.id}.");
        }

        private IEnumerable<(PlanetRecord record, WorldContainer world)> ReadBindings(WorldContainer[] worlds)
        {
            var save = SaveLoader.Instance;
            if (version < 1 || version > CurrentVersion)
                throw new InvalidDataException($"Unsupported planet catalog version {version}.");
            if (!Guid.TryParseExact(colony, "N", out Guid identity) || identity == Guid.Empty ||
                (save.GameInfo.colonyGuid != Guid.Empty && identity != save.GameInfo.colonyGuid))
                throw new InvalidDataException("Planet catalog colony mismatch.");
            if (clusterSeed != save.clusterDetailSave.globalWorldSeed)
                throw new InvalidDataException("Planet catalog seed mismatch.");
            if (planets == null) throw new InvalidDataException("Missing planet list.");
            var records = new Dictionary<AxialI, PlanetRecord>();
            foreach (var record in planets)
            {
                if (record == null) throw new InvalidDataException("Missing planet record.");
                if (record.archived != (record.snapshot != null) || (record.archived && version == 1))
                    throw new InvalidDataException($"Invalid archive state at ({record.location.r},{record.location.q}).");
                if (record.releasedSurface != null && (!record.archived || version < 4))
                    throw new InvalidDataException("Invalid released planet state.");
                if (version < 3 && record.generationRules != 0)
                    throw new InvalidDataException("Unexpected rules for a legacy planet.");
                if (records.ContainsKey(record.location))
                    throw new InvalidDataException($"Duplicate planet at ({record.location.r},{record.location.q}).");
                records.Add(record.location, record);
            }
            if (records.Count != worlds.Length) throw new InvalidDataException("Planet binding count mismatch.");
            foreach (var world in worlds)
            {
                var entity = world.GetComponent<AsteroidGridEntity>();
                if (entity == null || !records.TryGetValue(entity.Location, out var saved))
                    throw new InvalidDataException($"Mismatched planet record for world {world.id}.");
                released.TryGetValue(world, out var surface);
                if ((surface != null) != (saved.releasedSurface != null) || (surface != null && surface.Record != saved))
                    throw new InvalidDataException("Mismatched released planet.");
                var actual = Inspect(world, saved.generationRules, surface);
                if (saved.name != actual.name || saved.template != actual.template ||
                    saved.width != actual.width || saved.height != actual.height || saved.openSky != actual.openSky ||
                    saved.seed != actual.seed || saved.traits == null || !saved.traits.SequenceEqual(actual.traits) ||
                    saved.discovered != actual.discovered || saved.visited != actual.visited || saved.visitTime != actual.visitTime)
                    throw new InvalidDataException($"Mismatched planet record for world {world.id}.");
                yield return (saved, world);
            }
        }

        private static PlanetRecord Inspect(WorldContainer world, int generationRules, ReleasedSurface surface = null)
        {
            var entity = world.GetComponent<AsteroidGridEntity>();
            var grid = ClusterGrid.Instance;
            if (world.IsStartWorld || world.IsModuleInterior || world.ParentWorldId != world.id ||
                world.worldName != AsteroidWrite.Template || entity == null ||
                !world.HasTag(GeneratedAsteroid.Marker) || !grid.IsValidCell(entity.Location) ||
                grid.GetAsteroidAtCell(entity.Location) != entity ||
                grid.cellContents[entity.Location].Count(e => e is AsteroidGridEntity) != 1)
                throw new InvalidDataException($"Invalid generated world {world.id}.");

            surface?.Verify(world);
            bool openSky = surface?.Record.openSky ?? InspectGrid(world);
            return new PlanetRecord
            {
                location = entity.Location,
                name = entity.Name,
                template = world.worldName,
                traits = world.WorldTraitIds.ToArray(),
                width = Size.x,
                height = Size.y,
                seed = PlanetSeed.Terrain(SaveLoader.Instance.clusterDetailSave.globalWorldSeed, entity.Location, generationRules),
                generationRules = generationRules,
                openSky = openSky,
                discovered = world.IsDiscovered,
                visited = world.IsDupeVisited,
                visitTime = world.DupeVisitedTimestamp
            };
        }

        private static bool InspectGrid(WorldContainer world)
        {
            if (world.id < 0 || world.id >= ClusterManager.INVALID_WORLD_IDX ||
                ClusterManager.Instance.GetWorld(world.id) != world || world.WorldSize != Size)
                throw new InvalidDataException($"Invalid generated world {world.id}.");
            var offset = world.WorldOffset;
            ValidateBounds(offset, new Vector2I(Grid.WidthInCells, Grid.HeightInCells));
            bool openSky = Grid.IsCellBiomeSpaceBiome(Grid.XYToCell(offset.x, offset.y + LocalTerrain.ZoneHeight(true)));
            int zoneHeight = LocalTerrain.ZoneHeight(openSky);
            for (int i = 0; i < Size.x * Size.y; i++)
            {
                int cell = GameCell(offset, i);
                if (Grid.WorldIdx[cell] != world.id || Grid.IsCellBiomeSpaceBiome(cell) != (i / Size.x >= zoneHeight))
                    throw new InvalidDataException($"Invalid ownership or zone at {cell} in world {world.id}.");
            }
            return openSky;
        }

        internal void CheckNewLocation(AxialI location)
        {
            CheckReady();
            if (planets?.Count == 0 && GeneratedWorlds().Length != 0)
                throw new InvalidDataException("Missing generated world bindings.");
            string error = SaveError();
            if (error != null) throw new InvalidDataException(error);
            if (byLocation.ContainsKey(location)) throw new InvalidOperationException("Planet already registered.");
        }

        internal void Register(WorldContainer world, int generationRules)
        {
            if (!initialized || LoadError != null || planets == null)
                throw new InvalidOperationException("Planet catalog unavailable.");
            var record = Inspect(world, generationRules);
            if (byId.ContainsKey(world.id) || byLocation.ContainsKey(record.location))
                throw new InvalidOperationException("Duplicate planet binding.");
            if (version == 0)
            {
                var id = SaveLoader.Instance.GameInfo.colonyGuid;
                colony = (id == Guid.Empty ? Guid.NewGuid() : id).ToString("N");
                clusterSeed = SaveLoader.Instance.clusterDetailSave.globalWorldSeed;
                version = CurrentVersion;
            }
            Bind(record, world);
            planets.Add(record);
        }

        private void Bind(PlanetRecord record, WorldContainer world)
        {
            byLocation.Add(record.location, world);
            if (!IsReleased(world)) byId.Add(world.id, record);
        }

        internal WorldContainer Find(AxialI location)
        {
            CheckReady();
            return byLocation.TryGetValue(location, out var world) ? world : null;
        }

        internal PlanetRecord Find(WorldContainer world)
        {
            CheckReady();
            if (world == null) return null;
            if (!byId.TryGetValue(world.id, out var record))
            {
                if (!released.TryGetValue(world, out var surface)) return null;
                record = surface.Record;
            }
            return Find(record.location) == world ? record : null;
        }

        [HarmonyPatch(typeof(WorldContainer), nameof(WorldContainer.SetDupeVisited))]
        private static class Visit
        {
            private static void Postfix(WorldContainer __instance)
            {
                if (!__instance.HasTag(GeneratedAsteroid.Marker)) return;
                var catalog = Current;
                if (!catalog.byId.TryGetValue(__instance.id, out var record) || catalog.byLocation[record.location] != __instance)
                    return;
                record.visited = __instance.IsDupeVisited;
                record.visitTime = __instance.DupeVisitedTimestamp;
            }
        }
    }
}
