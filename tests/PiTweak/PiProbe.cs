using System;
using System.Collections;
using System.Collections.Generic;
using Klei.AI;
using System.IO;
using System.Linq;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class PiProbe : KMod.UserMod2
{
    private static string folder;
    private static bool started;

    public override void OnLoad(Harmony harmony)
    {
        string marker = Path.Combine(path, "PiProbe.run");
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
            __instance.StartCoroutine(CheckMenu(__instance));
        }
    }

    private static IEnumerator CheckMenu(MainMenu main)
    {
        for (int i = 0; i < 45; i++) yield return null;
        var checks = Edit(main);
        while (true)
        {
            try
            {
                if (!checks.MoveNext())
                {
                    LoadScreen.DoLoad(Path.Combine(folder, "input.sav"));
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

    private static Button OptionsButton(ModsScreen menu, string id)
    {
        var rows = Traverse.Create(menu).Field("displayedMods").GetValue<IEnumerable>();
        foreach (object row in rows)
        {
            var item = Traverse.Create(row);
            int index = item.Field("mod_index").GetValue<int>();
            if (Global.Instance.modManager.mods[index].staticID != id) continue;
            return item.Field("rect_transform").GetValue<RectTransform>().GetComponentsInChildren<Button>(true)
                .Single(button => button.name == "OvoniOptions");
        }
        throw new InvalidOperationException("Missing mod row");
    }

    private static bool Workshop => File.Exists(Path.Combine(folder, "workshop"));
    private static bool Enabled => !File.Exists(Path.Combine(folder, "defaults"));
    private static bool Standalone => File.Exists(Path.Combine(folder, "standalone"));

    private static IEnumerator Edit(MainMenu main)
    {
        Traverse.Create(main).Method("Mods").GetValue();
        yield return null;
        var menu = Object.FindFirstObjectByType<ModsScreen>();
        Transform Open(string id)
        {
            OptionsButton(menu, id).onClick.Invoke();
            return menu.transform.parent.Find("OvoniDialog/Panel");
        }
        if (!Standalone)
        {
            Transform other = Open("OvoniBetterWires");
            Require(other.GetComponentsInChildren<TMP_InputField>(true).Length == 0 &&
                other.GetComponentsInChildren<TextMeshProUGUI>().Any(t => t.text.Contains("PiTweak")), "Disabled wire page");
            other.Find("Cancel").GetComponent<Button>().onClick.Invoke();
            yield return null;
        }
        Transform panel = Open("OvoniPiTweak");
        void Click(string path) => panel.Find(path).GetComponent<Button>().onClick.Invoke();
        yield return null;
        Require(panel.Find("Tab9") != null, "All option pages");
        Click("Tab9");
        yield return null;
        foreach (string toggle in new[] { "KeepPackage", "PickPackage", "Reroll", "Shuffle" })
            Require(panel.Find("Page9/" + toggle + "/Toggle").GetComponent<Button>().IsInteractable() != Workshop,
                "Printing controls " + toggle + (Workshop ? " delegated" : " enabled"));
        Click("Reset");
        Click("Tab2");
        Click("Page2/Custom/Toggle");
        var field = panel.Find("Page3/WireWatts/Value").GetComponent<TMP_InputField>();
        Click("Tab3");
        yield return null;
        Require(field.IsInteractable() && field.text == "100000", "Custom ratings enabled");
        Click("Tab2");
        Click("Page2/Unlimited/Toggle");
        Click("Tab3");
        yield return null;
        Require(!field.IsInteractable(), "Unlimited locks inputs");
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "options.png"));
        yield return new WaitForSecondsRealtime(0.3f);
        Click("Cancel");
        yield return null;
        menu.Deactivate();
        yield return null;
    }

    [HarmonyPatch(typeof(Game), "OnSpawn")]
    private static class Map
    {
        private static void Postfix(Game __instance)
        {
            __instance.OnSpawnComplete += () => __instance.StartCoroutine(CheckMap());
        }
    }

    private static IEnumerator CheckMap()
    {
        SpeedControlScreen.Instance.Pause(false);
        yield return new WaitForSecondsRealtime(3f);
        var checks = Check();
        while (true)
        {
            try
            {
                if (!checks.MoveNext()) { Log("PASS"); break; }
            }
            catch (Exception e) { Log(e.ToString()); break; }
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
            var go = def.Build(cell, Orientation.Neutral, null, def.DefaultElements(), 295f, false);
            go.SetActive(true);
            Log($"Built {id} at {cell}");
            return go;
        }
        throw new Exception("No space for " + id);
    }

    private static IEnumerator Check()
    {
        foreach (var notice in UnityEngine.Object.FindObjectsByType<ConfirmDialogScreen>(FindObjectsSortMode.None))
        {
            var ui = Traverse.Create(notice);
            string title = ui.Field("titleText").GetValue<LocText>().text;
            if (!ui.Field("cancelButton").GetValue<GameObject>().activeSelf &&
                !ui.Field("configurableButton").GetValue<GameObject>().activeSelf &&
                (title == STRINGS.UI.FRONTEND.MOD_DIALOGS.MOD_EVENTS.TITLE.ToString() ||
                 title == STRINGS.UI.FRONTEND.MOD_DIALOGS.SAVE_GAME_MODS_DIFFER.TITLE.ToString() ||
                 ui.Field("popupMessage").GetValue<LocText>().text.Contains("Ovoni")))
                notice.Deactivate();
        }
        var pad = Components.Telepads.Items.FirstOrDefault();
        Log("Telepad " + (pad != null) + ", live Duplicants " + Components.LiveMinionIdentities.Items.Count);
        if (File.Exists(Path.Combine(folder, "reload")))
        {
            var history = SaveGame.Instance.GetComponent("PackageHistory");
            Require(history != null && Traverse.Create(history).Field("id").GetValue<string>() == "Algae",
                "Package history restored from save");
            Require(Immigration.Instance.RandomCarePackage().id == "Algae", "Restored package offered");
            yield break;
        }
        if (!Components.LiveMinionIdentities.Items.Any())
        {
            var stats = new MinionStartingStats(GameTags.Minions.Models.Standard, false, isDebugMinion: true);
            stats.Deliver(pad != null ? pad.transform.position : Grid.CellToPos(Grid.CellCount / 2 + Grid.WidthInCells / 2));
            yield return new WaitForSecondsRealtime(1f);
        }
        var dupe = Components.LiveMinionIdentities.Items.First();
        var calories = Db.Get().Amounts.Calories.Lookup(dupe);
        if (calories != null)
        {
            float previous = calories.value;
            calories.SetValue(previous - 10);
            Require((calories.value == previous) == Enabled, "Hunger lock");
        }
        float rating = Wire.GetMaxWattageAsFloat(Wire.WattageRating.Max1000);
        Require(rating == (!Enabled ? 1000 : Standalone ? 1000000000 : 43210), "Wire rating " + rating);
        var network = new ElectricalUtilityNetwork();
        network.AddItem(Assets.GetBuildingDef(WireConfig.ID).BuildingComplete.GetComponent<Wire>());
        var groups = new List<WireUtilityNetworkLink>[(int)Wire.WattageRating.NumRatings];
        groups[(int)Wire.WattageRating.Max1000] = new List<WireUtilityNetworkLink>
        {
            Assets.GetBuildingDef(WireBridgeConfig.ID).BuildingComplete.GetComponent<WireUtilityNetworkLink>()
        };
        Require(network.GetMaxSafeWattage(groups) == (Enabled && !Standalone ? 12345 : rating), "Bridge limit");
        var water = ElementLoader.FindElementByHash(SimHashes.Water);
        Require((water.lowTemp == 0 && water.highTemp == 10000) == Enabled, "Water transitions");
        Require((dupe.GetComponent<MinionResume>().AvailableSkillpoints >= 999) == Enabled, "Skill points");
        foreach (string id in new[] { "steam", "hot_water", "methane", "big_volcano" })
        {
            var config = new GeyserConfigurator.GeyserInstanceConfiguration { typeId = new HashedString(id) };
            Require((config.GetYearOffDuration() == 0f && config.GetOffDuration() == 0f) == Enabled &&
                config.GetEmitRate() > 0 && !float.IsInfinity(config.GetEmitRate()), "Vent " + id);
        }
        if (!Enabled) yield break;
        var building = Build(BatteryConfig.ID);
        yield return null;
        var battery = building.GetComponent<Battery>();
        Require(battery.capacity == 100000000f && battery.joulesLostPerSecond == 0, "Battery capacity and runoff");
        var hp = building.GetComponent<BuildingHP>();
        int before = hp.HitPoints;
        building.BoxingTrigger((int)GameHashes.DoBuildingDamage, new BuildingHP.DamageSourceInfo
        {
            damage = 1, source = STRINGS.BUILDINGS.DAMAGESOURCES.COMET
        });
        Require(hp.HitPoints == before, "Meteor protection");
        building.GetComponent<Deconstructable>().QueueDeconstruction(true);
        yield return null;
        yield return null;
        Require(building == null, "Instant deconstruction");
        var gas = Build(GourmetCookingStationConfig.ID).GetComponent<GourmetCookingStation>();
        var bin = Build(StorageLockerConfig.ID).GetComponent<Storage>();
        var tank = Build(GasReservoirConfig.ID).GetComponent<Storage>();
        yield return null;
        Require(bin.capacityKg == 1000000 && tank.capacityKg == 1000000 &&
            tank.GetComponent<ConduitConsumer>().capacityKG == tank.capacityKg, "Bin and reservoir");
        var recipe = gas.GetRecipe(MushroomWrapConfig.recipe.id);
        gas.SetRecipeQueueCount(recipe, 1);
        var ingredients = new List<GameObject>();
        foreach (var input in recipe.ingredients)
        {
            var item = Util.KInstantiate(Assets.GetPrefab(input.material), gas.transform.position);
            item.GetComponent<PrimaryElement>().Units = input.amount;
            item.SetActive(true);
            gas.inStorage.Store(item);
            ingredients.Add(item);
        }
        var op = gas.GetComponent<Operational>();
        foreach (var flag in op.Flags.Keys.ToArray()) op.SetFlag(flag, true);
        gas.Sim1000ms(1);
        Require(gas.GetAvailableFuel() >= 5 && gas.CurrentWorkingOrder == recipe &&
            gas.GetTotalSpeedModifier() < 0.001f, "Gas range and instant recipe");
        gas.CompleteWorkingOrder();
        Require(ingredients.All(i => i != null && i.GetComponent<PrimaryElement>().Mass > 0), "Preserved ingredients");
        var product = Components.Pickupables.Items.First(i => i.PrefabID() == MushroomWrapConfig.ID);
        Require(product.PrimaryElement.Units == 2 && recipe.results[0].amount == 1, "Doubled output without changing recipe");
        var rot = Db.Get().Amounts.Rot.Lookup(product);
        Require(rot != null && rot.GetDelta() == 0, "No food decay");
        var research = Research.Instance;
        var target = Db.Get().Techs.resources.First(t => !research.GetOrAdd(t).IsComplete() &&
            t.costsByResearchTypeID.Values.Any(cost => cost > 0f));
        research.SetActiveResearch(target, true);
        Require(research.GetOrAdd(target).IsComplete(), "Instant research " + target.Id);
        var world = ClusterManager.Instance.activeWorld;
        Require(world.currentSunlightIntensity == world.sunlight * 1.25f, "Fixed daylight");
        Require(Traverse.Create(Game.Instance.liquidConduitFlow).Field("MaxMass").GetValue<float>() == 10000, "Pipe capacity");
        ImmigrantScreen.InitializeImmigrantScreen(pad);
        yield return new WaitForSecondsRealtime(1f);
        var screen = ImmigrantScreen.instance;
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "offers.png"));
        yield return new WaitForSecondsRealtime(0.4f);
        var card = screen.GetComponentsInChildren<CarePackageContainer>().First();
        if (Workshop)
        {
            Require(!screen.GetComponentsInChildren<Button>(true).Any(b => b.name == "PiPick" || b.name == "PiRoll"),
                "Workshop handles printing, no duplicate controls");
            yield break;
        }
        var original = card.carePackageInstanceData;
        card.SelectDeliverable();
        card.GetComponentsInChildren<Button>().First(b => b.name == "PiRoll").onClick.Invoke();
        Require(!screen.IsSelected(original) && card.carePackageInstanceData != original, "Single package reroll and deselection");
        card.GetComponentsInChildren<Button>().First(b => b.name == "PiPick").onClick.Invoke();
        yield return new WaitForSecondsRealtime(0.5f);
        var panel = screen.transform.Find("PiPackages/Panel");
        Require(panel != null, "Package picker");
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "picker.png"));
        yield return new WaitForSecondsRealtime(0.4f);
        var search = panel.GetComponentInChildren<TMP_InputField>();
        search.text = "no_matching_item_xyz";
        Require(!panel.Find("Package0").gameObject.activeSelf, "Empty result");
        search.text = "Algae";
        panel.Find("Package0").GetComponent<Button>().onClick.Invoke();
        Require(card.Info != null, "Selected package " + card.Info.id);
        card.SelectDeliverable();
        var printed = card.Info;
        Traverse.Create(screen).Method("OnProceed").GetValue();
        yield return new WaitForSecondsRealtime(0.5f);
        SaveLoader.Instance.Save(Path.Combine(folder, "printed.sav"), false, false);
        yield return new WaitForSecondsRealtime(1f);
        ImmigrantScreen.InitializeImmigrantScreen(pad);
        yield return new WaitForSecondsRealtime(0.5f);
        Require(screen.GetComponentsInChildren<CarePackageContainer>().Any(c => c.Info.id == printed.id),
            "Last printed package offered again");
        var previousCard = screen.GetComponentsInChildren<CarePackageContainer>().First();
        Traverse.Create(screen).Method("OnRejectAll").GetValue();
        yield return new WaitForSecondsRealtime(0.5f);
        Require(screen.GetComponentsInChildren<CarePackageContainer>().All(c => c != previousCard) && screen.GetComponentsInChildren<CarePackageContainer>().Any(), "Reroll");
    }
}
