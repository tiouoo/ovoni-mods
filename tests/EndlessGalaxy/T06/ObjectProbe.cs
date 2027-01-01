using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Ovoni.Mods.EndlessGalaxy;
using UnityEngine;
using static GalaxyProbe;
using static LayoutProbe;

internal sealed class UnknownArchiveComponent : MonoBehaviour
{
    internal int Value = 37;
}

internal static class ObjectProbe
{
    internal static IEnumerator RejectUnknown(WorldContainer world)
    {
        var original = new ColonySnapshot();
        var marker = world.gameObject.AddComponent<UnknownArchiveComponent>();
        Check(world, "root", ArchiveBlock.UnknownComponent, nameof(UnknownArchiveComponent));
        Require(marker != null && marker.Value == 37, "Changed unknown root component");
        Object.Destroy(marker);
        yield return null;

        var child = new GameObject("InactiveChild");
        child.SetActive(false);
        child.transform.SetParent(world.transform, false);
        marker = child.AddComponent<UnknownArchiveComponent>();
        Check(world, "child", ArchiveBlock.UnknownComponent, "InactiveChild UnityEngine.Transform", nameof(UnknownArchiveComponent));
        Require(!child.activeSelf && marker.Value == 37, "Changed inactive component");
        child.transform.SetParent(null, false);
        child.transform.position = Grid.CellToPosCCC(Grid.XYToCell(633, 110), Grid.SceneLayer.Ore);
        Check(world, "unregistered", ArchiveBlock.UnsupportedObject, "InactiveChild cell=81593");
        Require(!child.activeSelf && marker.Value == 37, "Changed unregistered component");
        var layer = Grid.ObjectLayers[3];
        int cell = Grid.PosToCell(child);
        child.transform.position = Vector3.zero;
        layer.Add(cell, child);
        try
        {
            Check(world, "layer only", ArchiveBlock.UnsupportedObject, "InactiveChild cell=81593");
            int above = Grid.CellAbove(cell);
            Require(!layer.ContainsKey(above) && Grid.WorldIdx[above] == world.id, "Invalid second object cell");
            layer.Add(above, child);
            try
            {
                Check(world, "two cells", ArchiveBlock.UnsupportedObject, "InactiveChild cell=81593");
                layer.Remove(cell);
                layer.Remove(above);
                layer.Add(cell, child);
                layer.Add(above, child);
                Check(world, "reinserted cells", ArchiveBlock.UnsupportedObject, "InactiveChild cell=81593");
                Require(layer[cell] == child && layer[above] == child, "Changed grid layer");
            }
            finally
            {
                layer.Remove(above);
            }
        }
        finally
        {
            layer.Remove(cell);
        }
        Object.Destroy(child);
        yield return null;

        CheckRegistration(world);
        CheckMachines(world);
        CheckSettings(world);
        Check(world, "restored");
        original.Verify();
        WriteProbe.CheckSaving(1);
    }

    private static void CheckRegistration(WorldContainer world)
    {
        var root = world.GetComponent<SaveLoadRoot>();
        var group = SaveLoader.Instance.saveManager.GetLists().Values.Single(roots => roots.Contains(root));
        int index = group.IndexOf(root);
        group.RemoveAt(index);
        try
        {
            Check(world, "missing registration", ArchiveBlock.InvalidRoot, "registrations=0");
        }
        finally
        {
            group.Insert(index, root);
        }
    }

    private static void CheckMachines(WorldContainer world)
    {
        var controller = world.GetComponent<StateMachineController>();
        var machines = Traverse.Create(controller).Field<List<StateMachine.Instance>>("stateMachines").Value;
        var move = Components.LiveMinionIdentities.GetWorldItems(0).First().GetSMI<MoveToLocationMonitor.Instance>();
        machines.Add(move);
        try
        {
            Check(world, "machine", ArchiveBlock.UnknownMachine, "MoveToLocationMonitor");
            Require(machines.Last() == move, "Lost unknown state machine reference");
        }
        finally
        {
            machines.Remove(move);
        }

        var alert = world.GetSMI<AlertStateManager.Instance>();
        alert.SetHasTopPriorityChore(true);
        try
        {
            Check(world, "alert", ArchiveBlock.ActiveAlert, "Asteroid#");
            Require(alert.IsYellowAlert(), "Cleared yellow alert");
        }
        finally
        {
            alert.SetHasTopPriorityChore(false);
        }
    }

