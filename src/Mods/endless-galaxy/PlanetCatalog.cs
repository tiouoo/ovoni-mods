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
        [Serialize] internal bool openSky;
        [Serialize] internal bool discovered;
        [Serialize] internal bool visited;
        [Serialize] internal float visitTime;
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    internal sealed class PlanetCatalog : KMonoBehaviour, ISaveLoadable
    {
        private const int CurrentVersion = 1;
        [Serialize] private int version;
        [Serialize] private string colony;
        [Serialize] private int clusterSeed;
        [Serialize] private List<PlanetRecord> planets = new List<PlanetRecord>();

        // World IDs, object references and offsets are valid only in the current simulation.
        private readonly Dictionary<AxialI, WorldContainer> byLocation = new Dictionary<AxialI, WorldContainer>();
        private readonly Dictionary<int, PlanetRecord> byId = new Dictionary<int, PlanetRecord>();
        private bool initialized;
        private string error;

        internal static PlanetCatalog Current => SaveGame.Instance.GetComponent<PlanetCatalog>();
        internal int Count => planets.Count;
        internal string Colony => colony;
        internal bool Migrated { get; private set; }

        [HarmonyPatch(typeof(SaveGame), "OnPrefabInit")]
        private static class Attach
        {
            private static void Postfix(SaveGame __instance) => __instance.gameObject.AddOrGet<PlanetCatalog>();
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            Game.Instance.OnSpawnComplete += Initialize;
        }

        private void Initialize()
        {
            if (initialized) return;
            initialized = true;
            try
            {
                Restore();
            }
            catch (Exception failure)
            {
                byLocation.Clear();
                byId.Clear();
                error = failure.Message;
                OvoniMod.Log.Warning($"Planet catalog unavailable: {failure}");
            }
        }

        internal void CheckReady()
        {
            Initialize();
            if (error != null) throw new InvalidDataException(error);
        }

        private void Restore()
        {
            var save = SaveLoader.Instance;
            var worlds = ClusterManager.Instance.WorldContainers.Where(w => w.HasTag(GeneratedAsteroid.Marker)).ToArray();
            if (version == 0 && colony == null && planets != null && planets.Count == 0)
            {
                if (worlds.Length == 0) return;
                if (worlds.Length != 1) throw new InvalidDataException("Ambiguous legacy asteroids.");
                Register(worlds[0]);
                Migrated = true;
                return;
            }
            if (version != CurrentVersion || planets == null || planets.Count != worlds.Length ||
                !Guid.TryParseExact(colony, "N", out Guid identity) || identity == Guid.Empty ||
                (save.GameInfo.colonyGuid != Guid.Empty && identity != save.GameInfo.colonyGuid) ||
                clusterSeed != save.clusterDetailSave.globalWorldSeed)
                throw new InvalidDataException($"Invalid planet catalog version {version}, identity or bindings.");

            var records = planets.ToDictionary(p => p.location);
            foreach (var world in worlds)
            {
                var actual = Inspect(world);
                if (!records.TryGetValue(actual.location, out var saved) || saved.template != actual.template ||
                    saved.width != actual.width || saved.height != actual.height || saved.openSky != actual.openSky ||
                    saved.seed != actual.seed || saved.traits == null || !saved.traits.SequenceEqual(actual.traits) ||
                    saved.discovered != actual.discovered || saved.visited != actual.visited || saved.visitTime != actual.visitTime)
                    throw new InvalidDataException($"Mismatched planet record for world {world.id}.");
                Bind(saved, world);
            }
        }

        private static PlanetRecord Inspect(WorldContainer world)
        {
            var entity = world.GetComponent<AsteroidGridEntity>();
            var grid = ClusterGrid.Instance;
            var manager = ClusterManager.Instance;
            if (world.IsStartWorld || world.IsModuleInterior || world.ParentWorldId != world.id ||
                world.id < 0 || world.id >= ClusterManager.INVALID_WORLD_IDX || manager.GetWorld(world.id) != world ||
                world.WorldSize != Size || world.worldName != AsteroidWrite.Template || entity == null ||
                !world.HasTag(GeneratedAsteroid.Marker) || !grid.IsValidCell(entity.Location) ||
                grid.GetAsteroidAtCell(entity.Location) != entity ||
                grid.cellContents[entity.Location].Count(e => e is AsteroidGridEntity) != 1)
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
            return new PlanetRecord
            {
                location = entity.Location,
                name = entity.Name,
                template = world.worldName,
                traits = world.WorldTraitIds.ToArray(),
                width = world.WorldSize.x,
                height = world.WorldSize.y,
                seed = SaveLoader.Instance.clusterDetailSave.globalWorldSeed,
                openSky = openSky,
                discovered = world.IsDiscovered,
                visited = world.IsDupeVisited,
                visitTime = world.DupeVisitedTimestamp
            };
        }

        internal void Register(WorldContainer world)
        {
            if (!initialized || error != null || planets.Count != 0)
                throw new InvalidOperationException("Cannot register another prototype.");
            var record = Inspect(world);
            var id = SaveLoader.Instance.GameInfo.colonyGuid;
            Bind(record, world);
            colony = (id == Guid.Empty ? Guid.NewGuid() : id).ToString("N");
            clusterSeed = record.seed;
            version = CurrentVersion;
            planets.Add(record);
        }

        private void Bind(PlanetRecord record, WorldContainer world)
        {
            byLocation.Add(record.location, world);
            byId.Add(world.id, record);
        }

        internal WorldContainer Find(AxialI location)
        {
            CheckReady();
            return byLocation.TryGetValue(location, out var world) ? world : null;
        }

        internal PlanetRecord Find(WorldContainer world)
        {
            CheckReady();
            return byId.TryGetValue(world.id, out var record) && Find(record.location) == world ? record : null;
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
