using System;
using HarmonyLib;
using Ovoni.Mods.EndlessGalaxy;
using static GalaxyProbe;
using static LayoutProbe;

[HarmonyPatch]
internal static class WriteTrace
{
    private static TerrainCell[] expected;
    private static bool[] seen;
    private static int allocations;
    private static int registrations;
    private static int messages;
    private static int zones;
    private static bool samples;

    private static int id;
    private static Vector2I offset;

    internal static void Begin(TerrainCell[] terrain, int worldId = 9, int x = 602, int y = 0)
    {
        allocations = registrations = messages = zones = 0;
        samples = false;
        id = worldId;
        offset = new Vector2I(x, y);
        expected = terrain;
        seen = new bool[terrain.Length];
    }

    internal static void End()
    {
        expected = null;
        Log($"Trace allocations={allocations} registrations={registrations} zones={zones} ModifyCell={messages}");
    }

    internal static void CheckCounts(int worlds, int writes)
    {
        Require(allocations == worlds && registrations == worlds && zones == worlds * 8064 && messages == writes,
            $"Unexpected allocations={allocations} registrations={registrations} zones={zones} writes={messages}");
        for (int i = 0; i < expected.Length; i++)
            if (seen[i] != (worlds > 0 && expected[i].Element != SimHashes.Vacuum))
                throw new InvalidOperationException($"Wrong message coverage at local index {i}");
    }

    [HarmonyPrefix, HarmonyPatch(typeof(SimMessages), nameof(SimMessages.SimDataResizeGridAndInitializeVacuumCells))]
    private static void Allocate(Vector2I grid_size, int width, int height, int x_offset, int y_offset)
    {
        if (expected == null) return;
        allocations++;
        Log($"Allocate grid={grid_size} size={width}x{height} offset={x_offset},{y_offset}");
        Require(allocations == 1 && registrations == 0 && !ClusterManager.Instance.CanSave &&
            grid_size == new Vector2I(736, 304) && width == 64 && height == 128 && x_offset == offset.x && y_offset == offset.y,
            "Unexpected allocation");
    }

    [HarmonyPrefix, HarmonyPatch(typeof(ClusterManager), nameof(ClusterManager.RegisterWorldContainer))]
    private static void Register()
    {
        if (expected == null) return;
        registrations++;
        Require(allocations == 1 && registrations == 1 && !ClusterManager.Instance.CanSave, "Unexpected registration");
    }

    [HarmonyPrefix, HarmonyPatch(typeof(SimMessages), nameof(SimMessages.ModifyCellWorldZone))]
    private static void Zone(int cell, byte zone_id)
    {
        if (expected == null) return;
        if (zones >= 8064 || cell != Grid.XYToCell(offset.x + zones % 64, offset.y + zones / 64) ||
            Grid.WorldIdx[cell] != id || zone_id != (byte)ProcGen.SubWorld.ZoneType.Sandstone ||
            ClusterManager.Instance.CanSave || messages > 0)
            throw new InvalidOperationException($"Invalid zone {zone_id} at cell {cell}");
        zones++;
    }

    [HarmonyPrefix, HarmonyPatch(typeof(SimMessages), nameof(SimMessages.ModifyCell))]
    private static void Modify(int gameCell, ushort elementIdx, float temperature, float mass, byte disease_idx,
        int disease_count, SimMessages.ReplaceType replace_type, bool do_vertical_solid_displacement, int callbackIdx)
    {
        if (expected == null) return;
        messages++;
        int x = gameCell % 736 - offset.x;
        int y = gameCell / 736 - offset.y;
        if (x < 0 || x >= 64 || y < 0 || y >= 128 || registrations != 1 ||
            Grid.WorldIdx[gameCell] != id || ClusterManager.Instance.CanSave)
            throw new InvalidOperationException($"Unexpected write at {gameCell} ({x},{y})");
        int i = y * 64 + x;
        TerrainCell cell = expected[i];
        bool sample = cell.Element == SimHashes.Copper || cell.Element == SimHashes.Oxygen || cell.Element == SimHashes.Water;
        if (seen[i] || (samples && !sample) || cell.Element == SimHashes.Vacuum ||
            elementIdx != ElementLoader.elementTable[(int)cell.Element].idx || temperature != cell.Temperature ||
            mass != cell.Mass || disease_idx != byte.MaxValue || disease_count != 0 ||
            replace_type != SimMessages.ReplaceType.Replace || do_vertical_solid_displacement || callbackIdx != -1)
            throw new InvalidOperationException($"Bad write ({x},{y}) idx={elementIdx} mass={mass} T={temperature} expected={cell.Element}");
        seen[i] = true;
        samples = sample;
    }
}
