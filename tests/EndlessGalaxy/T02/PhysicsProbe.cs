using System;
using Ovoni.Mods.EndlessGalaxy;
using static GalaxyProbe;
using static LayoutProbe;

internal static class PhysicsProbe
{
    private static float ReadMass(int cell, SimHashes element)
    {
        return Grid.Element[cell].id == element ? Grid.Mass[cell] : 0f;
    }

    internal static void Trace(int step)
    {
        int Cell(int x, int y) => Grid.XYToCell(602 + x, y);
        int bottom = Cell(0, 0);
        Log($"Readback step={step} corner={Grid.Element[bottom].id}/{Grid.Mass[bottom]} " +
            $"oxygen={ReadMass(Cell(10, 24), SimHashes.Oxygen)} water={ReadMass(Cell(30, 25), SimHashes.Water)} " +
            $"copper={Grid.Temperature[Cell(48, 23)]},{Grid.Temperature[Cell(49, 23)]}");
    }

    internal static void Check(TerrainCell[] terrain, int step, WorldContainer target = null, int expectedOre = 214)
    {
        Vector2I offset = target == null ? new Vector2I(602, 0) : target.WorldOffset;
        int id = target == null ? 9 : target.id;
        int Cell(int x, int y) => Grid.XYToCell(offset.x + x, offset.y + y);
        float Mass(int x, int y, SimHashes element) => ReadMass(Cell(x, y), element);
        float oxygen = 0f;
        float water = 0f;
        float falling = 0f;
        for (int i = 0; i < 6; i++)
        {
            oxygen += Mass(10 + i, 24, SimHashes.Oxygen);
            water += Mass(30, 20 + i, SimHashes.Water);
            foreach (var particle in FallingWater.instance.GetInfo(Cell(30, 20 + i)))
            {
                Require(ElementLoader.elements[particle.Key].id == SimHashes.Water, "Unexpected liquid particle");
                falling += particle.Value;
            }
        }
        float gasSource = Mass(10, 24, SimHashes.Oxygen);
        float waterSource = Mass(30, 25, SimHashes.Water);
        float cold = Grid.Temperature[Cell(48, 23)];
        float hot = Grid.Temperature[Cell(49, 23)];
        Log($"step={step} oxygen={oxygen:R} source={gasSource:R} end={Mass(15, 24, SimHashes.Oxygen):R} " +
            $"water={water:R} source={waterSource:R} bottom={Mass(30, 20, SimHashes.Water):R} falling={falling:R} " +
            $"copper={cold:R},{hot:R}");
        int boundary = 0;
        int ore = 0;
        int vacuum = 0;
        for (int i = 0; i < terrain.Length; i++)
        {
            int x = i % 64;
            int y = i / 64;
            int cell = Cell(x, y);
            SimHashes actual = ElementLoader.elements[Grid.ElementIdx[cell]].id;
            float temperature = Grid.Temperature[cell];
            float mass = Grid.Mass[cell];
            bool gasCell = y == 24 && x >= 10 && x <= 15;
            bool waterCell = x == 30 && y >= 20 && y <= 25;
            bool matches = actual == terrain[i].Element && mass == terrain[i].Mass;
            if (Grid.IsCellBiomeSpaceBiome(cell) != (y >= 126))
                throw new InvalidOperationException($"Wrong space zone ({x},{y})");
            if (gasCell) matches = actual == SimHashes.Oxygen || actual == SimHashes.Vacuum;
            if (waterCell) matches = actual == SimHashes.Water || actual == SimHashes.Vacuum;
            if (!matches || Grid.WorldIdx[cell] != id || Grid.Element[cell].id != actual ||
                !(temperature >= 0 && temperature <= 10000) || !(mass >= 0 && mass < float.PositiveInfinity) ||
                (actual == SimHashes.Vacuum ? mass != 0 : temperature <= 0))
                throw new InvalidOperationException($"step={step} ({x},{y}) owner={Grid.WorldIdx[cell]} " +
                    $"actual={actual}/{Grid.Element[cell].id} mass={mass:R} T={temperature:R} " +
                    $"initial={terrain[i].Element} mass={terrain[i].Mass}");
            if (actual == SimHashes.Unobtanium) boundary++;
            if (actual == SimHashes.IronOre) ore++;
            if (actual == SimHashes.Vacuum) vacuum++;
        }
        Log($"Verified cells={terrain.Length} boundary={boundary} ore={ore} vacuum={vacuum}");
        Require(boundary == 376 && ore == expectedOre, "Missing boundary or ore");
        Require(Math.Abs(oxygen - 1.5f) <= 0.001f, "Oxygen mass changed");
        // Returning particles may still be queued between AddRemoveSubstance and the next grid refresh.
        Require(water + falling <= 500.05f, "Excess water");
        if (step >= 50)
        {
            Require(gasSource < 1.5f && Mass(15, 24, SimHashes.Oxygen) > 0, "No gas diffusion");
            Require(falling == 0 && Math.Abs(water - 500f) <= 0.05f && waterSource < 500f &&
                Mass(30, 20, SimHashes.Water) > 0, "Water did not settle");
            Require(cold > 280.01f && hot < 319.99f, "No heat exchange");
        }
    }
}
