using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using Newtonsoft.Json;
using Ovoni.Mods.EndlessGalaxy;
using UnityEngine;
using static GalaxyProbe;
using static LayoutProbe;
using static SaveSnapshot;
using Links = UtilityConnections;

[HarmonyPatch]
internal static class PipeProbe
{
    private static readonly ConduitType[] Types = { ConduitType.Liquid, ConduitType.Gas };
    private static readonly (int x, int y, Links links, float water, float oxygen)[] Sites =
    {
        (30, 108, Links.Right, 4.75f, 0.625f),
        (31, 108, Links.Left | Links.Up, 0, 0.75f),
        (31, 109, Links.Down | Links.Right, 1.5f, 0),
        (32, 109, Links.Left, 10, 1)
    };

    internal static bool Handles(string mode) => mode == "Pipes" || mode == "PipeLoad" || mode == "PipeCopy" || mode == "PipePhysics";

    private static int watched = -1;
    private static int spills;
    private static int Cell(WorldContainer world, int i) =>
        Grid.XYToCell(world.WorldOffset.x + Sites[i].x, world.WorldOffset.y + Sites[i].y);

    private static BuildingDef Definition(ConduitType type) =>
        Assets.GetBuildingDef(type == ConduitType.Liquid ? LiquidConduitConfig.ID : GasConduitConfig.ID);

    private static float Mass(ConduitType type, int i) => type == ConduitType.Liquid ? Sites[i].water : Sites[i].oxygen;
    private static SimHashes Element(ConduitType type) => type == ConduitType.Liquid ? SimHashes.Water : SimHashes.Oxygen;
    private static float Temperature(ConduitType type) => type == ConduitType.Liquid ? 317f : 282f;
    private static GameObject Pipe(ConduitType type, int cell) => Grid.Objects[cell, (int)Definition(type).ObjectLayer];

    [HarmonyPrefix, HarmonyPatch(typeof(SimMessages), nameof(SimMessages.ModifyCell))]
    private static void OnModify(int gameCell)
    {
        if (watched != -1 && Grid.WorldIdx[gameCell] == watched) spills++;
    }

    private static void InspectComponents(GameObject obj)
    {
        var parts = obj.GetComponents<Component>().Select(c => c.GetType().FullName +
            (c is KMonoBehaviour behaviour && !behaviour.enabled ? "(disabled)" : ""));
        Log($"Pipes {obj.name} children={obj.transform.childCount} components={string.Join(",", parts)}");
        foreach (var machine in obj.GetComponent<StateMachineController>())
            Log($"Pipes state {machine.GetType().FullName} {machine.GetCurrentState()?.name}");
        foreach (var work in obj.GetComponents<Workable>())
            Log($"Pipes work {work.GetType().Name} uses={StackSupport.Uses(work)} time={work.WorkTimeRemaining}/{work.GetWorkTime()}");
        var op = obj.GetComponent<Operational>();
        if (op != null) Log($"Pipes operational active={op.IsActive} enabled={op.IsOperational} subscriptions={LockerProbe.Subscriptions(op)}");
    }

    private static void Build(WorldContainer world, ConduitType type)
    {
        var def = Definition(type);
        for (int i = 0; i < Sites.Length; i++)
        {
            int cell = Cell(world, i);
            Require(def.IsValidPlaceLocation(null, cell, Orientation.Neutral, out string reason), $"Pipe site {type} {cell}: {reason}");
            var pipe = def.Build(cell, Orientation.Neutral, null, new[] { SimHashes.Granite.CreateTag() }, 296f, false, GameClock.Instance.GetTime());
            Require(pipe != null && Pipe(type, cell) == pipe, "Pipe was not placed");
            pipe.GetComponent<KAnimGraphTileVisualizer>().UpdateConnections(Sites[i].links);
            pipe.GetComponent<Prioritizable>().SetMasterPriority(new PrioritySetting(PriorityScreen.PriorityClass.basic, i + 3));
        }
    }

