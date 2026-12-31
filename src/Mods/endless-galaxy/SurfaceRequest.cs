using System;
using System.IO;
using Ovoni.Common;
using UnityEngine;

namespace Ovoni.Mods.EndlessGalaxy
{
    internal sealed partial class PlanetCatalog
    {
        private SurfaceRequest transfer;
        internal bool RecoveryRequired { get; private set; }

        internal SurfaceRequest StartRelease(WorldContainer world) => StartTransfer(world, false);
        internal SurfaceRequest StartRestore(WorldContainer world) => StartTransfer(world, true);

        private SurfaceRequest StartTransfer(WorldContainer world, bool restore)
        {
            if (!Game.IsOnMainThread() || this != Current || !IsFrozen(world) || !Ready(ClusterManager.Instance) ||
                !ClusterManager.Instance.CanSave || RecoveryRequired || blocker != 0 || transfer != null || IsReleased(world) != restore)
                throw new InvalidOperationException("Planet release unavailable.");
            string reason = SaveError();
            if (reason != null) throw new InvalidDataException(reason);
            var request = new SurfaceRequest(this, world, restore);
            transfer = request;
            try
            {
                Hold(restore ? "OvoniEndlessGalaxy.Restore" : "OvoniEndlessGalaxy.Release");
                return request;
            }
            catch
            {
                request.Cancel();
                throw;
            }
        }

        internal sealed class SurfaceRequest
        {
            private const float Timeout = 15;
            private readonly PlanetCatalog catalog;
            private readonly WorldContainer world;
            private readonly bool restore;
            private float deadline = Time.realtimeSinceStartup + Timeout;
            internal bool Pending => catalog != null && catalog.transfer == this;
            internal bool Free => Pending && !restore && catalog.Moving?.Free == true;
            internal bool Succeeded { get; private set; }
            internal bool Recovering { get; private set; }
            internal bool Cancelled { get; private set; }
            internal string Failure { get; private set; }

            internal SurfaceRequest(PlanetCatalog catalog, WorldContainer world, bool restore)
            {
                this.catalog = catalog;
                this.world = world;
                this.restore = restore;
            }

            internal void CommitRelease()
            {
                if (!Game.IsOnMainThread() || !Free || Cancelled || !catalog.HasExclusiveLock || Time.realtimeSinceStartup >= deadline)
                    throw new InvalidOperationException("Planet release cannot be committed.");
                try
                {
                    catalog.Moving.CommitRelease();
                    Succeeded = true;
                    Finish(true);
                }
                catch (Exception error)
                {
                    Failure = error.Message;
                    Cancel();
                    throw;
                }
            }

            internal void Cancel(bool unpause = true)
            {
                if (!Pending || Recovering) return;
                if (catalog.Moving == null)
                {
                    Cancelled = true;
                    Finish(unpause);
                    return;
                }
                // A restore that already allocated native cells must finish binding the frozen planet.
                Cancelled = !restore;
                Recovering = true;
                deadline = Time.realtimeSinceStartup + Timeout;
            }

            private void Finish(bool unpause)
            {
                catalog.transfer = null;
                catalog.Release(unpause);
            }

            internal void Update()
            {
                try
                {
                    if (!Recovering && (!catalog.HasExclusiveLock || Time.realtimeSinceStartup >= deadline))
                    {
                        Failure = restore ? "Restore interrupted." : "Release interrupted.";
                        Cancel();
                        return;
                    }
                    if (catalog.Moving == null)
                    {
                        if (catalog.PausedFrames < 3) return;
                        if (restore) catalog.BeginRestore(world);
                        else catalog.BeginRelease(world, this);
                        return;
                    }
                    if (Time.realtimeSinceStartup >= deadline) throw new TimeoutException("Planet recovery timed out.");
                    // A competing save blocker or camera transition can temporarily delay safe recovery.
                    if (!catalog.HasExclusiveLock) return;
                    catalog.Moving.Advance(Cancelled);
                    if (catalog.Moving == null)
                    {
                        // After allocation a restore finishes at a verified, still frozen planet.
                        Succeeded = restore;
                        Finish(true);
                    }
                }
                catch (Exception error)
                {
                    Failure = error.Message;
                    if (catalog.Moving == null)
                    {
                        Cancel();
                        return;
                    }
                    catalog.Isolate(error);
                }
            }
        }

        internal void Isolate(Exception error)
        {
            string step = Pending != null ? $"objects on world {Pending.Target?.id}" : Moving.ToString();
            Pending?.Fail(error);
            Pending = null;
            LoadError = $"Incomplete planet transfer {step}: {error.Message}";
            RecoveryRequired = true;
            Moving = null;
            transfer = null;
            if (speed != null && !speed.IsPaused) speed.Pause(false);
            Release(false);
            OvoniMod.Log.Warning($"{LoadError} Reload the last complete save. {error}");
        }
    }
}
