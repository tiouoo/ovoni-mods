using System;
using System.Collections;
using System.Linq;
using Ovoni.Mods.EndlessGalaxy;
using UnityEngine;
using static GalaxyProbe;
using static LayoutProbe;
using static SurfaceProbe;

internal sealed partial class RocketTrial
{
    private readonly WorldContainer home;
    private readonly WorldContainer asteroid;
    private LaunchPad departure;
    private LaunchPad arrival;
    private Clustercraft craft;
    private WorldContainer cabin;
    private AxialI waypoint;
    private int visits;
    private float visitedAt;
    private bool pilotPresent;

    internal RocketTrial(WorldContainer home, WorldContainer asteroid)
    {
        this.home = home;
        this.asteroid = asteroid;
    }

    internal IEnumerator Run(string request)
    {
        int subscription = Game.Instance.Subscribe((int)GameHashes.NewWorldVisited, OnVisit);
        try
        {
            var trial = RunRoute(request);
            while (trial.MoveNext()) yield return null;
        }
        finally
        {
            Game.Instance.Unsubscribe(subscription);
        }
    }

    private void OnVisit(object data)
    {
        if (!ReferenceEquals(data, asteroid)) return;
        visits++;
        visitedAt = asteroid.DupeVisitedTimestamp;
        pilotPresent = pilot != null && pilot.GetMyWorld() == asteroid;
        Log($"Visit world={asteroid.id} pilotPresent={pilotPresent} cycles={visitedAt}");
    }

    private IEnumerator RunRoute(string request)
    {
        Resume();
        int homeCell = FindSite();
        int site = Grid.XYToCell(asteroid.WorldOffset.x + 32, asteroid.WorldOffset.y + 85);
        Log($"Pads home={Grid.CellToXY(homeCell)} ceiling={home.maximumBounds.y} target={Grid.CellToXY(site)}");
        GridVisibility.Reveal(Grid.CellToXY(homeCell).x, Grid.CellToXY(homeCell).y, 14, 1f);
        departure = Place(LaunchPadConfig.ID, homeCell).GetComponent<LaunchPad>();
        arrival = Place(LaunchPadConfig.ID, site).GetComponent<LaunchPad>();
        var wait = Advance(1);
        while (wait.MoveNext()) yield return null;
        Require(departure.GetMyWorld() == home && arrival.GetMyWorld() == asteroid &&
            !departure.HasRocket() && !arrival.HasRocket(), "Launch pad placement");
        var setupCabin = PrepareCabin();
        while (setupCabin.MoveNext()) yield return null;
        Require(departure.HasRocketWithCommandModule() && craft.ModuleInterface.CurrentPad == departure,
            "Rocket not attached to home pad");
        var jump = Switch(cabin);
        while (jump.MoveNext()) yield return null;
        jump = Switch(home);
        while (jump.MoveNext()) yield return null;
        var route = SelectRoute(arrival);
        while (route.MoveNext()) yield return null;
        ArchiveProbe.Check(asteroid, "selected", ArchiveBlock.Destination, ArchiveBlock.LinkedPad);
        CheckCabin();
        if (request == "Rocket") yield break;
        Resume();
        var setup = PreparePilot();
        while (setup.MoveNext()) yield return null;
        var board = Board(home);
        while (board.MoveNext()) yield return null;
        if (request == "Board")
        {
            for (int i = 0; i < 18; i++)
            {
                wait = Advance(10);
                while (wait.MoveNext()) yield return null;
                CheckSurvival();
            }
            Log($"After 180s {PilotState()}");
            Require(passengers.CheckPilotBoarded() && craft.CheckReadyToLaunch(), "Lost pilot or readiness");
            yield break;
        }
        var flight = Fly(departure, arrival);
        while (flight.MoveNext()) yield return null;
        Require(!asteroid.IsDupeVisited && visits == 0, "Landing a crewed rocket counted as a visit");
        ArchiveProbe.Check(asteroid, "docked", ArchiveBlock.Docked, ArchiveBlock.ChildWorld);
        if (request == "Flight") yield break;

        jump = Switch(asteroid);
        while (jump.MoveNext()) yield return null;
        var exit = Disembark(asteroid, site + 7);
        while (exit.MoveNext()) yield return null;
        Require(asteroid.IsDupeVisited && visits == 1 && pilotPresent && visitedAt > 0, "Surface visit missing");
        ArchiveProbe.Check(asteroid, "occupied", ArchiveBlock.Resident, ArchiveBlock.Current);
        var work = WorkOnSurface(request, site);
        while (work.MoveNext()) yield return null;
        route = SelectRoute(departure);
        while (route.MoveNext()) yield return null;
        Resume();
        board = Board(asteroid);
        while (board.MoveNext()) yield return null;
        flight = Fly(arrival, departure);
        while (flight.MoveNext()) yield return null;
        jump = Switch(home);
        while (jump.MoveNext()) yield return null;
        exit = Disembark(home, Grid.OffsetCell(homeCell, -2, 2));
        while (exit.MoveNext()) yield return null;
        Require(Components.LiveMinionIdentities.GetWorldItems(home.id).Count == 2 &&
            craft.ModuleInterface.RangeInTiles == 2, "Missing returning crew or fuel reserve");
        Require(asteroid.IsDupeVisited && visits == 1 && asteroid.DupeVisitedTimestamp == visitedAt &&
            !cabin.IsDupeVisited, "Visit record changed after departure");
        if (request == "Store") CheckStock(asteroid, site);
        ArchiveProbe.Check(asteroid, "returned", ArchiveBlock.LinkedPad);
        if (ArchiveProbe.Enabled)
        {
            var selector = craft.ModuleInterface.GetClusterDestinationSelector();
            Require(!selector.Repeat && selector.PreviousDestination == arrival.GetMyWorldLocation(), "Lost previous destination");
            try
            {
                selector.Repeat = true;
                ArchiveProbe.Check(asteroid, "repeat", ArchiveBlock.ReturnRoute, ArchiveBlock.LinkedPad);
            }
            finally
            {
                selector.Repeat = false;
            }
        }
        CheckCabin();
    }

