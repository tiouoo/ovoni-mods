using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using Delaunay.Geo;
using HarmonyLib;
using Klei;
using Ovoni.Common;
using ProcGenGame;
using UnityEngine;
using ZoneType = ProcGen.SubWorld.ZoneType;
using static Ovoni.Mods.EndlessGalaxy.AsteroidPlacement;

namespace Ovoni.Mods.EndlessGalaxy
{
    // One in-memory asteroid. Keep saves blocked through simulation and inspection.
    internal sealed class AsteroidWrite : IDisposable
    {
        internal const string Template = "expansion1::worlds/TundraMoonlet";
        private const string Name = "OvoniEndlessGalaxy";
        private static readonly ConditionalWeakTable<SaveLoader, AsteroidWrite> ProtectedSaves =
            new ConditionalWeakTable<SaveLoader, AsteroidWrite>();
        internal static bool IsProtected(SaveLoader loader) => loader != null && ProtectedSaves.TryGetValue(loader, out _);
        private readonly ClusterManager manager;
        private readonly SaveLoader save;
        private readonly WorldContainer active;
        private readonly AxialI location;
        private int blocker;
        private WorldContainer created;
        private bool complete;
        private bool closed;

        internal AsteroidWrite(AxialI location)
        {
            if (!Game.IsOnMainThread()) throw new InvalidOperationException("Main thread required.");
            manager = ClusterManager.Instance;
            active = manager.activeWorld;
            save = SaveLoader.Instance;
            this.location = location;
        }

        internal WorldContainer Commit(TerrainCell[] terrain, bool openSky = false) =>
            Write(terrain, openSky, Name, 0);

        internal WorldContainer Generate(string name, bool openSky = false) =>
            Write(null, openSky, name, PlanetSeed.CurrentRules);

