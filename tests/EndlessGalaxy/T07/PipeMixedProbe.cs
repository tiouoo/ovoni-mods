using System.Collections;
using System.Linq;
using Ovoni.Mods.EndlessGalaxy;
using static GalaxyProbe;
using static LayoutProbe;
using static PipeArchiveProbe;
using static BinArchiveProbe;

internal static class PipeMixedProbe
{
    internal static IEnumerator PlaceAtBin(WorldContainer world, bool second)
    {
        int cell = AsteroidPlacement.GameCell(world.WorldOffset, First);
        var types = new[] { ConduitType.Liquid, ConduitType.Gas };
        foreach (var type in types)
        {
            var def = Assets.GetBuildingDef(PipeSupport.TagFor(type));
            Require(def.IsValidPlaceLocation(null, cell, Orientation.Neutral, out string reason), $"Invalid shared pipe site {reason}");
            var material = second ? SimHashes.SandStone : SimHashes.Granite;
            var obj = def.Build(cell, Orientation.Neutral, null, new[] { material.CreateTag() }, 296f, false, GameClock.Instance.GetTime());
            obj.GetComponent<KAnimGraphTileVisualizer>().UpdateConnections(0);
        }
        var wait = ReclaimProbe.WaitForReadback();
        while (wait.MoveNext()) yield return null;
        foreach (var type in types)
        {
            bool gas = type == ConduitType.Gas;
            var element = gas ? SimHashes.CarbonDioxide : SimHashes.DirtyWater;
            float kg = gas ? 0.25f : 2f;
            if (second) kg *= 2;
            var flow = Conduit.GetFlowManager(type);
            Require(flow.HasConduit(cell) && flow.AddElement(cell, element, kg, second ? 285f : 305f, 0, second ? 5500 : 4500) == kg,
                "Missing shared pipe or contents");
        }
    }

    internal static void CheckShared(WorldContainer world)
    {
        int cell = AsteroidPlacement.GameCell(world.WorldOffset, First);
        var layers = new[] { ObjectLayer.Building, ObjectLayer.Pickupables, ObjectLayer.GasConduit, ObjectLayer.LiquidConduit };
        var objects = layers.Select(layer => Grid.Objects[cell, (int)layer]).ToArray();
        Require(objects.All(obj => obj != null && obj.GetMyWorld() == world) && objects.Distinct().Count() == 4 &&
            objects[0].GetComponent<Storage>().items.Count == 1 && objects[1].GetComponent<Pickupable>().storage == null,
            "Missing bin, loose stack or separate conduit layer");
        foreach (var pipe in objects.Skip(2).Select(obj => obj.GetComponent<Conduit>()))
        {
            var network = (FlowUtilityNetwork)pipe.GetNetworkManager().GetNetworkForCell(cell);
            Require(pipe.Cell == cell && network.conduitCount == 1 && pipe.GetFlowManager().GetContents(cell).mass > 0,
                "Changed isolated segment at bin");
        }
        Log($"PipeMixed world={world.id} cell={cell} shared={string.Join(",", objects.Select(obj => obj.GetComponent<KPrefabID>().InstanceID))}");
    }

    internal static IEnumerator BuildAndSave(WorldContainer world, string folder)
    {
        foreach (var pipe in PipeCopyProbe.Ordered(world))
        {
            var flow = pipe.GetFlowManager();
            var data = flow.soaInfo.GetDiseaseData(flow.GetConduit(pipe.Cell).idx);
            Require(data.accumulatedError == 0f && data.mass == flow.GetContents(pipe.Cell).mass, "Expected native allocation after load");
        }
        Log("PipeReload active save reallocated eight packets");
        int guard = ClusterManager.Instance.AddSaveBlocker("T07 mixed pipe setup");
        try
        {
            var left = Build(world, First, "勘测箱 A", 6, SimHashes.Granite, SimHashes.Granite, 150f, 308f);
            while (left.MoveNext()) yield return null;
            var right = Build(world, Second, "返航箱 B", 8, SimHashes.SandStone, SimHashes.Copper, 55f, 312f);
            while (right.MoveNext()) yield return null;
            int cell = AsteroidPlacement.GameCell(world.WorldOffset, First);
            ElementLoader.FindElementByHash(SimHashes.IronOre).substance.SpawnResource(
                Grid.CellToPosCBC(cell, Grid.SceneLayer.Ore), 23f, 310f, byte.MaxValue, 0);
            var shared = PlaceAtBin(world, false);
            while (shared.MoveNext()) yield return null;
        }
        finally
        {
            ClusterManager.Instance.RemoveSaveBlocker(guard);
        }
        var before = SnapshotProbe.Check(world);
        Live(world, before);
        CheckShared(world);
        var freeze = LockerProbe.PreserveZero(Change(world, true, folder));
        while (freeze.MoveNext()) yield return null;
        Compare(before, PipeArchiveProbe.Frozen(world, true));
        var wait = RegionProbe.Observe(world, true, 160);
        while (wait.MoveNext()) yield return null;
        Compare(before, PipeArchiveProbe.Frozen(world, true));
        var save = FreezeProbe.SaveFrozen(world, folder);
        while (save.MoveNext()) yield return null;
    }

