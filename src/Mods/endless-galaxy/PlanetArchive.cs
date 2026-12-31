using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using Ovoni.Common;
using UnityEngine;

namespace Ovoni.Mods.EndlessGalaxy
{
    internal sealed partial class PlanetCatalog
    {
        private readonly HashSet<WorldContainer> frozen = new HashSet<WorldContainer>();
        private Dictionary<WorldContainer, PlanetSnapshot> restoring;
        private int readbacks;
        private int loadBlocker;
        internal bool Restoring => restoring != null;
        internal ArchiveRequest Pending { get; set; }

        private void BeginReadback()
        {
            var snapshots = new Dictionary<WorldContainer, PlanetSnapshot>();
            foreach (var world in frozen)
            {
                var record = Find(world);
                snapshots.Add(world, PlanetSnapshot.Read(record.snapshot, colony, record));
            }
            readbacks = 0;
            SpeedControlScreen.Instance.Pause(false);
            loadBlocker = ClusterManager.Instance.AddSaveBlocker("OvoniEndlessGalaxy.Load");
            restoring = snapshots;
        }

        // Exposure is populated after OnSpawnComplete. Radiation messages also need a second frame to arrive.
        internal void CheckReadback(float dt)
        {
            if (restoring == null) return;
            try
            {
                if (dt != 0) throw new InvalidDataException("Simulation resumed during archive load.");
                readbacks++;
                if (readbacks == 3)
                {
                    var radiation = new List<(int cell, float amount)>();
                    foreach (var pair in restoring) pair.Value.Verify(pair.Key, radiation);
                    foreach (var change in radiation) SimMessages.ModifyRadiationOnCell(change.cell, change.amount);
                    OvoniMod.Log.Info($"Restoring radiation in {radiation.Count} archived cells.");
                }
                if (readbacks < 6) return;
                foreach (var pair in restoring) pair.Value.Verify(pair.Key);
            }
            catch (Exception failure)
            {
                RejectLoad(failure);
            }
            restoring = null;
            ClusterManager.Instance.RemoveSaveBlocker(loadBlocker);
            if (SpeedControlScreen.Instance.IsPaused) SpeedControlScreen.Instance.Unpause(false);
        }

        internal string SaveError()
        {
            if (LoadError != null) return LoadError;
            if (Pending != null || restoring != null) return "Planet archive in progress.";
            if (frozen.Count == 0) return null;
            try
            {
                ValidateBindings();
                foreach (var world in frozen)
                {
                    var record = Find(world);
                    PlanetSnapshot.Read(record.snapshot, colony, record).Verify(world);
                }
                return null;
            }
            catch (Exception error)
            {
                return error.Message;
            }
        }

        internal void CommitArchive(WorldContainer world, bool archive)
        {
            var record = Find(world);
            if (Pending == null || record == null || record.archived == archive)
                throw new InvalidOperationException("Invalid archive transition.");
            byte[] data = archive ? PlanetSnapshot.Capture(world) : record.snapshot;
            PlanetSnapshot.Read(data, colony, record).Verify(world);
            if (archive) frozen.Add(world);
            else frozen.Remove(world);
            record.snapshot = archive ? data : null;
            record.archived = archive;
        }

        // The game reuses its region list. Only substitute the list delivered to the native simulation.
        [HarmonyPatch(typeof(SimMessages), nameof(SimMessages.NewGameFrame))]
        private static class FrozenRegions
        {
            private static void Prefix(ref List<Game.SimActiveRegion> activeRegions)
            {
                var catalog = Current;
                if (catalog == null || catalog.frozen.Count == 0) return;
                List<Game.SimActiveRegion> filtered = null;
                foreach (var world in catalog.frozen)
                {
                    if (world == null) continue;
                    for (int i = activeRegions.Count - 1; i >= 0; i--)
                    {
                        var region = activeRegions[i].region;
                        if (region.first != world.WorldOffset || region.second != world.WorldOffset + world.WorldSize) continue;
                        filtered ??= new List<Game.SimActiveRegion>(activeRegions);
                        filtered.Remove(activeRegions[i]);
                    }
                }
                if (filtered != null && filtered.Count > 0) activeRegions = filtered;
            }
        }
    }