        private WorldContainer Write(TerrainCell[] terrain, bool openSky, string name, int generationRules)
        {
            if (!Game.IsOnMainThread()) throw new InvalidOperationException("Main thread required.");
            if (closed || blocker != 0) throw new InvalidOperationException("Request already consumed.");
            if (IsProtected(save))
                throw new InvalidOperationException("Unfinished asteroid write. Reload the last complete save.");
            if (manager == null || manager != ClusterManager.Instance || save == null || save != SaveLoader.Instance ||
                active == null || manager.activeWorld != active || Game.IsQuitting() || Game.Instance.IsLoading() ||
                !manager.CanSave || !DlcManager.IsExpansion1Active() || !Game.IsDlcActiveForCurrentSave(DlcManager.EXPANSION1_ID))
                throw new InvalidOperationException("Colony unavailable or busy.");
            if (string.IsNullOrWhiteSpace(name)) throw new InvalidDataException("Missing planet name.");
            var catalog = PlanetCatalog.Current;
            catalog.CheckNewLocation(location);
            if (DebugHandler.RevealFogOfWar || !ClusterGrid.Instance.IsValidCell(location) ||
                ClusterGrid.Instance.cellContents[location].Count != 0 || ClusterGrid.Instance.IsCellVisible(location))
                throw new InvalidDataException("Expected an empty, unrevealed cluster cell.");
            var cells = generationRules == 0 ? (TerrainCell[])terrain?.Clone() :
                LocalTerrain.Generate(PlanetSeed.Terrain(save.clusterDetailSave.globalWorldSeed, location, generationRules), openSky);
            LocalTerrain.Validate(cells, ElementLoader.elementTable, ElementLoader.elements, openSky);
            Vector2I offset = Find(manager.WorldContainers, manager.PendingRocketInteriorDestructions);
            int zoneHeight = LocalTerrain.ZoneHeight(openSky);
            WorldDetailSave.OverworldCell zone = PrepareZone(offset, zoneHeight);
            int id = manager.WorldContainers.Count;
            WorldGen details = PrepareDetails(offset);
            GameObject prefab = Assets.GetPrefab(AsteroidConfig.ID);
            if (prefab == null || prefab.GetComponent<WorldContainer>() == null ||
                prefab.GetComponent<WorldInventory>() == null || prefab.GetComponent<AsteroidGridEntity>() == null ||
                Pathfinding.Instance == null || Game.Instance.roomProber == null)
                throw new InvalidOperationException("Missing asteroid components or game services.");

            blocker = manager.AddSaveBlocker(Name);
            if (blocker == 0 || manager.CanSave) throw new InvalidOperationException("Could not block saves.");
            ProtectedSaves.Add(save, this);
            // Allocation initializes native cells. On failure discard the session, never free its neighbours.
            if (!Grid.GetFreeGridSpace(Size, out Vector2I actual) || actual != offset)
                throw new InvalidOperationException($"Allocation changed from ({offset}) to ({actual}).");

            GameObject asteroid = Util.KInstantiate(prefab);
            WorldContainer world = asteroid.GetComponent<WorldContainer>();
            world.SetID(id);
            world.SetWorldDetails(details);
            AsteroidGridEntity entity = asteroid.GetComponent<AsteroidGridEntity>();
            entity.Init(name, location, details.Settings.world.asteroidIcon);
            asteroid.GetComponent<KPrefabID>().AddTag(GeneratedAsteroid.Marker, true);
            asteroid.SetActive(true);
            // Start may run next frame. Register before discovery listeners inspect the map.
            entity.Spawn();
            var entries = ClusterGrid.Instance.cellContents[location];
            if (entries.Count != 1 || entries[0] != entity || entity.Location != location)
                throw new InvalidOperationException($"Missing or duplicate asteroid at ({location.r},{location.q}).");
            if (manager.WorldContainers.Count != id + 1 || manager.WorldContainers[id] != world ||
                manager.GetWorld(id) != world || world.ParentWorldId != id || world.WorldOffset != offset ||
                world.WorldSize != Size || world.IsStartWorld || world.IsModuleInterior || world.IsDupeVisited ||
                world.worldInventory == null || manager.activeWorld != active)
                throw new InvalidOperationException($"Invalid asteroid registration for id {id} at ({offset}).");

            for (int i = 0; i < cells.Length; i++)
            {
                int cell = GameCell(offset, i);
                if (Grid.WorldIdx[cell] != ClusterManager.INVALID_WORLD_IDX)
                    throw new InvalidOperationException($"Cell {cell} claimed during allocation.");
                Grid.WorldIdx[cell] = (byte)id;
                Pathfinding.Instance.AddDirtyNavGridCell(cell);
            }
            save.clusterDetailSave.overworldCells.Add(zone);
            for (int i = 0; i < Size.x * zoneHeight; i++)
            {
                int cell = GameCell(offset, i);
                SimMessages.ModifyCellWorldZone(cell, (byte)zone.zoneType);
                World.Instance.zoneRenderData.worldZoneTypes[cell] = zone.zoneType;
            }
            world.SetDiscovered(false);
            if (!world.IsDiscovered || manager.activeWorld != active || manager.CanSave)
                throw new InvalidOperationException("Unexpected discovery or save state.");
            WriteLayer(cells, offset, id, samples: false);
            WriteLayer(cells, offset, id, samples: true);
            catalog.Register(world, generationRules);
            Game.Instance.roomProber.Refresh();
            manager.BoxingTrigger((int)GameHashes.WorldAdded, id);
            created = world;
            return world;
        }

        internal static WorldDetailSave.OverworldCell PrepareZone(Vector2I offset, int zoneHeight)
        {
            // Unzoned vacuum is space and vents gas and liquid even inside sealed rock.
            var zones = World.Instance?.zoneRenderData?.worldZoneTypes;
            if (zones == null || zones.Length != Grid.CellCount || SaveLoader.Instance.clusterDetailSave?.overworldCells == null)
                throw new InvalidOperationException("Missing world zone data.");
            for (int i = 0; i < Size.x * Size.y; i++)
                if (zones[GameCell(offset, i)] != ZoneType.Space)
                    throw new InvalidDataException($"Occupied zone at local index {i}.");

            return CreateZone(offset, zoneHeight);
        }