    private static void Fill(WorldContainer world, ConduitType type)
    {
        var flow = Conduit.GetFlowManager(type);
        for (int i = 0; i < Sites.Length; i++)
        {
            int cell = Cell(world, i);
            var obj = Pipe(type, cell);
            if (i == 0) InspectComponents(obj);
            var graph = obj.GetComponent<KAnimGraphTileVisualizer>();
            var manager = Conduit.GetNetworkManager(type);
            Log($"Pipes site={type}/{cell} node={graph.Connections} physical={manager.GetConnections(cell, true)} " +
                $"visual={manager.GetConnections(cell, false)} layers={Definition(type).ObjectLayer}/{Definition(type).TileLayer} flow={flow.HasConduit(cell)}");
            Require(flow.HasConduit(cell) && flow.GetContents(cell).mass == 0, "Pipe unavailable before fill");
            float mass = Mass(type, i);
            if (mass == 0) continue;
            float added = flow.AddElement(cell, Element(type), mass, Temperature(type), i == 3 ? (byte)0 : byte.MaxValue, i == 3 ? 20000 : 0);
            Require(added == mass, $"Short pipe fill at {cell}");
        }
    }

    // Network rebuilds replace flow handles across every world. Compare the actual contents and owners by cell.
    internal static string Outside(WorldContainer world, bool growth = false)
    {
        var other = new List<string>();
        foreach (var type in Types)
        {
            var flow = Conduit.GetFlowManager(type);
            var manager = Conduit.GetNetworkManager(type);
            for (int i = 0; i < flow.soaInfo.NumEntries; i++)
            {
                int cell = flow.soaInfo.GetCell(i);
                if (Grid.WorldIdx[cell] == world.id) continue;
                var obj = flow.soaInfo.GetConduitGO(i);
                var value = flow.GetContents(cell);
                var data = flow.soaInfo.GetDiseaseData(i);
                string counters = growth ? $"/{data.elemIdx}/{data.mass:R}/{data.accumulatedError:R}" : string.Empty;
                other.Add($"{type}/{cell}/{obj.GetComponent<KPrefabID>().InstanceID}/{manager.GetConnections(cell, true)}/" +
                    $"{manager.GetConnections(cell, false)}/{value.element}/{value.mass:R}/{value.temperature:R}/{value.diseaseIdx}/{value.diseaseCount}{counters}");
            }
        }
        Log($"Pipes outside={other.Count}");
        return string.Join("|", other.OrderBy(entry => entry, StringComparer.Ordinal));
    }

    private static void CheckNetwork(WorldContainer world, ConduitType type, int i, FlowUtilityNetwork network)
    {
        int cell = Cell(world, i);
        var manager = Conduit.GetNetworkManager(type);
        var flow = Conduit.GetFlowManager(type);
        var obj = Pipe(type, cell);
        var segment = flow.GetConduit(cell);
        var graph = obj.GetComponent<KAnimGraphTileVisualizer>();
        var conduit = obj.GetComponent<Conduit>();
        var def = Definition(type);
        Require(obj.GetMyWorld() == world && Grid.Objects[cell, (int)def.TileLayer] == obj && conduit.Cell == cell &&
            conduit.type == type && !conduit.IsDisconnected() && graph.isPhysicalBuilding && graph.connectionManager == manager,
            $"Mismatched {type} pipe at {cell}");
        Require(manager.GetNetworkForCell(cell) == network && manager.GetEndpoint(cell) == null && flow.HasConduit(cell) &&
            flow.GetPermittedFlow(cell) == ConduitFlow.FlowDirections.None && segment.GetCell(flow) == cell &&
            flow.soaInfo.GetConduitGO(segment.idx) == obj && flow.GetNetwork(segment) == network &&
            graph.Connections == Sites[i].links && manager.GetConnections(cell, true) == Sites[i].links &&
            manager.GetConnections(cell, false) == Sites[i].links, $"Changed {type} connections at {cell}");
        var adjacent = flow.soaInfo.GetConduitConnections(segment.idx);
        foreach (var (direction, link, neighbor) in new[]
        {
            (ConduitFlow.FlowDirections.Left, Links.Left, Grid.CellLeft(cell)),
            (ConduitFlow.FlowDirections.Right, Links.Right, Grid.CellRight(cell)),
            (ConduitFlow.FlowDirections.Up, Links.Up, Grid.CellAbove(cell)),
            (ConduitFlow.FlowDirections.Down, Links.Down, Grid.CellBelow(cell))
        })
        {
            int expected = (Sites[i].links & link) == 0 ? -1 : flow.GetConduit(neighbor).idx;
            Require(adjacent.GetConnection(direction) == expected, $"Wrong {direction} neighbor at {cell}");
        }
    }

