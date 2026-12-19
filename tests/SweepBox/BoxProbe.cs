using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using UnityEngine;

public sealed class BoxProbe : KMod.UserMod2
{
    private static string Folder;
    private static bool started;

    public override void OnLoad(Harmony harmony)
    {
        string marker = Path.Combine(path, "BoxProbe.run");
        if (!File.Exists(marker)) return;
        Folder = File.ReadAllText(marker).Trim();
        File.Delete(marker);
        if (string.IsNullOrEmpty(Folder) || !File.Exists(Path.Combine(Folder, "input.sav")))
            return;
        Log("Loaded");
        base.OnLoad(harmony);
    }

    private static void Log(string message) => File.AppendAllText(Path.Combine(Folder, "result.log"), message + "\n");

    [HarmonyPatch(typeof(MainMenu), "OnSpawn")]
    private static class Menu
    {
        private static void Postfix(MainMenu __instance)
        {
            if (started) return;
            started = true;
            __instance.StartCoroutine(Load());
        }
    }

    private static IEnumerator Load()
    {
        for (int i = 0; i < 45; i++) yield return null;
        Log("Loading copy");
        LoadScreen.DoLoad(Path.Combine(Folder, "input.sav"));
    }

    [HarmonyPatch(typeof(Game), "OnSpawn")]
    private static class Map
    {
        private static void Postfix(Game __instance)
        {
            __instance.OnSpawnComplete += () => __instance.StartCoroutine(Run());
        }
    }

    private static IEnumerator Run()
    {
        SpeedControlScreen.Instance.Pause(false);
        for (int i = 0; i < 30; i++) yield return null;
        var checks = CheckRules();
        while (true)
        {
            try
            {
                if (!checks.MoveNext())
                {
                    Log("PASS");
                    break;
                }
            }
            catch (Exception e)
            {
                Log(e.ToString());
                break;
            }
            yield return checks.Current;
        }
        App.Quit();
    }

    private static void Require(bool condition, string what)
    {
        if (!condition) throw new InvalidOperationException(what);
        Log(what);
    }

    private const string Id = "OvoniSweepBox";
    private static string Title => Strings.Get("STRINGS.BUILDINGS.OVONISWEEPBOX_REMINDER");

    private static GameObject Place(BuildingDef def, int world)
    {
        for (int cell = Grid.WidthInCells * 10; cell < Grid.CellCount - Grid.WidthInCells * 10; cell++)
        {
            if (Grid.WorldIdx[cell] != world || Grid.Solid[cell] ||
                (Grid.Visible[cell] == 0 && world == ClusterManager.Instance.activeWorldId) ||
                !def.IsValidPlaceLocation(null, cell, Orientation.Neutral, out _)) continue;
            // The test colony may have only explored its starting asteroid.
            if (Grid.Visible[cell] == 0)
            {
                ClusterManager.Instance.GetWorld(world).SetDiscovered();
                Grid.Reveal(cell);
            }
            var pos = Grid.CellToPosCBC(cell, Grid.SceneLayer.Building);
            var box = def.TryPlace(null, pos, Orientation.Neutral, def.DefaultElements(), null, false);
            Require(box != null && box.GetComponent<BuildingComplete>() != null &&
                box.GetComponent<Constructable>() == null, "Instant placement on world " + world);
            return box;
        }
        return null;
    }

    private static object CheckEntry(int expected)
    {
        var entries = Traverse.Create(NotificationScreen.Instance).Field("entriesByMessage").GetValue<IDictionary>();
        object entry = entries[Title];
        if (expected == 0)
        {
            Require(entry == null, "No reminders");
            return null;
        }
        var alerts = Traverse.Create(entry).Field("notifications").GetValue<List<Notification>>();
        var label = Traverse.Create(entry).Field("label").GetValue<GameObject>();
        string text = label.GetComponent<HierarchyReferences>().GetReference<LocText>("Text").text;
        Require(alerts.Count == expected && alerts.All(n => !n.expires && n.clickFocus != null) &&
            text == (expected == 1 ? Title : Title + " (" + expected + ")"), text);
        return entry;
    }