    [HarmonyLib.HarmonyPatch(typeof(FertilityMonitor.Instance), nameof(FertilityMonitor.Instance.LayEgg))]
    private static class HomeEgg
    {
        internal static bool Watching;
        internal static KPrefabID Spawned;

        private static void Postfix(FertilityMonitor.Instance __instance, UnityEngine.GameObject ___egg)
        {
            if (!Watching || ___egg == null) return;
            var parent = __instance.gameObject;
            var egg = ___egg.GetComponent<KPrefabID>();
            int cell = Grid.PosToCell(parent);
            Log($"PipeMixed lay parent={parent.PrefabID()} egg={egg.PrefabTag} id={egg.InstanceID} cell={cell} world={Grid.WorldIdx[cell]}");
            if (Grid.WorldIdx[cell] == 0 && Grid.PosToCell(___egg) == cell && SpeedControlScreen.Instance.IsPaused &&
                PlanetCatalog.Current.Pending == null) Spawned = egg;
        }
    }

    private static IEnumerator CheckPaused(WorldContainer world, PlanetSnapshot snapshot)
    {
        // A native lay-egg chore on the home asteroid can finish during paused render ticks.
        int start = KPrefabID.NextUniqueID;
        int guard = ClusterManager.Instance.AddSaveBlocker("T07 pause without transfer");
        try
        {
            HomeEgg.Watching = true;
            var wait = ReclaimProbe.WaitForReadback(45);
            while (wait.MoveNext()) yield return null;
            Require(GameClock.Instance.GetTimeAsDouble() == snapshot.Time, "Clock advanced during paused control");
            snapshot.Verify(world);
            var catalog = PlanetCatalog.Current;
            Compare(snapshot, PlanetSnapshot.Read(PlanetSnapshot.Capture(world), catalog.Colony, catalog.Find(world)));
            int end = KPrefabID.NextUniqueID;
            Log($"PipeMixed paused control ids={start}->{end}");
            if (end != start)
            {
                var owner = KPrefabIDTracker.Get().GetInstance(start);
                string added = owner == null ? "unregistered" : $"{owner.PrefabTag} position={owner.transform.position}";
                Log($"PipeMixed paused control id={start} {added}");
                Require(end == start + 1 && owner != null && owner.InstanceID == start && owner == HomeEgg.Spawned &&
                    Grid.WorldIdx[Grid.PosToCell(owner)] == 0, $"Unexpected object in paused control {start} {added}");
            }
        }
        finally
        {
            HomeEgg.Watching = false;
            HomeEgg.Spawned = null;
            ClusterManager.Instance.RemoveSaveBlocker(guard);
        }
    }

    internal static IEnumerator Reload(WorldContainer world, string folder)
    {
        var saved = PipeArchiveProbe.Frozen(world, true);
        var reject = PipeDamageProbe.Check(world, folder, saved);
        while (reject.MoveNext()) yield return null;
        var restore = Change(world, false, folder);
        while (restore.MoveNext()) yield return null;
        Live(world, saved);
        CheckShared(world);
        int cell = AsteroidPlacement.GameCell(world.WorldOffset, First);
        var gas = Conduit.GetFlowManager(ConduitType.Gas);
        var before = gas.GetContents(cell);
        var advance = RegionProbe.Observe(world, false, 25);
        while (advance.MoveNext()) yield return null;
        var current = SnapshotProbe.Check(world);
        Live(world, current);
        CheckShared(world);
        var after = gas.GetContents(cell);
        Require(after.mass == before.mass && after.element == before.element && after.temperature < before.temperature &&
            after.diseaseIdx == before.diseaseIdx && after.diseaseCount < before.diseaseCount,
            "Shared pipe did not exchange heat or update germs");
        Log($"PipeMixed temperature={before.temperature:R}->{after.temperature:R} germs={before.diseaseCount}->{after.diseaseCount}");
        var idle = CheckPaused(world, current);
        while (idle.MoveNext()) yield return null;
        var close = LockerProbe.PreserveZero(Change(world, true, folder));
        while (close.MoveNext()) yield return null;
        Compare(current, PipeArchiveProbe.Frozen(world, true));
    }
}
