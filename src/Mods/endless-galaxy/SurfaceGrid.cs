using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using Klei;
using UnityEngine;
using ZoneType = ProcGen.SubWorld.ZoneType;
using static Ovoni.Mods.EndlessGalaxy.AsteroidPlacement;

namespace Ovoni.Mods.EndlessGalaxy
{
    internal sealed partial class PlanetCatalog
    {
        // Native release and allocation affect both sides and the row above this bottom-aligned rectangle.
        private static class SurfaceGrid
        {
            private static readonly AccessTools.FieldRef<Substance, bool> Rendered =
                AccessTools.FieldRefAccess<Substance, bool>("renderedByWorld");

            internal static List<WorldDetailSave.OverworldCell> Regions => SaveLoader.Instance.clusterDetailSave.overworldCells;

            internal static void CheckBounds(Vector2I offset)
            {
                if (offset.y != 0 || offset.x <= 0 || offset.x + Size.x >= Grid.WidthInCells || Size.y >= Grid.HeightInCells)
                    throw new InvalidDataException($"Unsupported planet perimeter at ({offset}).");
            }

            internal static WorldDetailSave.OverworldCell Region(Vector2I offset, bool openSky)
            {
                var expected = AsteroidWrite.CreateZone(offset, LocalTerrain.ZoneHeight(openSky));
                WorldDetailSave.OverworldCell match = null;
                var area = new Rect(offset.x - 0.5f, offset.y - 0.5f, Size.x, Size.y);
                foreach (var region in Regions)
                {
                    if (region.poly == null || !region.poly.bounds.Overlaps(area)) continue;
                    if (match != null || region.zoneType != expected.zoneType || region.biomeIdx != expected.biomeIdx ||
                        region.tags == null || region.tags.Count != 0 || !region.poly.Vertices.SequenceEqual(expected.poly.Vertices))
                        throw new InvalidDataException($"Overlapping or altered planet zone at ({offset}).");
                    match = region;
                }
                return match ?? throw new InvalidDataException($"Missing planet zone at ({offset}).");
            }

            private static IEnumerable<int> Perimeter(Vector2I offset)
            {
                for (int y = 0; y < Size.y; y++)
                {
                    yield return Grid.XYToCell(offset.x - 1, y);
                    yield return Grid.XYToCell(offset.x + Size.x, y);
                }
                for (int x = offset.x - 1; x <= offset.x + Size.x; x++) yield return Grid.XYToCell(x, Size.y);
            }

            internal static float CheckBarrier(Vector2I offset)
            {
                CheckBounds(offset);
                float temperature = Grid.Temperature[Grid.XYToCell(offset.x - 1, 0)];
                if (temperature != 0 && temperature != 293) throw new InvalidDataException("Unsupported perimeter temperature.");
                ushort barrier = ElementLoader.GetElementIndex(SimHashes.Unobtanium);
                foreach (int cell in Perimeter(offset))
                {
                    if (Grid.WorldIdx[cell] != byte.MaxValue || Grid.ElementIdx[cell] != barrier || Grid.Mass[cell] != 9999f ||
                        Grid.Temperature[cell] != temperature || Grid.DiseaseIdx[cell] != byte.MaxValue || Grid.DiseaseCount[cell] != 0 ||
                        Grid.Properties[cell] != 0 || Grid.LightCount[cell] != 0 || Grid.Damage[cell] != 0 || BackwallManager.HasBackwall(cell) ||
                        Grid.ObjectLayers.Any(layer => layer.ContainsKey(cell)))
                        throw new InvalidDataException($"Occupied or altered planet perimeter at {cell}.");
                }
                foreach (var group in SaveLoader.Instance.saveManager.GetLists().Values)
                foreach (var root in group)
                {
                    var p = root.transform.position;
                    if (p.x >= offset.x - 1 && p.x < offset.x + Size.x + 1 && p.y >= 0 && p.y < Size.y + 1)
                        throw new InvalidDataException($"Save object in release area at {p}.");
                }
                return temperature;
            }

