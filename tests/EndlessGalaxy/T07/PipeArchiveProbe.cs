using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ovoni.Mods.EndlessGalaxy;
using UnityEngine;
using static GalaxyProbe;
using static LayoutProbe;
using static PipeCopyProbe;

internal static class PipeArchiveProbe
{
    private static PlanetCatalog Catalog => PlanetCatalog.Current;
    internal static bool Handles(string mode) => mode == "PipeArchive" || mode == "PipeWake" ||
        mode == "PipeReload" || mode == "PipeMixed";

    internal static IEnumerator Change(WorldContainer world, bool freeze, string folder, bool menu = false)
    {
        string outside = PipeProbe.Outside(world, growth: true);
        IEnumerator change;
        if (menu)
        {
            AccessProbe.DismissLoadNotice();
            yield return null;
            var select = AccessProbe.Select(world);
            while (select.MoveNext()) yield return null;
            change = MenuProbe.Change(world, freeze, closeMap: true);
        }
        else change = CargoProbe.Change(world, freeze, folder);
        var check = PipeProbe.CheckSpills(world, change);
        while (check.MoveNext()) yield return null;
        Require(PipeProbe.Outside(world, growth: true) == outside, "Archive changed other pipe networks");
    }

    internal static PlanetSnapshot Frozen(WorldContainer world, bool mixed)
    {
        var record = Catalog.Find(world);
        var saved = DualProbe.Read(world);
        Require(BitConverter.ToInt32(record.snapshot, 0) == 5 && Catalog.IsFrozen(world) && !Catalog.IsReleased(world) &&
            saved.Pipes.Length == (mixed ? 10 : 8) && saved.Lockers.Length == (mixed ? 2 : 0) && saved.Stacks.Length == (mixed ? 1 : 0) &&
            Components.BuildingCompletes.GetWorldItems(world.id).Count == 0 && Components.Pickupables.GetWorldItems(world.id).Count == 0 &&
            ArchiveEligibility.Check(world).Count == 0 && Catalog.SaveError() == null, "Incomplete pipe freeze");
        saved.CheckAbsent(new HashSet<int>());
        foreach (var pipe in saved.Pipes) pipe.CheckVacancy(world);
        Log($"PipeArchive frozen id={world.id} segments={saved.Pipes.Length} bins={saved.Lockers.Length} loose={saved.Stacks.Length} " +
            $"bytes={record.snapshot.Length} captured={saved.Time:R} now={GameClock.Instance.GetTimeAsDouble():R}");
        return saved;
    }

    internal static void Compare(PlanetSnapshot expected, PlanetSnapshot actual)
    {
        CargoProbe.Compare(expected.Pipes.Select(Encode).ToArray(), actual.Pipes.Select(Encode).ToArray());
        CargoProbe.Compare(expected.Lockers.Select(BinArchiveProbe.Encode).ToArray(), actual.Lockers.Select(BinArchiveProbe.Encode).ToArray());
        CargoProbe.Compare(expected.Stacks.Select(CargoProbe.Encode).ToArray(), actual.Stacks.Select(CargoProbe.Encode).ToArray());
    }

    internal static void Live(WorldContainer world, PlanetSnapshot saved)
    {
        saved.Verify(world);
        var pipes = Ordered(world);
        Require(!Catalog.IsFrozen(world) && Catalog.SaveError() == null && ArchiveEligibility.Check(world).Count == 0 &&
            pipes.Length == saved.Pipes.Length, "Incomplete pipe restore");
        var handles = new HashSet<int>();
        var roots = SaveLoader.Instance.saveManager.GetLists();
        for (int i = 0; i < pipes.Length; i++)
        {
            var pipe = pipes[i];
            var image = saved.Pipes[i];
            image.Verify(world, pipe);
            var root = pipe.GetComponent<SaveLoadRoot>();
            Require(roots[pipe.PrefabID()].Count(candidate => candidate == root) == 1 &&
                handles.Add(BuildingSupport.RegisteredHandle(pipe.gameObject)), "Missing or duplicate pipe registration");
        }
        if (saved.Lockers.Length != 0) BinArchiveProbe.CheckLive(world, saved);
        else PipeProbe.Inspect(world);
        var record = Catalog.Find(world);
        var actual = PlanetSnapshot.Read(PlanetSnapshot.Capture(world), Catalog.Colony, record);
        Compare(saved, actual);
        Log($"PipeArchive live id={world.id} segments={pipes.Length} heat={handles.Count} age={GameClock.Instance.GetTime() - pipes[0].GetComponent<BuildingComplete>().creationTime:R}");
    }

