using System.Collections;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using static GalaxyProbe;
using static LayoutProbe;
using static SurfaceProbe;

internal sealed partial class RocketTrial
{
    private MinionIdentity pilot;
    private SuitTank tank;
    private PassengerRocketModule passengers;

    internal IEnumerator Provision()
    {
        var crew = Components.LiveMinionIdentities.Items.ToArray();
        Require(crew.Length == 2 && crew.All(m => m.GetMyWorld() == home), "Unexpected original crew");
        var amounts = Db.Get().Amounts;
        pilot = crew.OrderByDescending(m => amounts.Breath.Lookup(m).value).First();
        foreach (var dupe in crew)
        {
            int cell = Grid.PosToCell(dupe);
            var equipment = dupe.GetEquipment();
            Log($"Before suit position={Grid.CellToXY(cell)} gas={Grid.Element[cell].id} " +
                $"breath={amounts.Breath.Lookup(dupe).value} pilot={dupe == pilot}");
            Require(!equipment.IsSlotOccupied(Db.Get().AssignableSlots.Suit), "Unexpected suit");
            var suit = Util.KInstantiate(Assets.GetPrefab(GameTags.AtmoSuit), dupe.transform.position);
            suit.SetActive(true);
            yield return null;
            var supply = suit.GetComponent<SuitTank>();
            supply.storage.AddGasChunk(SimHashes.Oxygen, supply.capacity - supply.GetTankAmount(), 295f, byte.MaxValue, 0, false);
            var item = suit.GetComponent<Equippable>();
            item.Assign(equipment.GetComponent<IAssignableIdentity>());
            suit.GetComponent<EquippableWorkable>().CancelChore("Manual equip");
            equipment.Equip(item);
            Require(equipment.IsEquipped(item) && supply.IsFull(), "Suit not ready");
            if (dupe == pilot) tank = supply;
        }
    }

    [HarmonyPatch(typeof(DeathMonitor.Instance), nameof(DeathMonitor.Instance.Kill))]
    private static class DeathCause
    {
        private static void Prefix(DeathMonitor.Instance __instance, Death death)
        {
            if (__instance.IsDuplicant) Log($"Duplicant death {death.Id}");
        }
    }

    private IEnumerator PreparePilot()
    {
        Require(!DebugHandler.InstantBuildMode && craft.ModuleInterface.CheckPreppedForLaunch(), "Launch prerequisites");
        passengers = craft.ModuleInterface.GetPassengerModule();
        var resume = pilot.GetComponent<MinionResume>();
        var skill = Db.Get().SkillPerks.CanUseRocketControlStation;
        if (!resume.HasPerk(skill)) resume.ApplyAdditionalSkillPerks(new[] { skill });
        passengers.GetComponent<AssignmentGroupController>().SetMember(pilot.assignableProxy.Get(), true);
        Require(passengers.GetDupePilot() == pilot.gameObject && passengers.GetCrewCount() == 1, "Pilot assignment");

        // Only the starting position on the isolated home pad is part of the fixture.
        int start = passengers.GetComponent<NavTeleporter>().GetCell() - 1;
        Require(Grid.WorldIdx[start] == home.id && !Grid.Solid[start], "Invalid starting cell");
        Log($"Pilot setup start={Grid.CellToXY(start)} oxygen={tank.GetTankAmount()}kg");
        pilot.GetComponent<ChoreDriver>().StopChore();
        pilot.GetComponent<Navigator>().Stop();
        pilot.transform.SetPosition(Grid.CellToPos(start, CellAlignment.Bottom, Grid.SceneLayer.Move));
        var wait = Advance(1);
        while (wait.MoveNext()) yield return null;
    }