        internal static WorldDetailSave.OverworldCell CreateZone(Vector2I offset, int zoneHeight)
        {
            // GenerateTexture samples polygons at integer grid coordinates on reload.
            var bounds = new Rect(offset.x - 0.5f, offset.y - 0.5f, Size.x, zoneHeight);
            return new WorldDetailSave.OverworldCell
            {
                poly = new Polygon(bounds),
                tags = new TagSet(),
                zoneType = ZoneType.Sandstone
            };
        }

        private WorldGen PrepareDetails(Vector2I offset)
        {
            if (!ProcGen.SettingsCache.worlds.HasWorld(Template))
                throw new InvalidDataException($"Missing template {Template}.");
            // WorldGenSettings clones the template. Use its metadata without offline generation.
            var details = new WorldGen(Template, null, null, false);
            details.SetWorldSize(Size.x, Size.y);
            details.SetPosition(offset);
            details.SetClusterLocation(location);
            details.data.globalWorldSeed = save.clusterDetailSave.globalWorldSeed;
            details.Settings.world.generatedSubworlds = new List<string>();
            details.Settings.world.seasons.Clear();
            return details;
        }

        private static void WriteLayer(TerrainCell[] cells, Vector2I offset, int id, bool samples)
        {
            for (int i = 0; i < cells.Length; i++)
            {
                TerrainCell value = cells[i];
                if (value.Element == SimHashes.Vacuum) continue;
                bool sample = value.Element == SimHashes.Oxygen || value.Element == SimHashes.Water || value.Element == SimHashes.Copper;
                if (sample != samples) continue;
                int cell = GameCell(offset, i);
                if (Grid.WorldIdx[cell] != id) throw new InvalidOperationException($"Lost ownership at {cell}.");
                SimMessages.ReplaceElement(cell, value.Element, CellEventLogger.Instance.SandBoxTool, value.Mass, value.Temperature);
            }
        }

        // The caller also owns object placement and verification after Commit returns.
        internal void Complete()
        {
            if (!Game.IsOnMainThread() || closed || complete || created == null || save != SaveLoader.Instance ||
                manager != ClusterManager.Instance || manager.CanSave || manager.GetWorld(created.id) != created ||
                ClusterGrid.Instance.GetAsteroidAtCell(location) != created.GetComponent<AsteroidGridEntity>())
                throw new InvalidOperationException("Cannot confirm asteroid write.");
            complete = true;
        }

        public void Dispose()
        {
            if (closed) return;
            closed = true;
            if (blocker == 0) return;
            manager.RemoveSaveBlocker(blocker);
            if (complete)
            {
                ProtectedSaves.Remove(save);
                return;
            }

            if (save == SaveLoader.Instance && SpeedControlScreen.Instance != null)
                SpeedControlScreen.Instance.Pause(false);
            OvoniMod.Log.Warning($"Incomplete asteroid at ({location.r},{location.q}). Reload the last complete save.");
        }

        // SaveLoader can be invoked directly even while ClusterManager.CanSave is false.
        [HarmonyPatch(typeof(SaveLoader), nameof(SaveLoader.Save), new[] { typeof(string), typeof(bool), typeof(bool) })]
        private static class SaveGuard
        {
            [HarmonyPriority(Priority.First)]
            private static bool Prefix(SaveLoader __instance, bool isAutoSave, ref string __result)
            {
                string failure = IsProtected(__instance) ? "Incomplete asteroid write." : null;
                if (failure == null && __instance == SaveLoader.Instance && SaveGame.Instance != null)
                    failure = PlanetCatalog.Current?.SaveError();
                if (failure == null) return true;
                if (!isAutoSave) throw new IOException(failure + " Reload the last complete save.");
                __result = SaveLoader.GetActiveSaveFilePath();
                return false;
            }
        }
    }
}
