using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Ovoni.Mods.EndlessGalaxy;
using UnityEngine;
using static GalaxyProbe;
using static LayoutProbe;

[HarmonyPatch]
internal static class RegionProbe
{
    private static WorldContainer target;
    private static int active;
    private static int frozen;
    private static int zero;
    private static bool exclude;
    private static bool observeOnly;
    private static string failure;

    [HarmonyPrefix, HarmonyPatch(typeof(SimMessages), nameof(SimMessages.NewGameFrame))]
    private static void Filter(ref List<Game.SimActiveRegion> activeRegions)
    {
        if (target == null || observeOnly) return;
        if (activeRegions.Count != 2 || activeRegions[0].region.first != Vector2I.zero ||
            activeRegions[0].region.second != new Vector2I(160, 274) ||
            activeRegions[1].region.first != target.WorldOffset ||
            activeRegions[1].region.second != target.WorldOffset + target.WorldSize)
        {
            failure = "Expected home and target regions";
            return;
        }
        if (exclude) activeRegions = new List<Game.SimActiveRegion> { activeRegions[0] };
    }

    [HarmonyPostfix, HarmonyPatch(typeof(SimMessages), nameof(SimMessages.NewGameFrame))]
    private static void Sent(float elapsed_seconds, List<Game.SimActiveRegion> activeRegions)
    {
        if (target == null) return;
        if (activeRegions.Count != (exclude ? 1 : 2) || (elapsed_seconds != 0f && elapsed_seconds != 0.2f) ||
            activeRegions[0].region.first != Vector2I.zero || activeRegions[0].region.second != new Vector2I(160, 274) ||
            (!exclude && (activeRegions[1].region.first != target.WorldOffset ||
                activeRegions[1].region.second != target.WorldOffset + target.WorldSize)))
            failure = "Unexpected forwarded simulation frame";
        if (elapsed_seconds == 0) zero++;
        else if (exclude) frozen++;
        else active++;
    }

    private readonly struct Sample
    {
        internal readonly (byte, ushort, float, float, byte, int, byte) material;
        internal readonly (byte, byte, float, float, int, byte, byte, byte, bool, bool) environment;

        internal Sample(int index)
        {
            int cell = Grid.XYToCell(602 + index % 64, index / 64);
            material = (Grid.WorldIdx[cell], Grid.ElementIdx[cell], Grid.Mass[cell], Grid.Temperature[cell],
                Grid.DiseaseIdx[cell], Grid.DiseaseCount[cell], Grid.Properties[cell]);
            environment = (Grid.Visible[cell], Grid.Spawnable[cell], Grid.Damage[cell], Grid.Radiation[cell],
                Grid.LightCount[cell], Grid.ExposedToSunlight[cell], Grid.StrengthInfo[cell], Grid.Insulation[cell],
                BackwallManager.HasBackwall(cell), Grid.IsCellBiomeSpaceBiome(cell));
        }
    }

    private static Sample[] Capture() => Enumerable.Range(0, 8192).Select(i => new Sample(i)).ToArray();

    private static bool Compare(Sample[] expected, string point)
    {
        int material = 0;
        int environment = 0;
        for (int i = 0; i < expected.Length; i++)
        {
            var now = new Sample(i);
            if (!expected[i].material.Equals(now.material) && ++material <= 2)
                Log($"Material diff {i}: {expected[i].material} -> {now.material}");
            if (!expected[i].environment.Equals(now.environment) && ++environment <= 2)
                Log($"Environment diff {i}: {expected[i].environment} -> {now.environment}");
        }
        Log($"Region {point} active={active} frozen={frozen} zero={zero} material={material} environment={environment} " +
            $"sun={target.currentSunlightIntensity:R} cosmic={target.currentCosmicIntensity:R}");
        return material == 0 && environment == 0;
    }

    private static IEnumerator Advance(int count)
    {
        int start = active + frozen;
        SurfaceProbe.Resume();
        float timeout = Time.realtimeSinceStartup + 80;
        while (active + frozen - start < count)
        {
            Require(failure == null && Time.realtimeSinceStartup < timeout, failure ?? "Region trial stalled");
            if (SpeedControlScreen.Instance.IsPaused) SurfaceProbe.Resume();
            yield return null;
        }
        SpeedControlScreen.Instance.Pause(false);
        int sync = zero;
        while (zero - sync < 3)
        {
            Require(Time.realtimeSinceStartup < timeout && SpeedControlScreen.Instance.IsPaused, "Waiting for paused readback");
            yield return null;
        }
        Require(failure == null && active + frozen - start == count, failure ?? "Missed target frame");
    }