    internal sealed class ArchiveRequest
    {
        private readonly WorldContainer world;
        private readonly bool archive;
        private int pausedFrames;
        private bool started;
        private bool cancelled;
        internal bool Succeeded { get; private set; }
        internal IReadOnlyList<(ArchiveBlock reason, string source)> Blockers { get; private set; }

        internal ArchiveRequest(WorldContainer world, bool archive)
        {
            this.world = world;
            this.archive = archive;
        }

        internal void Cancel() => cancelled = true;

        [HarmonyPatch(typeof(Game), "UnsafeSim200ms")]
        private static class Readback
        {
            private static void Postfix(float dt)
            {
                var catalog = PlanetCatalog.Current;
                catalog?.CheckReadback(dt);
                var request = catalog?.Pending;
                if (request == null) return;
                if (dt > 0) request.pausedFrames = 0;
                else request.pausedFrames++;
            }
        }

        private void Reject(ArchiveBlock reason, string source) => Blockers = new[] { (reason, source) };

        internal IEnumerator<object> Run()
        {
            if (!Game.IsOnMainThread() || started) throw new InvalidOperationException("Invalid archive request.");
            started = true;
            Blockers = ArchiveEligibility.Check(world);
            if (Blockers.Count != 0) yield break;
            var catalog = PlanetCatalog.Current;
            var manager = ClusterManager.Instance;
            var speed = SpeedControlScreen.Instance;
            var game = Game.Instance;
            var record = catalog.Find(world);
            if (record.archived == archive)
            {
                Reject(ArchiveBlock.WrongState, $"world={world.id}");
                yield break;
            }
            if (!manager.CanSave || AsteroidWrite.IsProtected(SaveLoader.Instance) || manager.PendingRocketInteriorDestructionCount != 0 ||
                catalog.Pending != null || catalog.Restoring || manager.activeWorld == null || !manager.activeWorld.IsDiscovered ||
                speed == null || game.IsLoading() || Game.IsQuitting() || DebugHandler.RevealFogOfWar)
            {
                Reject(ArchiveBlock.Busy, $"world={world.id}");
                yield break;
            }

            int blocker = manager.AddSaveBlocker("OvoniEndlessGalaxy.Archive");
            catalog.Pending = this;
            try
            {
                speed.Pause(false);
                float deadline = Time.realtimeSinceStartup + 15;
                while (pausedFrames < 3 && !cancelled && Time.realtimeSinceStartup < deadline && speed != null && speed.IsPaused)
                    yield return null;
                if (cancelled || speed == null || !speed.IsPaused || pausedFrames < 3 || game == null || game != Game.Instance ||
                    game.IsLoading() || Game.IsQuitting() || manager != ClusterManager.Instance || manager.activeWorld == null ||
                    catalog != PlanetCatalog.Current || manager.PendingRocketInteriorDestructionCount != 0 || DebugHandler.RevealFogOfWar)
                {
                    Reject(ArchiveBlock.Cancelled, "Archive interrupted");
                    yield break;
                }
                Blockers = ArchiveEligibility.Check(world);
                if (Blockers.Count != 0) yield break;
                if (record != catalog.Find(world) || record.archived == archive)
                {
                    Reject(ArchiveBlock.WrongState, $"world={world.id}");
                    yield break;
                }
                try
                {
                    catalog.CommitArchive(world, archive);
                    Succeeded = true;
                }
                catch (Exception error) when (error is InvalidDataException || error is IOException)
                {
                    Reject(ArchiveBlock.InvalidSnapshot, error.Message);
                }
            }
            finally
            {
                if (catalog != null) catalog.Pending = null;
                if (manager != null) manager.RemoveSaveBlocker(blocker);
                if (speed != null && speed == SpeedControlScreen.Instance && speed.IsPaused) speed.Unpause(false);
            }
        }
    }
}
