using System;
using System.Collections;
using System.Linq;
using HarmonyLib;
using Ovoni.Mods.EndlessGalaxy;
using UnityEngine;
using ZoneType = ProcGen.SubWorld.ZoneType;
using static GalaxyProbe;
using static LayoutProbe;

// Isolate the simulation messages before allowing the game to recycle an actual world ID.
[HarmonyPatch]
internal static class ReclaimProbe
{
    private static readonly Vector2I Origin = new Vector2I(602, 0);
    private static readonly Vector2I Size = new Vector2I(64, 128);
    private static int zeroFrames;
    private static int positiveFrames;

    [HarmonyPostfix, HarmonyPatch(typeof(Game), "UnsafeSim200ms")]
    private static void CountFrames(float dt)
    {
        if (dt == 0) zeroFrames++;
        else positiveFrames++;
    }

    internal static IEnumerator WaitForReadback(int frames = 5)
    {
        float deadline = Time.realtimeSinceStartup + 15;
        int positive = positiveFrames;
        int target = zeroFrames + frames;
        while (zeroFrames < target)
        {
            Require(Time.realtimeSinceStartup < deadline && SpeedControlScreen.Instance.IsPaused && !ClusterManager.Instance.CanSave,
                "Readback timed out or lost protection");
            yield return null;
        }
        Require(positive == positiveFrames, "Positive step while waiting for paused readback");
    }

    internal static IEnumerator Run(WorldContainer world, string mode, string folder)
    {
        var manager = ClusterManager.Instance;
        var catalog = PlanetCatalog.Current;
        var record = catalog.Find(world);
        var snapshot = PlanetSnapshot.Read(record.snapshot, catalog.Colony, record);
        Require(world.id == 9 && world.WorldOffset == Origin && world.WorldSize == Size && manager.WorldContainers.Last() == world &&
            catalog.IsFrozen(world) && catalog.SaveError() == null && manager.CanSave, "Unexpected reclaim target");
        var detach = mode == "Detach" ? new DetachProbe(world, record) : null;
        var original = new ColonySnapshot();
        var grid = new GridCheck();
        double time = GameClock.Instance.GetTimeAsDouble();
        int pauses = ArchiveProbe.Pauses;
        int blocker = 0;
        if (detach == null) blocker = manager.AddSaveBlocker("T07 Reclaim");
        else
        {
            WriteProbe.Reject<InvalidOperationException>(() => catalog.BeginRelease(world), "Planet release requires");
            catalog.Hold("T07 Detach");
        }
        try
        {
            WriteProbe.CheckSaving(1);
            grid.Check("before");
            var operation = detach == null ? Reclaim(world, snapshot, grid) : Transfer(world, detach, grid, folder);
            while (operation.MoveNext()) yield return null;
            grid.Check("restored");
            snapshot.Verify(world);
            original.Verify();
            Require(GameClock.Instance.GetTimeAsDouble() == time && catalog.SaveError() == null, "Archive damaged or advanced");
            WriteProbe.CheckSaving(1);
        }
        finally
        {
            if (detach == null) manager.RemoveSaveBlocker(blocker);
            else if (catalog.Moving == null) catalog.Release();
        }
        Require(ArchiveProbe.Pauses == pauses, "Transfer pause leak");
        WriteProbe.CheckSaving(0);
        float oxygen = Grid.Mass[Grid.XYToCell(612, 24)];
        var frozen = RegionProbe.Observe(world, true, 50);
        while (frozen.MoveNext()) yield return null;
        snapshot.Verify(world);
        var restored = FreezeProbe.ThawAndCheck(world, snapshot, oxygen);
        while (restored.MoveNext()) yield return null;
        WriteProbe.CheckSaving(0);
        Log($"T07 {mode} verified");
    }

