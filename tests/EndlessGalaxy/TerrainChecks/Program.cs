using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using Ovoni.Mods.EndlessGalaxy;

internal static class Program
{
    private static int Main(string[] args)
    {
        try
        {
            string managed = Path.Combine(args.Single(), "OxygenNotIncluded_Data", "Managed");
            AppDomain.CurrentDomain.AssemblyResolve += (sender, request) =>
            {
                string path = Path.Combine(managed, new AssemblyName(request.Name).Name + ".dll");
                return File.Exists(path) ? Assembly.LoadFrom(path) : null;
            };
            TerrainChecks.Run();
            Console.WriteLine("PASS");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }
}

internal static class TerrainChecks
{
    private const int Seed = 703825761;
    private static readonly List<Element> Elements = new List<Element>();
    private static readonly Dictionary<int, Element> Table = new Dictionary<int, Element>();
    private static int rejected;

    internal static void Run()
    {
        // Release 766861 values. ElementLoader initializes Unity, so use isolated tables here.
        Add(SimHashes.Vacuum, Element.State.Vacuum, 0f, 0f, 0f);
        Add(SimHashes.Unobtanium, Element.State.Solid | Element.State.Unbreakable, 20000f, 0f, 10000f);
        Add(SimHashes.Granite, Element.State.Solid, 1840f, 0f, 942f);
        Add(SimHashes.IronOre, Element.State.Solid, 1840f, 0f, 1808f);
        Add(SimHashes.Oxygen, Element.State.Gas, 1.8f, 90.19f, 10000f);
        Add(SimHashes.Water, Element.State.Liquid, 1000f, 272.5f, 372.5f);
        Add(SimHashes.Copper, Element.State.Solid, 3870f, 0f, 1357f);

        Require(LocalTerrain.Width == 64 && LocalTerrain.Height == 128, "Wrong dimensions");
        TerrainCell[] baseline = LocalTerrain.Generate(Seed);
        CheckGeometry(baseline);
        CheckLanding(Seed, baseline);
        string digest = Digest(baseline);
        Console.WriteLine($"seed={Seed}, cells={baseline.Length}, SHA-256={digest}");
        Require(digest == "09F042C61527DCACC505C9347F5B32617AEAD68257A90CE40FD418053601A74A", "Baseline changed");
        foreach (var group in baseline.GroupBy(cell => cell.Element))
            Console.WriteLine($"{group.Key}: {group.Count()} cells, {group.Sum(cell => (double)cell.Mass)} kg");

        TerrainCell[] alternate = LocalTerrain.Generate(Seed + 1);
        CheckGeometry(alternate);
        CheckLanding(Seed + 1, alternate);
        int changes = 0;
        TerrainCell[] repeat = LocalTerrain.Generate(Seed);
        for (int i = 0; i < baseline.Length; i++)
        {
            Require(baseline[i].Equals(repeat[i]), $"Seed replay mismatch at ({i % 64},{i / 64})");
            if (baseline[i].Element != alternate[i].Element) changes++;
        }
        Require(changes > 0 && digest == Digest(repeat), "Seed comparison failed");
        Console.WriteLine($"seed={Seed + 1}, changed elements={changes}");
        int seedCount = 2;
        foreach (int seed in new[] { int.MinValue, -1, 0, 1, int.MaxValue }.Concat(Enumerable.Range(Seed + 2, 128)))
        {
            try
            {
                TerrainCell[] cells = LocalTerrain.Generate(seed);
                CheckGeometry(cells);
                CheckLanding(seed, cells);
                seedCount++;
            }
            catch (Exception error)
            {
                throw new Exception($"Failed seed {seed}", error);
            }
        }
        CheckRejections(baseline);
        CheckGeometry(baseline);
        Require(digest == Digest(baseline), "Validation modified the input");
        Console.WriteLine($"{seedCount} seeds per profile, {rejected} rejections, valid retry");
    }

    private static void Add(SimHashes id, Element.State state, float capacity, float low, float high)
    {
        var element = new Element
        {
            id = id, idx = (ushort)Elements.Count, state = state,
            maxMass = capacity, lowTemp = low, highTemp = high
        };
        Elements.Add(element);
        Table.Add((int)id, element);
    }

