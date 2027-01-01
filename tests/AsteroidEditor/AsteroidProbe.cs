using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using Klei;
using Klei.CustomSettings;
using ProcGen;
using ProcGenGame;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Path = System.IO.Path;
using static Klei.CustomSettings.CustomMixingSettingsConfigs;

public sealed class AsteroidProbe : KMod.UserMod2
{
    private static string folder;
    private static ColonyDestinationSelectScreen screen;
    private static ColonyDestinationAsteroidBeltData cluster;
    private static readonly string[] Fragments = { "MixingCeresAsteroid", "MixingPrehistoricAsteroid", "MixingAquaticAsteroid" };

    public override void OnLoad(Harmony harmony)
    {
        string marker = Path.Combine(path, "AsteroidProbe.run");
        if (!File.Exists(marker)) return;
        folder = File.ReadAllText(marker).Trim();
        File.Delete(marker);
        File.WriteAllText(Path.Combine(folder, "process.txt"), System.Diagnostics.Process.GetCurrentProcess().Id.ToString());
        base.OnLoad(harmony);
    }

    private static void Log(string message) => File.AppendAllText(Path.Combine(folder, "result.log"), message + "\n");

    private static void Check(bool success, string message)
    {
        if (!success) throw new Exception(message);
        Log(message);
    }

    [HarmonyPatch(typeof(WorldGen), nameof(WorldGen.WORLDGEN_SAVE_FILENAME), MethodType.Getter)]
    private static class Output
    {
        private static void Postfix(ref string __result) => __result = Path.Combine(folder, "test.worldgen");
    }

    [HarmonyPatch(typeof(MainMenu), "OnSpawn")]
    private static class Menu
    {
        private static void Postfix(MainMenu __instance) => __instance.StartCoroutine(Run(__instance));
    }

    [HarmonyPatch(typeof(AsteroidDescriptorPanel), nameof(AsteroidDescriptorPanel.RefreshAsteroidLines))]
    private static class Preview
    {
        private static void Postfix(ColonyDestinationAsteroidBeltData __0) => cluster = __0;
    }

    private static IEnumerator Run(MainMenu menu)
    {
        var steps = Test(menu);
        while (true)
        {
            try { if (!steps.MoveNext()) break; }
            catch (Exception error) { Log(error.ToString()); break; }
            yield return steps.Current;
        }
        App.Quit();
    }

    private static void Click(string name, string row = null)
    {
        var button = screen.transform.parent.GetComponentsInChildren<Button>().Single(b => b.name == name &&
            (row == null || b.transform.parent.name.EndsWith(row, StringComparison.Ordinal)));
        if (!button.IsInteractable()) throw new Exception("Disabled: " + name);
        button.onClick.Invoke();
    }

    private static TMP_InputField Total() => screen.transform.parent.GetComponentsInChildren<TMP_InputField>().Single(f => f.name == "Total");