    internal static IEnumerator Observe(WorldContainer world, bool expectFrozen, int steps)
    {
        target = world;
        observeOnly = true;
        exclude = expectFrozen;
        try
        {
            double start = GameClock.Instance.GetTimeAsDouble();
            var advance = Advance(steps);
            while (advance.MoveNext()) yield return null;
            double elapsed = GameClock.Instance.GetTimeAsDouble() - start;
            Log($"Observed regions frozen={expectFrozen} steps={steps} elapsed={elapsed:R}");
            Require(Math.Abs(elapsed - steps * 0.2) < 0.5, "Simulation clock mismatch");
        }
        finally
        {
            target = null;
            observeOnly = false;
            exclude = false;
        }
    }

    internal static IEnumerator Run()
    {
        using (var write = WriteProbe.Create())
        {
            var terrain = WriteProbe.Commit(write, out target);
            try
            {
                var warmup = Advance(50);
                while (warmup.MoveNext()) yield return null;
                PhysicsProbe.Check(terrain, active);
                var blockers = ArchiveEligibility.Check(target);
                Log("Region blockers=" + string.Join(", ", blockers.Select(b => $"{b.reason} {b.source}")));
                Require(blockers.Count == 0, "Target not eligible after warmup");
                // The original pair has reached the heat exchange threshold by step 50.
                int cold = Grid.XYToCell(650, 23);
                int hot = Grid.XYToCell(651, 23);
                int oxygen = Grid.XYToCell(612, 24);
                float source = Grid.Mass[oxygen];
                SimMessages.ReplaceElement(cold, SimHashes.Copper, CellEventLogger.Instance.SandBoxTool, 100f, 280f);
                SimMessages.ReplaceElement(hot, SimHashes.Copper, CellEventLogger.Instance.SandBoxTool, 100f, 320f);
                for (int frame = 0; frame < 4; frame++) yield return null;
                Require(Grid.Temperature[cold] == 280f && Grid.Temperature[hot] == 320f &&
                    Grid.Mass[cold] == 100f && Grid.Mass[hot] == 100f, "Missing temperature gradient");
                var samples = Capture();
                for (int frame = 0; frame < 3; frame++) yield return null;
                Require(Compare(samples, "synchronized"), "Unstable paused readback");
                var snapshot = SnapshotProbe.Check(target);
                double time = GameClock.Instance.GetTimeAsDouble();
                exclude = true;
                bool unchanged = true;
                foreach (int steps in new[] { 5, 45, 100 })
                {
                    var advance = Advance(steps);
                    while (advance.MoveNext()) yield return null;
                    unchanged &= Compare(samples, "excluded");
                    snapshot.Verify(target);
                    PhysicsProbe.Trace(frozen);
                    WriteProbe.CheckSaving(1);
                }
                double elapsed = GameClock.Instance.GetTimeAsDouble() - time;
                Log($"Region elapsed={elapsed:R} active={active} frozen={frozen}");
                Require(active == 50 && frozen == 150 && elapsed >= 29.5 && elapsed < 30.5, "Missing region coverage");
                exclude = false;
                var resumed = Advance(50);
                while (resumed.MoveNext()) yield return null;
                PhysicsProbe.Check(terrain, active);
                Require(!Compare(samples, "resumed") && Grid.Mass[oxygen] < source, "Gas diffusion stalled");
                Require(Grid.Temperature[cold] > 280.01f && Grid.Temperature[hot] < 319.99f, "Heat exchange stalled");
                Require(unchanged, "Excluded region changed");
                SnapshotProbe.CheckChanged(snapshot, target);
                WriteProbe.CheckMarker(target);
                write.Complete();
            }
            finally
            {
                target = null;
                exclude = false;
            }
        }
        WriteProbe.CheckSaving(0);
        Log("T06 Region verified");
    }
}