    internal static object[] Inspect(WorldContainer world, bool initial = false)
    {
        var result = new List<object>();
        var ids = new HashSet<int>();
        var handles = new HashSet<int>();
        var networks = new HashSet<FlowUtilityNetwork>();
        Require(Components.BuildingCompletes.GetWorldItems(world.id).Count == 8, "Wrong pipe count");
        foreach (var type in Types)
        {
            var flow = Conduit.GetFlowManager(type);
            var manager = Conduit.GetNetworkManager(type);
            var network = (FlowUtilityNetwork)manager.GetNetworkForCell(Cell(world, 0));
            Log($"Pipes network={type} count={network?.conduitCount} ends={network?.sources.Count}/{network?.sinks.Count}");
            Require(network != null && networks.Add(network) && network.conduitCount == 4 &&
                network.sources.Count == 0 && network.sinks.Count == 0, "Unexpected pipe network or endpoints");
            for (int i = 0; i < Sites.Length; i++)
            {
                int cell = Cell(world, i);
                CheckNetwork(world, type, i, network);
                var obj = Pipe(type, cell);
                var id = obj.GetComponent<KPrefabID>();
                var material = obj.GetComponent<PrimaryElement>();
                var building = obj.GetComponent<BuildingComplete>();
                var priority = obj.GetComponent<Prioritizable>().GetMasterPriority();
                var value = flow.GetContents(cell);
                Log($"Pipes id={id.InstanceID} type={type} cell={cell} links={Sites[i].links} flow={flow.GetPermittedFlow(cell)} " +
                    $"shell={material.ElementID}/{material.Mass:R}/{material.Temperature:R} inside={value.element}/{value.mass:R}/" +
                    $"{value.temperature:R}/{value.diseaseIdx}/{value.diseaseCount}");
                Require(ids.Add(id.InstanceID) && KPrefabIDTracker.Get().GetInstance(id.InstanceID) == id &&
                    handles.Add(BuildingSupport.RegisteredHandle(obj)) && building.Def == Definition(type) &&
                    material.ElementID == SimHashes.Granite && material.Mass == building.Def.Mass.Single() &&
                    priority.priority_value == i + 3, "Pipe shell or setting changed");
                float mass = Mass(type, i);
                Require(value.mass == mass && value.movable_mass == mass && value.element == (mass == 0 ? SimHashes.Vacuum : Element(type)),
                    "Pipe mass changed");
                if (mass == 0) Require(value.Equals(ConduitFlow.ConduitContents.Empty), "Changed empty pipe");
                else
                {
                    Require(initial ? value.temperature == Temperature(type) :
                        Math.Abs(value.temperature - material.Temperature) < Math.Abs(Temperature(type) - 296f), "No content heat exchange");
                    Require(i == 3 ? value.diseaseCount > 0 && value.diseaseIdx == 0 : value.diseaseCount == 0, "Pipe disease changed");
                }
                result.Add(new { id.InstanceID, Cell = cell, type, building.creationTime, priority.priority_value,
                    material.ElementID, material.Mass, material.Temperature, Links = Sites[i].links,
                    Contents = new { value.element, value.mass, value.temperature, value.diseaseIdx, value.diseaseCount } });
            }
        }
        return result.ToArray();
    }

    internal static string DescribePipes(WorldContainer world)
    {
        var manager = ClusterManager.Instance;
        var buildings = BuildingIdentities();
        var people = PersonIdentities();
        WriteProbe.CheckMarker(world);
        Require(world.id == 9 && !PlanetCatalog.Current.IsFrozen(world) && manager.activeWorldId == 0 && manager.worldCount == 10 &&
            buildings.Length == 4054 && people.Length == 2 && PlanetCatalog.Current.SaveError() == null, "Changed pipe colony");
        return JsonConvert.SerializeObject(new { Time = GameClock.Instance.GetTimeAsDouble(), Worlds = manager.WorldContainers.Select(Describe),
            Star = Identity(world.GetComponent<KPrefabID>()), People = people, Buildings = buildings, Pipes = Inspect(world) });
    }

