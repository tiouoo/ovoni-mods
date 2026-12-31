using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using Ovoni.Mods.EndlessGalaxy;
using UnityEngine;
using static GalaxyProbe;
using static LayoutProbe;

[HarmonyPatch]
internal static class SimulationProbe
{
    private const int StartStep = 50;
    private static bool watching;
    private static int steps;
    private static int zeroFrames;
    private static int sent;
    private static int returned;
    private static string failure;
    private static float deadline;
    private static int resumes;
    private static bool committed;
    private static int covered;

    [HarmonyPostfix, HarmonyPatch(typeof(SimMessages), nameof(SimMessages.NewGameFrame))]
    private static void Sent(float elapsed_seconds, List<Game.SimActiveRegion> activeRegions)
    {
        if (!watching) return;
        sent++;
        if (elapsed_seconds != 0 && elapsed_seconds != 0.2f) failure = $"Unexpected dt={elapsed_seconds}";
        if (activeRegions.Count != (committed ? 2 : 1) || activeRegions[0].region.first != Vector2I.zero ||
            activeRegions[0].region.second != new Vector2I(160, 274))
            failure = $"Active region mismatch at step {steps}, regions={activeRegions.Count}";
        else if (committed)
        {
            var target = activeRegions[1].region;
            if (target.first != new Vector2I(602, 0) || target.second != new Vector2I(666, 128))
                failure = $"Target region mismatch at step {steps}: {target.first} .. {target.second}";
            if (elapsed_seconds > 0) covered++;
        }
    }

    [HarmonyPostfix, HarmonyPatch(typeof(Game), "UnsafeSim200ms")]
    private static void Returned(float dt)
    {
        if (!watching) return;
        if (++returned != sent) failure = $"Game frames sent={sent} returned={returned}";
        if (dt == 0f) zeroFrames++;
        else steps++;
    }

    private static bool Waiting(int target)
    {
        if (failure != null) throw new InvalidOperationException(failure);
        var speed = SpeedControlScreen.Instance;
        if (steps < target && speed.IsPaused)
        {
            Log($"Resume at step={steps} pauseCount={Traverse.Create(speed).Field("pauseCount").GetValue<int>()}");
            Require(++resumes <= 8, "Repeated pause during trial");
            speed.Unpause(false);
        }
        Require(Time.realtimeSinceStartup < deadline && steps <= target,
            $"Missed step {target}, current={steps}, zeros={zeroFrames}");
        return steps != target;
    }

    internal static IEnumerator Run(string folder, string request)
    {
        watching = true;
        deadline = Time.realtimeSinceStartup + 120;
        try
        {
            for (int i = 0; i < 45; i++) yield return null;
            var speed = SpeedControlScreen.Instance;
            Log($"Stable frame steps={steps} zeroFrames={zeroFrames} paused={speed.IsPaused}");
            speed.SetSpeed(1);
            while (Waiting(StartStep)) yield return null;
            LayoutProbe.Run();
            Require(SaveLoader.Instance.clusterDetailSave.globalWorldSeed == 703825761 &&
                !DebugHandler.RevealFogOfWar && ClusterManager.Instance.CanSave, "Unexpected trial baseline");
            var checkpoint = new ColonyCheckpoint(folder);
            checkpoint.Capture(0, null);
            if (request == "Allocation")
            {
                var manager = ClusterManager.Instance;
                var offset = AsteroidPlacement.Find(manager.WorldContainers, manager.PendingRocketInteriorDestructions);
                Require(offset == new Vector2I(602, 0), "Unexpected native test offset");
                int blocker = manager.AddSaveBlocker("T02 allocation only");
                try
                {
                    WriteProbe.CheckSaving(1);
                    Require(Grid.GetFreeGridSpace(new Vector2I(64, 128), out Vector2I actual) && actual == offset,
                        "Native allocation failed");
                    while (Waiting(StartStep + 5)) yield return null;
                    checkpoint.Capture(5, null, allocationOnly: true);
                    Log($"T02 Allocation verified offset={actual} step={steps}");
                }
                finally
                {
                    manager.RemoveSaveBlocker(blocker);
                }
                yield break;
            }
            using (var write = request == "Physics" ? WriteProbe.Create() : null)
            {
                WorldContainer added = null;
                TerrainCell[] terrain = null;
                Log($"Baseline step={steps} zeroFrames={zeroFrames}");
                if (write != null)
                {
                    terrain = WriteProbe.Commit(write, out added);
                    committed = true;
                }
                for (int elapsed = 1; elapsed <= 150; elapsed++)
                {
                    while (Waiting(StartStep + elapsed)) yield return null;
                    if (committed && elapsed < 5) PhysicsProbe.Trace(elapsed);
                    if (elapsed != 5 && elapsed != 50 && elapsed != 150) continue;
                    Log($"Checkpoint step={steps} elapsed={elapsed * 0.2f}s zeroFrames={zeroFrames} covered={covered}");
                    WriteProbe.CheckSaving(committed ? 1 : 0);
                    checkpoint.Capture(elapsed, added);
                    if (committed) PhysicsProbe.Check(terrain, elapsed);
                }
                Require(covered == (committed ? 150 : 0), "Incorrect target coverage");
                write?.Complete();
            }
            Require(sent == steps + zeroFrames && sent == returned, "Simulation trace incomplete");
            Log($"T02 {request} verified frames={sent} positive={steps} zero={zeroFrames}");
        }
        finally
        {
            watching = false;
            WriteProbe.CheckSaving(0);
        }
    }
}
