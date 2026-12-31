using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using Ovoni.Mods.EndlessGalaxy;
using static GalaxyProbe;
using static LayoutProbe;

internal static class CatalogProbe
{
    internal static void Run(string folder)
    {
        var catalog = PlanetCatalog.Current;
        var world = ClusterManager.Instance.GetWorld(9);
        WriteProbe.CheckMigration(folder);
        Require(!catalog.Migrated && RecoveryProbe.CheckRecoveredWorld() == File.ReadAllText(Path.Combine(folder, "expected.json")),
            "Catalog trial needs an intact versioned Retry save");
        var original = new ColonySnapshot();
        var grid = ClusterGrid.Instance;
        var spare = grid.cellContents.First(pair => pair.Value.Count == 0 && !grid.IsCellVisible(pair.Key)).Key;
        var record = catalog.Find(world);
        var data = Traverse.Create(catalog);
        var fields = Traverse.Create(record);
        var entries = data.Field<List<PlanetRecord>>("planets");

        void Reject<T>(Traverse<T> field, T invalid, string reason)
        {
            var valid = field.Value;
            try
            {
                field.Value = invalid;
                catalog.RebuildBindings();
                Require(catalog.LoadError != null && catalog.LoadError.StartsWith(reason, StringComparison.Ordinal),
                    $"Expected {reason}, got {catalog.LoadError}");
                using (var write = new AsteroidWrite(spare))
                {
                    try
                    {
                        write.Commit(null);
                        throw new InvalidOperationException("Invalid catalog accepted a new asteroid");
                    }
                    catch (InvalidDataException error) when (error.Message == catalog.LoadError)
                    {
                        Log($"Rejected catalog: {error.Message}");
                    }
                }
                FaultProbe.CheckSaveGuard(folder, catalog.LoadError);
                WriteProbe.CheckSaving(0);
                original.Verify();
            }
            finally
            {
                field.Value = valid;
                catalog.RebuildBindings();
            }
            Require(catalog.Find(world) == record && catalog.Find(record.location) == world, "Rebind failed");
        }

        Reject(data.Field<int>("version"), int.MaxValue, "Unsupported planet catalog version");
        Reject(data.Field<string>("colony"), Guid.NewGuid().ToString("N"), "Planet catalog colony mismatch");
        Reject(data.Field<int>("clusterSeed"), -1, "Planet catalog seed mismatch");
        Reject(entries, null, "Missing planet list");
        Reject(entries, new List<PlanetRecord> { null }, "Missing planet record");
        Reject(entries, new List<PlanetRecord> { record, record }, "Duplicate planet");
        Reject(entries, new List<PlanetRecord>(), "Planet binding count mismatch");
        Reject(fields.Field<AxialI>("location"), spare, "Mismatched planet record");
        Reject(fields.Field<bool>("openSky"), true, "Mismatched planet record");
        Reject(fields.Field<bool>("visited"), true, "Mismatched planet record");
        WriteProbe.CheckMarker(world);
        original.Verify();
        Log("T06 Catalog verified");
    }
}