    private static void CheckGeometry(TerrainCell[] cells)
    {
        LocalTerrain.Validate(cells, Table, Elements);
        Require(cells.Length == 8192, "Wrong cell count");
        int boundary = 0;
        int[] surface = new int[64];
        for (int i = 0; i < cells.Length; i++)
        {
            int x = i % 64;
            int y = i / 64;
            TerrainCell cell = cells[i];
            if (y >= 126) Expect(cells, x, y, SimHashes.Vacuum, 0f, 0f);
            else if (x == 0 || x == 63 || y == 0 || y == 125)
            {
                Expect(cells, x, y, SimHashes.Unobtanium, 20000f, 1f);
                boundary++;
            }
            else if (cell.Element == SimHashes.Granite)
            {
                Expect(cells, x, y, SimHashes.Granite, 1840f, 300f);
                surface[x] = y;
            }
            else if (cell.Element == SimHashes.IronOre) Expect(cells, x, y, SimHashes.IronOre, 800f, 300f);
        }
        Require(boundary == 376 && cells.Count(c => c.Element == SimHashes.Unobtanium) == 376, "Boundary");
        Require(surface.Skip(1).Take(62).Distinct().Count() > 1, "Flat surface");
        Require(cells.Count(c => c.Element == SimHashes.IronOre) >= 124, "Missing vein");
        Require(cells.Count(c => c.Element == SimHashes.Copper) == 2, "Copper count");
        Require(cells.Count(c => c.Element == SimHashes.Water) == 1, "Water count");
        Require(cells.Count(c => c.Element == SimHashes.Oxygen) == 1, "Oxygen count");

        CheckWalls(cells, 10, 24, 15, 24);
        CheckWalls(cells, 30, 20, 30, 25);
        CheckWalls(cells, 47, 22, 50, 24);
        Expect(cells, 10, 24, SimHashes.Oxygen, 1.5f, 300f);
        Expect(cells, 30, 25, SimHashes.Water, 500f, 300f);
        for (int step = 1; step <= 5; step++)
        {
            Expect(cells, 10 + step, 24, SimHashes.Vacuum, 0f, 0f);
            Expect(cells, 30, 25 - step, SimHashes.Vacuum, 0f, 0f);
        }
        for (int x = 47; x <= 50; x++)
        for (int y = 22; y <= 24; y++)
        {
            if (y == 23 && (x == 48 || x == 49))
                Expect(cells, x, y, SimHashes.Copper, 100f, x == 48 ? 280f : 320f);
            else Expect(cells, x, y, SimHashes.Vacuum, 0f, 0f);
        }
    }

    private static void CheckLanding(int seed, TerrainCell[] closed)
    {
        var open = LocalTerrain.Generate(seed, openSky: true);
        LocalTerrain.Validate(open, Table, Elements, openSky: true);
        Require(LocalTerrain.ZoneHeight(true) == 99 && LocalTerrain.ZoneHeight(false) == 126, "Zone height");
        Require(open.Count(c => c.Element == SimHashes.Unobtanium) == 314, "Open boundary");
        for (int i = 0; i < open.Length; i++)
        {
            int x = i % 64;
            int y = i / 64;
            if (x >= 16 && x <= 47 && y >= 78)
            {
                if (y > 84) Expect(open, x, y, SimHashes.Vacuum, 0f, 0f);
                else Expect(open, x, y, SimHashes.Granite, 1840f, 300f);
            }
            else if (y == 125 && x > 0 && x < 63) Expect(open, x, y, SimHashes.Vacuum, 0f, 0f);
            else if (!open[i].Equals(closed[i])) throw new Exception($"Unexpected change at ({x},{y})");
        }
        if (seed != Seed) return;
        string digest = Digest(open);
        Console.WriteLine($"Open sky SHA-256={digest}");
        Require(digest == "F52AAED44F47EF9ACE7C3013580ACEAF5185CD130CAEA0D873B4719581463088", "Landing profile changed");
        Reject(open, "open roof in closed world");
        Reject(closed, "closed landing site", true);
        open[84 * 64 + 16] = open[127 * 64];
        Reject(open, "missing ground", true);
        open[84 * 64 + 16] = open[65];
        open[85 * 64 + 47] = open[65];
        Reject(open, "obstructed landing", true);
        open[85 * 64 + 47] = open[127 * 64];
        LocalTerrain.Validate(open, Table, Elements, openSky: true);
    }

    private static void CheckWalls(TerrainCell[] cells, int left, int bottom, int right, int top)
    {
        for (int x = left - 1; x <= right + 1; x++)
        for (int y = bottom - 1; y <= top + 1; y++)
            if (x < left || x > right || y < bottom || y > top)
                Expect(cells, x, y, SimHashes.Granite, 1840f, 300f);
    }

