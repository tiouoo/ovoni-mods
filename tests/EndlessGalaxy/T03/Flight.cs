using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Ovoni.Mods.EndlessGalaxy;
using UnityEngine;
using static GalaxyProbe;
using static LayoutProbe;
using static SurfaceProbe;
using Status = Clustercraft.CraftStatus;

internal sealed partial class RocketTrial
{
    private static RocketTrial flying;
    private readonly List<Status> transitions = new List<Status>();
    private int starts;

    [HarmonyPatch(typeof(RocketControlStationLaunchWorkable), "OnStartWork")]
    private static class LaunchWork
    {
        private static void Prefix(RocketControlStationLaunchWorkable __instance, WorkerBase worker)
        {
            if (flying == null || __instance.GetMyWorld() != flying.cabin) return;
            Log($"Launch work {flying.PilotState()}");
            if (worker.gameObject == flying.pilot.gameObject) flying.starts++;
        }
    }

    [HarmonyPatch(typeof(Clustercraft), nameof(Clustercraft.SetCraftStatus))]
    private static class FlightStatus
    {
        private static void Postfix(Clustercraft __instance, Status craft_status)
        {
            if (flying == null || flying.craft != __instance) return;
            flying.transitions.Add(craft_status);
            Log($"Status {craft_status} {flying.Position()}");
        }
    }

    private float Fuel()
    {
        var engine = craft.ModuleInterface.GetEngine();
        return engine.GetComponent<FuelTank>().storage.GetAmountAvailable(engine.fuelTag);
    }

    private string Position()
    {
        var location = craft.Location;
        return $"at=({location.r},{location.q}) parent={cabin.ParentWorldId} fuel={Fuel()}kg " +
            $"speed={craft.Speed} t={GameClock.Instance.GetTimeAsDouble():F1}";
    }

    private IEnumerator Fly(LaunchPad source, LaunchPad target)
    {
        var modules = craft.ModuleInterface;
        Require(!DebugHandler.InstantBuildMode && craft.Status == Status.Grounded && craft.CheckReadyToLaunch() &&
            modules.CurrentPad == source && modules.GetClusterDestinationSelector().GetDestinationPad() == target &&
            craft.Location == source.GetMyWorldLocation() && craft.Destination == target.GetMyWorldLocation(),
            "Wrong launch state or destination");
        var start = craft.Location;
        var end = craft.Destination;
        float fuel = Fuel();
        float cost = modules.FuelPerHex * 2;
        Log($"Request launch {Position()} via=({waypoint.r},{waypoint.q}) cost={cost}kg");
        transitions.Clear();
        starts = 0;
        flying = this;
        try
        {
            modules.TriggerLaunch();
            Require(craft.LaunchRequested || craft.Status == Status.Launching, "Launch request rejected");
            float deadline = Time.realtimeSinceStartup + 105;
            double nextCheck = GameClock.Instance.GetTimeAsDouble();
            AxialI last = start;
            while (transitions.Count == 0 || craft.Status != Status.Grounded)
            {
                if (Time.realtimeSinceStartup > deadline)
                    throw new InvalidOperationException($"Flight timeout {craft.Status} {Position()} {PilotState()}");
                if (craft.Location != last)
                {
                    Log($"Route {Position()}");
                    if (target == arrival && craft.Location == waypoint)
                        ArchiveProbe.Check(asteroid, "in flight", ArchiveBlock.Inbound);
                    Require(craft.Location == (last == start ? waypoint : end) && last != end, "Unexpected hop");
                    float remaining = Fuel();
                    float expected = fuel - (last == start ? modules.FuelPerHex : cost);
                    Require(Math.Abs(remaining - expected) < 0.01f && modules.FuelRemaining == Mathf.Ceil(remaining),
                        $"Hop fuel {remaining} expected {expected}");
                    last = craft.Location;
                }
                double now = GameClock.Instance.GetTimeAsDouble();
                if (now >= nextCheck)
                {
                    CheckSurvival();
                    Require(passengers.CheckPilotBoarded(), "Pilot left cabin during flight");
                    WriteProbe.CheckSaving(1);
                    Log($"Flight {craft.Status} {Position()} {PilotState()}");
                    nextCheck = now + 30;
                }
                yield return null;
            }
            Require(starts == 1 && transitions.SequenceEqual(new[] { Status.Launching, Status.InFlight,
                Status.Landing, Status.Grounded }), $"Launch work={starts}, states={string.Join(",", transitions)}");
            Require(last == end && craft.Location == end, "Route incomplete");
        }
        finally
        {
            flying = null;
        }
        var settle = Advance(2);
        while (settle.MoveNext()) yield return null;
        Log($"Landed {Position()} bottom={Grid.CellToXY(Grid.PosToCell(modules.GetEngine()))} {PilotState()}");
        Require(modules.CurrentPad == target && target.HasRocketWithCommandModule() && !source.HasRocket() &&
            Grid.PosToCell(modules.GetEngine()) == target.RocketBottomPosition &&
            modules.ClusterModules.All(part => part.Get().GetMyWorld() == target.GetMyWorld()) &&
            modules.GetInteriorWorld() == cabin && passengers.CheckPilotBoarded(), "Wrong landing or cabin");
        Require(cost > 0 && Math.Abs(fuel - Fuel() - cost) < 0.01f, "Unexpected fuel consumption");
        CheckCabin();
        CheckSurvival();
    }
}