    internal RocketClusterDestinationSelector RouteSelector => craft.ModuleInterface.GetClusterDestinationSelector();

    internal IEnumerator PrepareRouteProbe()
    {
        Resume();
        departure = Place(LaunchPadConfig.ID, FindSite()).GetComponent<LaunchPad>();
        var wait = Advance(1);
        while (wait.MoveNext()) yield return null;
        var setup = PrepareCabin();
        while (setup.MoveNext()) yield return null;
        SpeedControlScreen.Instance.Pause(false);
    }

    private IEnumerator PrepareCabin()
    {
        Assemble();
        float deadline = Time.realtimeSinceStartup + 25;
        while (craft.ModuleInterface.GetInteriorWorld() == null)
        {
            Require(Time.realtimeSinceStartup < deadline, "Route probe interior pairing timed out");
            yield return null;
        }
        cabin = craft.ModuleInterface.GetInteriorWorld();
        Log(Describe(cabin));
        ArchiveProbe.Check(cabin, "cabin", ArchiveBlock.Interior);
        var wait = Advance(2);
        while (wait.MoveNext()) yield return null;
        CheckCabin();
    }

    private int FindSite()
    {
        int ceiling = (int)home.maximumBounds.y;
        for (int x = 12; x < home.WorldSize.x - 12; x++)
        {
            int floor = ceiling - 40;
            bool clear = true;
            for (int dx = -5; dx <= 5 && clear; dx++)
            for (int y = floor; y <= ceiling; y++)
            {
                int cell = Grid.XYToCell(x + dx, y);
                if (Grid.WorldIdx[cell] != home.id || Grid.Element[cell].id != SimHashes.Vacuum ||
                    Grid.Objects[cell, (int)ObjectLayer.Building] != null)
                {
                    clear = false;
                    break;
                }
            }
            if (clear) return Grid.XYToCell(x, floor);
        }
        throw new InvalidOperationException($"No clear pad site on home world, ceiling={ceiling}");
    }

    internal static GameObject Place(string id, int cell)
    {
        BuildingDef def = Assets.GetBuildingDef(id);
        var building = def.Build(cell, Orientation.Neutral, null, def.DefaultElements(), 295f, false);
        Require(building != null, $"Could not build {id} at {cell}");
        return building;
    }