    private static IEnumerator CheckRules()
    {
        var def = Assets.GetBuildingDef(Id);
        Require(def.GetUISprite() != null && def.CraftRecipe.Ingredients[0].amount == 0, def.Name + " icon and free recipe");
        if (File.Exists(Path.Combine(Folder, "reload")))
        {
            var boxes = Components.BuildingCompletes.Items.Where(x => x.Def == def).ToArray();
            Require(boxes.Length == 2, "Reload two boxes");
            var muted = boxes.Single(x => !x.GetComponent<ICheckboxControl>().GetCheckboxValue());
            Require(muted.GetComponent<TreeFilterable>().AcceptedTags.Count == 0 &&
                !muted.GetComponent<Storage>().GetOnlyFetchMarkedItems() &&
                muted.GetComponent<Storage>().capacityKg == 100000, "Saved empty filter, sweep flag, mute and capacity");
            CheckEntry(1);
            var full = boxes.Single(x => x != muted);
            var items = full.GetComponent<Storage>().items.ToArray();
            Require(items.Length == 3 && full.GetComponent<Storage>().GetOnlyFetchMarkedItems(), "Stored items and sweep only after reload");
            foreach (var box in boxes) box.gameObject.Trigger((int)GameHashes.MarkForDeconstruct);
            yield return null;
            yield return null;
            CheckEntry(0);
            Require(boxes.All(b => b == null) && items.All(i => i != null && i.transform.parent == null &&
                i.GetComponent<PrimaryElement>().Mass == 2f), "Instant removal preserves solid, bottle and canister");
            yield break;
        }

        var resources = new[] { SimHashes.Water, SimHashes.Oxygen, SimHashes.Copper };
        foreach (var resource in resources) DiscoveredResources.Instance.Discover(resource.CreateTag());
        PlanScreen.Instance.CopyBuildingOrder(def, null);
        yield return null;
        Require(Traverse.Create(BuildTool.Instance).Field("def").GetValue<BuildingDef>() == def &&
            PlanScreen.Instance.GetBuildableState(def) == PlanScreen.RequirementsState.Complete,
            "Build menu activates free box without research");
        BuildTool.Instance.Deactivate();
        yield return null;
        var cluster = ClusterManager.Instance;
        int rock = Enumerable.Range(0, Grid.CellCount).First(cell => Grid.WorldIdx[cell] == cluster.activeWorldId &&
            Grid.Visible[cell] > 0 && Grid.Solid[cell] && Grid.Element[cell].id != SimHashes.Unobtanium);
        Require(!def.IsValidPlaceLocation(null, rock, Orientation.Neutral, out _), "Cannot place inside rock");
        var first = Place(def, cluster.activeWorldId);
        var second = cluster.WorldContainers.Where(w => w.id != cluster.activeWorldId && !w.IsModuleInterior)
            .Select(w => Place(def, w.id)).FirstOrDefault(b => b != null) ?? Place(def, cluster.activeWorldId);
        for (int i = 0; i < 12; i++) yield return null;
        var storage = first.GetComponent<Storage>();
        var filters = first.GetComponent<TreeFilterable>();
        var control = first.GetComponent<ISingleSliderControl>();
        var toggle = first.GetComponent<ICheckboxControl>();
        var all = new HashSet<Tag>(storage.storageFilters.SelectMany(t => DiscoveredResources.Instance.GetDiscoveredResourcesFromTag(t)));
        Require(storage.GetOnlyFetchMarkedItems() && storage.fetchCategory == Storage.FetchCategory.StorageSweepOnly &&
            filters.AcceptedTags.SetEquals(all) && resources.All(r => all.Contains(r.CreateTag())) &&
            TUNING.STORAGEFILTERS.SPECIAL_STORAGE.All(storage.storageFilters.Contains), "Sweep only and all " + all.Count + " items including special categories");
        var deliveries = Traverse.Create(control).Field("deliveries").GetValue<FilteredStorage>();
        var orders = Traverse.Create(deliveries).Field("fetchList").GetValue<FetchList2>();
        Require(orders.FetchOrders.Single().Chores.Any(c => c.requiredTag == GameTags.Garbage), "Active fetch chore requires sweep mark");
        Require(control.GetSliderValue(0) == 1000 && toggle.GetCheckboxValue(), "Default 1000 t and reminder");
        var entry = CheckEntry(2);
        var click = AccessTools.Method(typeof(NotificationScreen), "OnClick");
        foreach (var target in new[] { first, second, first })
        {
            click.Invoke(NotificationScreen.Instance, new[] { entry });
            yield return new WaitForSecondsRealtime(1f);
            Require(cluster.activeWorldId == target.GetMyWorldId() &&
                SelectTool.Instance.selected == target.GetComponent<KSelectable>(), "Click focuses box on world " + cluster.activeWorldId);
        }
        var checkbox = UnityEngine.Object.FindObjectsByType<SingleCheckboxSideScreen>(FindObjectsSortMode.None)
            .Single(s => s.isActiveAndEnabled && s.label.text == toggle.CheckboxLabel);
        Require(checkbox.toggle.isOn, checkbox.label.text);
        checkbox.toggle.isOn = false;
        yield return null;
        CheckEntry(1);
        second.GetComponent<ICheckboxControl>().SetCheckboxValue(false);
        CheckEntry(0);
        checkbox.toggle.isOn = true;
        yield return null;
        CheckEntry(1);
        foreach (int value in new[] { -1, 10001, 10000, 1000, 100 })
        {
            control.SetSliderValue(value, 0);
            Require(storage.capacityKg == Mathf.Clamp(value, 1, 10000) * 1000f, "Capacity input " + value);
        }
        storage.SetOnlyFetchMarkedItems(false);
        filters.UpdateFilters(new HashSet<Tag>());
        second.Trigger((int)GameHashes.CopySettings, first);
        Require(second.GetComponent<Storage>().capacityKg == 100000 &&
            !second.GetComponent<Storage>().GetOnlyFetchMarkedItems() &&
            second.GetComponent<TreeFilterable>().AcceptedTags.Count == 0 &&
            !second.GetComponent<ICheckboxControl>().GetCheckboxValue(), "Copy filters and capacity without changing mute");
        control.SetSliderValue(10000, 0);
        filters.UpdateFilters(all);
        var copper = ElementLoader.FindElementByHash(SimHashes.Copper).substance;
        for (int i = 0; i < 100; i++)
            storage.Store(copper.SpawnResource(first.transform.position, 100000f, 295f, 255, 0, true), true);
        deliveries.FilterChanged();
        Require(storage.MassStored() == 10000000f && storage.RemainingCapacity() == 0f && deliveries.IsFull() &&
            Traverse.Create(deliveries).Field("fetchList").GetValue<FetchList2>() == null,
            "Full at 10000 t without overflow or further fetches, kg=" + storage.MassStored());
        control.SetSliderValue(100, 0);
        Require(storage.MassStored() == 10000000f && deliveries.IsFull(), "Lower limit preserves excess mass");
        storage.ConsumeAllIgnoringDisease();
        storage.SetOnlyFetchMarkedItems(true);
        filters.UpdateFilters(all);
        foreach (var resource in resources)
        {
            var item = ElementLoader.FindElementByHash(resource).substance.SpawnResource(first.transform.position, 2f, 295f, 255, 0, true);
            storage.Store(item, true);
        }
        yield return null;
        Require(storage.items.Count == 3 && storage.MassStored() == 6f, "Stored solid, bottled water and canistered oxygen");
        SaveLoader.Instance.Save(Path.Combine(Folder, "boxes.sav"), false, false);
        yield return new WaitForSecondsRealtime(1f);
    }
}
