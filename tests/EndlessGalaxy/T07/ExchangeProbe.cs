using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using Ovoni.Mods.EndlessGalaxy;
using UnityEngine;
using static GalaxyProbe;
using static LayoutProbe;
using Display = ColonyDiagnosticUtility.DisplaySetting;

[HarmonyPatch]
internal static class ExchangeProbe
{
    private static PlanetCatalog Catalog => PlanetCatalog.Current;
    private static ClusterManager Manager => ClusterManager.Instance;
    private static UserNavigation Navigation => SaveGame.Instance.GetComponent<UserNavigation>();
    private static MaterialSelectorSerializer Materials => SaveGame.Instance.materialSelectorSerializer;
    private static IDictionary Cameras => Traverse.Create(Navigation).Field("worldCameraPositions").GetValue<IDictionary>();
    private static IList Keys => Traverse.Create(Navigation).Field("hotkeyNavPoints").GetValue<IList>();

    private static SimMessages.WorldOffsetData[] offsets;

    [HarmonyPrefix, HarmonyPatch(typeof(SimMessages), nameof(SimMessages.DefineWorldOffsets))]
    private static void DefiningWorlds(List<SimMessages.WorldOffsetData> worldOffsets) => offsets = worldOffsets.ToArray();

    internal static void CheckOffsets()
    {
        Require(offsets != null && offsets.Length == Manager.worldCount, "Missing offsets at load");
        foreach (var world in Manager.WorldContainers)
        {
            var sent = offsets[world.id];
            Require(Manager.WorldContainers[world.id] == world && sent.worldOffsetX == world.WorldOffset.x &&
                sent.worldOffsetY == world.WorldOffset.y && sent.worldSizeX == world.Width && sent.worldSizeY == world.Height,
                $"Wrong native index at {world.id}");
        }
        Log($"Exchange native offsets match all {offsets.Length} world indices");
    }

    internal static void CheckSubscriptions(WorldContainer world, bool bound)
    {
        var inventory = world.worldInventory;
        foreach (var hash in new[] { GameHashes.NewDay, GameHashes.AddedFetchable, GameHashes.RemovedFetchable })
        {
            var target = hash == GameHashes.NewDay ? inventory.KObj : Game.Instance.KObj;
            Require(target.GetEventSystem(out var events), "Missing event system");
            var map = Traverse.Create(events).Field("entryMap").GetValue<IDictionary>();
            object list = map[(int)hash];
            int count = 0;
            if (list != null)
            {
                var item = list.GetType().GetProperty("Item");
                int size = Traverse.Create(list).Field<int>("count").Value;
                for (int i = 0; i < size; i++)
                {
                    object entry = item.GetValue(list, new object[] { i });
                    if (ReferenceEquals(Traverse.Create(entry).Field("context").GetValue(), inventory)) count++;
                }
            }
            Require(count == (bound ? 1 : 0), $"{hash} subscription count {count} while bound={bound}");
        }
        Log($"Exchange inventory subscriptions id={world.id} bound={bound} verified");
    }

    internal static IEnumerator Release(WorldContainer world, string folder, DetachProbe probe = null)
    {
        CheckSubscriptions(world, true);
        int id = world.id;
        var trackers = TrackerProbe.Check(id);
        var others = TrackerProbe.Others(id);
        int pauses = ArchiveProbe.Pauses;
        var record = Catalog.Find(world);
        var request = Catalog.StartRelease(world);
        WriteProbe.Reject<InvalidOperationException>(request.CommitRelease, "Planet release cannot be committed");
        var wait = RollbackProbe.Wait(() => request.Free || !request.Pending, "release");
        while (wait.MoveNext()) yield return null;
        Require(request.Free, request.Failure ?? "Release failed");
        if (probe != null)
        {
            var check = probe.CheckFree();
            while (check.MoveNext()) yield return null;
        }
        request.CommitRelease();
        Require(request.Succeeded && !request.Pending && Catalog.IsReleased(world) && Catalog.IsFrozen(world) &&
            Manager.GetWorld(id) == null && world.id == -1 && Catalog.Find(world) == record &&
            Catalog.Find(record.location) == world && PlanetCatalog.IsLocked(record.location) &&
            !PlanetCatalog.IsLocked(id) && ArchiveProbe.Pauses == pauses, "Incomplete release");
        WriteProbe.Reject<InvalidOperationException>(request.CommitRelease, "Planet release cannot be committed");
        WriteProbe.Reject<InvalidOperationException>(() => Catalog.StartRelease(world), "Planet release unavailable");
        CheckSubscriptions(world, false);
        TrackerProbe.CheckRemoval(trackers, others);
        OffloadProbe.RejectDamage(world, folder);
        WriteProbe.CheckSaving(0);
        Log($"Exchange released id={id} name={record.name} registered={Manager.worldCount}");
    }

