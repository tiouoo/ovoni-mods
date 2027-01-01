using System;
using System.Collections;
using System.Linq;
using Ovoni.Mods.EndlessGalaxy;
using static GalaxyProbe;
using static LayoutProbe;

internal static class PipeExchangeProbe
{
    internal static IEnumerator BuildSecond(WorldContainer world)
    {
        var topology = PipeTopologyProbe.Build(world);
        while (topology.MoveNext()) yield return null;
        var shared = PipeMixedProbe.PlaceAtBin(world, true);
        while (shared.MoveNext()) yield return null;
    }

    internal static void CheckWorld(WorldContainer world, PlanetSnapshot expected)
    {
        PipeArchiveProbe.Live(world, expected);
        PipeMixedProbe.CheckShared(world);
        bool first = PlanetCatalog.Current.Find(world).location == WriteProbe.Target;
        var pipes = PipeCopyProbe.Ordered(world);
        var networks = pipes.GroupBy(p => p.GetNetworkManager().GetNetworkForCell(p.Cell)).ToArray();
        var sizes = networks.Select(group => group.Count()).OrderBy(count => count);
        var expectedSizes = first ? new[] { 1, 1, 4, 4 } : new[] { 1, 1, 1, 4, 5 };
        Require(sizes.SequenceEqual(expectedSizes) && networks.All(group => group.Key is FlowUtilityNetwork network &&
            network.conduitCount == group.Count() && network.sources.Count == 0 && network.sinks.Count == 0),
            "Changed or cross-world flow network");
        float Mass(ConduitType type) => pipes.Where(p => p.type == type).Sum(p => p.GetFlowManager().GetContents(p.Cell).mass);
        float liquid = Mass(ConduitType.Liquid);
        float gas = Mass(ConduitType.Gas);
        Require(liquid == (first ? 18.25f : 9f) && gas == (first ? 2.625f : 2.375f), "Changed network mass");
        Log($"Pipe pair id={world.id} x={world.WorldOffset.x} pipes={pipes.Length} sizes={string.Join(",", sizes)} kg={liquid:R}/{gas:R}");
    }

    internal static IEnumerator Observe(WorldContainer world, IEnumerator advance)
    {
        int cell = AsteroidPlacement.GameCell(world.WorldOffset, BinArchiveProbe.First);
        var flow = Conduit.GetFlowManager(ConduitType.Gas);
        var before = flow.GetContents(cell);
        var pipes = PipeCopyProbe.Ordered(world);
        var created = pipes.Select(pipe => pipe.GetComponent<BuildingComplete>().creationTime).ToArray();
        while (advance.MoveNext()) yield return null;
        var after = flow.GetContents(cell);
        var data = flow.soaInfo.GetDiseaseData(flow.GetConduit(cell).idx);
        Log($"Pipe pair update world={world.id} temperature={before.temperature:R}->{after.temperature:R} " +
            $"germs={before.diseaseCount}->{after.diseaseCount} carry={data.accumulatedError:R}");
        Require(before.element == after.element && before.mass == after.mass && before.temperature != after.temperature &&
            before.diseaseIdx == after.diseaseIdx && after.diseaseCount > 0 && after.diseaseCount < before.diseaseCount &&
            data.accumulatedError != 0 && pipes.SequenceEqual(PipeCopyProbe.Ordered(world)) &&
            pipes.Select(p => p.GetComponent<BuildingComplete>().creationTime).SequenceEqual(created), "Pipe clock or physics changed");
    }

    internal static byte[] NativePayload(ArchivedPipe pipe, bool loaded)
    {
        var data = PipeCopyProbe.Encode(pipe);
        // Native loading allocates the growth record from the actual packet and starts a new fractional counter.
        int allocation = data.Length - 12;
        if (loaded)
        {
            Require(BitConverter.ToInt32(data, allocation) == BitConverter.ToInt32(data, 35) &&
                BitConverter.ToSingle(data, allocation + 4) == BitConverter.ToSingle(data, 39) &&
                BitConverter.ToSingle(data, allocation + 8) == 0f, $"Unexpected flow allocation on load {pipe.Id}");
        }
        else
        {
            Array.Copy(data, 35, data, allocation, 8);
            Array.Clear(data, allocation + 8, 4);
        }
        return data;
    }
}
