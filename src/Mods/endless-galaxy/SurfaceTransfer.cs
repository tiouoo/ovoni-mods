using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using Klei;
using UnityEngine;
using static Ovoni.Mods.EndlessGalaxy.AsteroidPlacement;

namespace Ovoni.Mods.EndlessGalaxy
{
    internal sealed partial class PlanetCatalog
    {
        internal int PausedFrames { get; private set; }
        internal SurfaceTransfer Moving { get; private set; }

        internal SurfaceTransfer BeginRelease(WorldContainer world, SurfaceRequest owner = null)
        {
            if (!Game.IsOnMainThread() || !HasExclusiveLock || Restoring || Moving != null || Pending != null ||
                transfer != owner || PausedFrames < 3 || !IsFrozen(world) || IsReleased(world))
                throw new InvalidOperationException("Planet release requires a locked, paused archive.");
            VerifyFrozen(world);
            var move = new SurfaceTransfer(this, world);
            Moving = move;
            move.Detach();
            return move;
        }

        private void BeginRestore(WorldContainer world)
        {
            VerifyFrozen();
            Moving = new SurfaceTransfer(this, world, true);
            Moving.Allocate();
        }

        internal sealed class SurfaceTransfer
        {
            private enum Phase { Bound, Releasing, Free, Allocating, Writing, Complete }
            private static readonly AccessTools.FieldRef<WorldContainer, Vector2I> Offset =
                AccessTools.FieldRefAccess<WorldContainer, Vector2I>("worldOffset");
            private static readonly AccessTools.FieldRef<WorldContainer, Vector2I> Dimensions =
                AccessTools.FieldRefAccess<WorldContainer, Vector2I>("worldSize");
            private readonly PlanetCatalog catalog;
            private readonly ClusterManager manager;
            private readonly WorldContainer world;
            private readonly PlanetRecord record;
            private readonly PlanetSnapshot snapshot;
            private readonly WorldDetailSave.OverworldCell region;
            private readonly int regionIndex;
            private readonly SurfaceSettings settings;
            private readonly Grid.VisFlags[] flags;
            private readonly Vector2I origin;
            private readonly float perimeter;
            private readonly int id;
            private readonly byte[] payload;
            private readonly ReleasedSurface detached;
            private Phase phase;
            private int ready;

            internal bool Free => phase == Phase.Free;
            public override string ToString() => $"{phase} ({record.location.r},{record.location.q}) id={id} offset=({origin})";

            internal void Advance(bool rollback)
            {
                if (catalog.PausedFrames < ready) return;
                switch (phase)
                {
                    case Phase.Releasing:
                        FinishRelease();
                        break;
                    case Phase.Free:
                        if (rollback) Allocate();
                        break;
                    case Phase.Allocating:
                        Restore();
                        break;
                    case Phase.Writing:
                        FinishRestore();
                        break;
                    default:
                        throw new InvalidOperationException($"Unexpected transfer phase {phase}.");
                }
            }

            internal SurfaceTransfer(PlanetCatalog catalog, WorldContainer world, bool restore = false)
            {
                this.catalog = catalog;
                manager = catalog.manager;
                this.world = world;
                if (restore)
                {
                    var surface = catalog.released[world];
                    record = surface.Record;
                    snapshot = PlanetSnapshot.Read(record.snapshot, catalog.colony, record);
                    settings = surface.Settings;
                    flags = surface.Flags;
                    perimeter = surface.Perimeter;
                    id = manager.WorldContainers.Count;
                    origin = FindOffset();
                    SurfaceGrid.CheckBounds(origin);
                    SurfaceSettings.CheckFree(id);
                    region = AsteroidWrite.PrepareZone(origin, LocalTerrain.ZoneHeight(record.openSky));
                    regionIndex = SurfaceGrid.Regions.Count;
                    phase = Phase.Free;
                    return;
                }
                id = world.id;
                origin = world.WorldOffset;
                var worlds = manager.WorldContainers;
                if (id != worlds.Count - 1 || worlds[id] != world || !world.worldInventory.enabled ||
                    world.worldInventory.WorldContainer != world || world.GetChildWorldIds().Count != 0)
                    throw new InvalidDataException("Only the last independent world can be released.");
                for (int i = 0; i < id; i++)
                {
                    if (worlds[i].id != i) throw new InvalidDataException("World indices are not contiguous.");
                    CheckGap(origin, worlds[i].WorldOffset, worlds[i].WorldSize);
                }
                // Refuse before WorldRemoved if the native allocator would choose a different rectangle on rollback.
                var remaining = worlds.GetRange(0, id);
                var dimensions = BestFit.GetGridOffset(remaining, manager.PendingRocketInteriorDestructions, Size, out var placement);
                ValidateBounds(placement, dimensions);
                if (placement != origin) throw new InvalidDataException("Original allocation cannot be recovered.");
                var timer = UnityEngine.Object.FindFirstObjectByType<Timelapser>();
                if (timer != null && (timer.CapturingTimelapseScreenshot ||
                    Traverse.Create(timer).Field<List<int>>("worldsToScreenshot").Value.Contains(id)))
                    throw new InvalidOperationException("World has a pending screenshot.");
                record = catalog.Find(world);
                snapshot = PlanetSnapshot.Read(record.snapshot, catalog.colony, record);
                snapshot.Verify(world);
                perimeter = SurfaceGrid.CheckBarrier(origin);
                region = SurfaceGrid.Region(origin, record.openSky);
                regionIndex = SurfaceGrid.Regions.IndexOf(region);
                InventoryEvents.Verify(world.worldInventory, true);
                settings = new SurfaceSettings(world);
                flags = new Grid.VisFlags[snapshot.Cells.Length];
                for (int i = 0; i < flags.Length; i++)
                {
                    int cell = GameCell(origin, i);
                    if ((Grid.BuildMasks[cell] & ~Grid.BuildFlags.Solid) != 0 || Grid.NavValidatorMasks[cell] != 0 ||
                        Grid.NavMasks[cell] != 0 || Grid.LightCount[cell] != 0 || Grid.Properties[cell] != 0 ||
                        FallingWater.instance.GetInfo(cell).Count != 0)
                        throw new InvalidDataException($"Unsupported cell state for release at {cell}.");
                    flags[i] = Grid.VisMasks[cell];
                }
                payload = new ReleasedSurface(record, settings, flags, perimeter).Encode(world);
                detached = ReleasedSurface.Decode(world, record, payload);
            }

