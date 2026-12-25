using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using Ovoni.Options;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class OptionsProbe : KMod.UserMod2
{
    private static string folder;
    private static OptionsProbe probe;
    private static bool started;

    public override void OnLoad(Harmony harmony)
    {
        string marker = Path.Combine(path, "OptionsProbe.run");
        if (!File.Exists(marker)) return;
        folder = File.ReadAllText(marker).Trim();
        File.Delete(marker);
        if (!File.Exists(Path.Combine(folder, "input.sav"))) return;
        probe = this;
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
            bool restart = File.Exists(Path.Combine(folder, "restart"));
            __instance.StartCoroutine(Run(Edit(__instance, restart), !restart));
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

    private static void CheckHit(Transform target)
    {
        Canvas.ForceUpdateCanvases();
        var rect = (RectTransform)target;
        var raycaster = rect.GetComponentInParent<GraphicRaycaster>();
        var current = UnityEngine.EventSystems.EventSystem.current;
        var data = new PointerEventData(current)
        {
            position = RectTransformUtility.WorldToScreenPoint(raycaster.eventCamera, rect.TransformPoint(rect.rect.center))
        };
        var hits = new List<RaycastResult>();
        current.RaycastAll(data, hits);
        foreach (var hit in hits.Take(2))
            Log(string.Join("/", hit.gameObject.GetComponentsInParent<Transform>().Reverse().Select(t => t.name)));
        Require(hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(rect),
            "Hit test " + rect.name + " " + string.Join(",", hits.Take(3).Select(hit => hit.gameObject.name)));
    }

    private static readonly string[] Ids = { "OvoniBetterWires", "OvoniCameraZoom", "OvoniDimensionalVault",
        "OvoniGeyserCracking", "OvoniNotificationControl", "OvoniUnlimitedMop" };
    public sealed class ReloadFixture : OvoniOptions<ReloadFixture>
    {
        public bool Enabled { get; set; }
    }
    private const string LastPage = "Ovoni.Options.LastMod";
    private const string PiTweak = "OvoniPiTweak";
    private static IDictionary Registry => (IDictionary)AppDomain.CurrentDomain.GetData("Ovoni.Options.Pages.v1");
    private const string Pages = "ModDropdown/List/View/Pages/";
    private static Transform Panel => Object.FindObjectsByType<KScreen>(FindObjectsSortMode.None)
        .Single(s => s.name == "OvoniDialog" && s.IsActive()).transform.Find("Panel");

    private static void CheckSize(string page)
    {
        var panel = (RectTransform)Panel;
        var target = ((RectTransform)panel.parent).rect.size * 0.94f;
        var actual = panel.rect.size * panel.localScale.x;
        Require(Vector2.Distance(actual, target) < 1 && panel.rect.width >= 819 && panel.rect.height >= 619,
            $"{page} panel {actual} expected {target}");
        var button = (RectTransform)panel.Find("SwitchMod");
        var cancel = (RectTransform)panel.Find("Cancel");
        Require(button.anchorMin.x == 1 && cancel.anchorMin == Vector2.right, "Anchored controls");
    }

    private static void Click(string key) => Panel.Find(key).GetComponent<Button>().onClick.Invoke();
    private static TMP_InputField Field(string key) => Panel.Find(key + "/Value").GetComponent<TMP_InputField>();
    private static void Escape() => KScreenManager.Instance.OnKeyDown(new KButtonEvent(null, InputEventType.KeyDown, Action.Escape));
    private static void Switch(int index)
    {
        Click("SwitchMod");
        Click(Pages + Ids[index]);
    }

    private static IEnumerator Edit(MainMenu main, bool restart)
    {
        var column = Traverse.Create(main).Field("buttonParent").GetValue<GameObject>().transform;
        var buttons = column.Cast<Transform>().Where(t => t.GetComponent<KButton>() != null).ToArray();
        LocText Label(Transform t) => t.GetComponentInChildren<LocText>(true);
        var mods = buttons.Single(t => Label(t)?.text == STRINGS.UI.FRONTEND.MODS.TITLE.ToString());
        var entry = buttons.Single(t => t.name == "OvoniOptions");
        Require(entry.GetSiblingIndex() == mods.GetSiblingIndex() + 1 &&
            (Label(entry).text == "Ovoni 选项" || Label(entry).text == "Ovoni Options"), "Unique entry below Mods");
        Require(((RectTransform)entry).rect.size == ((RectTransform)mods).rect.size &&
            entry.GetComponent<KImage>().colorStyleSetting == mods.GetComponent<KImage>().colorStyleSetting &&
            Label(entry).fontSize == Label(mods).fontSize && Label(entry).font == Label(mods).font,
            "Native main menu size, style and font");
        CheckHit(entry);
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "main.png"));
        yield return null;
        void Open() => entry.GetComponent<KButton>().SignalClick(KKeyCode.Mouse0);
        if (restart)
        {
            Open();
            yield return null;
            Require(Panel.Find("AmountKg") != null && KPlayerPrefs.GetString(LastPage) == Ids[5],
                "Main menu restores the last in-game selection after process restart");
            Click("Cancel");
            yield break;
        }
        KPlayerPrefs.SetString(LastPage, "MissingMod");
        Open();
        yield return null;
        Require(Panel.Find("WireWatts") != null || (Registry.Contains(PiTweak) && Panel.Find("Save") == null),
            "Missing page falls back to first registration");
        Switch(5);
        Click("Cancel");
        yield return null;
        Open();
        yield return null;
        Require(Panel.Find("AmountKg") != null && KPlayerPrefs.GetString(LastPage) == Ids[5],
            "Main menu restores the selected page after cancel");
        Escape();
        yield return null;
        // More pages than fit on a monitor, without changing installed mods.
        var extra = Enumerable.Range(1, 60).Select(i => $"TestPage{i:00}").ToArray();
        try
        {
            foreach (string id in extra)
                Registry.Add(id, ("Ovoni " + id + " (Scrolling example with a long title)",
                    (System.Action<Transform, LocText, ModsScreen, Transform>)null));
            Open();
            yield return null;
            Field("LimitKg").text = "73";
            Click("SwitchMod");
            yield return null;
            yield return null;
            var list = (RectTransform)Panel.Find("ModDropdown/List");
            var scroll = list.GetComponent<ScrollRect>();
            var bar = scroll.verticalScrollbar;
            var view = scroll.viewport;
            var last = (RectTransform)scroll.content.GetChild(scroll.content.childCount - 1);
            var hint = list.Find("Label").GetComponent<TextMeshProUGUI>();
            Require(bar.gameObject.activeInHierarchy && bar.size > 0 && bar.size < 1 &&
                Mathf.Approximately(bar.handleRect.rect.width, 14) &&
                Mathf.Approximately(((RectTransform)bar.targetGraphic.transform).rect.width, 7) &&
                view.rect.width < list.rect.width - 20,
                "Slim 7-unit thumb with 14-unit drag target and separate gutter");
            Require(hint.gameObject.activeInHierarchy && -hint.rectTransform.anchoredPosition.y > view.rect.height &&
                !hint.isTextTruncated && list.rect.width > 338, "Expanded width and fixed draft warning");
            var bottom = list.TransformPoint(new Vector3(list.rect.xMin, list.rect.yMin));
            var canvas = (RectTransform)Panel.parent;
            float gap = canvas.InverseTransformPoint(bottom).y - canvas.rect.yMin;
            Require(gap >= 9 && gap < 43, $"Whole rows down to screen margin: {gap}");
            CheckHit(bar.handleRect);
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "overflow.png"));
            yield return null;
            var pointer = new PointerEventData(UnityEngine.EventSystems.EventSystem.current) { scrollDelta = Vector2.down };
            scroll.OnScroll(pointer);
            yield return null;
            Require(scroll.content.anchoredPosition.y > 0, "Wheel moves the list");
            var handle = bar.handleRect;
            var raycaster = handle.GetComponentInParent<GraphicRaycaster>();
            pointer.pointerPressRaycast = new RaycastResult { module = raycaster };
            pointer.position = RectTransformUtility.WorldToScreenPoint(raycaster.eventCamera,
                handle.TransformPoint(handle.rect.center));
            bar.OnBeginDrag(pointer);
            pointer.position += Vector2.down * Screen.height;
            bar.OnDrag(pointer);
            yield return null;
            Require(Mathf.Abs(scroll.content.anchoredPosition.y + view.rect.height - scroll.content.rect.height) < 1,
                "Scrollbar reaches the last row");
            CheckHit(last);
            Require(!last.GetComponentInChildren<TextMeshProUGUI>().isTextTruncated, "Long title fits");
            Escape();
            Require(Field("LimitKg").text == "73", "Escape keeps the draft");
            Click("Cancel");
            yield return null;
        }
        finally
        {
            foreach (string id in extra) Registry.Remove(id);
        }

        Traverse.Create(main).Method("Mods").GetValue();
        yield return null;
        var menu = Object.FindFirstObjectByType<ModsScreen>();
        var rows = Traverse.Create(menu).Field("displayedMods").GetValue<IEnumerable>();
        Button camera = null;
        foreach (object row in rows)
        {
            var item = Traverse.Create(row);
            string id = Global.Instance.modManager.mods[item.Field("mod_index").GetValue<int>()].staticID;
            if (!id.StartsWith("Ovoni")) continue;
            var button = item.Field("rect_transform").GetValue<RectTransform>().GetComponentsInChildren<Button>(true)
                .SingleOrDefault(b => b.name == "OvoniOptions");
            Require((button != null) == Registry.Contains(id), "Mod entry " + id);
            if (id == Ids[1]) camera = button;
        }
        camera.onClick.Invoke();
        Require(Panel.Find("MaxZoomPercent") != null && KPlayerPrefs.GetString(LastPage) == Ids[5],
            "Direct entry opens its own page without overriding selection");
        string initial = Field("MaxZoomPercent").text;
        Field("MaxZoomPercent").text = "10001";
        Switch(5);
        yield return null;
        Require(Panel.Find("AmountKg") != null, "Main menu cross-mod switch");
        Switch(1);
        Require(Field("MaxZoomPercent").text == initial, "Unsaved draft discarded");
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
            __instance.OnSpawnComplete += () => __instance.StartCoroutine(Run(CheckMap(), false));
        }
    }

    private static IEnumerator CheckMap()
    {
        // A save copy loaded with local mods can show the one-button mismatch notice.
        foreach (var dialog in Object.FindObjectsByType<ConfirmDialogScreen>(FindObjectsSortMode.None))
        {
            var ui = Traverse.Create(dialog);
            string title = ui.Field("titleText").GetValue<LocText>().text;
            Log("Load dialog: " + title);
            if (!ui.Field("cancelButton").GetValue<GameObject>().activeSelf &&
                !ui.Field("configurableButton").GetValue<GameObject>().activeSelf &&
                (title == STRINGS.UI.FRONTEND.MOD_DIALOGS.SAVE_GAME_MODS_DIFFER.TITLE.ToString() ||
                 title == STRINGS.UI.FRONTEND.MOD_DIALOGS.MOD_EVENTS.TITLE.ToString()))
                dialog.Deactivate();
        }
        yield return null;
        var pause = PauseScreen.Instance;
        pause.Show();
        for (int i = 0; i < 10; i++) yield return null;
        var native = pause.buttonObjects;
        int index = Array.FindIndex(native, b => b.name == STRINGS.UI.FRONTEND.PAUSE_SCREEN.OPTIONS + "Button");
        var entry = native.Single(b => b.name.StartsWith("Ovoni "));
        Require(index >= 0 && native[index + 1] == entry && entry.GetComponent<KButton>() != null,
            "Unique native button below Options");
        var first = (RectTransform)native[index].transform;
        var second = (RectTransform)entry.transform;
        Require(first.rect.size == second.rect.size && first.lossyScale == second.lossyScale &&
            first.anchoredPosition.y > second.anchoredPosition.y, $"Native layout {second.rect.size} scale {second.lossyScale}");
        CheckHit(second);
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "pause.png"));
        yield return null;
        var scaler = pause.GetComponentInParent<KCanvasScaler>();
        float initialScale = scaler.GetUserScale();
        foreach (float scale in new[] { 0.75f, 1f, 1.5f, initialScale })
        {
            scaler.SetUserScale(scale);
            yield return null;
            yield return null;
            Require(first.rect.size == second.rect.size && first.lossyScale == second.lossyScale &&
                Mathf.Approximately(second.lossyScale.x, scaler.GetCanvasScale()), $"Native scaling {scale:P0}");
            CheckHit(second);
        }
        void Open(int page)
        {
            entry.GetComponent<KButton>().SignalClick(KKeyCode.Mouse0);
            Switch(page);
        }
        entry.GetComponent<KButton>().SignalClick(KKeyCode.Mouse0);
        yield return null;
        Require(Panel.Find("MaxZoomPercent") != null, "Pause menu restores selection from front end");
        foreach (string id in Registry.Keys.Cast<string>().Concat(new[] { Ids[1] }).ToArray())
        {
            Click("SwitchMod");
            Click(Pages + id);
            yield return null;
            CheckSize(id);
            if (id == PiTweak || id == "OvoniPlantAutoHarvest")
            {
                var groups = Panel.Find("Options").GetComponent<ScrollRect>().content;
                Require(groups.childCount > 0 && groups.Cast<Transform>().All(group =>
                    group.Find("Body").gameObject.activeSelf == (id != PiTweak)), id + " initial foldouts");
            }
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, id + ".png"));
            yield return null;
        }
        var zoom = Field("MaxZoomPercent");
        string originalZoom = zoom.text;
        zoom.text = "123";
        foreach (float factor in new[] { 0.75f, 1f, 1.6f, initialScale })
        {
            scaler.SetUserScale(factor);
            yield return null;
            yield return null;
            CheckSize($"Scale {factor}");
        }
        var rootRect = (RectTransform)Panel.parent;
        var delta = rootRect.sizeDelta;
        foreach (var size in new[] { new Vector2(640, 480), new Vector2(1280, 720), new Vector2(2560, 1080) })
        {
            rootRect.sizeDelta += size - rootRect.rect.size;
            yield return null;
            CheckSize(size.ToString());
        }
        rootRect.sizeDelta = delta;
        yield return null;
        Require(Field("MaxZoomPercent").text == "123", "Resize preserves draft");
        zoom.text = originalZoom;
        CheckHit(Panel.Find("SwitchMod"));
        Click("SwitchMod");
        yield return null;
        var list = Panel.Find(Pages.TrimEnd('/'));
        Require(list.Cast<Transform>().Select(t => t.name).SequenceEqual(Registry.Keys.Cast<string>()), "Ordered pages");
        var scroll = Panel.Find("ModDropdown/List").GetComponent<ScrollRect>();
        Require(scroll.viewport.rect.height >= 6 * 32 - 2, "No premature height cap");
        bool fits = Mathf.Abs(scroll.viewport.rect.height - scroll.content.rect.height) < 1;
        Require(scroll.verticalScrollbar.gameObject.activeSelf == !fits, "Scrollbar visible only on overflow");
        if (fits) CheckHit(list.GetChild(list.childCount - 1));
        CheckHit(list.GetChild(5));
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "switch.png"));
        yield return null;
        Escape();
        Require(!Panel.Find("ModDropdown").gameObject.activeSelf, "Escape only closes dropdown");
        Switch(0);
        if (Registry.Contains(PiTweak))
        {
            Require(Panel.Find("Save") == null, "PiTweak manages wire limits");
            Click("Cancel");
        }
        else
        {
            Field("WireWatts").text = "12345";
            Click("Save");
            Require(Wire.GetMaxWattageAsFloat(Wire.WattageRating.Max1000) == 12345, "Live wire limit");
        }
        yield return null;
        Open(1);
        yield return null;
        var camera = CameraController.Instance;
        camera.SnapTo(camera.transform.position, 40);
        Field("MaxZoomPercent").text = "500";
        Field("MinZoomPercent").text = "100";
        Click("SwitchMod");
        yield return null;
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "short.png"));
        yield return null;
        Click("ModDropdown/Dismiss");
        Click("Save");
        yield return null;
        Require(camera.minOrthographicSize == 4 && camera.targetOrthographicSize == 20, "Live zoom range");
        entry.GetComponent<KButton>().SignalClick(KKeyCode.Mouse0);
        yield return null;
        Require(Panel.Find("MaxZoomPercent") != null, "Pause menu restores selected page after save");
        Click("Cancel");
        yield return null;
        Open(2);
        yield return null;
        Click("Tab2");
        Field("Page2/RowHeight").text = "33";
        Click("Save");
        yield return null;
        var vault = PinnedResourcesPanel.Instance.transform.parent.parent.Find("OvoniDimensionalVaultPanel");
        Require(vault != null, "Vault panel found");
        var settings = Traverse.Create(vault.GetComponent<KScreen>()).Field("settings").GetValue();
        Require(Traverse.Create(settings).Property("RowHeight").GetValue<int>() == 33, "Live vault HUD layout");
        Open(3);
        yield return null;
        Field("SulfurKg").text = "127";
        Field("MaxPercent").text = "200";
        Click("Save");
        yield return null;
        var geysers = Object.FindObjectsByType<Geyser>(FindObjectsSortMode.None)
            .Where(g => g.GetComponent("Crackable") != null && g.configuration.geyserType.maxRatePerCycle > 0).ToArray();
        Require(geysers.Length > 0 && geysers.All(g => g.GetComponent<ManualDeliveryKG>().capacity == 127 &&
            g.GetComponent<Storage>().capacityKg == 127 && g.configuration.scaledRate <= g.configuration.geyserType.maxRatePerCycle * 2),
            "Live geyser capacities and limits " + geysers.Length);
        var geyser = geysers.First(g => g.configuration.scaledRate < g.configuration.geyserType.maxRatePerCycle * 2);
        Traverse.Create(geyser.GetComponent<Studyable>()).Field("studied").SetValue(true);
        var work = Traverse.Create(geyser.GetComponent("Crackable"));
        work.Method("StartOrder", true).GetValue();
        var storage = geyser.GetComponent<Storage>();
        var sulfur = ElementLoader.FindElementByHash(SimHashes.Sulfur).substance;
        storage.Store(sulfur.SpawnResource(geyser.transform.position, 127, 295, 255, 0, true), true);
        work.Method("Sim1000ms", 1f).GetValue();
        Require(work.Field("chore").GetValue() != null, "Cracking research pending");
        Open(3);
        Field("SulfurKg").text = "200";
        Click("Save");
        yield return null;
        var delivery = geyser.GetComponent<ManualDeliveryKG>();
        Require(work.Field("chore").GetValue() == null && !delivery.IsPaused && delivery.capacity == 200 &&
            storage.GetMassAvailable(delivery.RequestedItemTag) == 127, "Higher cost requests missing sulfur");
        Open(3);
        Field("MinBoost").text = Field("MaxBoost").text = "0";
        Click("Save");
        yield return null;
        Require(delivery.IsPaused && storage.GetMassAvailable(delivery.RequestedItemTag) == 0 &&
            !work.Field("markedForCracking").GetValue<bool>(), "Zero boost cancels and refunds");
        Open(4);
        yield return null;
        Click("Reset");
        Click("Save");
        yield return null;
        var notice = new Notification(STRINGS.MISC.NOTIFICATIONS.INSUFFICIENTOXYGENLASTCYCLE.NAME, NotificationType.BadMinor, expires: false);
        var source = Object.FindFirstObjectByType<Notifier>();
        source.Add(notice);
        yield return null;
        yield return null;
        var visible = Traverse.Create(NotificationScreen.Instance).Field("notifications").GetValue<List<Notification>>();
        Require(visible.Contains(notice), "Persistent alert visible");
        var plan = PlanScreen.Instance;
        plan.OnResearchComplete(Assets.GetBuildingDef("ResearchCenter"));
        var categories = Traverse.Create(plan).Field("toggleEntries").GetValue<IEnumerable>().Cast<object>();
        bool Badges() => categories.Any(c => Traverse.Create(c).Field("pendingResearchAttentions").GetValue<List<Tag>>().Count > 0);
        Require(Badges(), "Research badge visible");
        foreach (bool hide in new[] { true, false })
        {
            Open(4);
            yield return null;
            Click("Page0/HideResearch/Toggle");
            Click("Tab1");
            Click("Page1/LowOxygen/Toggle");
            Click("Save");
            yield return null;
            Require(visible.Contains(notice) != hide, "Live global filter " + hide);
            Require(!Badges(), "Research badges cleared");
        }
        notice.Clear();
        Open(5);
        yield return null;
        Field("LimitKg").text = "77";
        Click("Save");
        yield return null;
        Require(MopTool.maxMopAmt == 77, "Live mop limit");
        Open(1);
        yield return null;
        Escape();
        yield return null;
        Require(pause.IsScreenActive() && SpeedControlScreen.Instance.IsPaused && entry.activeInHierarchy,
            "Escape restores paused menu");
        CheckHit(second);
        pause.OnSaveComplete();
        yield return null;
        Require(pause.buttonObjects.Count(b => b.name.StartsWith("Ovoni ")) == 1, "Native refresh without duplicate");
        // Exercise registration boundaries without changing the player's enabled mods.
        var registry = Registry;
        var original = registry.Keys.Cast<string>().ToDictionary(id => id, id => registry[id]);
        try
        {
            registry.Clear();
            pause.OnSaveComplete();
            yield return null;
            Require(!pause.buttonObjects.Any(b => b.name.StartsWith("Ovoni ")), "No registrations, no button");
            registry.Add(Ids[5], original[Ids[5]]);
            pause.OnSaveComplete();
            yield return null;
            pause.buttonObjects.Single(b => b.name.StartsWith("Ovoni ")).GetComponent<KButton>().SignalClick(KKeyCode.Mouse0);
            yield return null;
            Click("SwitchMod");
            Require(Panel.Find(Pages.TrimEnd('/')).childCount == 1 && Field("LimitKg").text == "77", "Single registration");
            Escape();
            Escape();
            yield return null;

            // Temporarily replace the camera registration with a reload-only test page.
            var fixture = new OvoniOptionsBuilder<ReloadFixture>();
            fixture.Add(nameof(ReloadFixture.Enabled), "Enabled", "Test").Register(probe, requiresReload: true);
            pause.OnSaveComplete();
            yield return null;
            pause.buttonObjects.Single(b => b.name.StartsWith("Ovoni ")).GetComponent<KButton>().SignalClick(KKeyCode.Mouse0);
            Switch(5);
            Switch(1);
            yield return null;
            var hint = Panel.GetComponentsInChildren<TextMeshProUGUI>()
                .Single(t => t.text.Contains("重新载入存档") || t.text.Contains("Reload your save"));
            Require(!hint.isTextTruncated && hint.textInfo.lineCount == 1, "Reload-only page stays selectable with one-line hint");
            Click("Cancel");
        }
        finally
        {
            registry.Clear();
            foreach (var pair in original) registry.Add(pair.Key, pair.Value);
        }
        pause.Show(false);
        yield return null;
        vault.Find("Settings").GetComponent<Button>().onClick.Invoke();
        Switch(5);
        yield return null;
        Require(Field("LimitKg").text == "77", "Vault gear switch reads saved value");
        Click("Cancel");
    }
}
