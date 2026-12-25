using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Ovoni.Mods.PlantAutoHarvest;
using System.Linq;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class HarvestProbe : KMod.UserMod2
{
    private static string folder;
    private static bool started;

    public override void OnLoad(Harmony harmony)
    {
        string marker = Path.Combine(path, "HarvestProbe.run");
        if (!File.Exists(marker)) return;
        folder = File.ReadAllText(marker).Trim();
        File.Delete(marker);
        if (!File.Exists(Path.Combine(folder, "input.sav"))) return;
        Log("Loaded");
        base.OnLoad(harmony);
    }

    private static void Log(string line) => File.AppendAllText(Path.Combine(folder, "result.log"), line + "\n");

    private static void Require(bool condition, string step)
    {
        if (!condition) throw new InvalidOperationException(step);
        Log(step);
    }

    [HarmonyPatch(typeof(MainMenu), "OnSpawn")]
    private static class Menu
    {
        private static void Postfix(MainMenu __instance)
        {
            if (started) return;
            started = true;
            __instance.StartCoroutine(Run(Edit(__instance), true));
        }
    }

    private static IEnumerator Run(IEnumerator checks, bool menu)
    {
        for (int i = 0; i < 45; i++) yield return null;

        while (true)
        {
            try
            {
                if (!checks.MoveNext())
                {
                    if (menu)
                        LoadScreen.DoLoad(Path.Combine(folder, "input.sav"));
                    else
                    {
                        Log("PASS");
                        App.Quit();
                    }
                    yield break;
                }
            }
            catch (Exception e)
            {
                Log(e.ToString());
                App.Quit();
                yield break;
            }
            yield return checks.Current;
        }
    }

    private static Button OptionsButton(ModsScreen menu)
    {
        var rows = Traverse.Create(menu).Field("displayedMods").GetValue<IEnumerable>();
        foreach (object row in rows)
        {
            var item = Traverse.Create(row);
            int index = item.Field("mod_index").GetValue<int>();
            if (Global.Instance.modManager.mods[index].staticID != "OvoniPlantAutoHarvest") continue;
            return item.Field("rect_transform").GetValue<RectTransform>().GetComponentsInChildren<Button>(true)
                .Single(button => button.name == "OvoniOptions");
        }
        throw new InvalidOperationException("Missing Plant Auto Harvest row");
    }

    private static IEnumerator Edit(MainMenu main)
    {
        Traverse.Create(main).Method("Mods").GetValue();
        yield return null;
        var menu = Object.FindFirstObjectByType<ModsScreen>();
        Transform Open()
        {
            OptionsButton(menu).onClick.Invoke();
            return menu.transform.parent.Find("OvoniDialog/Panel");
        }
        Transform panel = Open();
        void Click(string id) => panel.Find(id).GetComponent<Button>().onClick.Invoke();
        ScrollRect List() => panel.Find("Options").GetComponent<ScrollRect>();
        Transform Section(string id) => List().content.Cast<Transform>().Single(x => x.Find("Body/" + id) != null);
        void Fold(string id) => Section(id).Find("Header").GetComponent<Button>().onClick.Invoke();
        Transform Row(string id) => Section(id).Find("Body/" + id);
        Toggle Check(string id) => Row(id).GetComponent<Toggle>();
        TMP_InputField Field(string id) => Row(id).Find("Value").GetComponent<TMP_InputField>();
        yield return null;
        Click("Reset");
        Require(List().content.Cast<Transform>().All(x => x.Find("Body").gameObject.activeSelf),
            "Harvest groups open by default");
        Fold("Enabled");
        Require(!Row("Enabled").gameObject.activeInHierarchy && Row("All").gameObject.activeInHierarchy,
            "Collapse one group independently");
        Fold("Enabled");
        yield return null;
        var plants = Section("All").Find("Body").Cast<Transform>().Skip(1).ToArray();
        Log(string.Join(", ", plants.Select(x => x.name + "=" + x.Find("Label").GetComponent<TextMeshProUGUI>().text)));
        Require(plants.Length > 5 && Check(Meal).isOn && !Check(Forage).isOn && Check("Enabled").isOn &&
            !Check("MultiplySeeds").isOn && !Check("MultiplyCrops").isOn &&
            !Row("SeedMultiplier").GetComponent<CanvasGroup>().interactable, "Default checks and disabled multiplier");
        Require(!Row(Meal).Find("Label").GetComponent<TextMeshProUGUI>().isTextOverflowing &&
            Row("Enabled").Find("Label").GetComponent<TextMeshProUGUI>().GetPreferredValues("Enable auto harvest").x <
            ((RectTransform)Row("Enabled")).rect.width - 44, "Species label and English sample fit");
        Check("All").isOn = true;
        Require(plants.All(x => x.GetComponent<Toggle>().isOn), "Select all including one-off forage");
        Check("All").isOn = false;
        Require(plants.All(x => !x.GetComponent<Toggle>().isOn), "Clear all");
        Check("All").isOn = true;
        Check(Meal).isOn = false;
        foreach (var row in plants.Where(p => Assets.GetPrefab(p.name).GetComponent<BasicForagePlantPlanted>() != null))
            row.GetComponent<Toggle>().isOn = false;
        Require(!Check("All").isOn && Check(Berry).isOn, "Select all with one exception");
        Check("MultiplySeeds").isOn = Check("MultiplyCrops").isOn = true;
        Field("SeedMultiplier").text = "101";
        Click("Save");
        Require(panel.gameObject.activeInHierarchy, "Range check");
        Field("SeedMultiplier").text = "4";
        Row("CropMultiplier").Find("Slider").GetComponent<Slider>().value = 3;
        List().verticalNormalizedPosition = 1;
        yield return null;
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "options.png"));
        yield return new WaitForSecondsRealtime(0.4f);
        Click("Save");
        yield return null;
        panel = Open();
        yield return null;
        Require(!Check(Meal).isOn && Field("SeedMultiplier").text == "4" &&
            Field("CropMultiplier").text == "3" && Check("MultiplySeeds").isOn, "Reopen saved settings");
        Click("Reset");
        Require(Check(Meal).isOn && !Check("MultiplySeeds").isOn, "Reset draft");
        Click("Cancel");
        yield return null;
        Require(!HarvestOptions.Instance.Plants[Meal] && HarvestOptions.Instance.Plants[Berry], "Cancel preserves choices");
        menu.Deactivate();
        yield return null;
    }

    [HarmonyPatch(typeof(Game), "OnSpawn")]
    private static class Map
    {
        private static void Postfix(Game __instance)
        {
            __instance.OnSpawnComplete += () => __instance.StartCoroutine(Run(CheckMap(), false));
        }
    }

    // Make a sealed growth chamber in the disposable save.
    private static int FindSite()
    {
        for (int cell = Grid.WidthInCells * 10; cell < Grid.CellCount; cell++)
        {
            if (!Grid.IsCellOffsetValid(cell, -2, -1) || !Grid.IsCellOffsetValid(cell, 5, 3))
                continue;
            bool ok = true;
            for (int y = -1; ok && y <= 3; y++)
            for (int x = -2; x <= 5; x++)
            {
                int c = Grid.OffsetCell(cell, x, y);
                if (!Grid.IsValidCellInWorld(c, ClusterManager.Instance.activeWorldId) ||
                    Grid.Element[c].id == SimHashes.Unobtanium ||
                    Grid.Objects[c, (int)ObjectLayer.Building] != null ||
                    Grid.Objects[c, (int)ObjectLayer.Plants] != null ||
                    Grid.Objects[c, (int)ObjectLayer.FoundationTile] != null)
                {
                    ok = false;
                    break;
                }
            }
            if (ok) return cell;
        }
        throw new InvalidOperationException("Need an unoccupied 8 x 5 area");
    }

    private const string Forage = BasicForagePlantPlantedConfig.ID;
    private const string Meal = BasicSingleHarvestPlantConfig.ID, Berry = "PrickleFlower";

    private static KIconButtonMenu.ButtonInfo[] Buttons(GameObject plant)
    {
        var buttons = Traverse.Create(Game.Instance.userMenu).Field("buttons")
            .GetValue<List<KeyValuePair<KIconButtonMenu.ButtonInfo, float>>>();
        buttons.Clear();
        plant.Trigger((int)GameHashes.RefreshUserMenu);
        return buttons.Select(x => x.Key).ToArray();
    }

    private static void TogglePlant(GameObject plant)
    {
        var button = Buttons(plant).Single(b => b.text.Contains("免人工") || b.text.Contains("Auto Drop"));
        Log(button.text);
        button.onClick();
    }

    private static void Copy(GameObject source, int cell)
    {
        Require(Buttons(source).Any(b => b.iconName == "action_mirror"), "Native Copy Settings button");
        CopySettingsTool.Instance.SetSourceObject(source);
        var tool = Traverse.Create(CopySettingsTool.Instance);
        tool.Method("OnDragTool", cell, 0).GetValue();
        tool.Method("OnDragComplete", Vector3.zero, Vector3.zero).GetValue();
    }

    private static IEnumerator CheckMap()
    {
        var options = HarvestOptions.Instance;
        var limits = new HarvestOptions { CropMultiplier = 0, SeedMultiplier = 150 };
        Require(limits.CropMultiplier == 1 && limits.SeedMultiplier == 100, "Multiplier limits");
        var speed = SpeedControlScreen.Instance;
        void Resume()
        {
            // The loaded colony may have a pause of its own.
            for (int i = 0; i < 8 && speed.IsPaused; i++) speed.Unpause(false);
            Require(!speed.IsPaused, "Simulation resumed");
        }
        speed.Pause(false);
        if (File.Exists(Path.Combine(folder, "reload")))
        {
            int cell = int.Parse(File.ReadAllText(Path.Combine(folder, "cell.txt")));
            PlantHarvest At(int c) => Components.Harvestables.Items.Single(x => Grid.PosToCell(x) == c).GetComponent<PlantHarvest>();
            Require(At(cell).Selected && !At(cell + 1).Selected && !At(cell + 2).Selected,
                "Reload explicit on, copied off and inherited off");
            options.Plants.Clear();
            Require(At(cell).Selected && !At(cell + 1).Selected && At(cell + 2).Selected, "Defaults still live after reload");
            yield break;
        }

        int start = FindSite();
        for (int i = -2; i <= 5; i++)
        for (int j = -1; j <= 3; j++)
        {
            Grid.Reveal(Grid.OffsetCell(start, i, j));
            bool wall = i == -2 || i == 5 || j == -1 || j == 3;
            SimMessages.ReplaceElement(Grid.OffsetCell(start, i, j), wall ? SimHashes.Granite : SimHashes.Oxygen,
                CellEventLogger.Instance.SandBoxTool, wall ? 1000f : 2f, 295f);
        }
        speed.SetSpeed(1);
        Resume();
        yield return new WaitForSecondsRealtime(1f);
        GameObject Plant(string id, int cell)
        {
            var plant = GameUtil.KInstantiate(Assets.GetPrefab(id), Grid.CellToPosCBC(cell, Grid.SceneLayer.BuildingBack),
                Grid.SceneLayer.BuildingBack);
            if (id != CritterTrapPlantConfig.ID) plant.GetComponent<PrimaryElement>().Temperature = 295f;
            plant.SetActive(true);
            return plant;
        }
        var a = Plant(Meal, start);
        var b = Plant(Berry, start + 1);
        var c = Plant(Meal, start + 2);
        yield return new WaitForSecondsRealtime(0.5f);
        speed.Pause(false);
        var source = a.GetComponent<PlantHarvest>();
        var target = b.GetComponent<PlantHarvest>();
        var other = c.GetComponent<PlantHarvest>();
        Require(!source.Selected && target.Selected && !other.Selected, "Per-species defaults");
        TogglePlant(a);
        Require(source.Selected && !other.Selected, "Enable one plant");
        TogglePlant(b);
        Require(!target.Selected, "Disable one plant");
        Copy(a, start + 1);
        Require(target.Selected, "Cross-species drag copy on");
        Copy(c, start + 1);
        Require(!target.Selected, "Copy inherited off as explicit off");
        Buttons(b).Single(x => x.iconName == "action_cancel" &&
            (x.text.Contains("收获") || x.text.Contains("Harvest"))).onClick();
        Require(target.Selected, "Return to species default");
        Copy(c, start + 1);
        Copy(b, start);
        Require(!source.Selected, "Copy back from flower to mealwood");
        TogglePlant(a);
        var harvest = a.GetComponent<Harvestable>();
        var growing = a.GetComponent<Growing>();
        var seeds = a.GetComponent<SeedProducer>();
        seeds.seedDropChances = 1f;
        float fruit = 0, seed = 0;
        a.Subscribe((int)GameHashes.CropSpawned, data => fruit += ((GameObject)data).GetComponent<PrimaryElement>().Units);
        a.Subscribe((int)GameHashes.SeedProduced, data => seed += ((GameObject)data).GetComponent<PrimaryElement>().Units);
        source.Sim1000ms(1);
        Require(fruit == 0 && seed == 0, "No early harvest");
        options.Enabled = false;
        growing.OverrideMaturityLevel(1f);
        harvest.harvestDesignatable.SetHarvestWhenReady(true);
        Log($"Before growth {start} {Grid.Element[start].id} {Grid.Mass[start]} {Grid.Temperature[start]} K");
        var state = a.GetComponent<StandardCropPlant>().smi;
        state.GoTo(state.sm.alive.idle);
        c.GetComponent<Growing>().OverrideMaturityLevel(1f);
        var muted = c.GetComponent<StandardCropPlant>().smi;
        muted.GoTo(muted.sm.alive.idle);
        float then = GameClock.Instance.GetTime();
        Resume();
        for (int i = 0; i < 60 && (!harvest.CanBeHarvested || !c.GetComponent<Harvestable>().CanBeHarvested); i++) yield return new WaitForSecondsRealtime(0.25f);
        yield return new WaitForSecondsRealtime(1.2f);
        speed.Pause(false);
        Log($"Simulation {GameClock.Instance.GetTime() - then}s, pre-fruiting={state.IsInsideState(state.sm.alive.pre_fruiting)}");
        Log($"Mature={growing.ReachedNextHarvest()} wilt={a.GetComponent<WiltCondition>().IsWilting()} ripe={harvest.CanBeHarvested} chore={harvest.HasChore()}");
        Require(harvest.CanBeHarvested && harvest.HasChore() && fruit == 0 && seed == 0,
            "Global pause preserves ripe plant and native chore");
        options.Enabled = true;
        Resume();
        yield return new WaitForSecondsRealtime(1.5f);
        speed.Pause(false);
        Log($"Drops {fruit}, {seed}");
        Require(fruit == 3 && seed == 4 && !harvest.CanBeHarvested && !harvest.HasChore() &&
            harvest.harvestDesignatable.HarvestWhenReady && !growing.ReachedNextHarvest(),
            "Scheduled harvest, multipliers, clean chore and regrowth");
        source.Sim1000ms(1f);
        Require(fruit == 3 && seed == 4, "No duplicate drops");
        a.GetComponent<Crop>().SpawnConfiguredFruit(null);
        Require(fruit == 4 && seed == 5, "Ordinary crop and seed drops unaffected");
        other.Sim1000ms(1);
        Require(c.GetComponent<Harvestable>().CanBeHarvested, "Disabled crop stays ripe");
        TogglePlant(c);
        float ordinary = 0, missingSeed = 0;
        c.GetComponent<SeedProducer>().seedDropChances = -1;
        c.Subscribe((int)GameHashes.CropSpawned, data => ordinary += ((GameObject)data).GetComponent<PrimaryElement>().Units);
        c.Subscribe((int)GameHashes.SeedProduced, data => missingSeed++);
        options.MultiplyCrops = false;
        other.Sim1000ms(1);
        Require(ordinary == 1 && missingSeed == 0, "Disabled crop bonus and unsuccessful seed roll");
        options.MultiplyCrops = true;
        Buttons(c).Single(x => x.iconName == "action_cancel" &&
            (x.text.Contains("收获") || x.text.Contains("Harvest"))).onClick();
        var forage = Plant(Forage, start + 3);
        Resume();
        yield return new WaitForSecondsRealtime(1f);
        speed.Pause(false);
        var once = forage.GetComponent<PlantHarvest>();
        Require(!once.Selected, "Forage opt-in");
        float food = 0;
        forage.Subscribe((int)GameHashes.SeedProduced, data => food += ((GameObject)data).GetComponent<PrimaryElement>().Units);
        TogglePlant(forage);
        Resume();
        for (int i = 0; i < 30 && forage != null; i++) yield return new WaitForSecondsRealtime(0.2f);
        speed.Pause(false);
        Require(forage == null && food == 3, $"One-off food uses crop multiplier: {food}");
        if (Assets.GetPrefab(CritterTrapPlantConfig.ID) != null)
        {
            var trap = Plant(CritterTrapPlantConfig.ID, start + 4);
            Resume();
            yield return new WaitForSecondsRealtime(0.5f);
            options.Enabled = false;
            var trapStates = trap.GetComponent<CritterTrapPlant>().smi;
            trapStates.GoTo(trapStates.sm.fruiting.idle);
            for (int i = 0; i < 10 && !trap.GetComponent<Harvestable>().CanBeHarvested; i++)
                yield return new WaitForSecondsRealtime(0.2f);
            speed.Pause(false);
            Require(trap.GetComponent<Harvestable>().CanBeHarvested, "Trap harvestable");
            options.Enabled = true;
            float meat = 0;
            trap.Subscribe((int)GameHashes.CropSpawned, data => meat += ((GameObject)data).GetComponent<PrimaryElement>().Units);
            trap.GetComponent<PlantHarvest>().Sim1000ms(1f);
            Require(meat == 0, "Trap schedules a delayed drop");
            Resume();
            yield return new WaitForSecondsRealtime(1f);
            speed.Pause(false);
            Require(meat == 30, $"Delayed trap crop multiplied: {meat}");
        }
        File.WriteAllText(Path.Combine(folder, "cell.txt"), start.ToString());
        SaveLoader.Instance.Save(Path.Combine(folder, "plants.sav"), false, false);
        yield return new WaitForSecondsRealtime(2f);
        Require(File.Exists(Path.Combine(folder, "plants.sav")), "Saved separate colony");
    }
}