            internal static void Release(Vector2I offset)
            {
                for (int i = 0; i < Size.x * Size.y; i++)
                {
                    int cell = GameCell(offset, i);
                    Grid.WorldIdx[cell] = byte.MaxValue;
                    Grid.Visible[cell] = 0;
                    Grid.Spawnable[cell] = 0;
                    Grid.Damage[cell] = 0;
                    Grid.VisMasks[cell] = 0;
                    World.Instance.zoneRenderData.worldZoneTypes[cell] = ZoneType.Space;
                    SimMessages.ModifyCellWorldZone(cell, byte.MaxValue);
                }
                SimMessages.SimDataFreeCells(Size.x, Size.y, offset.x, offset.y);
            }

            // Call only after the simulation has published the new native grid. These messages don't send solid events.
            internal static void SyncEmpty(Vector2I offset, bool allocated)
            {
                if (allocated && CheckBarrier(offset) != 0) throw new InvalidDataException("Unexpected new perimeter.");
                for (int y = 0; y <= Size.y; y++)
                for (int x = offset.x - 1; x <= offset.x + Size.x; x++)
                {
                    int cell = Grid.XYToCell(x, y);
                    bool barrier = allocated && (x == offset.x - 1 || x == offset.x + Size.x || y == Size.y);
                    var element = ElementLoader.elements[Grid.ElementIdx[cell]];
                    if (Grid.WorldIdx[cell] != byte.MaxValue || Grid.Radiation[cell] != 0 ||
                        (!barrier && (!element.IsVacuum || Grid.Mass[cell] != 0 || Grid.DiseaseCount[cell] != 0)))
                        throw new InvalidDataException($"Uncleared planet cell {cell}.");
                    Grid.Element[cell] = element;
                    Grid.SetSolid(cell, barrier, CellEventLogger.Instance.SimMessagesSolid);
                    Grid.RenderedByWorld[cell] = element.substance != null && Rendered(element.substance);
                    World.Instance.groundRenderer.MarkDirty(cell);
                    Pathfinding.Instance.AddDirtyNavGridCell(cell);
                }
                Pathfinding.Instance.UpdateNavGrids();
                Game.Instance.roomProber.Refresh();
            }

            internal static void Restore(WorldContainer world, PlanetSnapshot snapshot, Grid.VisFlags[] flags, float barrierTemperature)
            {
                var offset = world.WorldOffset;
                if (barrierTemperature > 0)
                    foreach (int cell in Perimeter(offset))
                        SimMessages.ReplaceElement(cell, SimHashes.Unobtanium, CellEventLogger.Instance.SandBoxTool, 9999, barrierTemperature);
                for (int i = 0; i < snapshot.Cells.Length; i++)
                {
                    var saved = snapshot.Cells[i];
                    int cell = GameCell(offset, i);
                    if (Grid.WorldIdx[cell] != byte.MaxValue) throw new InvalidDataException($"Cell {cell} already claimed.");
                    Grid.WorldIdx[cell] = checked((byte)world.id);
                    Grid.Visible[cell] = saved.Visible;
                    Grid.Spawnable[cell] = saved.Spawnable;
                    Grid.Damage[cell] = saved.Damage;
                    Grid.VisMasks[cell] = flags[i];
                    World.Instance.zoneRenderData.worldZoneTypes[cell] = saved.Zone;
                    SimMessages.ModifyCellWorldZone(cell, saved.Zone == ZoneType.Space ? byte.MaxValue : (byte)saved.Zone);
                    var material = saved.Material;
                    byte disease = saved.Disease.Length == 0 ? byte.MaxValue : Db.Get().Diseases.GetIndex(new HashedString(saved.Disease));
                    SimMessages.ReplaceElement(cell, material.Element, CellEventLogger.Instance.SandBoxTool,
                        material.Mass, material.Temperature, disease, saved.Count);
                    if (saved.Radiation != 0) SimMessages.ModifyRadiationOnCell(cell, saved.Radiation);
                    Pathfinding.Instance.AddDirtyNavGridCell(cell);
                }
                Game.Instance.roomProber.Refresh();
            }
        }
    }
}
