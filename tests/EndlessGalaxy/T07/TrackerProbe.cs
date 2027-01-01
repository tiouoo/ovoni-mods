using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using static GalaxyProbe;
using static LayoutProbe;

internal static class TrackerProbe
{
    private static readonly HashSet<WorldTracker> removed = new HashSet<WorldTracker>();

    private static List<WorldTracker> All => Traverse.Create(TrackerTool.Instance)
        .Field<List<WorldTracker>>("worldTrackers").Value;

    internal static WorldTracker[] ForWorld(int id) => All.Where(t => t.WorldID == id).ToArray();

    internal static WorldTracker[] Others(int id) => All.Where(t => t.WorldID != id).ToArray();

    internal static void CheckRemoval(WorldTracker[] previous, WorldTracker[] others)
    {
        removed.UnionWith(previous);
        Require(All.SequenceEqual(others) && !removed.Overlaps(All), "Incomplete or unrelated tracker removal");
    }

    // AddNewWorldTrackers builds its resource list from installed assets, even in an older save.
    // Use the untouched starting asteroid in this process as the reference, including chore groups.
    internal static WorldTracker[] Check(int id)
    {
        var expected = ForWorld(0);
        var current = ForWorld(id);
        var tags = current.OfType<ResourceTracker>().Select(t => t.tag).ToArray();
        var groups = current.OfType<WorkTimeTracker>().Select(t => t.choreGroup).ToArray();
        Log($"Trackers world={id} total={current.Length}/{expected.Length} resources={tags.Length} " +
            $"unique={tags.Distinct().Count()} groups={groups.Length} removed={removed.Count}");
        Require(id > 0 && current.Distinct().Count() == current.Length && !removed.Overlaps(All) &&
            current.Select(t => t.GetType()).SequenceEqual(expected.Select(t => t.GetType())),
            $"Changed tracker instances or types for world {id}");
        Require(tags.Contains(SimHashes.Granite.CreateTag()) && tags.Distinct().Count() == tags.Length &&
            tags.SequenceEqual(expected.OfType<ResourceTracker>().Select(t => t.tag)),
            $"Changed resource tracker tags for world {id}");
        Require(groups.Length == Db.Get().ChoreGroups.Count && groups.Distinct().Count() == groups.Length &&
            groups.SequenceEqual(expected.OfType<WorkTimeTracker>().Select(t => t.choreGroup)) &&
            groups.SequenceEqual(current.OfType<ChoreCountTracker>().Select(t => t.choreGroup)) &&
            groups.SequenceEqual(expected.OfType<ChoreCountTracker>().Select(t => t.choreGroup)),
            $"Changed chore trackers for world {id}");
        return current;
    }
}