    private static Component AlertRules(WorldContainer world) => world.GetComponents<Component>()
        .SingleOrDefault(c => c.GetType().FullName == "Ovoni.Mods.NotificationControl.AlertRules");

    private static Dictionary<string, string> Muted(Component rules) =>
        Traverse.Create(rules).Field<Dictionary<string, string>>("muted").Value;

    internal static string MuteLabel(WorldContainer world)
    {
        var rules = AlertRules(world);
        if (rules == null) return null;
        var entries = Muted(rules);
        if (entries.Count == 0) return null;
        Require(entries.Count == 1 && entries.ContainsKey("*") && !string.IsNullOrEmpty(entries["*"]), "Unexpected alert rules");
        return entries["*"];
    }

    internal static void MuteArchived(WorldContainer world)
    {
        var rules = AlertRules(world);
        if (rules == null) return;
        Require(MuteLabel(world) == null && PlanetCatalog.Current.IsFrozen(world), "Unexpected initial rules or planet state");
        Traverse.Create(rules).Method("MuteAll").GetValue();
        var error = PlanetCatalog.Current.SaveError();
        Log($"T06 archived mute={MuteLabel(world)} saveError={error}");
        Require(error == null && MuteLabel(world) != null, "Cannot save muted planet");
    }

    internal static void CheckRestoredMute(WorldContainer world, string expected)
    {
        Require(expected == MuteLabel(world), "Thaw changed alert rules");
        if (expected == null) return;
        Require(ArchiveEligibility.Check(world).Count == 0, "Valid rules blocked a new archive");
        var rules = AlertRules(world);
        Traverse.Create(rules).Method("Restore", "*").GetValue();
        Require(MuteLabel(world) == null && PlanetCatalog.Current.SaveError() == null, "Could not unmute restored asteroid");
        Log($"T06 restored notification rules verified label={expected}");
    }

    private static void CheckSettings(WorldContainer world)
    {
        var rules = AlertRules(world);
        if (rules != null)
        {
            var muted = Muted(rules);
            muted.Add(string.Empty, "probe");
            try
            {
                Check(world, "alert rules", ArchiveBlock.UnknownComponent, "AlertRules");
                Require(muted[string.Empty] == "probe", "Changed notification rules");
            }
            finally
            {
                muted.Remove(string.Empty);
            }
        }
        var seasons = world.GetSeasonIds();
        seasons.Add("T06");
        try
        {
            Check(world, "season", ArchiveBlock.ActiveSeason, "Asteroid#");
            Require(seasons.Single() == "T06", "Changed season");
        }
        finally
        {
            seasons.Remove("T06");
        }
    }

    internal static void Check(WorldContainer world, string point, ArchiveBlock reason = ArchiveBlock.UnsupportedObject,
        params string[] sources)
    {
        var before = new ColonySnapshot();
        var blockers = ArchiveProbe.Reject(world);
        Log($"T06 objects {point} count={blockers.Count}: " +
            string.Join(", ", blockers.Take(15).Select(b => $"{b.reason} {b.source}")));
        if (sources.Length == 0) Require(blockers.Single().reason == ArchiveBlock.Busy, "Expected protected write");
        else Require(blockers.Count == sources.Length && blockers.All(b => b.reason == reason), $"Unexpected objects at {point}");
        foreach (string source in sources)
            Require(blockers.Count(b => b.source.Contains(source)) == 1, $"Expected {source} at {point}");
        before.Verify();
    }
}
