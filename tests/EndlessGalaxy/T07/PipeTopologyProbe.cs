using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Ovoni.Mods.EndlessGalaxy;
using static GalaxyProbe;
using static LayoutProbe;
using Links = UtilityConnections;

internal static class PipeTopologyProbe
{
    // The first gas pipe touches the loop but must never join it. Place each network out of path order.
    private static readonly (ConduitType type, int x, int y, Links links, int size)[] Sites =
    {
        (ConduitType.Gas, 30, 108, 0, 1),
        (ConduitType.Gas, 32, 109, Links.Left | Links.Down, 4),
        (ConduitType.Gas, 31, 108, Links.Right | Links.Up, 4),
        (ConduitType.Gas, 31, 109, Links.Right | Links.Down, 4),
        (ConduitType.Gas, 32, 108, Links.Left | Links.Up, 4),
        (ConduitType.Liquid, 31, 109, Links.Down, 5),
        (ConduitType.Liquid, 31, 107, Links.Up, 5),
        (ConduitType.Liquid, 32, 108, Links.Left, 5),
        (ConduitType.Liquid, 30, 108, Links.Right, 5),
        (ConduitType.Liquid, 31, 108, Links.Left | Links.Right | Links.Up | Links.Down, 5)
    };

    private static int Cell(WorldContainer world, int i) => Grid.XYToCell(world.WorldOffset.x + Sites[i].x, world.WorldOffset.y + Sites[i].y);
    private static SimHashes Element(int i) => Sites[i].type == ConduitType.Gas ? SimHashes.CarbonDioxide : SimHashes.DirtyWater;
    private static float Mass(int i) => (i + 1) * 0.125f;

    private static string Describe(WorldContainer world)
    {
        var pipes = PipeCopyProbe.Ordered(world);
        var groups = new HashSet<FlowUtilityNetwork>();
        var result = new List<object>();
        Require(pipes.Length == Sites.Length, "Incomplete pipe fixture");
        for (int i = 0; i < pipes.Length; i++)
        {
            int cell = Cell(world, i);
            var pipe = pipes[i];
            var site = Sites[i];
            var flow = pipe.GetFlowManager();
            var value = flow.GetContents(cell);
            var network = pipe.GetNetworkManager().GetNetworkForCell(cell) as FlowUtilityNetwork;
            var data = flow.soaInfo.GetDiseaseData(flow.GetConduit(cell).idx);
            Require(pipe.Cell == cell && pipe.type == site.type && pipe.GetComponent<KAnimGraphTileVisualizer>().Connections == site.links &&
                network != null && network.conduitCount == site.size && network.sources.Count == 0 && network.sinks.Count == 0,
                $"Unexpected topology at {pipe.type}/{cell} count={network?.conduitCount} expected={site.size}");
            Require(value.mass == Mass(i) && value.element == Element(i) && value.temperature == 308f && value.diseaseCount == 1000 + i &&
                data.mass == 0 && data.elemIdx == ElementLoader.GetElementIndex(SimHashes.Vacuum), "Fresh packet or allocation changed");
            groups.Add(network);
            result.Add(new { cell, pipe.type, site.links, value.element, value.mass, value.temperature, value.diseaseIdx, value.diseaseCount });
        }
        Require(groups.Count == 3, "Merged unconnected pipes");
        Log($"PipeCopy topology single=1 loop=4 cross=5 packets={result.Count} allocated=Vacuum/0");
        return JsonConvert.SerializeObject(result);
    }

    internal static IEnumerator Build(WorldContainer world)
    {
        for (int i = 0; i < Sites.Length; i++)
        {
            var site = Sites[i];
            var def = Assets.GetBuildingDef(PipeSupport.TagFor(site.type));
            int cell = Cell(world, i);
            Require(def.IsValidPlaceLocation(null, cell, Orientation.Neutral, out string reason), $"Invalid site {cell}: {reason}");
            var pipe = def.Build(cell, Orientation.Neutral, null, new[] { SimHashes.SandStone.CreateTag() }, 295f, false, GameClock.Instance.GetTime());
            pipe.GetComponent<KAnimGraphTileVisualizer>().UpdateConnections(site.links);
        }
        var wait = ReclaimProbe.WaitForReadback();
        while (wait.MoveNext()) yield return null;
        for (int i = 0; i < Sites.Length; i++)
        {
            var flow = Conduit.GetFlowManager(Sites[i].type);
            Require(flow.AddElement(Cell(world, i), Element(i), Mass(i), 308f, 0, 1000 + i) == Mass(i), "Short topology fill");
        }
    }

    internal static IEnumerator Run(WorldContainer world)
    {
        int guard = ClusterManager.Instance.AddSaveBlocker("T07 pipe topology");
        try
        {
            var build = Build(world);
            while (build.MoveNext()) yield return null;
            var trial = PipeCopyProbe.RoundTrip(world, false, Describe);
            while (trial.MoveNext()) yield return null;
        }
        finally
        {
            ClusterManager.Instance.RemoveSaveBlocker(guard);
        }
    }
}