    private static IEnumerator RejectBlockedRestore(WorldContainer world)
    {
        int pauses = ArchiveProbe.Pauses;
        var before = new ColonySnapshot();
        var cancel = Catalog.StartRestore(world);
        cancel.Cancel();
        Require(!cancel.Pending && cancel.Cancelled && !cancel.Succeeded, "Restore ignored cancellation");
        int cell = Grid.XYToCell(668, 0);
        Require(Grid.WorldIdx[cell] == byte.MaxValue, "Expected free target");
        Grid.WorldIdx[cell] = 9;
        var request = Catalog.StartRestore(world);
        var wait = RollbackProbe.Wait(() => !request.Pending, "blocked restore");
        while (wait.MoveNext()) yield return null;
        Require(Grid.WorldIdx[cell] == 9 && !request.Succeeded && request.Failure == $"Cell {cell} already belongs to a world.",
            $"Expected claimed target rejection, got {request.Failure}");
        Grid.WorldIdx[cell] = byte.MaxValue;
        Require(ArchiveProbe.Pauses == pauses && Catalog.IsReleased(world) && Catalog.Moving == null && !Catalog.RecoveryRequired,
            "Preflight changed the released planet");
        before.Verify();
        CheckSubscriptions(world, false);
        WriteProbe.CheckSaving(0);
        Log("Exchange cancelled restore and occupied cell rejected");
    }

    internal static IEnumerator Restore(WorldContainer world, int id, bool interrupt = false)
    {
        var before = new ColonySnapshot();
        int pauses = ArchiveProbe.Pauses;
        var request = Catalog.StartRestore(world);
        if (interrupt)
        {
            var allocated = RollbackProbe.Wait(() => Catalog.Moving != null || !request.Pending, "allocation");
            while (allocated.MoveNext()) yield return null;
            request.Cancel();
            Require(request.Pending && request.Recovering && !request.Cancelled && world.id == -1,
                "Interrupted native allocation lost its guard");
        }
        var wait = RollbackProbe.Wait(() => !request.Pending, "restore");
        while (wait.MoveNext()) yield return null;
        Log($"Exchange restore id={world.id} target={id} ok={request.Succeeded} failure={request.Failure} error={Catalog.LoadError}");
        Require(request.Succeeded && !request.Cancelled && request.Failure == null && ArchiveProbe.Pauses == pauses &&
            !Catalog.IsReleased(world) && Catalog.IsFrozen(world) && Manager.GetWorld(id) == world && world.id == id &&
            world.ParentWorldId == id && world.WorldOffset == new Vector2I(id == 9 ? 602 : 668, 0), "Wrong reallocation");
        WriteProbe.Reject<InvalidOperationException>(() => Catalog.StartRestore(world), "Planet release unavailable");
        CheckSubscriptions(world, true);
        TrackerProbe.Check(id);
        before.Verify(world, true);
        DualProbe.Read(world);
        WriteProbe.CheckSaving(0);
    }

    private static Vector3 Position(object point) => Traverse.Create(point).Field<Vector3>("pos").Value;

    internal static void CheckPlanet(WorldContainer world, bool first, PlanetSnapshot original = null)
    {
        int id = world.id;
        int x = world.WorldOffset.x;
        var diagnostics = ColonyDiagnosticUtility.Instance;
        var display = diagnostics.diagnosticDisplaySettings[id];
        bool stress = diagnostics.IsCriteriaEnabled(id, "StressDiagnostic", "CheckStressed");
        var camera = new Vector3(x + (first ? 32 : 36), first ? 42 : 48);
        var material = first ? SimHashes.Granite : SimHashes.SandStone;
        var selected = Materials.GetPreviousElement(id, 0, StorageLockerConfig.ID);
        var trackers = TrackerProbe.Check(id);
        Log($"Exchange check {id} camera={Position(Cameras[id])} material={selected} display={display["StressDiagnostic"]} " +
            $"hotkey={Position(Keys[first ? 0 : 2])} trackers={trackers.Length} stress={stress} mute={ObjectProbe.MuteLabel(world)}");
        Require(first || stress, "Second planet inherited disabled stress criterion");
        Require(Catalog.Find(world).location == (first ? WriteProbe.Target : DualProbe.Second) &&
            Position(Cameras[id]) == camera && Cameras[id].Equals(Keys[first ? 0 : 2]) &&
            Position(Keys[1]) == new Vector3(80, 137) && selected == material.CreateTag() &&
            display["StressDiagnostic"] == (first ? Display.Never : Display.Always) &&
            world.worldInventory.enabled && world.worldInventory.WorldContainer == world &&
            world.worldInventory.GetAccessibleAmounts().Values.All(amount => amount == 0), "Mixed transferred settings");
        // A populated surface may already have exchanged heat before the first archive.
        if (original != null) original.Verify(world);
        else Require(Grid.Temperature[Grid.XYToCell(x + 48, 23)] == (first ? 280 : 285) &&
            Grid.Temperature[Grid.XYToCell(x + 49, 23)] == (first ? 320 : 315), "Mixed copper markers");
        AccessProbe.CheckRow(world, true);
    }