    private static IEnumerator Transfer(WorldContainer world, DetachProbe probe, GridCheck grid, string folder)
    {
        var catalog = PlanetCatalog.Current;
        WriteProbe.Reject<InvalidOperationException>(() => catalog.BeginRelease(world), "Planet release requires");
        var wait = WaitForReadback();
        while (wait.MoveNext()) yield return null;
        var manager = ClusterManager.Instance;
        int foreign = manager.AddSaveBlocker("T07 other operation");
        WriteProbe.Reject<InvalidOperationException>(() => catalog.BeginRelease(world), "Planet release requires");
        manager.RemoveSaveBlocker(foreign);
        probe.CheckRejections();
        grid.Check("before");
        var transfer = catalog.BeginRelease(world);
        WriteProbe.Reject<InvalidOperationException>(() => catalog.BeginRelease(world), "Planet release requires");
        WriteProbe.Reject<InvalidOperationException>(transfer.FinishRelease, "Planet transfer unavailable");
        WriteProbe.Reject<InvalidOperationException>(() => catalog.Release(), "Cannot unlock a moving planet");
        WriteProbe.Reject<InvalidOperationException>(catalog.RebuildBindings, "Busy planet catalog");
        FaultProbe.CheckSaveGuard(folder, "Planet archive in progress.");
        wait = WaitForReadback();
        while (wait.MoveNext()) yield return null;
        grid.Check("free", true);
        foreign = manager.AddSaveBlocker("T07 simultaneous operation");
        WriteProbe.Reject<InvalidOperationException>(transfer.FinishRelease, "Planet transfer unavailable");
        manager.RemoveSaveBlocker(foreign);
        transfer.FinishRelease();
        grid.Check("cleared", true);
        var check = probe.CheckFree();
        while (check.MoveNext()) yield return null;
        transfer.Allocate();
        WriteProbe.Reject<InvalidOperationException>(transfer.Restore, "Planet transfer unavailable");
        wait = WaitForReadback();
        while (wait.MoveNext()) yield return null;
        grid.Check("allocate", true);
        transfer.Restore();
        WriteProbe.Reject<InvalidOperationException>(transfer.FinishRestore, "Planet transfer unavailable");
        wait = WaitForReadback();
        while (wait.MoveNext()) yield return null;
        transfer.FinishRestore();
        WriteProbe.Reject<InvalidOperationException>(transfer.Allocate, "Planet transfer unavailable");
        probe.CheckBindings();
    }

    private static IEnumerator Reclaim(WorldContainer world, PlanetSnapshot snapshot, GridCheck grid)
    {
        SimMessages.SimDataFreeCells(Size.x, Size.y, Origin.x, Origin.y);
        var wait = WaitForReadback();
        while (wait.MoveNext()) yield return null;
        grid.Check("free");
        SyncEmptyCells(false);
        grid.Check("cleared");
        SimMessages.SimDataResizeGridAndInitializeVacuumCells(new Vector2I(Grid.WidthInCells, Grid.HeightInCells),
            Size.x, Size.y, Origin.x, Origin.y);
        wait = WaitForReadback();
        while (wait.MoveNext()) yield return null;
        grid.Check("allocate");
        SyncEmptyCells(true);
        grid.Check("ready");
        grid.RestorePerimeter();

        for (int i = 0; i < snapshot.Cells.Length; i++)
        {
            var saved = snapshot.Cells[i];
            var material = saved.Material;
            int cell = Grid.XYToCell(Origin.x + i % Size.x, Origin.y + i / Size.x);
            Require(Grid.WorldIdx[cell] == world.id, "Lost cell ownership");
            byte disease = saved.Disease.Length == 0 ? byte.MaxValue : Db.Get().Diseases.GetIndex(new HashedString(saved.Disease));
            SimMessages.ReplaceElement(cell, material.Element, CellEventLogger.Instance.SandBoxTool,
                material.Mass, material.Temperature, disease, saved.Count);
            SimMessages.ModifyCellWorldZone(cell, saved.Zone == ZoneType.Space ? byte.MaxValue : (byte)saved.Zone);
            Require(Grid.Radiation[cell] == 0, "Residual radiation after reallocation");
            if (saved.Radiation != 0) SimMessages.ModifyRadiationOnCell(cell, saved.Radiation);
        }
        wait = WaitForReadback();
        while (wait.MoveNext()) yield return null;
    }

    private static void SyncEmptyCells(bool perimeter)
    {
        var rendered = AccessTools.FieldRefAccess<Substance, bool>("renderedByWorld");
        for (int y = 0; y <= 128; y++)
        for (int x = 601; x <= 666; x++)
        {
            int cell = Grid.XYToCell(x, y);
            bool barrier = perimeter && (x == 601 || x == 666 || y == 128);
            // Free and allocation replace the native data without publishing the normal element and solid events.
            var element = ElementLoader.elements[Grid.ElementIdx[cell]];
            Require(element.id == (barrier ? SimHashes.Unobtanium : SimHashes.Vacuum), "Unexpected readback material");
            Grid.Element[cell] = element;
            Grid.SetSolid(cell, barrier, CellEventLogger.Instance.SimMessagesSolid);
            Grid.RenderedByWorld[cell] = element.substance != null && rendered(element.substance);
            World.Instance.groundRenderer.MarkDirty(cell);
            Pathfinding.Instance.AddDirtyNavGridCell(cell);
        }
        Game.Instance.roomProber.Refresh();
    }

