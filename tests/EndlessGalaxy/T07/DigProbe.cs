using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using Ovoni.Mods.EndlessGalaxy;
using UnityEngine;
using static GalaxyProbe;
using static LayoutProbe;

[HarmonyPatch(typeof(Diggable), "OnCleanUp")]
internal static class DigProbe
{
    private static Dictionary<int, GameObject> Layer => Grid.ObjectLayers[(int)ObjectLayer.DigPlacer];
    private static GameObject replacing;
    private static GameObject replacement;

    // Simulate another registration arriving between native cleanup and the next frame.
    [HarmonyPriority(Priority.Last)]
    private static void Postfix(Diggable __instance)
    {
        if (ReferenceEquals(replacing, null) || !ReferenceEquals(replacing, __instance.gameObject)) return;
        Layer[__instance.GetCell()] = replacement;
        replacing = null;
    }

    private static void RejectMissing(WorldContainer world, int cell, ObjectLayer layer, GameObject marker)
    {
        var entries = Grid.ObjectLayers[(int)layer];
        entries.Add(cell, marker);
        try
        {
            var block = ArchiveProbe.Reject(world).Single();
            Require(block.reason == ArchiveBlock.UnsupportedObject && block.source.Contains($"cell={cell}") &&
                ReferenceEquals(entries[cell], marker), "Unexpected cleanup during archive check");
            Log($"Dig rejected missing layer={layer} literal={ReferenceEquals(marker, null)}");
        }
        finally
        {
            entries.Remove(cell);
        }
    }

    private static IEnumerator Cancel(WorldContainer world, GameObject marker)
    {
        marker.Trigger((int)GameHashes.Cancel);
        Require(marker.GetComponentInChildren<EasingAnimations>().IsPlaying &&
            ArchiveProbe.Reject(world).Any(b => b.reason == ArchiveBlock.PendingChore), "Lost dig while cancellation was animating");
        var wait = RollbackProbe.Wait(() => marker == null, "dig cancellation animation");
        while (wait.MoveNext()) yield return null;
        wait = ReclaimProbe.WaitForReadback();
        while (wait.MoveNext()) yield return null;
    }

    private static IEnumerator CheckOriginal(WorldContainer world)
    {
        int cell = Enumerable.Range(0, Grid.CellCount).First(i => Grid.WorldIdx[i] == 0 && Grid.Visible[i] > 0 &&
            Grid.Solid[i] && !Grid.Foundation[i] && Grid.Element[i].hardness != byte.MaxValue &&
            Grid.ObjectLayers.All(layer => !layer.ContainsKey(i)));
        var original = DigTool.PlaceDig(cell);
        Require(original != null, "Missing home control marker");
        var wait = ReclaimProbe.WaitForReadback();
        while (wait.MoveNext()) yield return null;
        Require(ArchiveEligibility.Check(world).Count == 0, "Unrelated dig blocked expedition");
        original.Trigger((int)GameHashes.Cancel);
        wait = RollbackProbe.Wait(() => original == null, "home cancellation");
        while (wait.MoveNext()) yield return null;
        wait = ReclaimProbe.WaitForReadback();
        while (wait.MoveNext()) yield return null;
        Require(Layer.TryGetValue(cell, out var value) && ReferenceEquals(value, original), "Original world was cleaned");
        Layer.Remove(cell);
        Log($"Dig home control cell={cell} native key retained");
    }