            private void RequirePhase(Phase expected)
            {
                if (!Game.IsOnMainThread() || catalog.Moving != this || phase != expected ||
                    !catalog.HasExclusiveLock || catalog.PausedFrames < ready)
                    throw new InvalidOperationException($"Planet transfer unavailable at {phase}.");
            }

            private void RefreshAlert()
            {
                var map = ClusterMapScreen.Instance;
                if (map == null) return;
                var icon = map.GetEntityVisAnim(world.GetComponent<AsteroidGridEntity>());
                if (icon != null && icon.alertVignette != null) icon.alertVignette.worldID = world.id;
            }

            internal void Detach()
            {
                RequirePhase(Phase.Bound);
                // Removal listeners still query the parent and the old world ID.
                manager.UnregisterWorldContainer(world);
                catalog.byId.Remove(id);
                settings.Remove(id);
                InventoryEvents.Detach(world.worldInventory);
                world.SetID(-1);
                Offset(world) = Vector2I.zero;
                Dimensions(world) = Vector2I.zero;
                SurfaceGrid.Regions.RemoveAt(regionIndex);
                RefreshAlert();
                SurfaceGrid.Release(origin);
                phase = Phase.Releasing;
                ready = catalog.PausedFrames + 5;
            }

            internal void FinishRelease()
            {
                RequirePhase(Phase.Releasing);
                SurfaceGrid.SyncEmpty(origin, false);
                SurfaceSettings.CheckFree(id);
                if (manager.GetWorld(id) != null || manager.WorldContainers.Contains(world) || catalog.byId.ContainsKey(id) ||
                    catalog.Find(record.location) != world || !catalog.IsFrozen(world) || world.id != -1 || world.worldInventory.enabled)
                    throw new InvalidDataException("Released world is still bound.");
                phase = Phase.Free;
            }

            internal void CommitRelease()
            {
                RequirePhase(Phase.Free);
                SurfaceSettings.CheckFree(id);
                catalog.released.Add(world, detached);
                record.releasedSurface = payload;
                try
                {
                    catalog.VerifyFrozen();
                }
                catch
                {
                    catalog.released.Remove(world);
                    record.releasedSurface = null;
                    throw;
                }
                phase = Phase.Complete;
                catalog.Moving = null;
            }

            internal void Allocate()
            {
                RequirePhase(Phase.Free);
                SurfaceSettings.CheckFree(id);
                if (manager.WorldContainers.Count != id || FindOffset() != origin)
                    throw new InvalidDataException("Original world space unavailable.");
                AsteroidWrite.PrepareZone(origin, LocalTerrain.ZoneHeight(record.openSky));
                if (!Grid.GetFreeGridSpace(Size, out var offset) || offset != origin)
                    throw new InvalidOperationException("Unexpected native allocation.");
                phase = Phase.Allocating;
                ready = catalog.PausedFrames + 5;
            }

            private Vector2I FindOffset() => AsteroidPlacement.Find(manager.WorldContainers, manager.PendingRocketInteriorDestructions);

            internal void Restore()
            {
                RequirePhase(Phase.Allocating);
                SurfaceGrid.SyncEmpty(origin, true);
                if (manager.WorldContainers.Count != id || manager.GetWorld(id) != null || catalog.byId.ContainsKey(id))
                    throw new InvalidDataException("World slot claimed during recovery.");
                world.SetID(id);
                Offset(world) = origin;
                Dimensions(world) = Size;
                manager.RegisterWorldContainer(world);
                catalog.released.Remove(world);
                record.releasedSurface = null;
                catalog.byId.Add(id, record);
                SurfaceGrid.Regions.Insert(regionIndex, region);
                SurfaceGrid.Restore(world, snapshot, flags, perimeter);
                InventoryEvents.Attach(world.worldInventory);
                settings.Restore(world);
                manager.BoxingTrigger((int)GameHashes.WorldAdded, id);
                RefreshAlert();
                phase = Phase.Writing;
                ready = catalog.PausedFrames + 5;
            }

            internal void FinishRestore()
            {
                RequirePhase(Phase.Writing);
                InventoryEvents.Verify(world.worldInventory, true);
                Pathfinding.Instance.UpdateNavGrids();
                catalog.VerifyFrozen();
                snapshot.Verify(world);
                if (SurfaceGrid.CheckBarrier(origin) != perimeter || SurfaceGrid.Region(origin, record.openSky) != region ||
                    manager.WorldContainers[id] != world || !world.worldInventory.enabled)
                    throw new InvalidDataException("Restored planet boundary or binding changed.");
                phase = Phase.Complete;
                catalog.Moving = null;
            }
        }
    }
}