    private void Assemble()
    {
        var engineDef = Assets.GetBuildingDef(CO2EngineConfig.ID);
        bool sandbox = Game.Instance.SandboxModeActive;
        GameObject engine;
        try
        {
            Game.Instance.SandboxModeActive = true;
            engine = departure.AddBaseModule(engineDef, engineDef.DefaultElements());
        }
        finally
        {
            Game.Instance.SandboxModeActive = sandbox;
        }
        Require(engine != null, "Missing rocket base");
        var modules = engine.GetComponent<RocketModuleCluster>().CraftInterface;
        craft = modules.GetComponent<Clustercraft>();
        int top = Grid.OffsetCell(departure.RocketBottomPosition, 0, engineDef.HeightInCells);
        var nose = Place(HabitatModuleSmallConfig.ID, top).GetComponent<RocketModuleCluster>();
        if (nose.CraftInterface == null) modules.AddModule(nose);
        Require(nose.CraftInterface == modules && modules.ClusterModules.Count == 2, "Module attachment");
        var fuel = engine.GetComponent<FuelTank>();
        fuel.storage.AddGasChunk(SimHashes.CarbonDioxide, fuel.targetFillMass, 295f, byte.MaxValue, 0, false);
        Log($"Modules={modules.ClusterModules.Count} engine={Grid.CellToXY(Grid.PosToCell(engine))} " +
            $"nose={Grid.CellToXY(top)} fuel={fuel.storage.MassStored()}kg");
    }

    private void CheckCabin()
    {
        var modules = craft.ModuleInterface;
        var door = modules.GetPassengerModule().GetComponent<ClustercraftExteriorDoor>();
        Require(door.HasTargetWorld() && door.GetTargetWorld() == cabin && door.GetInteriorDoor().GetMyWorld() == cabin &&
            cabin.IsModuleInterior && cabin.id == 10 && cabin.ParentWorldId == modules.CurrentPad.GetMyWorldId() &&
            cabin.IsDiscovered &&
            cabin.WorldSize == TUNING.ROCKETRY.ROCKET_INTERIOR_SIZE, "Interior ownership or paired door");
        ValidateOwnership(ClusterManager.Instance.WorldContainers.ToArray());
        var stations = Components.RocketControlStations.GetWorldItems(cabin.id);
        Log($"Door exterior={Grid.CellToXY(Grid.PosToCell(door))} interior={Grid.CellToXY(door.TargetCell())} " +
            $"stations={stations.Count} range={modules.RangeInTiles} height={modules.RocketHeight}");
        Require(stations.Count == 1, "Expected one control station in the cabin");
    }

    private IEnumerator SelectRoute(LaunchPad pad, bool reserveReturn = true)
    {
        var modules = craft.ModuleInterface;
        var selector = modules.GetClusterDestinationSelector();
        AxialI end = pad.GetMyWorldLocation();
        var landing = craft.CanLandAtPad(pad, out string reason);
        Require(landing == Clustercraft.PadLandingStatus.CanLandImmediately, $"Landing {landing}: {reason}");
        foreach (var part in modules.ClusterModules)
            Require(ConditionFlightPathIsClear.HasModuleAccessToSpace(part.Get().GetComponent<Building>(), out int obstruction),
                $"Flight path blocked at cell {obstruction}");
        var path = ClusterGrid.Instance.GetPath(craft.Location, end, selector, out string failure);
        Require(path != null && path.Count == 2 && path.Last() == end, $"Flight path: {failure}");
        waypoint = path.First();
        Log($"Path to ({end.r},{end.q}) hops={path.Count} fuel range={modules.RangeInTiles} landing={landing}");
        Require(modules.RangeInTiles >= path.Count * (pad == arrival && reserveReturn ? 2 : 1), "Insufficient fuel");
        var map = ClusterMapScreen.Instance;
        map.ShowInSelectDestinationMode(selector);
        yield return null;
        map.SelectHex(map.GetClusterMapHexAtLocation(end));
        yield return null;
        Require(craft.Destination == end, "Destination not selected by starmap");
        selector.SetDestinationPad(pad);
        Require(selector.GetDestinationPad() == pad, "Landing pad selection");
        ManagementMenu.Instance.CloseAll();
        Log($"Route selected status={craft.Status} readyForBoarding={modules.CheckPreppedForLaunch()}");
    }
}