    private static IEnumerator CheckOrders(WorldContainer world, int cell)
    {
        var original = new ColonySnapshot();
        var controller = PlayerController.Instance;
        var previous = controller.ActiveTool;
        try
        {
            controller.ActivateTool(DigTool.Instance);
            yield return null;
            var pending = new ArchiveRequest(world, true);
            pending.Start();
            Require(pending.IsPending, "Missing initial archive lock");
            var marker = DigTool.PlaceDig(cell);
            Require(marker != null && ReferenceEquals(Layer[cell], marker), "Dig marker missing");
            var ready = RollbackProbe.Wait(() => !pending.IsPending, "late dig");
            while (ready.MoveNext()) yield return null;
            var dig = marker.GetComponent<Diggable>();
            var reasons = ArchiveProbe.Reject(world);
            Log("Dig active " + string.Join(", ", reasons));
            Require(!pending.Succeeded && pending.Blockers.Any(b => b.reason == ArchiveBlock.UnsupportedObject) &&
                reasons.Any(b => b.reason == ArchiveBlock.PendingChore) && reasons.Any(b => b.source.Contains("DigPlacer#")) &&
                Components.Diggables.Items.Contains(dig) && !dig.chore.isComplete && Diggable.GetDiggable(cell) == dig,
                "Active dig or late order ignored");
            int blocker = ClusterManager.Instance.AddSaveBlocker("T07 cancel dig");
            try
            {
                var chore = dig.chore;
                var wait = Cancel(world, marker);
                while (wait.MoveNext()) yield return null;
                Log($"Dig cancelled destroyed={marker == null} key={Layer.ContainsKey(cell)} done={chore.isComplete} null={chore.isNull}");
                Require(marker == null && !Layer.ContainsKey(cell) && (chore.isComplete || chore.isNull) &&
                    !Components.Diggables.Items.Any(d => ReferenceEquals(dig, d)) && ArchiveEligibility.Check(world).Count == 0,
                    "Retired dig is still registered");
                RejectMissing(world, cell, ObjectLayer.DigPlacer, null);
                RejectMissing(world, cell, ObjectLayer.DigPlacer, marker);
                RejectMissing(world, cell, ObjectLayer.Building, marker);
                replacing = DigTool.PlaceDig(cell);
                replacement = Components.Pickupables.GetWorldItems(world.id).First().gameObject;
                wait = ReclaimProbe.WaitForReadback();
                while (wait.MoveNext()) yield return null;
                wait = Cancel(world, replacing);
                while (wait.MoveNext()) yield return null;
                Require(ReferenceEquals(replacing, null) && ReferenceEquals(Layer[cell], replacement) &&
                    ArchiveProbe.Reject(world).Single().reason == ArchiveBlock.UnsupportedObject, "Lost replacement marker");
                Layer.Remove(cell);
                replacement = null;
                Log("Dig replacement retained and blocked");
                wait = CheckOriginal(world);
                while (wait.MoveNext()) yield return null;
            }
            finally
            {
                ClusterManager.Instance.RemoveSaveBlocker(blocker);
            }
        }
        finally
        {
            controller.ActivateTool(previous);
        }
        original.Verify();
        WriteProbe.CheckSaving(0);
    }

    internal static IEnumerator Run(string folder)
    {
        var manager = ClusterManager.Instance;
        var world = manager.GetWorld(9);
        int cell = Grid.XYToCell(613, 23);
        string expected = SaveTrial.ReadCheckpoint(Path.Combine(folder, "expected.json"));
        Require(RecoveryProbe.CheckRecoveredWorld() == expected && !Layer.ContainsKey(cell) && Grid.Solid[cell] &&
            Grid.WorldIdx[cell] == world.id && !Grid.Foundation[cell], "Invalid dig baseline");
        var other = Layer.Where(pair => Grid.WorldIdx[pair.Key] != world.id).ToArray();
        var orders = CheckOrders(world, cell);
        while (orders.MoveNext()) yield return null;
        Require(RecoveryProbe.CheckRecoveredWorld() == expected && ArchiveEligibility.Check(world).Count == 0 &&
            Layer.Count == other.Length && other.All(pair => ReferenceEquals(pair.Value, Layer[pair.Key])), "Unrelated dig changed");
        Log($"Dig original keys={other.Length} target={cell} unchanged");
        var operations = new[]
        {
            CargoProbe.Change(world, true, folder), ExchangeProbe.Release(world, folder),
            DualProbe.CreateSecond(world, true), ExchangeProbe.Restore(world, 10), CargoProbe.Change(world, false, folder)
        };
        foreach (var operation in operations)
            while (operation.MoveNext()) yield return null;
        Require(Grid.WorldIdx[cell] == 9 && world.id == 10 && !Layer.ContainsKey(cell) && !Layer.ContainsKey(cell + 66) &&
            Components.Pickupables.GetWorldItems(9).Count == 0 && Components.Pickupables.GetWorldItems(10).Count == 2 &&
            ArchiveEligibility.Check(world).Count == 0, "Dig state survived grid reuse");
        WriteProbe.CheckSaving(0);
        Log("T07 Dig verified");
    }
}