    private static void CheckEligibility(WorldContainer world, bool draining = false)
    {
        var blocked = draining ? ArchiveProbe.Reject(world) : ArchiveEligibility.Check(world);
        Log($"Pipes draining={draining} blockers=" + string.Join(", ", blocked));
        if (!draining) Require(blocked.Count == 0, "Idle pipes rejected");
        else Require(blocked.Count == 2 && blocked.Any(reason => reason.reason == ArchiveBlock.UnsupportedObject &&
            reason.source.Contains("LiquidConduit#")) && blocked.Any(reason => reason.reason == ArchiveBlock.PendingChore &&
            reason.source.StartsWith("EmptyStorage#")), "Missing pipe or plumbing job refusal");
    }

    private static IEnumerator CreatePipes(WorldContainer world, string folder)
    {
        var open = FreezeProbe.Change(world, false);
        while (open.MoveNext()) yield return null;
        string other = Outside(world);
        int guard = ClusterManager.Instance.AddSaveBlocker("T07 pipe layout");
        try
        {
            foreach (var type in Types) Build(world, type);
            var wait = ReclaimProbe.WaitForReadback();
            while (wait.MoveNext()) yield return null;
            foreach (var type in Types) Fill(world, type);
            Inspect(world, true);
            Require(Outside(world) == other, "Installing pipes changed another network");
            var advance = RegionProbe.Observe(world, false, 25);
            while (advance.MoveNext()) yield return null;
        }
        finally
        {
            ClusterManager.Instance.RemoveSaveBlocker(guard);
        }
        CheckEligibility(world);
        var save = SaveActive(world, folder);
        while (save.MoveNext()) yield return null;
    }

    internal static IEnumerator SaveActive(WorldContainer world, string folder)
    {
        string expected = DescribePipes(world);
        File.WriteAllText(Path.Combine(folder, "expected.json"), expected);
        TestPaths.SaveManual();
        for (int frame = 0; frame < 15; frame++) yield return null;
        string path = Path.Combine(folder, "manual.sav");
        Require(SaveLoader.GetActiveSaveFilePath() == path && expected == DescribePipes(world), "Changed pipes on save");
        SaveTrial.CheckHeader(path, false);
    }

    private static IEnumerator Remove(WorldContainer world)
    {
        var other = Outside(world);
        var pipes = Components.BuildingCompletes.GetWorldItems(world.id).Select(b => b.GetComponent<Conduit>()).ToArray();
        var old = pipes.Select(pipe => (id: pipe.GetComponent<KPrefabID>().InstanceID, heat: BuildingSupport.RegisteredHandle(pipe.gameObject),
            pipe.type, pipe.Cell, callback: pipe.GetComponent<ConduitFlowKAnimVisualizer>(), op: pipe.GetComponent<Operational>())).ToArray();
        var colony = new ColonySnapshot(pipes.Select(p => p.GetComponent<SaveLoadRoot>()));
        int guard = ClusterManager.Instance.AddSaveBlocker("T07 pipe cleanup");
        try
        {
            watched = world.id;
            spills = 0;
            foreach (var pipe in pipes)
            {
                var flow = pipe.GetFlowManager();
                var value = flow.GetContents(pipe.Cell);
                var removed = flow.RemoveElement(pipe.Cell, value.mass);
                Require(removed.Equals(value) && flow.IsConduitEmpty(pipe.Cell), "Could not extract full packet");
            }
            foreach (var pipe in pipes)
            {
                var op = pipe.GetComponent<Operational>();
                if (op != null) GameClock.Instance.Unsubscribe_obsolete((int)GameHashes.NewDay, op.OnNewDay);
                Util.KDestroyGameObject(pipe.gameObject);
            }
            var wait = ReclaimProbe.WaitForReadback();
            while (wait.MoveNext()) yield return null;
            var callbacks = Traverse.Create(typeof(ConduitFlowKAnimVisualizer)).Field("instances").GetValue<IList>();
            foreach (var (id, heat, type, cell, callback, op) in old)
            {
                var manager = Conduit.GetNetworkManager(type);
                var flow = Conduit.GetFlowManager(type);
                Require(ReferenceEquals(KPrefabIDTracker.Get().GetInstance(id), null) && !BuildingSupport.HasHeat(heat) &&
                    !callbacks.Contains(callback) && (ReferenceEquals(op, null) || LockerProbe.Subscriptions(op) == 0), "Retained pipe owner");
                Require(!flow.HasConduit(cell) && flow.GetContents(cell).Equals(ConduitFlow.ConduitContents.Empty) &&
                    manager.GetNetworkForCell(cell) == null && manager.GetEndpoint(cell) == null &&
                    manager.GetConnections(cell, false) == 0 && Pipe(type, cell) == null && Grid.Objects[cell, (int)Definition(type).TileLayer] == null,
                    $"Pipe or contents remain at {cell}");
            }
            Require(spills == 0 && pipes.All(p => p == null) && Components.BuildingCompletes.GetWorldItems(world.id).Count == 0 &&
                other == Outside(world), "Spill or damage to other networks");
            colony.Verify();
        }
        finally
        {
            watched = -1;
            ClusterManager.Instance.RemoveSaveBlocker(guard);
        }
        Require(ArchiveEligibility.Check(world).Count == 0, "Pipe references after cleanup");
        Log($"Pipes removed={pipes.Length} spills={spills} other networks verified");
    }

