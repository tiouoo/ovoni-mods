using System;
using System.Collections;
using System.IO;
using System.Linq;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class MopProbe : KMod.UserMod2
{
    private static string folder;
    private static bool started;

    public override void OnLoad(Harmony harmony)
    {
        string marker = Path.Combine(path, "MopProbe.run");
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
            if (Global.Instance.modManager.mods[index].staticID != "OvoniUnlimitedMop") continue;
            return item.Field("rect_transform").GetValue<RectTransform>().GetComponentsInChildren<Button>(true)
                .Single(button => button.name == "OvoniOptions");
        }
        throw new InvalidOperationException("Missing Unlimited Mop row");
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
        TMP_InputField Field(string key) => panel.Find(key + "/Value").GetComponent<TMP_InputField>();
        void Click(string key) => panel.Find(key).GetComponent<Button>().onClick.Invoke();
        yield return null;
        foreach (string key in new[] { "AmountKg", "LimitKg" })
        {
            var label = panel.Find(key + "/Label").GetComponent<TextMeshProUGUI>();
            string tip = panel.Find(key).GetComponent<ToolTip>().GetMultiString(0);
            Require(label.text.Contains("kg") && label.text.Contains("0 =") && !label.isTextOverflowing &&
                tip.Length > 10 && !tip.Contains("{"), label.text + " " + tip);
        }
        Click("Reset");
        Require(Field("AmountKg").text == "20" && Field("LimitKg").text == "0", "Defaults 20 / 0");
        Field("AmountKg").text = "10001";
        Click("Save");
        Require(panel.gameObject.activeInHierarchy, "Rejected out-of-range amount");
        panel.Find("AmountKg/Slider").GetComponent<Slider>().value = 37;
        Require(Field("AmountKg").text == "37", "Slider updates amount");
        Field("LimitKg").text = "150";
        Click("Save");
        yield return null;
        panel = Open();
        Require(Field("AmountKg").text == "37" && Field("LimitKg").text == "150" &&
            MopTool.maxMopAmt == 150f, "Reopened 37 / 150 and applied limit");
        Click("Reset");
        Click("Cancel");
        yield return null;
        panel = Open();
        Require(Field("LimitKg").text == "150", "Cancelled reset");
        Click("Reset");
        Field("AmountKg").text = "0";
        Click("Save");
        yield return null;
        panel = Open();
        Require(Field("AmountKg").text == "0" && Field("LimitKg").text == "0", "Whole cell saved");
        Click("Reset");
        Click("Save");
        yield return null;
        Require(MopTool.maxMopAmt == float.MaxValue, "Restored unlimited default");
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

    // Carve sealed test cells in natural rock in the disposable save.
    private static int FindRock()
    {
        for (int cell = 0; cell < Grid.CellCount; cell++)
        {
            if (!Grid.IsCellOffsetValid(cell, -2, -1) || !Grid.IsCellOffsetValid(cell, 5, 2))
                continue;
            bool ok = true;
            for (int y = -1; ok && y <= 2; y++)
            for (int x = -2; x <= 5; x++)
            {
                int c = Grid.OffsetCell(cell, x, y);
                if (!Grid.IsValidCellInWorld(c, ClusterManager.Instance.activeWorldId) ||
                    !Grid.Solid[c] || Grid.Element[c].id == SimHashes.Unobtanium ||
                    Grid.Temperature[c] < 280 || Grid.Temperature[c] > 340 ||
                    Grid.Objects[c, (int)ObjectLayer.FoundationTile] != null)
                {
                    ok = false;
                    break;
                }
            }
            if (ok) return cell;
        }
        throw new InvalidOperationException("Need 8 x 4 rock");
    }

    private static GameObject Drag(int cell)
    {
        Traverse.Create(MopTool.Instance).Method("OnDragTool", cell, 0).GetValue();
        return Grid.Objects[cell, (int)ObjectLayer.MopPlacer];
    }

    private static IEnumerator CheckMap()
    {
        var speed = SpeedControlScreen.Instance;
        speed.SetSpeed(0);
        if (speed.IsPaused) speed.Unpause(false);
        Require(!DebugHandler.InstantBuildMode && MopTool.Instance != null, "Normal mop tool");
        var options = AccessTools.TypeByName("Ovoni.Mods.UnlimitedMop.MopOptions");
        var save = AccessTools.Method(options.BaseType, "Save");
        foreach (var (amount, limit) in new[] { (20, 0), (37, 150), (0, 0) })
        {
            // Exercise the first case with the defaults saved through the menu.
            if (amount != 20)
            {
                object settings = Activator.CreateInstance(options);
                options.GetProperty("AmountKg").SetValue(settings, amount);
                options.GetProperty("LimitKg").SetValue(settings, limit);
                Require((bool)save.Invoke(null, new[] { settings }), "Saved test settings");
            }
            Require(MopTool.maxMopAmt == (limit == 0 ? float.MaxValue : limit), $"Amount {amount}, limit {limit}");
            var test = CheckSpill(amount, limit);
            while (test.MoveNext()) yield return test.Current;
        }
    }

    private static IEnumerator CheckSpill(int amount, int limit)
    {
        int c = FindRock();
        int deep = c + 4;
        int top = Grid.CellAbove(deep);
        void Put(int cell, SimHashes element, float kg) =>
            SimMessages.ReplaceElement(cell, element, CellEventLogger.Instance.SandBoxTool, kg, 295f);
        Put(c, SimHashes.Water, limit == 0 ? 800 : 150);
        Put(c + 1, SimHashes.CrudeOil, 500);
        Put(c - 1, SimHashes.DirtyWater, 7);
        Put(deep, SimHashes.Water, 1000);
        Put(top, SimHashes.Water, 500);
        yield return new WaitForSecondsRealtime(1f);
        float start = Grid.Mass[c];
        Require(start == (limit == 0 ? 800 : 150) && Grid.Mass[c + 1] == 500 && Grid.Mass[c - 1] == 7,
            $"Initial kg {start}, {Grid.Mass[c + 1]}, {Grid.Mass[c - 1]}");
        MopTool.Instance.Activate();
        yield return null;
        Require(Grid.Element[top].IsLiquid && Drag(top) == null, "No order without a solid floor");
        Require((Drag(deep) != null) == (limit == 0), $"Deep water {Grid.Mass[deep]} kg, limit {limit}");
        var placed = Drag(c);
        Require(placed != null, "Order created at " + start + " kg");
        yield return new WaitForSecondsRealtime(0.5f);
        var mop = placed.GetComponent<Moppable>();
        Require(mop != null && mop.worker == null && Traverse.Create(mop).Method("IsThereLiquid").GetValue<bool>(),
            "Task survives spawn and recognizes liquid");
        var worker = Components.LiveMinionIdentities.Items.First().GetComponent<WorkerBase>();
        Require(worker != null, "Duplicant worker found");
        mop.StartWork(worker);
        if (amount > 0)
        {
            mop.Sim200ms(0.2f);
            mop.StopWork(worker, false);
        }
        // For a complete spill, keep the worker scheduled until the sim has
        // applied consumption and the normal 200 ms update sees the dry cells.
        yield return new WaitForSecondsRealtime(0.7f);
        float expected = amount == 0 ? start : 2 * amount;
        // Water can spread into the newly emptied cell before the next frame.
        float Remaining(SimHashes id) => Enumerable.Range(c - 1, 3)
            .Where(cell => Grid.Element[cell].id == id).Sum(cell => Grid.Mass[cell]);
        float water = Remaining(SimHashes.Water);
        Require(Math.Abs(water - (start - expected)) < 0.01f, $"Water remaining {water} kg, expected {start - expected}");
        float oil = limit > 0 ? 500 : amount == 0 ? 0 : 500 - 2 * amount;
        Require(Math.Abs(Remaining(SimHashes.CrudeOil) - oil) < 0.01f && Remaining(SimHashes.DirtyWater) == 0,
            $"Oil remaining {Remaining(SimHashes.CrudeOil)} kg, expected {oil}, small spill cleared");
        float bottled = Components.Pickupables.Items.Where(p => Grid.PosToCell(p) == c)
            .Select(p => p.GetComponent<PrimaryElement>()).Where(p => p.ElementID == SimHashes.Water).Sum(p => p.Mass);
        Require(bottled == expected, $"Bottled water {bottled} kg, expected {expected}");
        if (amount == 0)
        {
            // The game schedules removal one simulation second after the cells dry.
            double before = GameClock.Instance.GetTimeAsDouble();
            float deadline = Time.realtimeSinceStartup + 10f;
            while (placed != null && GameClock.Instance.GetTimeAsDouble() - before < 3)
            {
                if (Time.realtimeSinceStartup >= deadline)
                    throw new TimeoutException("Simulation stalled while waiting for mop removal");
                if (SpeedControlScreen.Instance.IsPaused)
                {
                    Log("Resuming paused simulation in the test copy");
                    SpeedControlScreen.Instance.Unpause(false);
                }
                yield return null;
            }
            Log($"Waited {GameClock.Instance.GetTimeAsDouble() - before:F2} game seconds");
            Require(placed == null && Grid.Objects[c, (int)ObjectLayer.MopPlacer] == null,
                "Completed order removed");
        }
    }
}
