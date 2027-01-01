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
    private const float Cargo = 150f;

    private void TraceLooseGranite(string point)
    {
        if (!ArchiveProbe.Enabled) return;
        var loose = Components.Pickupables.GetWorldItems(asteroid.id).Single(p => p.PrefabID() == Granite && p.storage == null);
        StackProbe.TraceOre(point, loose);
    }

    private IEnumerator WorkOnSurface(string request, int site)
    {
        if (request == "Return") yield break;
        var work = Mine(Grid.OffsetCell(site, 9, -1));
        while (work.MoveNext()) yield return null;
        TraceLooseGranite("dug");
        if (request == "Mine") yield break;
        work = BuildLocker(site + 6);
        while (work.MoveNext()) yield return null;
        TraceLooseGranite("built");
        if (request == "Build") yield break;
        work = Stock(site);
        while (work.MoveNext()) yield return null;
    }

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

    private static float GraniteMass(WorldContainer asteroid)
    {
        return Components.Pickupables.GetWorldItems(asteroid.id).Where(p => p.PrefabID() == Granite && p.storage == null)
            .Sum(p => p.GetComponent<PrimaryElement>().Mass);
    }

    private IEnumerator Stock(int site)
    {
        var locker = Grid.Objects[site + 6, (int)ObjectLayer.Building];
        var storage = locker.GetComponent<Storage>();
        var pack = pilot.GetComponent<Storage>();
        Require(pack.GetAmountAvailable(Granite) == 0 && storage.MassStored() == 0, "Unexpected initial cargo");
        float picked = 0;
        bool delivered = false;
        bool Fetching() => pilot.GetMyWorld() == asteroid &&
            pilot.GetComponent<ChoreDriver>().GetCurrentChore()?.choreType == Db.Get().ChoreTypes.StorageFetch;
        int pickupEvent = pack.Subscribe((int)GameHashes.OnStorageChange, _ =>
        {
            float amount = pack.GetAmountAvailable(Granite);
            if (amount <= picked || !Fetching()) return;
            picked = amount;
            Log($"Pickup {amount}kg {PilotState()}");
        });
        int deliveryEvent = storage.Subscribe((int)GameHashes.OnStorageChange, _ =>
        {
            float amount = storage.GetAmountAvailable(Granite);
            delivered |= picked == Cargo && amount == Cargo && Fetching();
            Log($"Stored {amount}kg {PilotState()}");
        });
        try
        {
            locker.GetComponent<StorageLocker>().UserMaxCapacity = Cargo;
            locker.GetComponent<TreeFilterable>().AddTagToFilter(Granite);
            float deadline = Time.realtimeSinceStartup + 45;
            while (storage.MassStored() < Cargo)
            {
                if (Time.realtimeSinceStartup > deadline)
                    throw new InvalidOperationException($"Stock stalled picked={picked} stored={storage.MassStored()} {PilotState()}");
                yield return null;
            }
            var wait = Advance(2);
            while (wait.MoveNext()) yield return null;
            Require(delivered && picked == Cargo && pack.GetAmountAvailable(Granite) == 0, "Missing pilot delivery");
            CheckStock(asteroid, site);
            CheckSurvival();
        }
        finally
        {
            pack.Unsubscribe(pickupEvent);
            storage.Unsubscribe(deliveryEvent);
        }
    }

    internal static void CheckStock(WorldContainer asteroid, int site)
    {
        var locker = Grid.Objects[site + 6, (int)ObjectLayer.Building];
        Require(locker != null && locker.GetMyWorld() == asteroid && locker.PrefabID() == StorageLockerConfig.ID,
            "Lost locker");
        var storage = locker.GetComponent<Storage>();
        var settings = locker.GetComponent<StorageLocker>();
        var filter = locker.GetComponent<TreeFilterable>().AcceptedTags;
        float loose = GraniteMass(asteroid);
        Log($"Stock world={asteroid.id} loose={loose}kg stored={storage.MassStored()}kg cap={settings.UserMaxCapacity}kg");
        Require(!Grid.Solid[Grid.OffsetCell(site, 9, -1)] && settings.UserMaxCapacity == Cargo &&
            filter.Count == 1 && filter.Contains(Granite) && storage.GetAmountAvailable(Granite) == Cargo &&
            storage.ExactMassStored() == Cargo && Math.Abs(loose - 370f) < 0.01f &&
            locker.GetComponent<PrimaryElement>().Mass == 400f, "Stock or settings mismatch");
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
        float remaining = GraniteMass(asteroid);
        Log($"Built locker {Grid.CellToXY(cell)} element={material.ElementID} mass={material.Mass}kg loose={remaining}kg");
        Require(builtByPilot && delivered == cost && material.ElementID == SimHashes.Granite &&
            material.Mass == cost && Math.Abs(remaining + cost - 920f) < 0.01f, "Construction or mass balance mismatch");
        CheckSurvival();
    }

    private IEnumerator Mine(int cell)
    {
        Require(ClusterManager.Instance.activeWorld == asteroid && pilot.GetMyWorld() == asteroid &&
            Grid.WorldIdx[cell] == asteroid.id && Grid.Visible[cell] > 0 && Grid.Solid[cell] &&
            Grid.Element[cell].id == SimHashes.Granite && Grid.Mass[cell] == 1840f && GraniteMass(asteroid) == 0 &&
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
            if (ArchiveProbe.Enabled) LockerProbe.DigMarker = marker;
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
        float debris = GraniteMass(asteroid);
        Log($"Mined {Grid.CellToXY(cell)} element={Grid.Element[cell].id} debris={debris}kg {PilotState()}");
        DigResult.Target = -1;
        Require(started && !wrongWorker && pilot.GetMyWorld() == asteroid && Grid.WorldIdx[cell] == asteroid.id &&
            DigResult.Count == 1 && DigResult.Element == SimHashes.Granite && DigResult.Mass == 1840f &&
            !Grid.Solid[cell] && Grid.Element[cell].id != SimHashes.Granite && Math.Abs(debris - 920f) < 0.01f,
            "Mining worker, completion, tile or yield mismatch");
        CheckSurvival();
    }
}