    internal static void MarkSecond(WorldContainer a, WorldContainer b)
    {
        Require(!Catalog.IsFrozen(b) && Catalog.IsReleased(a) && Catalog.Find(a) != Catalog.Find(b) &&
            Materials.GetPreviousElement(9, 0, StorageLockerConfig.ID) == Tag.Invalid, "Stale slot after reuse");
        Navigation.SetWorldCameraStartPosition(9, new Vector3(638, 48));
        Keys[2] = Cameras[9];
        Materials.SetSelectedElement(9, 0, StorageLockerConfig.ID, SimHashes.SandStone.CreateTag());
        ColonyDiagnosticUtility.Instance.diagnosticDisplaySettings[9]["StressDiagnostic"] = Display.Always;
        SimMessages.ReplaceElement(Grid.XYToCell(650, 23), SimHashes.Copper, CellEventLogger.Instance.SandBoxTool, 100f, 285f);
        SimMessages.ReplaceElement(Grid.XYToCell(651, 23), SimHashes.Copper, CellEventLogger.Instance.SandBoxTool, 100f, 315f);
    }

    internal static IEnumerator Run(string folder, string mode)
    {
        CheckOffsets();
        WorldContainer a;
        WorldContainer b;
        if (mode == "Exchange" || mode == "Offload")
        {
            a = FreezeProbe.LoadFrozen(folder);
            var original = DualProbe.Read(a);
            ColonyDiagnosticUtility.Instance.SetCriteriaEnabled(a.id, "StressDiagnostic", "CheckStressed", false);
            var probe = new DetachProbe(a, Catalog.Find(a));
            var release = Release(a, folder, probe);
            while (release.MoveNext()) yield return null;
            var add = DualProbe.CreateSecond(a, true);
            while (add.MoveNext()) yield return null;
            b = Manager.GetWorld(9);
            MarkSecond(a, b);
            var freeze = FreezeProbe.Change(b, true);
            while (freeze.MoveNext()) yield return null;
            var second = DualProbe.Read(b);
            if (mode == "Offload")
            {
                var offload = OffloadProbe.Save(a, b, folder);
                while (offload.MoveNext()) yield return null;
                Log("T07 Offload verified");
                yield break;
            }
            var blocked = RejectBlockedRestore(a);
            while (blocked.MoveNext()) yield return null;
            var restore = Restore(a, 10, true);
            while (restore.MoveNext()) yield return null;
            original.Verify(a);
            second.Verify(b);
            probe.CheckRelocated();
            CheckPlanet(a, true);
            CheckPlanet(b, false);
            var save = DualProbe.SavePair(folder, true);
            while (save.MoveNext()) yield return null;
        }
        else if (mode == "Reattach")
        {
            var load = OffloadProbe.Reattach(folder);
            while (load.MoveNext()) yield return null;
            a = Manager.GetWorld(10);
            b = Manager.GetWorld(9);
        }
        else
        {
            SaveTrial.CheckHeader(Path.Combine(folder, "input.sav"), false);
            WriteProbe.CheckMigration(folder);
            a = Manager.GetWorld(10);
            b = Manager.GetWorld(9);
            FreezeProbe.CheckRadiation(a, b);
            string actual = DualProbe.DescribePair(true);
            File.WriteAllText(Path.Combine(folder, "actual.json"), actual);
            Require(actual == SaveTrial.ReadCheckpoint(Path.Combine(folder, "expected.json")), "Changed exchange save");
            CheckPlanet(a, true);
            CheckPlanet(b, false);
            bool stress = ColonyDiagnosticUtility.Instance.IsCriteriaEnabled(a.id, "StressDiagnostic", "CheckStressed");
            var first = DualProbe.Read(a);
            var second = DualProbe.Read(b);
            double time = GameClock.Instance.GetTimeAsDouble();
            var reject = Catalog.StartRelease(b);
            var wait = RollbackProbe.Wait(() => !reject.Pending, "non-tail rejection");
            while (wait.MoveNext()) yield return null;
            Require(!reject.Succeeded && reject.Failure == "Only the last independent world can be released." &&
                DualProbe.DescribePair(true) == actual, "Unexpected non-tail release");
            var operations = new[] { Release(a, folder), Release(b, folder), Restore(a, 9), Restore(b, 10) };
            foreach (var operation in operations)
                while (operation.MoveNext()) yield return null;
            Require(GameClock.Instance.GetTimeAsDouble() == time, "Time advanced during reverse swap");
            DualProbe.DescribePair();
            Require(ColonyDiagnosticUtility.Instance.IsCriteriaEnabled(a.id, "StressDiagnostic", "CheckStressed") == stress,
                "Stress criterion changed during reverse swap");
            first.Verify(a);
            second.Verify(b);
            CheckPlanet(a, true);
            CheckPlanet(b, false);
        }
        var occupied = DualProbe.Read(b);
        var thaw = FreezeProbe.Change(a, false);
        while (thaw.MoveNext()) yield return null;
        var advance = RegionProbe.Observe(a, false, 50);
        while (advance.MoveNext()) yield return null;
        PhysicsProbe.Check(LocalTerrain.Generate(703825761), 100, a);
        occupied.Verify(b);
        Require(!Catalog.IsFrozen(a) && Catalog.IsFrozen(b) && Catalog.SaveError() == null, "Exchange damaged other star");
        WriteProbe.CheckSaving(0);
        Log($"T07 {mode} verified");
    }
}
