using System;
using System.IO;
using System.Linq;
using Ovoni.Mods.EndlessGalaxy;
using static GalaxyProbe;
using static LayoutProbe;

internal static class SnapshotProbe
{
    internal static PlanetSnapshot Check(WorldContainer world)
    {
        var before = new ColonySnapshot();
        var catalog = PlanetCatalog.Current;
        var record = catalog.Find(world);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        byte[] data = PlanetSnapshot.Capture(world);
        PlanetSnapshot snapshot = PlanetSnapshot.Read(data, catalog.Colony, record);
        snapshot.Verify(world);
        watch.Stop();
        Log($"Snapshot size={data.Length} roundtrip={watch.ElapsedMilliseconds}ms time={snapshot.Time:R}");
        Require(snapshot.Time == GameClock.Instance.GetTimeAsDouble() && snapshot.Sunlight == world.currentSunlightIntensity &&
            snapshot.CosmicRadiation == world.currentCosmicIntensity && snapshot.Cells.Length == 8192, "Snapshot header");
        for (int i = 0; i < snapshot.Cells.Length; i++)
        {
            int cell = Grid.XYToCell(602 + i % 64, i / 64);
            var value = snapshot.Cells[i];
            Require(value.Material.Element == Grid.Element[cell].id && value.Material.Mass == Grid.Mass[cell] &&
                value.Material.Temperature == Grid.Temperature[cell] && value.Disease.Length == 0 && value.Count == 0 &&
                value.Visible == Grid.Visible[cell] && value.Spawnable == Grid.Spawnable[cell] &&
                value.Damage == Grid.Damage[cell] && value.Properties == Grid.Properties[cell] &&
                value.Radiation == Grid.Radiation[cell] && value.Exposure == Grid.ExposedToSunlight[cell] &&
                value.Light == Grid.LightCount[cell] && value.Strength == Grid.StrengthInfo[cell] &&
                value.Insulation == Grid.Insulation[cell] && value.Zone == World.Instance.zoneRenderData.worldZoneTypes[cell],
                $"Snapshot readback at {i}");
        }
        Require(data.SequenceEqual(PlanetSnapshot.Capture(world)), "Nondeterministic snapshot");
        void Reject(byte[] invalid, string colony, string reason)
        {
            try
            {
                PlanetSnapshot.Read(invalid, colony, record);
                throw new InvalidOperationException($"Accepted damaged snapshot: {reason}");
            }
            catch (InvalidDataException e) when (e.Message.StartsWith(reason, StringComparison.Ordinal))
            {
                Log($"Snapshot rejected: {e.Message}");
            }
        }
        Reject(null, catalog.Colony, "Missing planet snapshot");
        Reject(data.Take(data.Length - 1).ToArray(), catalog.Colony, "Planet snapshot checksum");
        var changed = (byte[])data.Clone();
        changed[changed.Length / 2] ^= 1;
        Reject(changed, catalog.Colony, "Planet snapshot checksum");
        changed[0] = 99;
        Reject(changed, catalog.Colony, "Unsupported planet snapshot version");
        Reject(data, Guid.NewGuid().ToString("N"), "Planet snapshot identity");
        var location = record.location;
        try
        {
            record.location = new AxialI(location.q, location.r);
            Reject(data, catalog.Colony, "Planet snapshot identity");
        }
        finally
        {
            record.location = location;
        }
        Require(data.SequenceEqual(PlanetSnapshot.Capture(world)), "Snapshot source changed");
        before.Verify();
        return snapshot;
    }

    internal static void CheckChanged(PlanetSnapshot snapshot, WorldContainer world)
    {
        try
        {
            snapshot.Verify(world);
            throw new InvalidOperationException("Matched changed grid");
        }
        catch (InvalidDataException e) when (e.Message.StartsWith("Changed planet cell", StringComparison.Ordinal))
        {
            Log($"Snapshot mismatch detected: {e.Message}");
        }
    }
}
