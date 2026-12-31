using System;
using System.Collections;
using HarmonyLib;
using Ovoni.Mods.EndlessGalaxy;
using UnityEngine;
using static GalaxyProbe;
using static LayoutProbe;

internal static class RollbackProbe
{
    internal static IEnumerator Wait(Func<bool> reached, string phase)
    {
        float timeout = Time.realtimeSinceStartup + 20;
        while (!reached())
        {
            Require(Time.realtimeSinceStartup < timeout && SpeedControlScreen.Instance.IsPaused && !ClusterManager.Instance.CanSave,
                $"Timed out or lost protection while waiting for {phase}");
            yield return null;
        }
    }

    internal static IEnumerator Run(string folder, string mode)
    {
        var world = FreezeProbe.LoadFrozen(folder);
        var catalog = PlanetCatalog.Current;
        var manager = ClusterManager.Instance;
        var record = catalog.Find(world);
        byte[] bytes = record.snapshot;
        var snapshot = PlanetSnapshot.Read(bytes, catalog.Colony, record);
        var original = new ColonySnapshot();
        var grid = new ReclaimProbe.GridCheck();
        double time = GameClock.Instance.GetTimeAsDouble();
        int pauses = ArchiveProbe.Pauses;
        int id = world.id;
        var immediate = catalog.StartRelease(world);
        Require(immediate.Pending && ArchiveProbe.Pauses == pauses + 1, "Missing release lock");
        WriteProbe.Reject<InvalidOperationException>(() => catalog.StartRelease(world), "Planet release unavailable");
        FaultProbe.CheckSaveGuard(folder, "Planet archive in progress.");
        immediate.Cancel();
        immediate.Cancel();
        Require(immediate.Cancelled && !immediate.Pending && ArchiveProbe.Pauses == pauses && catalog.SaveError() == null,
            "Cancel before release failed");
        WriteProbe.CheckSaving(0);

        var rejected = catalog.StartRelease(world);
        int cell = Grid.XYToCell(601, 0);
        Grid.Damage[cell] = 1;
        var wait = Wait(() => !rejected.Pending, "preflight rejection");
        while (wait.MoveNext()) yield return null;
        Grid.Damage[cell] = 0;
        Require(rejected.Failure?.StartsWith("Occupied or altered planet perimeter") == true &&
            ArchiveProbe.Pauses == pauses && catalog.Moving == null && catalog.SaveError() == null, "Changed preflight accepted");
        original.Verify();
        Log("Rollback immediate cancel and later preflight rejection verified");
        string[] trials = mode == "Isolate" ? new[] { mode } : new[] { "Foreign", "Early", "Timeout", "View", "Resume" };
        foreach (string trial in trials)
        {
            var probe = new DetachProbe(world, record);
            if (trial == "Resume") SurfaceProbe.Resume();
            var request = catalog.StartRelease(world);
            wait = Wait(() => world.id == -1, "world removal");
            while (wait.MoveNext()) yield return null;
            if (trial == "Early") request.Cancel();
            else if (trial == "Resume")
            {
                Require(ArchiveProbe.Pauses == 1, "Missing exclusive pause");
                SpeedControlScreen.Instance.Unpause(false);
                Require(request.Cancelled && ArchiveProbe.Pauses == 1, "Resumed in the middle of a transfer");
                for (int i = 0; i < pauses; i++) SpeedControlScreen.Instance.Pause(false);
            }
            else
            {
                wait = Wait(() => request.Free, "free space");
                while (wait.MoveNext()) yield return null;
                grid.Check("cleared", true);
                var free = probe.CheckFree();
                while (free.MoveNext()) yield return null;
                if (trial == "Foreign")
                {
                    int foreign = manager.AddSaveBlocker("T07 busy");
                    wait = ReclaimProbe.WaitForReadback();
                    while (wait.MoveNext()) yield return null;
                    WriteProbe.CheckSaving(2);
                    Require(request.Free && request.Cancelled && world.id == -1, "Recovery ignored foreign lock");
                    manager.RemoveSaveBlocker(foreign);
                }
                else if (trial == "Timeout") Traverse.Create(request).Field<float>("deadline").Value = 0;
                else if (trial == "View") Traverse.Create(catalog).Field<WorldContainer>("active").Value = manager.GetWorld(1);
                else request.Cancel();
            }
            wait = Wait(() => world.id == id, "restored binding");
            while (wait.MoveNext()) yield return null;
            Require(request.Pending && request.Cancelled && !request.Free, "Missing write barrier on rollback");
            if (trial == "Isolate") record.snapshot = Array.Empty<byte>();
            wait = Wait(() => !request.Pending, "rollback result");
            while (wait.MoveNext()) yield return null;
            if (trial == "Isolate")
            {
                record.snapshot = bytes;
                Require(catalog.RecoveryRequired && request.Failure == "Missing planet snapshot." &&
                    catalog.LoadError.StartsWith("Incomplete planet transfer Writing") && catalog.SaveError() == catalog.LoadError,
                    "Failed recovery did not isolate the save");
                for (int i = 0; i <= pauses; i++) SpeedControlScreen.Instance.Unpause(false);
                Require(ArchiveProbe.Pauses == 1, "Isolated game resumed");
                WriteProbe.Reject<InvalidOperationException>(catalog.RebuildBindings, "Busy planet catalog");
                WriteProbe.Reject<InvalidOperationException>(() => catalog.StartRelease(world), "Planet release unavailable");
                FaultProbe.CheckSaveGuard(folder, "Incomplete planet transfer Writing");
                Log(catalog.LoadError);
            }
            else
            {
                bool interrupted = trial == "Foreign" || trial == "Timeout" || trial == "View";
                Require(request.Failure == (interrupted ? "Release interrupted." : null) && catalog.SaveError() == null &&
                    ArchiveProbe.Pauses == pauses && !catalog.RecoveryRequired, $"Recovery failed {trial}: {request.Failure}");
            }
            Require(catalog.Moving == null && catalog.IsFrozen(world) && GameClock.Instance.GetTimeAsDouble() == time,
                "Rollback changed archive or clock");
            WriteProbe.CheckSaving(0);
            grid.Check("restored");
            original.Verify();
            snapshot.Verify(world);
            probe.CheckBindings();
            Log($"Rollback {trial} verified");
        }
        if (mode == "Rollback")
        {
            var thaw = FreezeProbe.ThawAndCheck(world, snapshot, Grid.Mass[Grid.XYToCell(612, 24)]);
            while (thaw.MoveNext()) yield return null;
        }
        Log($"T07 {mode} verified");
    }
}
