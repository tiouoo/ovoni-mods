using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ovoni.Mods.EndlessGalaxy;
using UnityEngine;
using static GalaxyProbe;
using static LayoutProbe;

internal static class SurveyProbe
{
    internal static IEnumerator Run()
    {
        using (var write = WriteProbe.Create())
        {
            WriteProbe.Commit(write, out var world);
            for (int i = 0; i < 5; i++) yield return null;
            Inspect(world, 0);
            var restrictions = ObjectProbe.RejectUnknown(world);
            while (restrictions.MoveNext()) yield return null;
            FaultProbe.PlaceItems();
            Require(!SaveLoader.Instance.saveManager.GetLists().Values.SelectMany(roots => roots)
                .Any(root => world.ContainsPoint(root.transform.position)), "Expected stacks pending registration");
            ObjectProbe.Check(world, "same frame", ArchiveBlock.UnsupportedObject, "Granite#", "Copper#");
            for (int i = 0; i < 5; i++) yield return null;
            Inspect(world, 2);
            write.Complete();
        }
        WriteProbe.CheckSaving(0);
        Log("T06 Survey verified");
    }

    internal static void Inspect(WorldContainer world, int expectedItems)
    {
        var original = new ColonySnapshot();
        var objects = new HashSet<GameObject> { world.gameObject };
        int roots = 0;
        foreach (var group in SaveLoader.Instance.saveManager.GetLists().Values)
        foreach (var root in group)
        {
            if (root.gameObject != world.gameObject && !world.ContainsPoint(root.transform.position)) continue;
            roots++;
            Log($"Survey root {root.name} id={root.GetComponent<KPrefabID>().InstanceID} cell={Grid.PosToCell(root)}");
            objects.Add(root.gameObject);
        }
        for (int layer = 0; layer < Grid.ObjectLayers.Length; layer++)
        foreach (var entry in Grid.ObjectLayers[layer])
        {
            if (!Grid.IsValidCell(entry.Key) || Grid.WorldIdx[entry.Key] != world.id) continue;
            Log($"Survey grid layer={layer} cell={entry.Key} object={entry.Value.name}");
            objects.Add(entry.Value);
        }
        foreach (var obj in objects)
        {
            var components = obj.GetComponentsInChildren<Component>(true);
            var names = components.Select(c => c.GetType().FullName);
            Log($"Survey {obj.name} components={string.Join(",", names)}");
            foreach (var controller in obj.GetComponentsInChildren<StateMachineController>(true))
            foreach (var machine in controller)
                Log($"Survey {obj.name} machine={machine.GetType().FullName}");
        }
        Log($"Survey roots={roots} objects={objects.Count} items={Components.Pickupables.GetWorldItems(world.id).Count}");
        Require(roots == expectedItems + 1 && objects.Count == roots &&
            Components.Pickupables.GetWorldItems(world.id).Count == expectedItems, "Unexpected survey objects");
        if (expectedItems == 0) ObjectProbe.Check(world, "empty");
        else
        {
            var blockers = ArchiveEligibility.Check(world);
            Require(blockers.Count == 0, "Registered stacks should be eligible");
            Log("T06 registered stacks eligible");
        }
        original.Verify();
    }
}