    private static IEnumerator RejectEndpoint(WorldContainer world, Conduit pipe, Endpoint kind)
    {
        int cell = pipe.Cell;
        var manager = pipe.GetNetworkManager();
        Require(manager.GetEndpoint(cell) == null, "Endpoint fixture occupied");
        var endpoint = new FlowUtilityNetwork.NetworkItem(pipe.type, kind, cell, pipe.gameObject);
        int guard = ClusterManager.Instance.AddSaveBlocker("T07 pipe endpoint");
        try
        {
            manager.AddToNetworks(cell, endpoint, true);
            var wait = ReclaimProbe.WaitForReadback();
            while (wait.MoveNext()) yield return null;
            Require(ReferenceEquals(manager.GetEndpoint(cell), endpoint) && endpoint.Network != null &&
                (kind == Endpoint.Source ? endpoint.Network.sources : endpoint.Network.sinks).Contains(endpoint), "Missing test endpoint");
            var blocked = ArchiveProbe.Reject(world);
            Require(blocked.Count == 4 && blocked.All(reason => reason.reason == ArchiveBlock.UnsupportedObject &&
                reason.source.Contains(pipe.PrefabID() + "#")), "Endpoint did not block its complete network");
            Log($"PipeArchive refused {pipe.type} {kind} count={blocked.Count}");
            manager.RemoveFromNetworks(cell, endpoint, true);
            wait = ReclaimProbe.WaitForReadback();
            while (wait.MoveNext()) yield return null;
            Require(manager.GetEndpoint(cell) == null && ArchiveEligibility.Check(world).Count == 0, "Endpoint did not clear");
        }
        finally
        {
            if (ReferenceEquals(manager.GetEndpoint(cell), endpoint)) manager.RemoveFromNetworks(cell, endpoint, true);
            ClusterManager.Instance.RemoveSaveBlocker(guard);
        }
    }

    private static IEnumerator RejectChanges(WorldContainer world)
    {
        var before = new ColonySnapshot();
        var pipes = Ordered(world);
        string input = PipeProbe.DescribePipes(world);
        var source = RejectEndpoint(world, pipes[0], Endpoint.Source);
        while (source.MoveNext()) yield return null;
        var sink = RejectEndpoint(world, pipes.Last(), Endpoint.Sink);
        while (sink.MoveNext()) yield return null;
        var pipe = pipes[0];
        var layer = Grid.ObjectLayers[(int)ObjectLayer.Building];
        Require(!layer.ContainsKey(pipe.Cell), "Unexpected building at pipe");
        layer.Add(pipe.Cell, pipe.gameObject);
        try
        {
            Require(ArchiveProbe.Reject(world).Single().source.Contains("LiquidConduit#"), "Invalid pipe layer accepted");
        }
        finally
        {
            layer.Remove(pipe.Cell);
        }
        var request = new ArchiveRequest(world, true);
        request.Start();
        Require(request.IsPending && !request.ChangingObjects, "Missing archive preflight");
        pipe.GetComponent<EmptyConduitWorkable>().MarkForEmptying();
        while (request.IsPending) yield return null;
        Require(!request.Succeeded && !request.ChangingObjects && !Catalog.IsFrozen(world) && Catalog.Find(world).snapshot == null &&
            request.Blockers.Any(b => b.reason == ArchiveBlock.PendingChore), "Late pipe job failed to block archive");
        pipe.Trigger((int)GameHashes.Cancel);
        for (int i = 0; i < 5; i++) yield return null;
        Require(ArchiveEligibility.Check(world).Count == 0 && input == PipeProbe.DescribePipes(world), "Pipe refusal changed contents");
        before.Verify();
        WriteProbe.CheckSaving(0);
        Log("PipeArchive refused extra layer and late plumbing order");
    }

    private static IEnumerator Archive(WorldContainer world, string folder)
    {
        var rejected = RejectChanges(world);
        while (rejected.MoveNext()) yield return null;
        var before = SnapshotProbe.Check(world);
        var freeze = Change(world, true, folder);
        while (freeze.MoveNext()) yield return null;
        Compare(before, Frozen(world, false));
        var original = Catalog.Find(world).snapshot.ToArray();
        var advance = RegionProbe.Observe(world, true, 160);
        while (advance.MoveNext()) yield return null;
        Compare(before, Frozen(world, false));
        Require(Catalog.Find(world).snapshot.SequenceEqual(original), "Frozen pipes changed over time");
        var save = FreezeProbe.SaveFrozen(world, folder);
        while (save.MoveNext()) yield return null;
    }

    private static IEnumerator Wake(WorldContainer world, string folder)
    {
        var saved = Frozen(world, false);
        var rejected = PipeDamageProbe.Check(world, folder, saved);
        while (rejected.MoveNext()) yield return null;
        var open = Change(world, false, folder);
        while (open.MoveNext()) yield return null;
        Live(world, saved);
        var freeze = Change(world, true, folder, menu: true);
        while (freeze.MoveNext()) yield return null;
        Compare(saved, Frozen(world, false));
        var wait = RegionProbe.Observe(world, true, 50);
        while (wait.MoveNext()) yield return null;
        open = Change(world, false, folder, menu: true);
        while (open.MoveNext()) yield return null;
        Live(world, saved);
        var move = RegionProbe.Observe(world, false, 25);
        while (move.MoveNext()) yield return null;
        SavePhysics(world, folder);
        var save = PipeProbe.SaveActive(world, folder);
        while (save.MoveNext()) yield return null;
    }

    internal static IEnumerator Run(string folder, string mode)
    {
        bool mixed = mode == "PipeMixed";
        string filename = mixed ? "expected.json" : "source-expected.json";
        var world = mode == "PipeArchive" || mode == "PipeReload" ? PipeProbe.LoadActive(folder, filename, out _) :
            FreezeProbe.LoadFrozen(folder, filename, zeroRadiation: mode == "PipeWake");
        var trial = mode switch
        {
            "PipeArchive" => Archive(world, folder),
            "PipeWake" => Wake(world, folder),
            "PipeReload" => PipeMixedProbe.BuildAndSave(world, folder),
            "PipeMixed" => PipeMixedProbe.Reload(world, folder),
            _ => throw new InvalidOperationException(mode)
        };
        while (trial.MoveNext()) yield return null;
        WriteProbe.CheckSaving(0);
        Log($"T07 {mode} verified");
    }
}