    internal sealed class GridCheck
    {
        private readonly (byte, ushort, float, float, byte, int, byte)[] original =
            Enumerable.Range(0, Grid.CellCount).Select(ReadCell).ToArray();
        private readonly bool[] solids = Enumerable.Range(0, Grid.CellCount).Select(i => Grid.Solid[i]).ToArray();
        private readonly Element[] materials = Grid.Element.ToArray();

        internal void RestorePerimeter()
        {
            int count = 0;
            for (int y = 0; y <= 128; y++)
            for (int x = 601; x <= 666; x++)
            {
                if (x > 601 && x < 666 && y < 128) continue;
                int cell = Grid.XYToCell(x, y);
                var (owner, element, mass, temperature, disease, germs, properties) = original[cell];
                Require(owner == byte.MaxValue && ElementLoader.elements[element].id == SimHashes.Unobtanium &&
                    mass == 9999 && temperature == 293 && disease == byte.MaxValue && germs == 0 && properties == 0 &&
                    Grid.WorldIdx[cell] == owner && Grid.ElementIdx[cell] == element && Grid.Mass[cell] == mass &&
                    Grid.Temperature[cell] == 0, "Unexpected native perimeter");
                SimMessages.ReplaceElement(cell, SimHashes.Unobtanium, CellEventLogger.Instance.SandBoxTool, mass, temperature);
                count++;
            }
            Require(count == 322, "Wrong perimeter count");
        }

        internal void Check(string stage, bool released = false)
        {
            int outside = 0;
            int vacuum = 0;
            int barriers = 0;
            int mismatch = 0;
            int solid = 0;
            int radiation = 0;
            int exposure = 0;
            int count = 0;
            float mass = 0;
            int changed = 0;
            for (int cell = 0; cell < Grid.CellCount; cell++)
            {
                Grid.CellToXY(cell, out int x, out int y);
                var now = ReadCell(cell);
                if (x < 601 || x > 666 || y > 128)
                {
                    if (!original[cell].Equals(now) || Grid.Solid[cell] != solids[cell] || Grid.Element[cell] != materials[cell])
                        throw new InvalidOperationException($"Outside change {stage} ({x},{y}): {original[cell]} -> {now}");
                    outside++;
                    continue;
                }
                bool inner = x >= 602 && x < 666 && y < 128;
                if (Grid.WorldIdx[cell] != (inner && !released ? 9 : byte.MaxValue)) throw new InvalidOperationException($"Owner changed at {cell}");
                if (!original[cell].Equals(now) || Grid.Solid[cell] != solids[cell] || Grid.Element[cell] != materials[cell])
                {
                    changed++;
                    if (stage == "restored" && changed <= 2)
                        Log($"Reclaim {stage} ({x},{y}) {original[cell]} {materials[cell].id} {solids[cell]} -> " +
                            $"{now} {Grid.Element[cell].id} {Grid.Solid[cell]}");
                }
                if (Grid.Element[cell].idx != Grid.ElementIdx[cell]) mismatch++;
                if (Grid.Solid[cell]) solid++;
                if (Grid.Radiation[cell] > 0) radiation++;
                if (Grid.ExposedToSunlight[cell] > 0) exposure++;
                var element = ElementLoader.elements[Grid.ElementIdx[cell]];
                if (element.IsVacuum && Grid.Mass[cell] == 0) vacuum++;
                if (!inner && element.id == SimHashes.Unobtanium && Grid.Mass[cell] == 9999) barriers++;
                if (inner)
                {
                    mass += Grid.Mass[cell];
                    count++;
                }
            }
            Log($"Reclaim {stage} outside={outside} size={count} mass={mass:R} vacuum={vacuum} barriers={barriers} " +
                $"solid={solid} stale={mismatch} radiation={radiation} exposure={exposure} changed={changed}");
            Require(outside == 215230 && count == 8192, "Bad reclaim geometry");
            if (stage == "free" || stage == "cleared") Require(vacuum == 8514 && mass == 0 && barriers == 0, "Native free left material");
            else Require(barriers == 322, "Missing native perimeter");
            if (stage == "allocate" || stage == "ready") Require(vacuum == 8192 && mass == 0, "Reused grid not empty");
            if (stage == "ready" || stage == "cleared")
                Require(mismatch == 0 && solid == barriers && radiation == 0, "Stale empty cell cache");
            if (stage == "before" || stage == "restored")
                Require(changed == 0 && mismatch == 0 && radiation == 128 && exposure == 192, "Cell or cache differences");
        }
    }
}
