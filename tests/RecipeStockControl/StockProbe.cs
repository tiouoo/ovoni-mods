using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using Ovoni.Mods.RecipeStockControl;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public sealed class StockProbe : KMod.UserMod2
{
    private static string folder;
    private static bool started;

    public override void OnLoad(Harmony harmony)
    {
        string marker = Path.Combine(path, "StockProbe.run");
        if (!File.Exists(marker)) return;
        folder = File.ReadAllText(marker).Trim();
        File.Delete(marker);
        if (!File.Exists(Path.Combine(folder, "input.sav"))) return;
        Log("Loaded");
        base.OnLoad(harmony);
    }

    private static void Log(string text)
    {
        if (folder == null) Console.WriteLine(text);
        else File.AppendAllText(Path.Combine(folder, "result.log"), text + "\n");
    }

    private static void Check(bool valid, string text)
    {
        if (!valid) throw new Exception(text);
        Log(text);
    }

    [HarmonyPatch(typeof(MainMenu), "OnSpawn")]
    private static class Menu
    {
        private static void Postfix(MainMenu __instance)
        {
            if (started) return;
            started = true;
            __instance.StartCoroutine(Load());
        }

        private static IEnumerator Load()
        {
            for (int i = 0; i < 45; i++) yield return null;
            LoadScreen.DoLoad(Path.Combine(folder, "input.sav"));
        }
    }

    [HarmonyPatch(typeof(Game), "OnSpawn")]
    private static class Map
    {
        private static void Postfix(Game __instance) =>
            __instance.OnSpawnComplete += () => __instance.StartCoroutine(Run());
    }

    private static IEnumerator Run()
    {
        SpeedControlScreen.Instance.Pause(false);
        var checks = Verify();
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
            catch (Exception error)
            {
                Log(error.ToString());
                break;
            }
            yield return checks.Current;
        }
        App.Quit();
    }

    private static GameObject Build(string id)
    {
        BuildingDef def = Assets.GetBuildingDef(id);
        for (int cell = Grid.WidthInCells * 10; cell < Grid.CellCount - Grid.WidthInCells * 10; cell++)
        {
            if (Grid.WorldIdx[cell] != ClusterManager.Instance.activeWorldId || Grid.Visible[cell] == 0 ||
                Grid.Solid[cell] || !def.IsValidPlaceLocation(null, cell, Orientation.Neutral, out _)) continue;
            var go = def.Build(cell, Orientation.Neutral, null, new List<Tag> { SimHashes.Copper.CreateTag() }, 295f, false);
            go.SetActive(true);
            Log($"Built {id} at {cell}");
            return go;
        }
        throw new Exception("No space for " + id);
    }

    public static void Logic()
    {
        Tag a = SimHashes.Oxygen.CreateTag(), b = SimHashes.Hydrogen.CreateTag();
        var first = new StockLimit { Material = a, Start = true, Stop = true, Below = 100, Target = 300 };
        var second = new StockLimit { Material = b, Start = true, Stop = true, Below = 200, Target = 400 };
        var rule = new StockRule { ControlProducts = true, Products = { first, second } };
        rule.Upgrade();
        StockState At(float x, float y) => rule.Evaluate(tag => tag == a ? x : y);
        int cases = 0;
        foreach (bool startAll in new[] { true, false })
        foreach (bool stopAll in new[] { true, false })
        foreach (bool demand in new[] { true, false })
        foreach (int x in new[] { 99, 100, 299, 300, 301 })
        foreach (int y in new[] { 199, 200, 399, 400, 401 })
        {
            rule.Start.All = startAll;
            rule.Stop.All = stopAll;
            rule.Demand = demand;
            int starts = (x < 100 ? 1 : 0) + (y < 200 ? 1 : 0);
            int stops = (x >= 300 ? 1 : 0) + (y >= 400 ? 1 : 0);
            var expected = stops >= (stopAll ? 2 : 1) ? StockState.Full :
                demand || starts >= (startAll ? 2 : 1) ? StockState.Running : StockState.Waiting;
            if (At(x, y) != expected) throw new Exception($"Case {startAll} {stopAll} {demand} {x} {y}");
            cases++;
        }
        Log($"AND/OR, equality, overlap, hysteresis: {cases}");
        rule.Start.Children[1].Material = a;
        rule.Stop.Children.RemoveAt(1);
        Check(At(150, 0) == StockState.Running && At(300, 0) == StockState.Full, "Duplicate product");
        rule.Start.Children.RemoveAt(1);
        var start = rule.Start.Children[0];
        start.TargetId = 1;
        start.Value = 80;
        Check(At(240, 0) == StockState.Waiting && At(239, 0) == StockState.Running, "80 percent");
        rule.Reserve = true;
        rule.Inputs.Add(new StockLimit { Material = b, Start = true, Below = 5 });
        rule.Inputs.Add(new StockLimit { Material = a, Start = true, Below = 6 });
        Check(At(250, 5) == StockState.Low && At(250, 6) == StockState.Running && At(6, 8) == StockState.Low,
            "Reserves and suspended demand");
        if (folder == null) VerifySaveFormat(rule);
        rule.ControlProducts = false;
        Check(At(999, 8) == StockState.Running && At(999, 5) == StockState.Low, "Reserves alone");
        rule.ControlProducts = true;
        var target = rule.Stop.Children[0];
        rule.Stop.Children.Clear();
        Check(!rule.Valid() && At(1, 1) == StockState.Locked, "Empty stop group rejected");
        rule.Stop.Children.Add(target);
        target.Value = float.NaN;
        Check(!rule.Valid(), "Invalid mass rejected");
        target.Value = 100;
        start.Value = 101;
        Check(!rule.Valid(), "Invalid percentage rejected");
        rule.Reserve = rule.ControlProducts = false;
        Check(At(1, 1) == StockState.Manual, "Disabled automation");
        NestedConditions(a, b);
    }

    private static void NestedConditions(Tag a, Tag b)
    {
        Tag c = SimHashes.Water.CreateTag(), d = SimHashes.Methane.CreateTag();
        StockCondition Leaf(Tag tag, Comparison comparison, float value) =>
            new StockCondition { Material = tag, Comparison = comparison, Value = value };
        StockCondition Group(bool all, params StockCondition[] children)
        {
            var group = StockCondition.Group(all);
            group.Children.AddRange(children);
            return group;
        }

        var rule = new StockRule
        {
            ControlProducts = true,
            Start = Group(false,
                Group(true, Leaf(a, Comparison.Below, 1), Leaf(b, Comparison.Above, 1)),
                Group(false, Leaf(c, Comparison.AtMost, 1), Leaf(d, Comparison.AtLeast, 2))),
            Stop = Group(true,
                Group(false, Leaf(a, Comparison.AtLeast, 2), Leaf(b, Comparison.AtMost, 0)),
                Group(true, Leaf(c, Comparison.Above, 0), Group(false,
                    Leaf(d, Comparison.Below, 1), Leaf(b, Comparison.AtLeast, 2))))
        };
        int cases = 0;
        foreach (bool demand in new[] { false, true })
        for (int x = 0; x <= 2; x++)
        for (int y = 0; y <= 2; y++)
        for (int z = 0; z <= 2; z++)
        for (int w = 0; w <= 2; w++)
        {
            bool start = (x < 1 && y > 1) || (z <= 1 || w >= 2);
            bool stop = (x >= 2 || y <= 0) && (z > 0 && (w < 1 || y >= 2));
            rule.Demand = demand;
            var expected = stop ? StockState.Full : demand || start ? StockState.Running : StockState.Waiting;
            if (rule.Evaluate(tag => tag == a ? x : tag == b ? y : tag == c ? z : w) != expected)
                throw new Exception($"Nested case {x} {y} {z} {w} {demand}");
            cases++;
        }
        Log($"Nested AND/OR, comparisons, overlap and hysteresis: {cases}");
        var copy = rule.Copy();
        copy.Stop.Children[1].Children[1].Children.Clear();
        copy.Start.Children[0].Children[0].Value = 42;
        Check(!copy.Valid() && copy.Evaluate(_ => 1) == StockState.Locked && rule.Valid() &&
            rule.Start.Children[0].Children[0].Value == 1, "Empty nested group rejected and deep copy isolated");
        var legacy = new StockRule
        {
            ControlProducts = true, StartAll = false, StopAll = true,
            Products =
            {
                new StockLimit { Material = a, Stop = true, Target = 100 },
                new StockLimit { Material = a, Stop = true, Start = true, Percent = true, Target = 300 }
            }
        };
        Check(legacy.Evaluate(_ => 239) == StockState.Running && !legacy.Start.All && legacy.Stop.All,
            "Legacy percentage links to the correct duplicate stop");
        legacy.Stop.Children[1].Value = 400;
        legacy.Demand = false;
        Check(legacy.Evaluate(_ => 319) == StockState.Running, "Relative threshold follows the linked stop");
        legacy.Start.Detach(legacy.Stop);
        Check(legacy.Start.Children[0].TargetId == 0 && legacy.Start.Children[0].Value == 320,
            "Removing a stop keeps the absolute threshold");
    }

    // Run in a separate PowerShell process. The game's directory belongs to the
    // active save and must never be replaced by the test inside a game process.
    private static void VerifySaveFormat(StockRule rule)
    {
        KSerialization.Manager.Initialize();
        var data = new MemoryStream();
        var directory = new MemoryStream();
        rule.RecipeId = "test";
        rule.ManualCount = 17;
        KSerialization.Serializer.Serialize(rule, new BinaryWriter(data));
        KSerialization.Manager.SerializeDirectory(new BinaryWriter(directory));
        KSerialization.Manager.DeserializeDirectory(new FastReader(directory.ToArray()));
        var copy = new StockRule();
        Check(KSerialization.Deserializer.Deserialize(copy, new FastReader(data.ToArray())) &&
            copy.RecipeId == rule.RecipeId && copy.ManualCount == 17 && copy.Demand == rule.Demand &&
            copy.Start.Children[0].Material == rule.Start.Children[0].Material &&
            copy.Start.Children[0].RelativeTo(copy.Stop.Children[0]) == 240 && copy.Inputs.Count == 2 &&
            copy.Evaluate(tag => 250) == StockState.Running, "KSerialization round trip");
    }

    private static void CheckHit(Transform target)
    {
        Canvas.ForceUpdateCanvases();
        var rect = (RectTransform)target;
        var raycaster = rect.GetComponentInParent<GraphicRaycaster>();
        var events = UnityEngine.EventSystems.EventSystem.current;
        var pointer = new PointerEventData(events);
        pointer.position = RectTransformUtility.WorldToScreenPoint(raycaster.eventCamera, rect.TransformPoint(rect.rect.center));
        var hits = new List<RaycastResult>();
        events.RaycastAll(pointer, hits);
        Check(hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(rect),
            "Hit " + rect.name + " " + string.Join(",", hits.Take(3).Select(hit => hit.gameObject.name)));
    }

    private static void CheckNestedSettings(StockRule rule)
    {
        var start = rule.Start.Children[1];
        var stop = rule.Stop.Children[1];
        Check(rule.Valid() && rule.Reserve && rule.Start.All && rule.Stop.All && !start.All && !stop.All &&
            start.Children.Count == 2 && stop.Children.Count == 2 &&
            start.Children[0].Material == SimHashes.DirtyWater.CreateTag() && start.Children[0].Value == 200 &&
            start.Children[1].Material == SimHashes.SlimeMold.CreateTag() && start.Children[1].Comparison == Comparison.Above &&
            stop.Children[0].Value == 500 && stop.Children[1].Comparison == Comparison.AtMost && stop.Children[1].Value == 20 &&
            rule.Stop.Children[0].Value == 300, "Independent subgroups, materials, comparison, thresholds and reserve");
    }

    private static IEnumerator Verify()
    {
        for (int i = 0; i < 900 && !ClusterManager.Instance.activeWorld.worldInventory.HasValidCount; i++) yield return null;
        Check(ClusterManager.Instance.activeWorld.worldInventory.HasValidCount, "Inventory ready");
        Logic();
        yield return new WaitForSecondsRealtime(0.5f);
        // Dismiss informational mod notices only. Leave any prompt with choices intact.
        foreach (var notice in UnityEngine.Object.FindObjectsByType<ConfirmDialogScreen>(FindObjectsSortMode.None))
        {
            var ui = Traverse.Create(notice);
            string message = ui.Field("popupMessage").GetValue<LocText>().text;
            if (!ui.Field("cancelButton").GetValue<GameObject>().activeSelf &&
                !ui.Field("configurableButton").GetValue<GameObject>().activeSelf &&
                (message.Contains("Recipe Stock Control") || message.Contains("已卸载:") || message.Contains("Uninstalled:") ||
                 message.Contains("先前未启用:") || message.Contains("Previously disabled:") ||
                 (message.Contains("版本更新:") && message.Contains("重启需求:"))))
                notice.Deactivate();
        }
        yield return new WaitForSecondsRealtime(0.5f);
        var monitor = StockMonitor.Instance;
        var buildings = Assets.BuildingDefs.Select(def => def.BuildingComplete).Where(go => go != null).ToList();
        var eligible = buildings.Where(go => go.GetComponent<ComplexFabricator>() != null ||
            (go.GetComponent<Operational>() != null && (go.GetComponent<ElementConverter>() != null ||
            go.GetComponent<EnergyGenerator>() != null))).ToList();
        Check(eligible.Count > 10 && eligible.All(go => go.GetComponent<StockControl>() != null), $"Covered {eligible.Count} prefabs");
        Log(string.Join(", ", eligible.Select(go => go.name)));
        var restored = Components.ComplexFabricators.Items.OfType<GourmetCookingStation>()
            .FirstOrDefault(f => f.GetComponent<StockControl>().Find(SalsaConfig.recipe)?.Enabled == true);
        if (restored != null)
        {
            var saved = restored.GetComponent<StockControl>();
            Check(saved.Find(MushroomWrapConfig.recipe).Demand && restored.GetAvailableFuel() == 7, "Demand and fuel persisted");
            var distillery = UnityEngine.Object.FindObjectsByType<AlgaeDistillery>(FindObjectsSortMode.None)
                .Select(f => f.GetComponent<StockControl>()).First(c => c.Find(null)?.Enabled == true);
            var loadedRule = distillery.Find(null);
            Check(loadedRule.Start.All && loadedRule.Stop.All && loadedRule.Reserve && loadedRule.Valid(),
                "Multi-output settings persisted");
            if (loadedRule.Start.Children.Count == 3 && loadedRule.Start.Children[1].Children == null)
                Check(loadedRule.Start.Children[2].Value == 200 && loadedRule.Stop.Children[1].Value == 500 &&
                    loadedRule.Stop.Children[0].Value == 300, "Migrated previous paired product rows");
            else
                CheckNestedSettings(loadedRule);
            float start = GameClock.Instance.GetTime();
            // Pause is reference-counted. Loaded games can already carry a pause.
            for (int i = 0; i < 8 && SpeedControlScreen.Instance.IsPaused; i++)
                SpeedControlScreen.Instance.Unpause(false);
            Check(!SpeedControlScreen.Instance.IsPaused, "Simulation resumed");
            for (int i = 0; i < 100 && saved.Find(SalsaConfig.recipe).State != StockState.Full; i++)
                yield return new WaitForSecondsRealtime(0.1f);
            Log($"Elapsed {GameClock.Instance.GetTime() - start}s, paused {SpeedControlScreen.Instance.IsPaused}, active {monitor.Active.Count}, orders {saved.Find(SalsaConfig.recipe).State}/{saved.Find(MushroomWrapConfig.recipe).State}, distillery {loadedRule.State}");
            SpeedControlScreen.Instance.Pause(false);
            Check(saved.Find(SalsaConfig.recipe).State == StockState.Full &&
                saved.Find(MushroomWrapConfig.recipe).State == StockState.Running &&
                loadedRule.State != StockState.Manual, "Automatic scan after reload");
            Check(saved.Find(SalsaConfig.recipe).Stop.Children[0].Value == 0 &&
                saved.Find(MushroomWrapConfig.recipe).Demand && monitor.Interval == 3 &&
                restored.GetRecipeQueueCount(SalsaConfig.recipe) == 0 &&
                restored.GetRecipeQueueCount(MushroomWrapConfig.recipe) == ComplexFabricator.QUEUE_INFINITE, "Reloaded production settings");
            yield break;
        }
        Check(monitor.Interval == 2, "Old save defaults");
        var gas = Build(GourmetCookingStationConfig.ID).GetComponent<GourmetCookingStation>();
        var compost = Build(CompostConfig.ID).GetComponent<StockControl>();
        var copy = Build(CompostConfig.ID).GetComponent<StockControl>();
        var tank = Build(GasReservoirConfig.ID).GetComponent<Storage>();
        var distiller = Build(AlgaeDistilleryConfig.ID).GetComponent<StockControl>();
        for (int i = 0; i < 30; i++) yield return null;
        var world = gas.GetMyWorld();
        Tag methane = SimHashes.Methane.CreateTag();
        float before = monitor.Amount(world, methane);
        tank.AddGasChunk(SimHashes.Methane, 12, 295, 255, 0, false);
        yield return null;
        Check(Mathf.Abs(monitor.Amount(world, methane) - before - 12) < 0.001f, "Reservoir counted once");
        var control = gas.GetComponent<StockControl>();
        // PostProcess creates new instances for the actual ingredient combinations.
        var a = gas.GetRecipe(SalsaConfig.recipe.id);
        var b = gas.GetRecipe(MushroomWrapConfig.recipe.id);
        var manual = gas.GetRecipe(SurfAndTurfConfig.recipe.id);
        Check(control.Find(a) == null && !control.Defaults(a).Enabled, "Manual by default");
        var glass = ComplexRecipeManager.Get().recipes.First(r => r.fabricators.Contains(GlassForgeConfig.ID));
        Check(control.Defaults(glass).Start.Children[0].Material == SimHashes.Glass.CreateTag(), "Molten glass maps to glass");
        gas.inStorage.AddGasChunk(SimHashes.Methane, 7, 295, 255, 0, false);
        gas.SetRecipeQueueCount(manual, 3);
        StockRule Auto(ComplexRecipe recipe)
        {
            var rule = control.Defaults(recipe);
            rule.ControlProducts = true;
            control.Apply(recipe, rule);
            return rule;
        }
        Auto(a);
        Auto(b);
        var full = control.Draft(a);
        full.Stop.Children[0].Value = 0;
        gas.keepAdditionalTag = Tag.Invalid;
        control.Apply(a, full);
        for (int i = 0; i < 20; i++) monitor.Sim1000ms(1);
        Check(gas.GetRecipeQueueCount(a) == 0 && gas.GetRecipeQueueCount(b) == ComplexFabricator.QUEUE_INFINITE &&
            gas.GetRecipeQueueCount(manual) == 3 && gas.GetAvailableFuel() == 7, "Full, running and manual orders retain gas");
        foreach (var input in b.ingredients)
        {
            var item = Util.KInstantiate(Assets.GetPrefab(input.material), gas.transform.position);
            item.GetComponent<PrimaryElement>().Units = input.amount;
            item.SetActive(true);
            gas.inStorage.Store(item);
        }
        var operational = gas.GetComponent<Operational>();
        foreach (var flag in operational.Flags.Keys.ToArray()) operational.SetFlag(flag, true);
        gas.Sim1000ms(1);
        Log($"Active order {gas.CurrentWorkingOrder?.id}, operational {operational.IsOperational}, gas {gas.GetAvailableFuel()}");
        Check(gas.CurrentWorkingOrder == b, "Other recipe starts");
        gas.CompleteWorkingOrder();
        Check(gas.GetAvailableFuel() == 7 && gas.CurrentWorkingOrder == null, "Other recipe completes without ejecting gas");
        var stop = compost.Defaults(null);
        stop.ControlProducts = true;
        stop.Stop.Children[0].Value = 0;
        compost.Apply(null, stop);
        copy.Trigger((int)GameHashes.CopySettings, compost.gameObject);
        Check(!copy.GetComponent<Operational>().IsOperational && copy.Find(null).Enabled, "Compost copy stops");
        compost.Apply(null, compost.Defaults(null));
        Check(copy.Find(null).Enabled && !compost.Find(null).Enabled, "Independent settings");
        SelectTool.Instance.Select(gas.GetComponent<KSelectable>());
        yield return new WaitForSecondsRealtime(0.5f);
        var side = DetailsScreen.Instance.GetComponentInChildren<ComplexFabricatorSideScreen>();
        var screen = (SelectedRecipeQueueScreen)DetailsScreen.Instance.SetSecondarySideScreen(side.recipeScreenPrefab, "Test");
        screen.SetRecipeCategory(side, gas, b.recipeCategoryID);
        yield return new WaitForSecondsRealtime(0.5f);
        var edit = StockSideScreen.Current.GetComponentInChildren<Button>();
        Check(edit.interactable && edit.gameObject.activeInHierarchy, "Native recipe selected");
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "side.png"));
        yield return new WaitForSecondsRealtime(0.3f);
        CheckHit(edit.transform);
        edit.onClick.Invoke();
        yield return new WaitForSecondsRealtime(0.5f);
        var dialog = UnityEngine.Object.FindFirstObjectByType<StockDialog>();
        var panel = (RectTransform)dialog.transform.Find("StockPanel");
        Check(panel.rect.width > 0 && panel.localScale.x > 0 && panel.GetComponentsInChildren<TextMeshProUGUI>()
            .Any(t => t.text.Contains(StockText.TITLE.ToString())), "Localized dialog");
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "dialog.png"));
        yield return new WaitForSecondsRealtime(0.3f);
        Check(((RectTransform)panel.Find("Bar")).rect.height == 42 &&
            ((RectTransform)panel.Find("Close")).rect.size == Vector2.one * 36 &&
            panel.Find("Close/Icon").GetComponent<Image>().sprite.name == "Close", "Compact header and close icon");
        CheckHit(panel.Find("Close"));
        panel.Find("Faster").GetComponent<Button>().onClick.Invoke();
        panel.Find("Controls/View/Rows/Start/Group").GetComponent<Button>().onClick.Invoke();
        yield return null;
        panel.Find("Close").GetComponent<Button>().onClick.Invoke();
        yield return null;
        Check(monitor.Interval == 2 && control.Find(b).Start.Children.Count == 1 &&
            UnityEngine.Object.FindFirstObjectByType<StockDialog>() == null,
            "Close discards interval draft");
        edit.onClick.Invoke();
        yield return null;
        panel = (RectTransform)UnityEngine.Object.FindFirstObjectByType<StockDialog>().transform.Find("StockPanel");
        CheckHit(panel.Find("Apply"));
        CheckHit(panel.Find("Controls/View/Rows/Start/Logic"));
        panel.Find("Faster").GetComponent<Button>().onClick.Invoke();
        panel.Find("Controls/View/Rows/Start/Logic").GetComponent<Button>().onClick.Invoke();
        yield return null;
        panel.Find("Apply").GetComponent<Button>().onClick.Invoke();
        yield return null;
        Check(!control.Find(b).Start.All && monitor.Interval == 3, "Logic and interval applied");
        var off = control.Draft(b);
        off.ControlProducts = false;
        control.Apply(b, off);
        Check(control.Find(b).State == StockState.Manual && gas.GetRecipeQueueCount(b) == 0, "Switch off restores manual queue and label");
        Auto(b);
        gas.SetRecipeQueueCount(b, 2);
        control.Scan();
        Check(!control.Find(b).Enabled && gas.GetRecipeQueueCount(b) == 2, "Manual edit takes precedence");
        Auto(b);
        SelectTool.Instance.Select(distiller.GetComponent<KSelectable>());
        yield return new WaitForSecondsRealtime(0.4f);
        edit = StockSideScreen.Current.GetComponentInChildren<Button>();
        CheckHit(edit.transform);
        edit.onClick.Invoke();
        yield return new WaitForSecondsRealtime(0.4f);
        panel = (RectTransform)UnityEngine.Object.FindFirstObjectByType<StockDialog>().transform.Find("StockPanel");
        Transform Rows() => panel.Find("Controls/View/Rows");
        void Toggle(string name) => Rows().Find(name).GetComponent<Button>().onClick.Invoke();
        Toggle("Products");
        yield return null;
        Toggle("Reserve");
        yield return null;
        CheckHit(Rows().Find("Start/Group"));
        Toggle("Start/Group");
        yield return null;
        Toggle("Start2.1/Remove");
        yield return null;
        Check(!panel.Find("Apply").GetComponent<Button>().interactable, "Empty subgroup blocks Apply");
        Toggle("Start2/Add");
        yield return null;
        Toggle("Start2.1/Material");
        yield return null;
        CheckHit(Rows().Find("Start2.1Choice1"));
        Toggle("Start2.1Choice1");
        yield return null;
        var amount = Rows().Find("Start2.1/Value").GetComponent<TMP_InputField>();
        CheckHit(amount.transform);
        amount.onEndEdit.Invoke("200");
        Toggle("Start2/Add");
        yield return null;
        Toggle("Start2.2/Material");
        yield return null;
        Toggle("Start2.2Choice2");
        yield return null;
        Toggle("Start2.2/Comparison");
        yield return null;
        Toggle("Start2.2/Comparison");
        yield return null;
        Rows().Find("Stop1/Slider").GetComponent<Slider>().value = 300;
        Toggle("Stop/Logic");
        yield return null;
        Toggle("Stop/Group");
        yield return null;
        Toggle("Stop2/Add");
        yield return null;
        Toggle("Stop2.2/Material");
        yield return null;
        Toggle("Stop2.2Choice2");
        yield return null;
        Toggle("Stop2.2/Comparison");
        yield return null;
        Toggle("Stop2.2/Comparison");
        yield return null;
        Rows().Find("Stop2.2/Slider").GetComponent<Slider>().value = 20;
        Rows().Find("Stop2.1/Slider").GetComponent<Slider>().value = 500;
        yield return new WaitForSecondsRealtime(0.4f);
        CheckHit(Rows().Find("Stop2.2/Remove"));
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "products.png"));
        yield return new WaitForSecondsRealtime(0.3f);
        panel.Find("Controls").GetComponent<ScrollRect>().verticalNormalizedPosition = 1;
        yield return new WaitForSecondsRealtime(0.3f);
        CheckHit(Rows().Find("Start2/Add"));
        bool Shows(string name, LocString label) => Rows().Find(name).GetComponentsInChildren<TextMeshProUGUI>()
            .Any(text => text.text == label.ToString());
        float algae = monitor.Amount(world, SimHashes.Algae.CreateTag());
        float water = monitor.Amount(world, SimHashes.DirtyWater.CreateTag());
        LocString Result(bool met) => met ? StockText.MET : StockText.UNMET;
        float slime = monitor.Amount(world, SimHashes.SlimeMold.CreateTag());
        bool subgroup = water < 200 || slime > 100;
        Check(Shows("Start1", Result(algae < 100)) && Shows("Start2", Result(subgroup)) &&
            Shows("Start", Result(algae < 100 && subgroup)) && Shows("Stop", Result(algae >= 300 && (water >= 500 || slime <= 20))),
            "Live preview of thresholds and groups");
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "groups.png"));
        yield return new WaitForSecondsRealtime(0.3f);
        panel.Find("Apply").GetComponent<Button>().onClick.Invoke();
        yield return null;
        CheckNestedSettings(distiller.Find(null));
        SelectTool.Instance.Select(null);
        SaveLoader.Instance.Save(Path.Combine(folder, "stock.sav"), false, false);
        yield return new WaitForSecondsRealtime(2f);
        Check(File.Exists(Path.Combine(folder, "stock.sav")), "Saved copy");
    }
}
