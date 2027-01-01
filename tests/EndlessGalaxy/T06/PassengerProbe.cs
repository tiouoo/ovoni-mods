using System.Collections;
using System.IO;
using System.Linq;
using Ovoni.Mods.EndlessGalaxy;
using UnityEngine;
using static GalaxyProbe;
using static LayoutProbe;

internal static class PassengerProbe
{
    internal static IEnumerator Run(string folder)
    {
        var manager = ClusterManager.Instance;
        var world = manager.GetWorld(9);
        var origin = manager.GetStartWorld().GetComponent<AsteroidGridEntity>().Location;
        var target = world.GetComponent<AsteroidGridEntity>().Location;
        Require(RecoveryProbe.CheckRecoveredWorld() == SaveTrial.ReadCheckpoint(Path.Combine(folder, "expected.json")),
            "Passenger trial requires a complete Retry save");
        var people = SaveSnapshot.PersonIdentities();
        int home = Grid.XYToCell(12, 240);
        var gun = RocketTrial.Place(RailGunConfig.ID, home).GetComponent<ClusterDestinationSelector>();
        for (int i = 0; i < 5; i++) yield return null;
        gun.SetDestination(target);
        Check(world, "selected", gun, ArchiveBlock.DeliveryTarget);
        Require(gun.GetDestination() == target, "Lost delivery selection");
        gun.SetDestination(origin);
        ArchiveProbe.CheckWithStacks(world, "cleared selection", new ArchiveBlock[0]);

        var receiver = Place(WarpReceiverConfig.ID, 612).GetComponent<WarpReceiver>();
        var tank = Place(CryoTankConfig.ID, 622).GetComponent<CryoTank>();
        for (int i = 0; i < 5; i++) yield return null;
        Require(receiver.GetMyWorld() == world && tank.GetMyWorld() == world && tank.HasDefrostedFriend(),
            "Remote receiver or tank unavailable");
        int count = Components.WarpReceivers.Items.Count;
        Check(world, "receiver", receiver, ArchiveBlock.WarpDevice);
        Check(world, "closed tank", tank, ArchiveBlock.StoredResident);
        Require(Components.WarpReceivers.Items.Count == count && tank.HasDefrostedFriend(), "Device changed");

        var host = Components.LiveMinionIdentities.GetWorldItems(0).First();
        var person = new MinionStartingStats(GameTags.Minions.Models.Standard, false, isDebugMinion: true).Deliver(host.transform.position);
        for (int i = 0; i < 5; i++) yield return null;
        int id = person.GetComponent<KPrefabID>().InstanceID;
        Require(id > 0 && Components.LiveMinionIdentities.Items.Count == 3, "Missing extra passenger");
        var pod = Place(EscapePodConfig.ID, 644);
        var storage = pod.GetComponent<MinionStorage>();
        storage.SerializeMinion(person);
        var passenger = storage.GetStoredMinionInfo().Single();
        Require(storage.GetMyWorld() == world && passenger.serializedMinion.Get().InstanceID == id,
            "Stored passenger is not linked to the pod");
        Check(world, "stored", storage, ArchiveBlock.StoredResident);
        var lander = pod.GetSMI<TravellingCargoLander.StatesInstance>();
        lander.StartSM();
        lander.Travel(origin, target);
        var selector = pod.GetComponent<ClusterDestinationSelector>();
        Require(lander.sm.destinationWorld.Get(lander) == world.id && selector.GetDestination() == target &&
            storage.GetMyWorld() != world, "Pod did not depart");
        Check(world, "in flight", selector, ArchiveBlock.Payload);
        selector.SetDestination(origin);
        Require(lander.sm.destinationWorld.Get(lander) == world.id && selector.GetDestination() == origin,
            "Lost retained lander destination");
        Check(world, "retained ID", selector, ArchiveBlock.Payload);
        for (int i = 0; i < 5; i++) yield return null;
        Check(world, "registered pod", selector, ArchiveBlock.Payload);
        Require(storage.GetStoredMinionInfo().Single().id == passenger.id && passenger.serializedMinion.Get().InstanceID == id &&
            SaveSnapshot.PersonIdentities().SequenceEqual(people), "Changed passenger or original duplicants");
        WriteProbe.CheckMarker(world);
        WriteProbe.CheckSaving(0);
        Log($"Stored passenger id={id} retained, original people={people.Length}");
        Log("T06 Passengers verified");
    }

    private static GameObject Place(string prefab, int x)
    {
        int cell = Grid.XYToCell(x, 110);
        Require(Grid.WorldIdx[cell] == 9 && Grid.Element[cell].IsVacuum && Grid.Objects[cell, (int)ObjectLayer.Building] == null,
            $"Invalid passenger fixture site at {cell}");
        var instance = Util.KInstantiate(Assets.GetPrefab(prefab), Grid.CellToPosCBC(cell, Grid.SceneLayer.Building));
        instance.SetActive(true);
        return instance;
    }

    private static void Check(WorldContainer world, string point, KMonoBehaviour item, ArchiveBlock reason)
    {
        var before = new ColonySnapshot();
        var id = item.GetComponent<KPrefabID>();
        string name = $"{id.PrefabTag}#{id.InstanceID}";
        var blockers = ArchiveProbe.Reject(world);
        Log($"T06 passengers {point}: " + string.Join(", ", blockers.Select(b => $"{b.reason} {b.source}")));
        Require(blockers.Count(b => b.reason == reason && b.source == name) == 1, $"Missing {reason} {name} at {point}");
        before.Verify();
        WriteProbe.CheckSaving(0);
    }
}
