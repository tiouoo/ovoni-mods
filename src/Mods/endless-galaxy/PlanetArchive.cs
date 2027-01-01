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
        private bool refreshRows;
        private static readonly AccessTools.FieldRef<ClusterManager, int> SaveBlockers =
            AccessTools.FieldRefAccess<ClusterManager, int>("saveBlockerCount");
        private WorldContainer active;
        private SaveLoader save;
        private int blocker;
        private ClusterManager manager;
        private SpeedControlScreen speed;
        internal bool Restoring => restoring != null;
        internal ArchiveRequest Pending { get; set; }

        private void BeginReadback()
        {
            var snapshots = new Dictionary<WorldContainer, PlanetSnapshot>();
            var reserved = new HashSet<int>();
            foreach (var world in frozen)
            {
                var record = Find(world);
                var snapshot = PlanetSnapshot.Read(record.snapshot, colony, record);
                snapshot.CheckAbsent(reserved);
                if (IsReleased(world)) snapshot.VerifySettings(world);
                else snapshots.Add(world, snapshot);
            }
            restoring = snapshots;
            try
            {
                Hold("OvoniEndlessGalaxy.Load");
            }
            catch
            {
                restoring = null;
                Release();
                throw;
            }
        }

        // Exposure is populated after OnSpawnComplete. Radiation messages also need a second frame to arrive.
        internal void CheckReadback(float dt)
        {
            if (blocker != 0) PausedFrames = dt == 0 ? PausedFrames + 1 : 0;
            if (dt != 0 && (Moving != null || Pending?.ChangingObjects == true))
                Isolate(new InvalidDataException("Simulation advanced during transfer."));
            if (restoring == null) return;
            try
            {
                if (dt != 0) throw new InvalidDataException("Simulation resumed during archive load.");
                if (PausedFrames == 3)
                {
                    var radiation = new List<(int cell, float amount)>();
                    ValidateBindings();
                    foreach (var pair in restoring)
                    {
                        CheckFrozenReferences(pair.Key, pair.Value);
                        pair.Value.Verify(pair.Key, radiation);
                    }
                    foreach (var change in radiation) SimMessages.ModifyRadiationOnCell(change.cell, change.amount);
                    OvoniMod.Log.Info($"Restoring radiation in {radiation.Count} archived cells.");
                }
                if (PausedFrames < 6) return;
                foreach (var pair in restoring) pair.Value.Verify(pair.Key);
            }
            catch (Exception failure)
            {
                RejectLoad(failure);
            }
            restoring = null;
            Release();
        }

        internal static bool Ready(ClusterManager manager) => manager != null && manager.PendingRocketInteriorDestructionCount == 0 &&
            manager.activeWorld != null && manager.activeWorld.IsDiscovered && SpeedControlScreen.Instance != null &&
            !Game.IsQuitting() && Game.Instance != null && !Game.Instance.IsLoading() && !DebugHandler.RevealFogOfWar &&
            !DebugHandler.TimelapseMode && CameraController.Instance != null && CameraController.Instance.activeFadeRoutine == null &&
            SaveLoader.Instance != null && !AsteroidWrite.IsProtected(SaveLoader.Instance);

        internal bool HasExclusiveLock => blocker != 0 && this == Current && manager == ClusterManager.Instance &&
            save == SaveLoader.Instance && speed == SpeedControlScreen.Instance && Ready(manager) &&
            speed.IsPaused && SaveBlockers(manager) == 1 &&
            (active == manager.activeWorld || (transfer?.Recovering == true && !Locked(manager.activeWorld)));

        internal void Hold(string description)
        {
            if (blocker != 0) throw new InvalidOperationException("Planet archive already locked.");
            PausedFrames = 0;
            manager = ClusterManager.Instance;
            active = manager.activeWorld;
            save = SaveLoader.Instance;
            speed = SpeedControlScreen.Instance;
            blocker = manager.AddSaveBlocker(description);
            speed.Pause(false);
        }

        internal void Release(bool unpause = true)
        {
            if (transfer != null || Moving != null) throw new InvalidOperationException("Cannot unlock a moving planet.");
            if (blocker == 0) return;
            if (manager != null) manager.RemoveSaveBlocker(blocker);
            blocker = 0;
            if (unpause && speed != null && speed == SpeedControlScreen.Instance && speed.IsPaused) speed.Unpause(false);
            manager = null;
            active = null;
            save = null;
            speed = null;
        }

        protected override void OnCleanUp()
        {
            transfer = null;
            Moving = null;
            Pending?.Cancel();
            Pending = null;
            restoring = null;
            Release();
            base.OnCleanUp();
        }

        // Diggable removes its task and emits digDestroyedLayer, but leaves its key in the grid.
        // Observe the actual owner during destruction, before Unity makes its components inaccessible.
        private readonly List<(int cell, GameObject marker, Chore chore)> retiredDigs =
            new List<(int, GameObject, Chore)>();

        [HarmonyPatch(typeof(Diggable), "OnCleanUp")]
        private static class RetireDig
        {
            private static void Postfix(Diggable __instance)
            {
                if (Game.IsQuitting() || __instance.GetType() != typeof(Diggable)) return;
                int cell = __instance.GetCell();
                if (!Grid.IsValidCell(cell)) return;
                var catalog = Current;
                if (catalog == null || !catalog.byId.ContainsKey(Grid.WorldIdx[cell])) return;
                var marker = __instance.gameObject;
                var identity = marker.GetComponent<KPrefabID>();
                if (identity != null && identity.PrefabTag == (Tag)DigPlacerConfig.ID &&
                    ReferenceEquals(Grid.Objects[cell, (int)ObjectLayer.DigPlacer], marker))
                    catalog.retiredDigs.Add((cell, marker, __instance.chore));
            }
        }

        private void ClearRetiredDigs()
        {
            var layer = Grid.ObjectLayers[(int)ObjectLayer.DigPlacer];
            foreach (var (cell, marker, chore) in retiredDigs)
            {
                if (marker != null || (chore != null && !chore.isComplete && !chore.isNull)) continue;
                // A new order can already own this cell. Do not send a second object-change event.
                if (layer.TryGetValue(cell, out var current) && ReferenceEquals(current, marker)) layer.Remove(cell);
            }
            retiredDigs.Clear();
        }

        // The catalog owns the transition even if the screen which requested it has closed.
        private void LateUpdate()
        {
            if (retiredDigs.Count != 0) ClearRetiredDigs();
            Pending?.Update();
            transfer?.Update();
            if (!refreshRows) return;
            refreshRows = false;
            ArchiveAccess.RefreshRows();
        }

        [HarmonyPatch(typeof(SpeedControlScreen), nameof(SpeedControlScreen.Unpause))]
        private static class Resume
        {
            private static bool Prefix(SpeedControlScreen __instance, int ___pauseCount)
            {
                if (___pauseCount != 1) return true;
                var catalog = Current;
                if (catalog == null) return true;
                if (catalog.RecoveryRequired) return false;
                if (catalog.speed != __instance) return true;
                if (catalog.Restoring || catalog.Pending?.ChangingObjects == true) return false;
                // Unbinding has native side effects. Keep the last pause until rollback is verified.
                catalog.transfer?.Cancel(false);
                if (catalog.Moving != null) return false;
                // The original method will consume the last pause itself.
                catalog.Pending?.Cancel(false);
                return true;
            }
        }

        private static void CheckFrozenReferences(WorldContainer world, PlanetSnapshot snapshot)
        {
            var blockers = ArchiveEligibility.References(world);
            if (blockers.Count != 0)
                throw new InvalidDataException($"Archived world {world.id}: {blockers[0].reason} {blockers[0].source}");
            foreach (var pipe in snapshot.Pipes) pipe.CheckVacancy(world);
        }

        internal void VerifyFrozen(WorldContainer except = null)
        {
            ValidateBindings();
            var reserved = new HashSet<int>();
            foreach (var world in frozen)
            {
                bool inactive = IsReleased(world);
                var record = Find(world);
                var snapshot = PlanetSnapshot.Read(record.snapshot, colony, record);
                snapshot.CheckAbsent(reserved);
                if (!inactive) CheckFrozenReferences(world, snapshot);
                if (world == except) continue;
                if (inactive) snapshot.VerifySettings(world);
                else snapshot.Verify(world);
            }
        }

        internal string SaveError()
        {
            if (LoadError != null) return LoadError;
            if (Pending != null || restoring != null || transfer != null || Moving != null) return "Planet archive in progress.";
            if (version == 0 && colony == null && planets?.Count == 0 && byId.Count == 0 && byLocation.Count == 0 && frozen.Count == 0)
                return null;
            try
            {
                VerifyFrozen();
                return null;
            }
            catch (Exception error)
            {
                return error.Message;
            }
        }

        internal void CommitArchive(WorldContainer world, bool archive, byte[] data)
        {
            var record = Find(world);
            if (Pending == null || record == null || record.archived == archive)
                throw new InvalidOperationException("Invalid archive transition.");
            if (record.snapshot != (archive ? null : data)) throw new InvalidDataException("Changed planet snapshot.");
            ValidateBindings();
            PlanetSnapshot.Read(data, colony, record).Verify(world);
            if (archive) frozen.Add(world);
            else frozen.Remove(world);
            record.snapshot = archive ? data : null;
            record.archived = archive;
            refreshRows = true;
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
                    if (world == null || world.id < 0) continue;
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
        private bool started;
        private PlanetCatalog catalog;
        private PlanetRecord record;
        private float deadline;
        private ObjectTransfer objects;
        private byte[] data;
        private int ready;
        internal bool ChangingObjects => IsPending && objects != null;
        internal WorldContainer Target => world;
        internal bool IsPending => catalog != null && catalog.Pending == this;
        internal bool Succeeded { get; private set; }
        internal IReadOnlyList<(ArchiveBlock reason, string source)> Blockers { get; private set; }

        internal ArchiveRequest(WorldContainer world, bool archive)
        {
            this.world = world;
            this.archive = archive;
        }

        internal void Cancel(bool unpause = true)
        {
            if (!IsPending || ChangingObjects) return;
            Reject(ArchiveBlock.Cancelled, "Archive interrupted");
            catalog.Pending = null;
            catalog.Release(unpause);
        }

        [HarmonyPatch(typeof(Game), "UnsafeSim200ms")]
        private static class Readback
        {
            private static void Postfix(float dt)
            {
                var catalog = PlanetCatalog.Current;
                catalog?.CheckReadback(dt);
            }
        }

        private void Reject(ArchiveBlock reason, string source) => Blockers = new[] { (reason, source) };

        internal void Start()
        {
            if (!Game.IsOnMainThread() || started) throw new InvalidOperationException("Invalid archive request.");
            started = true;
            try
            {
                Blockers = ArchiveEligibility.Check(world);
                if (Blockers.Count != 0) return;
                catalog = PlanetCatalog.Current;
                record = catalog.Find(world);
                if (record.archived == archive)
                {
                    Reject(ArchiveBlock.WrongState, $"world={world.id}");
                    return;
                }
                var manager = ClusterManager.Instance;
                if (!manager.CanSave || catalog.Pending != null || catalog.Restoring || !PlanetCatalog.Ready(manager))
                {
                    Reject(ArchiveBlock.Busy, $"world={world.id}");
                    return;
                }
                deadline = Time.realtimeSinceStartup + 15;
                catalog.Pending = this;
                catalog.Hold("OvoniEndlessGalaxy.Archive");
            }
            catch (Exception error)
            {
                Cancel();
                Fail(error);
            }
        }

        internal void Update()
        {
            try
            {
                if (ChangingObjects)
                {
                    if (Time.realtimeSinceStartup >= deadline) throw new TimeoutException("Object transfer timed out.");
                    if (!catalog.HasExclusiveLock || catalog.PausedFrames < ready) return;
                    if (catalog.Find(world) != record) throw new InvalidDataException("Planet binding changed.");
                    objects.Verify();
                    Commit();
                }
                else
                {
                    if (Time.realtimeSinceStartup >= deadline || !catalog.HasExclusiveLock)
                    {
                        Cancel();
                        return;
                    }
                    if (catalog.PausedFrames < 3) return;
                    Prepare();
                    if (ChangingObjects) return;
                }
            }
            catch (Exception error)
            {
                if (ChangingObjects)
                {
                    catalog.Isolate(error);
                    return;
                }
                Fail(error);
            }
            catalog.Pending = null;
            catalog.Release();
        }

        private void Prepare()
        {
            Blockers = ArchiveEligibility.Check(world);
            if (Blockers.Count != 0) return;
            if (record != catalog.Find(world) || record.archived == archive)
            {
                Reject(ArchiveBlock.WrongState, $"world={world.id}");
                return;
            }
            catalog.VerifyFrozen();
            data = archive ? PlanetSnapshot.Capture(world) : record.snapshot;
            var snapshot = PlanetSnapshot.Read(data, catalog.Colony, record);
            snapshot.Verify(world);
            if (!snapshot.HasObjects)
            {
                Commit();
                return;
            }
            objects = new ObjectTransfer(world, archive, snapshot);
            ready = catalog.PausedFrames + 5;
            objects.Begin();
        }

        private void Commit()
        {
            catalog.CommitArchive(world, archive, data);
            Succeeded = true;
        }

        internal void Fail(Exception error)
        {
            Reject(ArchiveBlock.InvalidSnapshot, error.Message);
            if (!(error is InvalidDataException || error is IOException))
                OvoniMod.Log.Warning($"Archive failed: {error}");
        }
    }
}
