using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class WireProbe : KMod.UserMod2
{
    private static string folder;
    private static bool started;

    public override void OnLoad(Harmony harmony)
    {
        string marker = Path.Combine(path, "WireProbe.run");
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

    private static Button OptionsButton(ModsScreen menu)
    {
        var rows = Traverse.Create(menu).Field("displayedMods").GetValue<IEnumerable>();
        foreach (object row in rows)
        {
            var item = Traverse.Create(row);
            int index = item.Field("mod_index").GetValue<int>();
            if (Global.Instance.modManager.mods[index].staticID != "OvoniBetterWires") continue;
            return item.Field("rect_transform").GetValue<RectTransform>().GetComponentsInChildren<Button>(true)
                .Single(button => button.name == "OvoniOptions");
        }
        throw new InvalidOperationException("Missing Better Wires row");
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
        TMP_InputField Field(string name) => panel.Find(name + "/Value").GetComponent<TMP_InputField>();
        void Click(string name) => panel.Find(name).GetComponent<Button>().onClick.Invoke();
        int Dialogs() => Object.FindObjectsByType<ConfirmDialogScreen>(FindObjectsSortMode.None).Length;
        int dialogs = Dialogs();
        string tooltip = panel.Find("WireWatts").GetComponent<ToolTip>().GetMultiString(0);
        Require(tooltip.Contains("保存后立即生效") || tooltip.Contains("as soon as you save"), "Tooltip " + tooltip);
        var network = new ElectricalUtilityNetwork();
        var def = Assets.GetBuildingDef(WireConfig.ID);
        network.AddItem(def.BuildingComplete.GetComponent<Wire>());
        var bridges = new List<WireUtilityNetworkLink>[(int)Wire.WattageRating.NumRatings];
        bridges[(int)Wire.WattageRating.Max1000] = new List<WireUtilityNetworkLink>
        {
            Assets.GetBuildingDef(WireBridgeConfig.ID).BuildingComplete.GetComponent<WireUtilityNetworkLink>()
        };
        Click("Reset");
        Click("Save");
        yield return null;
        Require(Dialogs() == dialogs && network.GetMaxSafeWattage(bridges) == 100000, "Saved defaults");
        panel = Open();
        Field("WireWatts").text = "499";
        Click("Save");
        Require(panel.gameObject.activeInHierarchy && Wire.GetMaxWattageAsFloat(Wire.WattageRating.Max1000) == 100000,
            "Rejected input below minimum");
        Field("WireWatts").text = "1000000";
        Field("WireBridgeWatts").text = "500";
        Field("ConductiveWatts").text = "10000";
        Field("ConductiveBridgeWatts").text = "1000";
        Field("InsulatedWatts").text = "20000";
        Field("InsulatedBridgeWatts").text = "2000";
        Field("HeavyWatts").text = "30000";
        Field("HeavyPlateWatts").text = "3000";
        Field("HeavyConductiveWatts").text = "40000";
        Field("HeavyConductivePlateWatts").text = "4000";
        Click("Save");
        Require(Wire.GetMaxWattageAsFloat(Wire.WattageRating.Max1000) == 1000000 &&
            network.GetMaxSafeWattage(bridges) == 500, "Existing network uses saved limits immediately");
        network.UpdateOverloadTime(1f, 600f, bridges);
        Require(Traverse.Create(network).Field("timeOverloaded").GetValue<float>() > 0, "Overload at 600 W");
        yield return null;
        Require(Dialogs() == dialogs, "No restart prompt");
        panel = Open();
        Require(Field("WireWatts").text == "1000000" && Field("WireBridgeWatts").text == "500", "Reopened values");
        Click("Reset");
        Click("Cancel");
        yield return null;
        Require(network.GetMaxSafeWattage(bridges) == 500, "Cancelled reset keeps saved limits");
        panel = Open();
        Field("WireBridgeWatts").text = "800";
        Click("Save");
        network.UpdateOverloadTime(2f, 600f, bridges);
        Require(network.GetMaxSafeWattage(bridges) == 800 && Traverse.Create(network).Field("timeOverloaded").GetValue<float>() == 0,
            "Raising the bridge limit clears overload at 600 W");
        CheckLimits();
        menu.Deactivate();
        yield return null;
    }

    private static void CheckLimits()
    {
        CheckPair(WireConfig.ID, WireBridgeConfig.ID, 1000000, 800);
        CheckPair(WireRefinedConfig.ID, WireRefinedBridgeConfig.ID, 10000, 1000);
        CheckPair(WireRubberConfig.ID, WireRubberBridgeConfig.ID, 20000, 2000);
        CheckPair(WireHighWattageConfig.ID, WireBridgeHighWattageConfig.ID, 30000, 3000);
        CheckPair(WireRefinedHighWattageConfig.ID, WireRefinedBridgeHighWattageConfig.ID, 40000, 4000);
    }

    private static void CheckPair(string wireId, string bridgeId, int wireWatts, int bridgeWatts)
    {
        var def = Assets.GetBuildingDef(wireId);
        var network = new ElectricalUtilityNetwork();
        network.AddItem(def.BuildingComplete.GetComponent<Wire>());
        var groups = new List<WireUtilityNetworkLink>[(int)Wire.WattageRating.NumRatings];
        string expected = string.Format(STRINGS.UI.BUILDINGEFFECTS.MAX_WATTAGE, GameUtil.GetFormattedWattage(wireWatts));
        Require(def.EffectDescription.Any(effect => effect.text == expected) && network.GetMaxSafeWattage(groups) == wireWatts,
            wireId + " " + expected);
        var bridge = Assets.GetBuildingDef(bridgeId).BuildingComplete.GetComponent<WireUtilityNetworkLink>();
        groups[(int)bridge.maxWattageRating] = new List<WireUtilityNetworkLink> { bridge };
        Require(network.GetMaxSafeWattage(groups) == bridgeWatts, bridgeId + " " + bridgeWatts);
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
        yield return new WaitForSecondsRealtime(2f);
        try
        {
            CheckLimits();
            Require(Wire.GetMaxWattageAsFloat(Wire.WattageRating.Max50000) == 40000, "New limit after loading save");
            var sensor = Util.KInstantiate(Assets.GetBuildingDef(LogicWattageSensorConfig.ID).BuildingComplete)
                .GetComponent<LogicWattageSensor>();
            Require(sensor.RangeMax == 60000 && sensor.GetRangeMaxInputField() == 60000 &&
                sensor.GetRanges.Last().peakValue == 60000, "Sensor range " + sensor.RangeMax);
            Log("PASS");
        }
        catch (Exception e) { Log(e.ToString()); }
        App.Quit();
    }
}
