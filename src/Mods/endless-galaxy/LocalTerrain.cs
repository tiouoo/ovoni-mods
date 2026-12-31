using System;
using System.Collections.Generic;
using System.IO;

namespace Ovoni.Mods.EndlessGalaxy
{
    internal readonly struct TerrainCell
    {
        internal readonly SimHashes Element;
        internal readonly float Mass;
        internal readonly float Temperature;

        internal TerrainCell(SimHashes element, float mass, float temperature = 300f)
        {
            Element = element;
            Mass = mass;
            Temperature = temperature;
        }
    }

    internal static class LocalTerrain
    {
        internal const int Width = 64;
        internal const int Height = 128;
        private const int Roof = Height - 3;
        private const int MinSurface = 78;
        private const int MaxSurface = 98;
        private const int MinVein = 44;
        private const int MaxVein = 60;
        private const int MinThickness = 2;
        private const int MaxThickness = 5;

        private static readonly TerrainCell Vacuum = new TerrainCell(SimHashes.Vacuum, 0f, 0f);
        private static readonly TerrainCell Boundary = new TerrainCell(SimHashes.Unobtanium, 20000f, 1f);
        private static readonly TerrainCell Rock = new TerrainCell(SimHashes.Granite, 1840f);
        private static readonly TerrainCell Ore = new TerrainCell(SimHashes.IronOre, 800f);

        // The array index is the only cell address. It is local to this asteroid.
        internal static TerrainCell[] Generate(int seed, bool openSky = false)
        {
            var cells = new TerrainCell[Width * Height];
            uint state = unchecked((uint)seed);
            int surface = 88;
            int vein = 52;
            for (int x = 0; x < Width; x++)
            {
                surface = Math.Max(MinSurface, Math.Min(MaxSurface, surface + Next(ref state, 5) - 2));
                vein = Math.Max(MinVein, Math.Min(MaxVein, vein + Next(ref state, 3) - 1));
                int thickness = MinThickness + Next(ref state, MaxThickness - MinThickness + 1);
                for (int y = 0; y < Height; y++)
                {
                    TerrainCell layer = y > surface ? Vacuum : Rock;
                    if (y >= vein && y < vein + thickness) layer = Ore;
                    cells[y * Width + x] = FixedCell(x, y, openSky) ?? layer;
                }
            }
            return cells;
        }

        // Fixed integer sequence, independent of Unity and the colony's random state.
        private static int Next(ref uint state, int count)
        {
            state = unchecked(1664525u * state + 1013904223u);
            return (int)((state >> 16) % count);
        }

        internal static int ZoneHeight(bool openSky) => openSky ? MaxSurface + 1 : Roof + 1;

        private static TerrainCell? FixedCell(int x, int y, bool openSky)
        {
            if (y > Roof) return Vacuum;
            if (y == 0 || x == 0 || x == Width - 1 || (!openSky && y == Roof)) return Boundary;
            // Keep the vein and underground samples intact below a level landing site.
            if (openSky && x >= 16 && x <= 47 && y >= MinSurface)
                return y <= 84 ? Rock : Vacuum;

            // Separate horizontal diffusion, vertical flow and heat exchange samples.
            if (y == 24 && x >= 10 && x <= 15)
                return x == 10 ? new TerrainCell(SimHashes.Oxygen, 1.5f) : Vacuum;
            if (x == 30 && y >= 20 && y <= 25)
                return y == 25 ? new TerrainCell(SimHashes.Water, 500f) : Vacuum;
            if (x >= 47 && x <= 50 && y >= 22 && y <= 24)
            {
                if (y == 23 && x == 48) return new TerrainCell(SimHashes.Copper, 100f, 280f);
                if (y == 23 && x == 49) return new TerrainCell(SimHashes.Copper, 100f, 320f);
                return Vacuum;
            }
            return null;
        }

        internal static void Validate(TerrainCell[] cells, Dictionary<int, Element> table, List<Element> elements,
            bool openSky = false)
        {
            if (cells == null || cells.Length != Width * Height)
                throw new InvalidDataException($"Expected {Width * Height} local cells.");
            if (table == null || elements == null)
                throw new InvalidDataException("Element tables are unavailable.");

            for (int x = 0; x < Width; x++)
            {
                int veinStart = -1;
                int oreCount = 0;
                bool aboveSurface = false;
                for (int y = 0; y < Height; y++)
                {
                    TerrainCell cell = cells[y * Width + x];
                    ValidateElement(cell, x, y, table, elements);
                    TerrainCell? expected = FixedCell(x, y, openSky);
                    if (expected.HasValue)
                    {
                        TerrainCell sample = expected.Value;
                        if (cell.Element != sample.Element || cell.Mass != sample.Mass || cell.Temperature != sample.Temperature)
                            throw new InvalidDataException($"Damaged boundary or sample at ({x},{y}).");
                        continue;
                    }

                    if (cell.Element == SimHashes.Vacuum && y > MinSurface)
                    {
                        aboveSurface = true;
                        continue;
                    }
                    if (aboveSurface || y > MaxSurface)
                        throw new InvalidDataException($"Obstructed sky at ({x},{y}).");
                    if (cell.Element == SimHashes.Granite) continue;
                    if (cell.Element != SimHashes.IronOre)
                        throw new InvalidDataException($"Unexpected {cell.Element} layer at ({x},{y}).");
                    if (oreCount == 0) veinStart = y;
                    if (veinStart < MinVein || veinStart > MaxVein || y != veinStart + oreCount)
                        throw new InvalidDataException($"Misplaced iron ore at ({x},{y}).");
                    oreCount++;
                }
                if (x > 0 && x < Width - 1 && (oreCount < MinThickness || oreCount > MaxThickness))
                    throw new InvalidDataException($"Invalid iron vein in column {x}.");
            }
        }

        private static void ValidateElement(TerrainCell cell, int x, int y, Dictionary<int, Element> table, List<Element> elements)
        {
            if (!table.TryGetValue((int)cell.Element, out Element element) || element == null ||
                element.disabled || element.id != cell.Element || element.idx == ushort.MaxValue ||
                element.idx >= elements.Count || elements[element.idx] != element)
                throw new InvalidDataException($"Unresolved element {cell.Element} at ({x},{y}).");
            if (!ValidProperties(cell, element))
                throw new InvalidDataException($"Invalid {cell.Element} at ({x},{y}): {cell.Mass} kg, {cell.Temperature} K.");
        }

        private static bool ValidProperties(TerrainCell cell, Element element)
        {
            if (cell.Element == SimHashes.Vacuum)
                return element.IsVacuum && cell.Mass == 0f && cell.Temperature == 0f;

            Element.State state = Element.State.Solid;
            if (cell.Element == SimHashes.Oxygen) state = Element.State.Gas;
            if (cell.Element == SimHashes.Water) state = Element.State.Liquid;
            return element.IsState(state) && cell.Mass > 0f && cell.Mass <= element.maxMass &&
                   !float.IsInfinity(cell.Mass) && cell.Temperature > 0f && cell.Temperature <= 10000f &&
                   cell.Temperature > element.lowTemp && cell.Temperature < element.highTemp;
        }
    }
}
