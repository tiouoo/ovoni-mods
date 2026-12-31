using System;
using System.Collections;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using static GalaxyProbe;
using static LayoutProbe;
using static SurfaceProbe;

internal sealed partial class RocketTrial
{
    private static readonly Tag Granite = SimHashes.Granite.CreateTag();

    [HarmonyPatch(typeof(WorldDamage), nameof(WorldDamage.OnDigComplete))]
    private static class DigResult
    {
        internal static int Target = -1;
        internal static int Count;
        internal static float Mass;
        internal static SimHashes Element;

        private static void Postfix(int cell, float mass, ushort element_idx)
        {
            if (cell != Target) return;
            Count++;
            Mass = mass;
            Element = ElementLoader.elements[element_idx].id;
            Log($"Dig complete {Grid.CellToXY(cell)} {Element} mass={Mass}kg");
        }
    }

    private float GraniteMass()
    {
        return Components.Pickupables.GetWorldItems(asteroid.id).Where(p => p.PrefabID() == Granite)
            .Sum(p => p.GetComponent<PrimaryElement>().Mass);
    }

    private IEnumerator BuildLocker(int cell)
    {
        var def = Assets.GetBuildingDef(StorageLockerConfig.ID);
        var materials = new[] { Granite };
        float cost = def.Mass.Single();
        float deadline = Time.realtimeSinceStartup + 10;
        while (!def.MaterialsAvailable(materials, asteroid))
        {
            if (Time.realtimeSinceStartup > deadline)
                throw new InvalidOperationException($"Missing local granite {asteroid.worldInventory.GetAmount(Granite, false)}kg");
            yield return null;
        }
        Require(Grid.WorldIdx[cell] == asteroid.id && !DebugHandler.InstantBuildMode && cost > 0 && cost < 920f &&
            asteroid.worldInventory.GetAmount(Granite, false) >= cost, "Local materials or site unavailable");
        Require(def.IsValidPlaceLocation(null, cell, Orientation.Neutral, out string reason), $"Locker site: {reason}");
        var position = Grid.CellToPosCBC(cell, Grid.SceneLayer.Building);
        var order = def.TryPlace(null, position, Orientation.Neutral, materials);
        Require(order != null && order.GetComponent<Constructable>() != null, "Construction order rejected");
        var job = order.GetComponent<Constructable>();
        var supplies = order.GetComponent<Storage>();
        Log($"Build order {Grid.CellToXY(cell)} granite={cost}kg {PilotState()}");
        Require(supplies.MassStored() == 0, "Materials preloaded");
        bool builtByPilot = false;
        float delivered = 0;
        job.OnWorkableEventCB += (work, evt) =>
        {
            if (evt == Workable.WorkableEvent.WorkStarted)
            {
                builtByPilot = work.GetWorker()?.gameObject == pilot.gameObject;
                delivered = supplies.GetAmountAvailable(Granite);
            }
            Log($"Construct {evt} delivered={delivered}kg {PilotState()}");
        };
        deadline = Time.realtimeSinceStartup + 55;
        float amount = 0;
        while (job != null)
        {
            if (supplies != null && supplies.MassStored() != amount)
            {
                amount = supplies.MassStored();
                Log($"Delivery {amount}kg {PilotState()}");
            }
            if (Time.realtimeSinceStartup > deadline)
                throw new InvalidOperationException($"Construction stalled at {amount}kg {PilotState()}");
            yield return null;
        }
        var wait = Advance(2);
        while (wait.MoveNext()) yield return null;
        var locker = Grid.Objects[cell, (int)def.ObjectLayer];
        Require(locker != null && locker.PrefabID() == StorageLockerConfig.ID && locker.GetMyWorld() == asteroid &&
            locker.GetComponent<BuildingComplete>() != null && locker.GetComponent<Storage>().MassStored() == 0,
            "Completed locker missing or not empty");
        var material = locker.GetComponent<PrimaryElement>();
        float remaining = GraniteMass();
        Log($"Built locker {Grid.CellToXY(cell)} element={material.ElementID} mass={material.Mass}kg loose={remaining}kg");
        Require(builtByPilot && delivered == cost && material.ElementID == SimHashes.Granite &&
            material.Mass == cost && Math.Abs(remaining + cost - 920f) < 0.01f, "Construction or mass balance mismatch");
        CheckSurvival();
    }

    private IEnumerator Mine(int cell)
    {
        Require(ClusterManager.Instance.activeWorld == asteroid && pilot.GetMyWorld() == asteroid &&
            Grid.WorldIdx[cell] == asteroid.id && Grid.Visible[cell] > 0 && Grid.Solid[cell] &&
            Grid.Element[cell].id == SimHashes.Granite && Grid.Mass[cell] == 1840f && GraniteMass() == 0 &&
            Diggable.GetDiggable(cell) == null && !DebugHandler.InstantBuildMode, "Unexpected mining site");
        var controller = PlayerController.Instance;
        var previous = controller.ActiveTool;
        Diggable dig;
        try
        {
            controller.ActivateTool(DigTool.Instance);
            yield return null;
            GameObject marker = DigTool.PlaceDig(cell);
            Require(marker != null, "Dig designation rejected");
            dig = marker.GetComponent<Diggable>();
        }
        finally
        {
            controller.ActivateTool(previous);
        }
        bool started = false;
        DigResult.Count = 0;
        DigResult.Target = cell;
        bool wrongWorker = false;
        dig.OnWorkableEventCB += (job, evt) =>
        {
            if (evt == Workable.WorkableEvent.WorkStarted)
            {
                started = true;
                wrongWorker |= job.GetWorker()?.gameObject != pilot.gameObject;
            }
            Log($"Dig {evt} target={Grid.CellToXY(cell)} {PilotState()}");
        };
        yield return null;
        var navigator = pilot.GetComponent<Navigator>();
        Log($"Mine target={Grid.CellToXY(cell)} hardness={Grid.Element[cell].hardness} reachable={navigator.CanReach(dig)} " +
            $"scheduleWork={pilot.GetComponent<Schedulable>().IsAllowed(Db.Get().ScheduleBlockTypes.Work)}");
        float deadline = Time.realtimeSinceStartup + 40;
        while (Grid.Solid[cell] || Diggable.GetDiggable(cell) != null)
        {
            if (Time.realtimeSinceStartup >= deadline)
                throw new InvalidOperationException($"Mining stalled {PilotState()} started={started} count={DigResult.Count}");
            yield return null;
        }
        var wait = Advance(2);
        while (wait.MoveNext()) yield return null;
        float debris = GraniteMass();
        Log($"Mined {Grid.CellToXY(cell)} element={Grid.Element[cell].id} debris={debris}kg {PilotState()}");
        DigResult.Target = -1;
        Require(started && !wrongWorker && pilot.GetMyWorld() == asteroid && Grid.WorldIdx[cell] == asteroid.id &&
            DigResult.Count == 1 && DigResult.Element == SimHashes.Granite && DigResult.Mass == 1840f &&
            !Grid.Solid[cell] && Grid.Element[cell].id != SimHashes.Granite && Math.Abs(debris - 920f) < 0.01f,
            "Mining worker, completion, tile or yield mismatch");
        CheckSurvival();
    }
}
