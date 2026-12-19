using System;
using System.Collections;
using System.IO;
using System.Linq;
using HarmonyLib;
using Ovoni.Mods.CameraZoom;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class ZoomProbe : KMod.UserMod2
{
    private static string folder;
    private static bool started;

    public override void OnLoad(Harmony harmony)
    {
        string marker = Path.Combine(path, "ZoomProbe.run");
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
            if (Global.Instance.modManager.mods[index].staticID != "OvoniCameraZoom") continue;
            return item.Field("rect_transform").GetValue<RectTransform>().GetComponentsInChildren<Button>(true)
                .Single(button => button.name == "OvoniOptions");
        }
        throw new InvalidOperationException("Missing Camera Zoom row");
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
        const string near = nameof(ZoomOptions.MaxZoomPercent);
        const string far = nameof(ZoomOptions.MinZoomPercent);
        foreach (string key in new[] { near, far })
        {
            var label = panel.Find(key + "/Label").GetComponent<TextMeshProUGUI>();
            string tip = panel.Find(key).GetComponent<ToolTip>().GetMultiString(0);
            Require(label.text.Contains("%") && !label.isTextOverflowing && tip.Contains("100%") &&
                !tip.Contains("{"), label.text + " " + tip);
        }
        Click("Reset");
        Require(Field(near).text == "2000" && Field(far).text == "0", "Defaults 2000 / auto");
        Field(near).text = "10001";
        Click("Save");
        Require(panel.gameObject.activeInHierarchy, "Rejected invalid maximum");
        panel.Find(near + "/Slider").GetComponent<Slider>().value = 500;
        Require(Field(near).text == "500", "Slider updates maximum");
        Field(far).text = "101";
        Click("Save");
        Require(panel.gameObject.activeInHierarchy, "Rejected invalid minimum");
        Field(far).text = "20";
        Click("Save");
        yield return null;
        panel = Open();
        Require(Field(near).text == "500" && Field(far).text == "20", "Reopened 500 / 20");
        Click("Reset");
        Click("Cancel");
        yield return null;
        panel = Open();
        Require(Field(far).text == "20", "Cancelled reset");
        Click("Reset");
        Click("Save");
        yield return null;
        Require(ZoomOptions.Instance.MaxZoomPercent == 2000 && ZoomOptions.Instance.MinZoomPercent == 0,
            "Restored defaults");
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

    // Allow synthetic zoom events while the game runs in the background.
    private static bool sending;

    [HarmonyPatch(typeof(CameraController), nameof(CameraController.IsMouseOverGameWindow), MethodType.Getter)]
    private static class MouseOver
    {
        private static void Postfix(ref bool __result)
        {
            if (sending) __result = true;
        }
    }

    private static void Zoom(CameraController camera, Action action, float expected)
    {
        sending = true;
        try
        {
            for (int i = 0; i < 150; i++)
            {
                float old = camera.targetOrthographicSize;
                var e = new KButtonEvent(null, InputEventType.KeyDown, action);
                camera.OnKeyDown(e);
                if (!e.Consumed) throw new InvalidOperationException("Unconsumed " + action);
                if (old == camera.targetOrthographicSize) break;
            }
        }
        finally { sending = false; }
        float actual = camera.targetOrthographicSize;
        Require(Mathf.Approximately(actual, expected), $"{action} target {actual}, expected {expected}");
    }

    private static IEnumerator WaitForZoom(CameraController camera, float target)
    {
        float deadline = Time.realtimeSinceStartup + 5f;
        while (Mathf.Abs(camera.OrthographicSize - target) > target * 0.001f && Time.realtimeSinceStartup < deadline)
            yield return null;
    }

    private static IEnumerator CheckMap()
    {
        CameraController camera = CameraController.Instance;
        Require(!camera.FreeCameraEnabled && !camera.DisableUserCameraControl, "Normal camera");
        camera.GetWorldCamera(out Vector2I offset, out Vector2I size);
        Log($"World {size.x} x {size.y}, aspect {camera.baseCamera.aspect}");
        Zoom(camera, Action.ZoomIn, 1f);
        yield return WaitForZoom(camera, 1f);
        Require(Mathf.Abs(camera.OrthographicSize - 1f) < 0.01f, $"Close-up {camera.OrthographicSize}");

        camera.SetMaxOrthographicSize(20f);
        float fit = Mathf.Max(20f, Mathf.Max(size.y, size.x / camera.baseCamera.aspect) * 0.6f);
        Zoom(camera, Action.ZoomOut, fit);
        yield return WaitForZoom(camera, fit);
        Require(Mathf.Abs(camera.OrthographicSize - fit) < fit * 0.002f, $"Overview {camera.OrthographicSize}");
        foreach (int x in new[] { offset.x, offset.x + size.x })
        foreach (int y in new[] { offset.y, offset.y + size.y })
        {
            Vector3 p = camera.baseCamera.WorldToViewportPoint(new Vector3(x, y));
            Require(p.x >= 0 && p.x <= 1 && p.y >= 0 && p.y <= 1 && p.z > 0, $"Corner {x}, {y} at {p}");
        }

        // Reapply the load-time limits with custom and out-of-range config values.
        var settings = ZoomOptions.Instance;
        foreach (var (max, min, close, far) in new[] { (500, 20, 4f, 100f), (0, 101, 10f, 20f),
            (10001, 1, 0.2f, 2000f) })
        {
            settings.MaxZoomPercent = max;
            settings.MinZoomPercent = min;
            Traverse.Create(camera).Method("Restore").GetValue();
            var center = new Vector3(offset.x + size.x / 2, offset.y + size.y / 2);
            camera.SetTargetPosForWorldChange(center, far * 2, false);
            Require(Mathf.Approximately(camera.targetOrthographicSize, far), "World change clamps far zoom");
            camera.SetTargetPosForWorldChange(center, close / 2, false);
            Require(Mathf.Approximately(camera.targetOrthographicSize, close), "World change clamps near zoom");
            camera.SnapTo(center, 20f);
            Zoom(camera, Action.ZoomIn, close);
            yield return WaitForZoom(camera, close);
            Require(Mathf.Abs(camera.OrthographicSize - close) < close * 0.002f, $"Near {camera.OrthographicSize}");
            Zoom(camera, Action.ZoomOut, far);
            Require(!camera.isTargetPosSet, "Fixed zoom keeps cursor anchoring");
            yield return WaitForZoom(camera, far);
            Require(Mathf.Abs(camera.OrthographicSize - far) < far * 0.002f, $"Far {camera.OrthographicSize}");
        }
        settings.MinZoomPercent = -1;
        Require(settings.MinZoomPercent == 0, "Negative minimum falls back to auto");
    }
}