    private static IEnumerator Test(MainMenu menu)
    {
        for (int i = 0; i < 45; i++) yield return null;
        var settings = CustomGameSettings.Instance;
        settings.LoadClusters();
        settings.SetSurvivalDefaults();
        DestinationSelectPanel.ChosenClusterCategorySetting = (int)ClusterLayout.ClusterCategory.SpacedOutStyle;
        settings.SetQualitySetting(CustomGameSettingConfigs.ClusterLayout, "expansion1::clusters/SandstoneStartCluster");
        foreach (var config in new[] { DLC2Mixing, DLC4Mixing, DLC5Mixing }) settings.SetMixingSetting(config, "Enabled");
        foreach (var config in new[] { CeresAsteroidMixing, PrehistoricAsteroidMixing, AquaticAsteroidMixing })
            settings.SetMixingSetting(config, WorldMixingSettingConfig.GuaranteeMixingLevelId);
        Log("Creating destination screen");
        var prefab = menu.GetComponent<NewGameFlow>().newGameFlowScreens.OfType<ColonyDestinationSelectScreen>().First();
        screen = Util.KInstantiateUI<ColonyDestinationSelectScreen>(prefab.gameObject, menu.transform.parent.gameObject, true);
        if (!screen.IsActive() && !screen.activateOnSpawn) screen.Activate();
        for (int i = 0; i < 20; i++) yield return null;
        settings.SetQualitySetting(CustomGameSettingConfigs.WorldgenSeed, "51435592");
        for (int i = 0; i < 5; i++) yield return null;
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "destination.png"));
        yield return null;
        var source = settings.GetCurrentClusterLayout();
        var originals = source.worldPlacements.Select(p => p.world).ToArray();
        int expected = originals.Length + Fragments.Length;
        Log(string.Join(", ", cluster.Layout.worldPlacements.Select(p => p.world)));
        Check(cluster.Layout.worldPlacements.Take(originals.Length).Select(p => p.world).SequenceEqual(originals), "Original planets retained");
        Check(Fragments.All(id => cluster.worlds.Any(w => w.filePath.EndsWith(id))), "All three DLC fragments added");
        screen.RefreshRowsAndDescriptions();
        Click("OvoniAsteroids");
        for (int i = 0; i < 10; i++) yield return null;
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "editor.png"));
        yield return null;
        Check(int.Parse(Total().text) == expected, "Repeated refresh stable");
        var search = screen.transform.parent.GetComponentsInChildren<TMP_InputField>().Single(f => f.name == "Search");
        search.text = "TundraMoonlet";
        Check(screen.transform.parent.GetComponentsInChildren<Button>().Count(b => b.name == "Add") == 1, "Search filtered");
        search.text = "";
        Total().onEndEdit.Invoke("999");
        Check(Total().text == "255", "World ID bound enforced");
        Total().onEndEdit.Invoke("1");
        Check(Total().text == "1", "Home retained");
        Total().onEndEdit.Invoke("28");
        Check(Total().text == "28", "Total increased");
        Click("Reset");
        Check(int.Parse(Total().text) == expected, "Defaults restored");
        Click("Remove", "MarshyMoonlet");
        Click("Add", "TundraMoonlet");
        Click("Add", "TundraMoonlet");
        Click("Apply");
        for (int i = 0; i < 8; i++) yield return null;
        var worlds = cluster.worlds;
        var tundra = worlds.Where(w => w.filePath.EndsWith("TundraMoonlet")).ToList();
        Check(tundra.Distinct().Count() == 3 && !worlds.Any(w => w.filePath.EndsWith("MarshyMoonlet")), "Removed and duplicated worlds");
        var wgsm = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "WGSM");
        if (wgsm != null)
        {
            const string prefix = "Ony.OxygenNotIncluded.WGSM.";
            int gears = screen.GetComponentsInChildren<Transform>(true).Count(t => t.name == "settings-icon");
            Check(gears == expected + 1, $"WGSM gears after applying edits: {gears}");
            var seed = wgsm.GetType(prefix + "World_Extensions").GetMethod("GetWorldSeed");
            foreach (var world in tundra.Concat(worlds.Where(w => w.filePath.Contains("Mixing"))))
                Check((int)seed.Invoke(null, new object[] { world, cluster }) == cluster.seed + worlds.IndexOf(world) + 1,
                    "WGSM seed " + world.filePath);
            var set = wgsm.GetType(prefix + "TraitsCache").GetMethod("Set");
            var firstTraits = cluster.GetWorldTraits(tundra[0]);
            set.Invoke(null, new object[] { cluster.seed + worlds.IndexOf(tundra[1]) + 1, tundra[1], new List<WorldTrait>() });
            Check(cluster.GetWorldTraits(tundra[1]).Count == 0, "WGSM selection in preview");
            Check(firstTraits.Count > 0 && firstTraits.SequenceEqual(cluster.GetWorldTraits(tundra[0])), "Sibling traits preserved");
        }
        var generated = new Cluster(source.filePath, cluster.seed, new List<string>(), true, false);
        Check(generated.worlds.Select(w => w.Settings.world.filePath).SequenceEqual(cluster.Layout.worldPlacements.Select(p => p.world)), "Generation matches preview");
        if (wgsm != null) Check(generated.worlds[worlds.IndexOf(tundra[1]) + 1].Settings.GetWorldTraitIDs().Length == 0, "WGSM traits in generation");
        Click("OvoniAsteroids");
        yield return null;
        Click("Reset");
        Click("Cancel");
        yield return null;
        Check(cluster.Layout.worldPlacements.Count == expected + 1, "Cancel preserved applied edits");
        Check(source.worldPlacements.Select(p => p.world).SequenceEqual(originals), "YAML cache intact");
        Check(WorldGen.WORLDGEN_SAVE_FILENAME == Path.Combine(folder, "test.worldgen"), "Output redirected");
        int worldSeed = cluster.seed;
        generated.Generate((key, percent, stage) => true, error => Log(error.errorDesc + " " + error.exception),
            worldSeed, worldSeed, worldSeed, worldSeed);
        while (!generated.HasGenerationStopped) yield return null;
        generated.Join();
        Check(generated.Status == Cluster.WorldGenStatus.Complete, "Terrain generation completed");
        var reader = new FastReader(File.ReadAllBytes(WorldGen.WORLDGEN_SAVE_FILENAME));
        var restored = Cluster.Load(reader);
        var simulations = new List<SimSaveFileStructure>();
        restored.LoadClusterSim(simulations, reader);
        Check(restored.worlds.Count == expected + 1 && simulations.Count == restored.worlds.Count, "All simulations reloaded");
        Check(restored.worlds.Select(w => w.GetClusterLocation()).Distinct().Count() == expected + 1, "Unique starmap locations");
        Check(restored.poiPlacements.Count == generated.clusterLayout.poiPlacements.Sum(p => p.numToSpawn), "Space POIs preserved");
        Check(restored.worlds.Select(w => w.Settings.world.filePath).SequenceEqual(generated.worlds.Select(w => w.Settings.world.filePath)),
            "World types preserved on reload");
        if (wgsm != null)
            Check(restored.worlds[worlds.IndexOf(tundra[1]) + 1].Settings.GetWorldTraitIDs().Length == 0, "WGSM selection reloaded");
        Click("OvoniAsteroids");
        yield return null;
        Total().onEndEdit.Invoke("1");
        Click("Apply");
        yield return null;
        Check(cluster.worlds.Count == 0 && cluster.Layout.GetStartWorld() == originals[0], "Home-only preview");
        Click("OvoniAsteroids");
        yield return null;
        Click("Reset");
        Click("Apply");
        yield return null;
        foreach (var config in new[] { CeresAsteroidMixing, PrehistoricAsteroidMixing, AquaticAsteroidMixing })
            settings.SetMixingSetting(config, "Disabled");
        Check(cluster.Layout.worldPlacements.Select(p => p.world).SequenceEqual(originals), "Mixing off restores original cluster");
        foreach (var config in new[] { CeresAsteroidMixing, PrehistoricAsteroidMixing, AquaticAsteroidMixing })
            settings.SetMixingSetting(config, WorldMixingSettingConfig.GuaranteeMixingLevelId);
        Check(cluster.Layout.worldPlacements.Count == expected, "Mixing on restores fragments");
        Click("OvoniAsteroids");
        yield return null;
        Total().onEndEdit.Invoke("28");
        Click("Apply");
        yield return null;
        var large = new Cluster(source.filePath, cluster.seed, new List<string>(), true, false);
        Check(large.worlds.Count == 28 && large.numRings > source.numRings && large.AssignClusterLocations() &&
            large.worlds.Select(w => w.GetClusterLocation()).Distinct().Count() == 28, "Expanded starmap for 28 worlds");
        Check(large.poiPlacements.Count == large.clusterLayout.poiPlacements.Sum(p => p.numToSpawn), "Space POIs on expanded map");
        Log("PASS");
    }
}