    private IEnumerator Board(WorldContainer source)
    {
        Require(pilot.GetMyWorld() == source && !passengers.CheckPilotBoarded(), "Pilot already aboard or missing");
        var nav = pilot.GetComponent<Navigator>();
        int outside = passengers.GetComponent<NavTeleporter>().GetCell();
        int inside = passengers.GetComponent<ClustercraftExteriorDoor>().TargetCell();
        Log($"Board from={Grid.CellToXY(Grid.PosToCell(pilot))} door={Grid.CellToXY(outside)} " +
            $"outside={nav.CanReach(outside)} inside={nav.CanReach(inside)}");
        DoorCrossing.Watch(nav);
        passengers.RequestCrewBoard(PassengerRocketModule.RequestCrewState.Request);
        float deadline = Time.realtimeSinceStartup + 20;
        while (!passengers.CheckPilotBoarded())
        {
            if (Time.realtimeSinceStartup >= deadline || Components.LiveMinionIdentities.Count != 2)
                throw new System.InvalidOperationException($"Board failed {PilotState()} " +
                    $"outside={nav.CanReach(outside)} inside={nav.CanReach(inside)}");
            yield return null;
        }
        var wait = Advance(1);
        while (wait.MoveNext()) yield return null;
        DoorCrossing.Check(outside, inside, Db.Get().ChoreTypes.RocketEnterExit);
        var (aboard, assigned) = passengers.GetCrewBoardedFraction();
        var station = Components.RocketControlStations.GetWorldItems(cabin.id).Single();
        bool reachable = nav.CanReach(station.GetComponent<RocketControlStationLaunchWorkable>());
        Log($"Boarded {PilotState()} crew={aboard}/{assigned} visited={cabin.IsDupeVisited} station={reachable} ready={craft.CheckReadyToLaunch()}");
        Require(Components.LiveMinionIdentities.Count == 2 && passengers.CheckPassengersBoarded() &&
            aboard == 1 && assigned == 1 &&
            pilot.GetMyWorld() == cabin && Components.LiveMinionIdentities.GetWorldItems(cabin.id).Contains(pilot) &&
            reachable && craft.CheckReadyToLaunch() &&
            tank.HasOxygen() && pilot.GetEquipment().IsEquipped(tank.GetComponent<Equippable>()), "Pilot not ready");
        CheckCabin();
    }

    private void CheckSurvival()
    {
        Require(Components.LiveMinionIdentities.Count == 2, "Crew loss");
        foreach (var dupe in Components.LiveMinionIdentities.Items)
        {
            float breath = Db.Get().Amounts.Breath.Lookup(dupe).value;
            Require(breath > 0 && !dupe.HasTag(GameTags.SuffocatingIncapacitated) && !dupe.HasTag(GameTags.Dying),
                $"Crew in distress at {Grid.CellToXY(Grid.PosToCell(dupe))} breath={breath}");
        }
        Require(tank.HasOxygen() && pilot.GetEquipment().IsEquipped(tank.GetComponent<Equippable>()), "Pilot suit lost");
    }

    private string PilotState()
    {
        var chore = pilot.GetComponent<ChoreDriver>().GetCurrentChore();
        return $"world={pilot.GetMyWorldId()} position={Grid.CellToXY(Grid.PosToCell(pilot))} " +
            $"chore={chore?.choreType.Id} oxygen={tank.GetTankAmount()}kg";
    }

    [HarmonyPatch(typeof(NavTeleportTransitionLayer), nameof(NavTeleportTransitionLayer.BeginTransition))]
    private static class DoorCrossing
    {
        private static Navigator tracked;
        private static int count;
        private static int from;
        private static int to;
        private static ChoreType task;

        internal static void Watch(Navigator nav)
        {
            tracked = nav;
            count = 0;
        }

        private static void Postfix(Navigator navigator, Navigator.ActiveTransition transition)
        {
            if (navigator != tracked || transition.start != NavType.Teleport) return;
            count++;
            from = Grid.PosToCell(navigator);
            to = Grid.OffsetCell(from, transition.x, transition.y);
            task = navigator.GetComponent<ChoreDriver>().GetCurrentChore()?.choreType;
            Log($"Door transit {Grid.CellToXY(from)} -> {Grid.CellToXY(to)} chore={task?.Id}");
        }

        internal static void Check(int source, int destination, ChoreType expected)
        {
            tracked = null;
            Require(count == 1 && from == source && to == destination && task == expected,
                $"Door crossings={count} {from} -> {to} chore={task?.Id}");
        }
    }
}
