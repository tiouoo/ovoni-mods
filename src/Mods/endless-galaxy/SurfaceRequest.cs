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

        internal SurfaceRequest StartRelease(WorldContainer world)
        {
            if (!Game.IsOnMainThread() || this != Current || !IsFrozen(world) || !Ready(ClusterManager.Instance) ||
                !ClusterManager.Instance.CanSave || RecoveryRequired || blocker != 0 || transfer != null)
                throw new InvalidOperationException("Planet release unavailable.");
            string reason = SaveError();
            if (reason != null) throw new InvalidDataException(reason);
            var request = new SurfaceRequest(this, world);
            transfer = request;
            try
            {
                Hold("OvoniEndlessGalaxy.Release");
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
            private float deadline = Time.realtimeSinceStartup + Timeout;
            internal bool Pending => catalog != null && catalog.transfer == this;
            internal bool Free => Pending && catalog.Moving?.Free == true;
            internal bool Cancelled { get; private set; }
            internal string Failure { get; private set; }

            internal SurfaceRequest(PlanetCatalog catalog, WorldContainer world)
            {
                this.catalog = catalog;
                this.world = world;
            }

            internal void Cancel(bool unpause = true)
            {
                if (!Pending || Cancelled) return;
                Cancelled = true;
                if (catalog.Moving == null) Finish(unpause);
                else deadline = Time.realtimeSinceStartup + Timeout;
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
                    if (!Cancelled && (!catalog.HasExclusiveLock || Time.realtimeSinceStartup >= deadline))
                    {
                        Failure = "Release interrupted.";
                        Cancel();
                        return;
                    }
                    if (catalog.Moving == null)
                    {
                        if (catalog.PausedFrames >= 3) catalog.BeginRelease(world, this);
                        return;
                    }
                    if (Time.realtimeSinceStartup >= deadline) throw new TimeoutException("Planet recovery timed out.");
                    // A competing save blocker or camera transition can temporarily delay safe recovery.
                    if (!catalog.HasExclusiveLock) return;
                    catalog.Moving.Advance(Cancelled);
                    if (catalog.Moving == null) Finish(true);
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

        private void Isolate(Exception error)
        {
            LoadError = $"Incomplete planet transfer {Moving}: {error.Message}";
            RecoveryRequired = true;
            Moving = null;
            transfer = null;
            if (speed != null && !speed.IsPaused) speed.Pause(false);
            Release(false);
            OvoniMod.Log.Warning($"{LoadError} Reload the last complete save. {error}");
        }
    }
}
