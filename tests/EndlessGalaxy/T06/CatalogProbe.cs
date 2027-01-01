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
        Require(!catalog.Migrated && RecoveryProbe.CheckRecoveredWorld() == SaveTrial.ReadCheckpoint(Path.Combine(folder, "expected.json")),
            "Catalog trial needs an intact versioned Retry save");
        var original = new ColonySnapshot();
        var grid = ClusterGrid.Instance;
        var spare = grid.cellContents.First(pair => pair.Value.Count == 0 && !grid.IsCellVisible(pair.Key)).Key;
        var record = catalog.Find(world);
        var data = Traverse.Create(catalog);
        var fields = Traverse.Create(record);
        var entries = data.Field<List<PlanetRecord>>("planets");

        void CheckInvalid(string reason)
        {
            var rejection = ArchiveProbe.Reject(world).Single();
            Require(rejection.reason == ArchiveBlock.InvalidBinding && rejection.source.StartsWith(reason, StringComparison.Ordinal),
                $"Expected invalid binding {reason}, got {rejection}");
        }

        void Reject<T>(Traverse<T> field, T invalid, string reason)
        {
            var valid = field.Value;
            try
            {
                field.Value = invalid;
                CheckInvalid(reason);
                Require(catalog.LoadError == null, "Archive check changed catalog status");
                FaultProbe.CheckSaveGuard(folder, reason);
                catalog.RebuildBindings();
                CheckInvalid(reason);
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
        Reject(fields.Field<string>("name"), "T06", "Mismatched planet record");
        Reject(fields.Field<int>("seed"), -1, "Mismatched planet record");
        Reject(fields.Field<int>("generationRules"), 99, "Unsupported planet generation rules");
        Reject(fields.Field<bool>("openSky"), true, "Mismatched planet record");
        Reject(fields.Field<bool>("visited"), true, "Mismatched planet record");
        Reject(fields.Field<bool>("archived"), true, "Invalid archive state");
        Reject(fields.Field<byte[]>("snapshot"), new byte[1], "Invalid archive state");
        var index = data.Field<Dictionary<AxialI, WorldContainer>>("byLocation").Value;
        try
        {
            index[record.location] = ClusterManager.Instance.GetStartWorld();
            CheckInvalid("Stale planet binding");
            index.Remove(record.location);
            CheckInvalid("Planet index count mismatch");
            Require(!index.ContainsKey(record.location), "Repaired index during inspection");
        }
        finally
        {
            catalog.RebuildBindings();
        }
        Require(ArchiveProbe.Reject(null).Single().reason == ArchiveBlock.MissingWorld, "Missing world accepted");
        ArchiveProbe.CheckWithStacks(world, "index restored", Array.Empty<ArchiveBlock>());
        WriteProbe.CheckMarker(world);
        original.Verify();
        Log("T06 Catalog verified");
    }
}