    internal static IEnumerator CheckSpills(WorldContainer world, IEnumerator trial)
    {
        watched = world.id;
        spills = 0;
        try
        {
            while (trial.MoveNext()) yield return null;
            Require(spills == 0, $"Unexpected pipe spills {spills}");
            Log("Pipes spills=0");
        }
        finally
        {
            watched = -1;
        }
    }

    internal static WorldContainer LoadActive(string folder, string expectedFile, out string actual)
    {
        string input = Path.Combine(folder, "input.sav");
        Require(SpeedControlScreen.Instance.IsPaused && SaveLoader.GetActiveSaveFilePath() == input, "Wrong active input");
        SaveTrial.CheckHeader(input, false);
        WriteProbe.CheckMigration(folder);
        var world = ClusterManager.Instance.GetWorld(9);
        actual = DescribePipes(world);
        File.WriteAllText(Path.Combine(folder, "actual.json"), actual);
        Require(SaveTrial.MatchesSurface(Path.Combine(folder, expectedFile), actual), "Changed network after load");
        CheckEligibility(world);
        return world;
    }

    internal static IEnumerator Run(string folder, string mode)
    {
        if (mode == "Pipes")
        {
            var world = FreezeProbe.LoadFrozen(folder, "source-expected.json");
            var create = CreatePipes(world, folder);
            while (create.MoveNext()) yield return null;
        }
        else
        {
            var world = LoadActive(folder, "expected.json", out string actual);
            var pipe = Pipe(ConduitType.Liquid, Cell(world, 0));
            var work = pipe.GetComponent<EmptyConduitWorkable>();
            work.MarkForEmptying();
            Require(Traverse.Create(work).Field<Chore>("chore").Value != null, "Missing plumbing job");
            CheckEligibility(world, draining: true);
            if (mode == "PipeCopy")
                WriteProbe.Reject<InvalidDataException>(() => new ArchivedPipe(world, pipe.GetComponent<Conduit>()), "Pending pipe work");
            pipe.Trigger((int)GameHashes.Cancel);
            for (int i = 0; i < 5; i++) yield return null;
            Require(Traverse.Create(work).Field<Chore>("chore").Value == null && actual == DescribePipes(world), "Plumbing cancel changed network");
            CheckEligibility(world);
            if (mode == "PipeCopy" || mode == "PipePhysics")
            {
                var copy = CheckSpills(world, PipeCopyProbe.Run(world, folder, mode == "PipeCopy"));
                while (copy.MoveNext()) yield return null;
            }
            var remove = Remove(world);
            while (remove.MoveNext()) yield return null;
            if (mode == "PipeCopy")
            {
                var shapes = CheckSpills(world, PipeTopologyProbe.Run(world));
                while (shapes.MoveNext()) yield return null;
                remove = Remove(world);
                while (remove.MoveNext()) yield return null;
            }
            var roundTrip = FreezeProbe.Change(world, true);
            while (roundTrip.MoveNext()) yield return null;
            DualProbe.Read(world);
        }
        WriteProbe.CheckSaving(0);
        Log($"T07 {mode} verified");
    }
}
