using System;
using System.Collections;
using System.Linq;
using static GalaxyProbe;
using static LayoutProbe;
using static SurfaceProbe;

internal sealed partial class RocketTrial
{
    internal IEnumerator CheckReload()
    {
        departure = Components.LaunchPads.GetWorldItems(home.id).Single();
        arrival = Components.LaunchPads.GetWorldItems(asteroid.id).Single();
        Require(departure.HasRocketWithCommandModule() && !arrival.HasRocket(), "Reloaded platforms");
        var modules = departure.LandedRocket.CraftInterface;
        craft = modules.GetComponent<Clustercraft>();
        cabin = modules.GetInteriorWorld();
        passengers = modules.GetPassengerModule();
        Require(craft.Status == Clustercraft.CraftStatus.Grounded && modules.CurrentPad == departure &&
            cabin == ClusterManager.Instance.GetWorld(10) && passengers.GetCrewCount() == 1 &&
            modules.RangeInTiles == 2 && Math.Abs(Fuel() - 100f / 3) < 0.01f, "Reloaded craft mismatch");
        CheckCabin();
        var crew = passengers.GetDupePilot();
        Require(crew != null && crew.GetComponent<MinionResume>().HasPerk(Db.Get().SkillPerks.CanDigVeryFirm),
            "Missing saved pilot or mining skill");
        pilot = crew.GetComponent<MinionIdentity>();
        tank = pilot.GetEquipment().GetAssignable(Db.Get().AssignableSlots.Suit)?.GetComponent<SuitTank>();
        Require(tank != null, "Missing saved suit");
        Log($"Reloaded pilot {PilotState()} {Position()}");
        Resume();
        var change = Switch(asteroid);
        while (change.MoveNext()) yield return null;
        int boxCell = Grid.XYToCell(640, 85);
        var box = Grid.Objects[boxCell, (int)ObjectLayer.Building];
        var storage = box.GetComponent<Storage>();
        var filter = box.GetComponent<TreeFilterable>();
        filter.RemoveTagFromFilter(Granite);
        var wait = Advance(3);
        while (wait.MoveNext()) yield return null;
        Log($"Reload unpacked {GraniteMass(asteroid)}kg stored={storage.MassStored()}kg");
        Require(!filter.ContainsTag(Granite) && storage.MassStored() == 0 && Math.Abs(GraniteMass(asteroid) - 520f) < 0.01f,
            "Filter drop or mass mismatch");
        change = Switch(home);
        while (change.MoveNext()) yield return null;
        var route = SelectRoute(arrival, reserveReturn: false);
        while (route.MoveNext()) yield return null;
        Resume();
        wait = Advance(2);
        while (wait.MoveNext()) yield return null;
        int outside = passengers.GetComponent<NavTeleporter>().GetCell();
        int inside = passengers.GetComponent<ClustercraftExteriorDoor>().TargetCell();
        var nav = pilot.GetComponent<Navigator>();
        Require(nav.GetMyWorld() == home && nav.CanReach(outside) && nav.CanReach(inside), "Lost door navigation");
        var board = Board(home);
        while (board.MoveNext()) yield return null;
        CheckSurvival();
        Log("Reload route, boarding and inventory operation verified");
    }
}