    private static void Expect(TerrainCell[] cells, int x, int y, SimHashes id, float mass, float temperature)
    {
        TerrainCell cell = cells[y * 64 + x];
        if (cell.Element != id || cell.Mass != mass || cell.Temperature != temperature)
            throw new Exception($"Expected {id} at ({x},{y}), got {cell.Element} {cell.Mass} kg {cell.Temperature} K");
    }

    private static void CheckRejections(TerrainCell[] baseline)
    {
        void Change(int x, int y, TerrainCell cell, string reason)
        {
            var copy = (TerrainCell[])baseline.Clone();
            copy[y * 64 + x] = cell;
            Reject(copy, reason);
        }

        Reject(null, "null");
        Reject(new TerrainCell[8191], "short");
        Reject(new TerrainCell[8193], "long");
        Change(1, 1, default, "missing cell");
        Change(1, 1, new TerrainCell((SimHashes)int.MaxValue, 1f), "unknown element");
        foreach (float invalid in new[] { float.NaN, float.NegativeInfinity, float.PositiveInfinity, -1f, 0f, float.MaxValue })
        {
            Change(1, 1, new TerrainCell(SimHashes.Granite, invalid), $"mass {invalid}");
            Change(1, 1, new TerrainCell(SimHashes.Granite, 100f, invalid), $"temperature {invalid}");
        }
        Change(1, 1, new TerrainCell(SimHashes.Granite, 1841f), "over capacity");
        Change(1, 1, new TerrainCell(SimHashes.Granite, 1840f, 942f), "phase transition");
        Change(30, 25, new TerrainCell(SimHashes.Water, 500f, 272.5f), "freezing");
        Change(30, 25, new TerrainCell(SimHashes.Water, 500f, 372.5f), "boiling");
        Change(2, 120, new TerrainCell(SimHashes.Vacuum, 1f, 0f), "vacuum mass");
        Change(2, 120, new TerrainCell(SimHashes.Vacuum, 0f, float.NaN), "vacuum temperature");
        TerrainCell empty = baseline[127 * 64];
        TerrainCell rock = baseline[65];
        Change(63, 124, empty, "side leak");
        Change(32, 125, rock, "roof");
        Change(0, 126, rock, "top clearance");
        Change(9, 24, empty, "gas leak");
        Change(30, 19, empty, "liquid leak");
        Change(30, 20, rock, "blocked fall");
        Change(47, 23, rock, "thermal bridge");
        Change(49, 23, baseline[23 * 64 + 48], "no thermal gradient");
        Change(1, 120, rock, "floating rock");
        Change(2, 70, new TerrainCell(SimHashes.IronOre, 800f), "stray ore");
        var noOre = baseline.Select(cell => cell.Element == SimHashes.IronOre ? rock : cell).ToArray();
        Reject(noOre, "missing vein");

        Element water = Table[(int)SimHashes.Water];
        Table.Remove((int)SimHashes.Water);
        Reject(baseline, "missing lookup");
        Table.Add((int)SimHashes.Water, water);
        ushort index = water.idx;
        water.idx = ushort.MaxValue;
        Reject(baseline, "invalid index");
        water.idx = (ushort)Elements.Count;
        Reject(baseline, "out of bounds index");
        water.idx = 0;
        Reject(baseline, "wrong reverse lookup");
        water.idx = index;
        water.disabled = true;
        Reject(baseline, "disabled element");
        water.disabled = false;
        water.state = Element.State.Gas;
        Reject(baseline, "wrong phase");
        water.state = Element.State.Liquid;
        water.maxMass = 499f;
        Reject(baseline, "lower capacity");
        water.maxMass = 1000f;
        water.highTemp = 300f;
        Reject(baseline, "changed boiling point");
        water.highTemp = 372.5f;
        water.lowTemp = 301f;
        Reject(baseline, "changed freezing point");
        water.lowTemp = 272.5f;
    }

    private static void Reject(TerrainCell[] cells, string reason, bool openSky = false)
    {
        try
        {
            LocalTerrain.Validate(cells, Table, Elements, openSky);
        }
        catch (InvalidDataException)
        {
            rejected++;
            return;
        }
        throw new Exception($"Accepted {reason}");
    }

    private static string Digest(TerrainCell[] cells)
    {
        using (var stream = new MemoryStream())
        using (var writer = new BinaryWriter(stream))
        using (var sha = SHA256.Create())
        {
            foreach (TerrainCell cell in cells)
            {
                writer.Write((int)cell.Element);
                writer.Write(cell.Mass);
                writer.Write(cell.Temperature);
            }
            return BitConverter.ToString(sha.ComputeHash(stream.ToArray())).Replace("-", "");
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}
