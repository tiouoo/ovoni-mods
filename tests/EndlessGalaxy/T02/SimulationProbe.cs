using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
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

    [HarmonyPostfix, HarmonyPatch(typeof(SimMessages), nameof(SimMessages.NewGameFrame))]
    private static void Sent(float elapsed_seconds, List<Game.SimActiveRegion> activeRegions)
    {
        if (!watching) return;
        sent++;
        if (elapsed_seconds != 0 && elapsed_seconds != 0.2f) failure = $"Unexpected dt={elapsed_seconds}";
        if (activeRegions.Count != 1 || activeRegions[0].region.first != Vector2I.zero ||
            activeRegions[0].region.second != new Vector2I(160, 274))
            failure = $"Active region mismatch at step {steps}, regions={activeRegions.Count}";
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

    internal static IEnumerator Run(string folder)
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
            foreach (int elapsed in new[] { 0, 5, 50, 150 })
            {
                while (Waiting(StartStep + elapsed)) yield return null;
                Log($"Checkpoint step={steps} elapsed={elapsed * 0.2f}s zeroFrames={zeroFrames}");
                checkpoint.Capture(elapsed);
            }
            Require(sent == steps + zeroFrames && sent == returned, "Simulation trace incomplete");
            Log($"T02 Control verified frames={sent} positive={steps} zero={zeroFrames}");
        }
        finally
        {
            watching = false;
        }
    }
}
