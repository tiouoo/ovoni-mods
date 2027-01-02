using System;
using System.Collections;
using System.Collections.Generic;
using Klei.AI;
using System.IO;
using System.Linq;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed partial class PiProbe : KMod.UserMod2
{
    private static string folder;
    private static bool started;
    private static KeyCode pressedKey;

    [HarmonyPatch]
    private static class ShortcutInput
    {
        private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
        {
            var assembly = AccessTools.TypeByName("Ovoni.Mods.PiTweak.PiOptions").Assembly;
            yield return AccessTools.Method(assembly.GetType("Ovoni.Options.OptionsScreen"), "ScreenUpdate");
            yield return AccessTools.Method(assembly.GetType("Ovoni.Mods.PiTweak.PiShortcuts"), "Update");
        }

        private static bool AnyKeyDown() => pressedKey != KeyCode.None;
        private static bool KeyDown(KeyCode key) => key == pressedKey;
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) =>
            instructions.MethodReplacer(AccessTools.PropertyGetter(typeof(Input), nameof(Input.anyKeyDown)),
                AccessTools.Method(typeof(ShortcutInput), nameof(AnyKeyDown)))
                .MethodReplacer(AccessTools.Method(typeof(Input), nameof(Input.GetKeyDown), new[] { typeof(KeyCode) }),
                    AccessTools.Method(typeof(ShortcutInput), nameof(KeyDown)));
    }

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
    private static bool Coexist => File.Exists(Path.Combine(folder, "coexist"));
    private static bool Paintings => File.Exists(Path.Combine(folder, "paintings"));
    private static bool Pressure => File.Exists(Path.Combine(folder, "pressure"));

    private static IEnumerator Edit(MainMenu main)
    {
        if (Paintings || Pressure) yield break;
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
        ScrollRect List() => panel.Find("Options").GetComponent<ScrollRect>();
        Transform Section(string name) => List().content.Cast<Transform>().Single(t => t.Find("Body/" + name) != null);
        Transform Row(string name) => Section(name).Find("Body/" + name);
        void Fold(string name) => Section(name).Find("Header").GetComponent<Button>().onClick.Invoke();
        void Toggle(string name) => Row(name).Find("Toggle").GetComponent<Button>().onClick.Invoke();
        void Wheel(Transform target) => ExecuteEvents.ExecuteHierarchy(target.gameObject,
            new PointerEventData(UnityEngine.EventSystems.EventSystem.current) { scrollDelta = Vector2.down },
            ExecuteEvents.scrollHandler);
        var scroll = List();
        var bar = scroll.verticalScrollbar;
        var savePosition = panel.Find("Save").position;
        var options = AccessTools.TypeByName("Ovoni.Mods.PiTweak.PiOptions");
        var switches = options.GetProperties().Where(p => p.CanWrite && p.PropertyType == typeof(bool)).ToArray();
        string Key(string name) => Row(name).Find("Bind/Label").GetComponent<TextMeshProUGUI>().text;
        Require(switches.All(p => Key(p.Name) == "") && Row("Speed1").Find("Bind") == null,
            $"All {switches.Length} switches have blank shortcuts");
        int count = options.GetProperties().Count(p => p.CanRead && p.CanWrite);
        Require(panel.Find("Tab0") == null && scroll.content.childCount >= 25 &&
            scroll.content.Cast<Transform>().Sum(t => t.Find("Body").childCount) == count &&
            scroll.content.Cast<Transform>().All(t => !t.Find("Body").gameObject.activeSelf),
            $"Single list with {scroll.content.childCount} collapsed groups and {count} options");
        Require(Section("WireWatts").gameObject.activeSelf == (Enabled && !Standalone), "Initial wire visibility");
        foreach (string feature in new[] { "NoVignette", "TallJobs", "SmallJuicer", "DrywallCover" })
            Require((Row(feature).GetComponent<CanvasGroup>()?.interactable ?? true) != Coexist,
                "Workshop ownership " + feature);
        var header = (RectTransform)Section("SolarSafe").Find("Header");
        var title = header.GetComponentInChildren<TextMeshProUGUI>();
        var arrow = (RectTransform)header.Find("Arrow");
        Require(header.rect.width < scroll.viewport.rect.width / 2 && header.GetComponent<Image>().color.a == 0 &&
            arrow.anchoredPosition.x < title.rectTransform.anchoredPosition.x &&
            title.rectTransform.anchoredPosition.x < ((RectTransform)Row("SolarSafe")).anchoredPosition.x,
            "Compact transparent header, left arrow and indented rows");
        Require(title.GetPreferredValues("Construction and deconstruction").x + 40 < scroll.viewport.rect.width,
            "English header sample fits");
        var closedRotation = arrow.localRotation;
        Fold("Fed");
        Fold("HarmSafe");
        yield return null;
        Require(bar.gameObject.activeInHierarchy && bar.size > 0 && bar.size < 1, "Overflow scrollbar");
        Click("Reset");
        yield return null;
        float collapsed = scroll.content.rect.height;
        Fold("SolarSafe");
        Fold("NoHeat");
        yield return null;
        Require(Quaternion.Angle(closedRotation, arrow.localRotation) > 89 &&
            Row("SolarSafe").gameObject.activeInHierarchy && Row("NoHeat").gameObject.activeInHierarchy &&
            scroll.content.rect.height > collapsed, "Two independent foldouts");
        Fold("NoHeat");
        yield return null;
        Row("SolarSafe").Find("Bind").GetComponent<Button>().onClick.Invoke();
        pressedKey = KeyCode.F11;
        yield return null;
        pressedKey = KeyCode.None;
        Require(Key("SolarSafe") == "F11", "Capture shortcut");
        Row("SolarHeat").Find("Bind").GetComponent<Button>().onClick.Invoke();
        pressedKey = KeyCode.F11;
        yield return null;
        pressedKey = KeyCode.None;
        Require(Key("SolarSafe") == "F11" && Key("SolarHeat") == "", "Reject duplicate key");
        Row("SolarSafe").Find("Bind").GetComponent<Button>().onClick.Invoke();
        KScreenManager.Instance.OnKeyDown(new KButtonEvent(null, InputEventType.KeyDown, Action.Escape));
        Require(Key("SolarSafe") == "" && panel.gameObject.activeInHierarchy, "Escape clears only the shortcut");
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "options.png"));
        yield return new WaitForSecondsRealtime(0.3f);
        Fold("SolarSafe");
        Require(scroll.content.rect.height == collapsed, "Collapse restores list height");
        Wheel(Section("SolarSafe").Find("Header"));
        yield return null;
        Require(scroll.content.anchoredPosition.y > 0 && panel.Find("Save").position == savePosition,
            "Wheel scrolls headers while footer stays put");
        bar.value = 0;
        yield return null;
        Require(Mathf.Abs(scroll.content.anchoredPosition.y + scroll.viewport.rect.height - collapsed) < 1,
            "Scrollbar reaches last group");
        Fold("KeepPackage");
        yield return null;
        foreach (string toggle in new[] { "KeepPackage", "PickPackage", "Reroll", "Shuffle" })
            Require(Row(toggle).Find("Toggle").GetComponent<Button>().IsInteractable() != Workshop,
                "Printing controls " + toggle + (Workshop ? " delegated" : " enabled"));
        Fold("KeepPackage");
        Require(scroll.content.anchoredPosition.y <= collapsed - scroll.viewport.rect.height + 1, "Clamp after collapse");
        bar.value = 1;
        Fold("Custom");
        var wires = Section("WireWatts");
        Require(!wires.gameObject.activeSelf, "Default wire group hidden");
        Toggle("Custom");
        Require(wires.gameObject.activeSelf && !Row("WireWatts").gameObject.activeInHierarchy &&
            wires.GetSiblingIndex() == Section("Custom").GetSiblingIndex() + 1, "Custom reveals collapsed ratings");
        Fold("WireWatts");
        var field = Row("WireWatts").Find("Value").GetComponent<TMP_InputField>();
        scroll.content.anchoredPosition = Vector2.up * -((RectTransform)Section("Custom")).anchoredPosition.y;
        yield return null;
        Require(field.IsInteractable() && field.text == "100000", "Custom ratings enabled");
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "wires.png"));
        yield return new WaitForSecondsRealtime(0.3f);
        float offset = scroll.content.anchoredPosition.y;
        Wheel(Row("WireWatts").Find("Slider"));
        Require(scroll.content.anchoredPosition.y > offset && field.text == "100000", "Slider forwards wheel");
        yield return null;
        offset = scroll.content.anchoredPosition.y;
        Wheel(field.transform);
        Require(scroll.content.anchoredPosition.y > offset, "Input forwards wheel");
        field.text = "54321";
        Toggle("Custom");
        Require(!wires.gameObject.activeSelf, "Disabling custom removes entire group");
        Toggle("Custom");
        Fold("WireWatts");
        Require(field.text == "54321", "Hidden draft retained");
        Toggle("Unlimited");
        Require(!wires.gameObject.activeSelf && !Row("Custom").Find("Toggle").GetComponent<Button>().IsInteractable(),
            "Unlimited hides ratings and locks custom toggle");
        Toggle("Unlimited");
        Fold("WireWatts");
        field.text = "499";
        Fold("WireWatts");
        scroll.verticalNormalizedPosition = 0;
        Click("Save");
        yield return null;
        var point = scroll.viewport.InverseTransformPoint(field.transform.position);
        Require(field.gameObject.activeInHierarchy && scroll.viewport.rect.Contains(point) && field.isFocused,
            "Validation expands and focuses invalid input");
        Click("Reset");
        Require(!wires.gameObject.activeSelf && field.text == "100000", "Reset hides and resets ratings");
        Click("Cancel");
        yield return null;
        panel = Open("OvoniPiTweak");
        yield return null;
        Require(Section("WireWatts").gameObject.activeSelf == (Enabled && !Standalone) &&
            Row("WireWatts").Find("Value").GetComponent<TMP_InputField>().text == (Enabled ? "43210" : "100000"),
            "Cancel preserves saved settings");
        var pipes = Section("LiquidPipe");
        Require(Section("PreventLiquidPipePhaseChange") == pipes && Section("PreventGasPipePhaseChange") == pipes &&
            pipes != Section("Freeze") && pipes != Section("Liquefy"), "Pipe and global phase options in separate groups");
        Fold("LiquidPipe");
        yield return null;
        var liquidPacket = Row("LiquidPacket").Find("Value").GetComponent<TMP_InputField>();
        var gasPacket = Row("GasPacket").Find("Value").GetComponent<TMP_InputField>();
        Require(liquidPacket.text == (Enabled ? "137" : "10000") && gasPacket.text == (Enabled ? "23" : "10000") &&
            liquidPacket.IsInteractable() == Enabled && gasPacket.IsInteractable() == Enabled, "Separate pipe limits and defaults");
        Toggle("BigPipes");
        Require(liquidPacket.IsInteractable() != Enabled && gasPacket.IsInteractable() != Enabled, "Pipe fields follow switch");
        Toggle("BigPipes");
        List().content.anchoredPosition = Vector2.up * -((RectTransform)pipes).anchoredPosition.y;
        yield return null;
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "pipes.png"));
        yield return new WaitForSecondsRealtime(0.3f);
        Fold("LiquidPipe");
        Require(Section("AlignBuildCategories") == Section("TallMenu") && Section("BuildColumns") == Section("TallMenu"),
            "Alignment and columns in construction menu");
        Fold("TallMenu");
        var columns = Row("BuildColumns").Find("Value").GetComponent<TMP_InputField>();
        Require(columns.text == "3" && columns.IsInteractable(), "Three columns by default, independent of row limit");
        if (Enabled)
        {
            columns.text = "6";
            Toggle("AlignBuildCategories");
        }
        Fold("TallMenu");
        List().verticalNormalizedPosition = 1f;
        Fold("SolarSafe");
        foreach (var pair in new[] { ("SolarSafe", KeyCode.F11), ("SolarHeat", KeyCode.F10), ("SolarClear", KeyCode.F9) })
        {
            Row(pair.Item1).Find("Bind").GetComponent<Button>().onClick.Invoke();
            pressedKey = pair.Item2;
            yield return null;
            pressedKey = KeyCode.None;
        }
        Click("Save");
        yield return null;
        Require(panel == null || !panel.gameObject.activeInHierarchy, "Save closes grouped options");
        panel = Open("OvoniPiTweak");
        yield return null;
        Require(Key("SolarSafe") == "F11" && Key("SolarHeat") == "F10" && Key("SolarClear") == "F9",
            "Bindings survive reopening");
        Require(Row("BuildColumns").Find("Value").GetComponent<TMP_InputField>().text == (Enabled ? "6" : "3"),
            "Column setting survives reopening");
        Click("Reset");
        Require(switches.All(p => Key(p.Name) == ""), "Defaults clear all bindings");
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
        var checks = Pressure ? CheckPressure() : Check();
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

    private static GameObject Build(string id, int avoidEndpoint = -1)
    {
        BuildingDef def = Assets.GetBuildingDef(id);
        for (int cell = Grid.WidthInCells * 10; cell < Grid.CellCount - Grid.WidthInCells * 10; cell++)
        {
            if (avoidEndpoint >= 0 && (Grid.OffsetCell(cell, def.UtilityInputOffset) == avoidEndpoint ||
                Grid.OffsetCell(cell, def.UtilityOutputOffset) == avoidEndpoint)) continue;
            if (Grid.WorldIdx[cell] != ClusterManager.Instance.activeWorldId || Grid.Visible[cell] == 0 ||
                Grid.Solid[cell] || !def.IsValidPlaceLocation(null, cell, Orientation.Neutral, out _)) continue;
            var go = def.Build(cell, Orientation.Neutral, null, def.DefaultElements(), 295f, false);
            go.SetActive(true);
            Log($"Built {id} at {cell}");
            return go;
        }
        throw new Exception("No space for " + id);
    }

    private static IEnumerator CheckDigging(System.Action<bool> allow)
    {
        const string neutronium = "OVONINEUTRONIUM";
        var tool = DigTool.Instance;
        var controller = PlayerController.Instance;
        var previous = controller.ActiveTool;
        controller.ActivateTool(tool);
        yield return null;
        var menu = ToolMenu.Instance.toolParameterMenu;
        string tiles = ToolParameterMenu.FILTERLAYERS.TILES;
        Require(tool.IsActiveLayer(tiles) && !tool.IsActiveLayer(neutronium), "Neutronium starts unchecked");
        int FindTile(bool neutron) => Enumerable.Range(0, Grid.CellCount).First(c =>
            Grid.WorldIdx[c] == ClusterManager.Instance.activeWorldId && Grid.Solid[c] && !Grid.Foundation[c] &&
            (Grid.Element[c].id == SimHashes.Unobtanium) == neutron && Diggable.GetDiggable(c) == null);
        int hard = FindTile(true), rock = FindTile(false);
        Require(DigTool.PlaceDig(hard) == null && menu.TryClickToggle(neutronium) && tool.IsActiveLayer(tiles),
            "Tiles excludes neutronium and both can be checked");
        Require(menu.TryClickToggle(tiles) && !tool.IsActiveLayer(tiles) && tool.IsActiveLayer(neutronium) &&
            DigTool.PlaceDig(rock) == null, "Neutronium alone excludes regular tiles");
        var marker = DigTool.PlaceDig(hard);
        yield return null;
        Require(marker != null && marker.GetComponent<Diggable>().WillDigTile(), "Neutronium alone creates a dig order");
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "dig.png"));
        yield return new WaitForSecondsRealtime(0.3f);
        Require(menu.TryClickToggle(neutronium) && DigTool.PlaceDig(hard) == null &&
            marker.GetComponent<Diggable>().WillDigTile(), "Filter preserves existing orders");
        allow(false);
        yield return null;
        Require(!menu.TryClickToggle(neutronium) && !tool.IsActiveLayer(tiles) && Diggable.GetDiggable(hard) == null,
            "Disabling permission cancels orders and locks just the neutronium filter");
        allow(true);
        Require(!tool.IsActiveLayer(neutronium) && menu.TryClickToggle(neutronium), "Re-enable while tool is open");
        menu.TryClickToggle(neutronium);
        menu.TryClickToggle(tiles);
        controller.ActivateTool(previous);

        // Exercise the actual completion callback without breaching a world edge.
        int cell = Enumerable.Range(0, Grid.CellCount).First(c => Grid.Visible[c] > 0 && !Grid.Solid[c] &&
            Grid.WorldIdx[c] == ClusterManager.Instance.activeWorldId && Grid.Objects[c, (int)ObjectLayer.Pickupables] == null);
        void Finish(SimHashes id, float mass) => WorldDamage.Instance.OnDigComplete(cell, mass, 295f,
            ElementLoader.FindElementByHash(id).idx, byte.MaxValue, 0);
        Finish(SimHashes.Unobtanium, 20000f);
        yield return null;
        Require(Grid.Objects[cell, (int)ObjectLayer.Pickupables] == null, "20 t neutronium yields no items");
        Finish(SimHashes.SandStone, 200f);
        yield return null;
        var drop = Grid.Objects[cell, (int)ObjectLayer.Pickupables];
        Require(drop != null && drop.GetComponent<PrimaryElement>().Mass == 100f, "200 kg sandstone yields 100 kg");
        Util.KDestroyGameObject(drop);
    }

    private static IEnumerator CheckPipePhases(System.Action<bool, bool, bool> configure)
    {
        var speed = SpeedControlScreen.Instance;
        var liquid = Game.Instance.liquidConduitFlow;
        var gas = Game.Instance.gasConduitFlow;
        var water = ElementLoader.FindElementByHash(SimHashes.Water);
        var steam = ElementLoader.FindElementByHash(SimHashes.Steam);
        float freeze = water.lowTemp, boil = water.highTemp, condense = steam.lowTemp;
        var pipe = Build(LiquidConduitConfig.ID);
        var vent = Build(GasConduitConfig.ID);
        int l = Grid.PosToCell(pipe), g = Grid.PosToCell(vent);
        speed.Unpause(false);
        yield return new WaitForSecondsRealtime(1.2f);
        speed.Pause(false);
        var liquidHP = pipe.GetComponent<BuildingHP>();
        var gasHP = vent.GetComponent<BuildingHP>();
        int hp = liquidHP.HitPoints, gasHp = gasHP.HitPoints;
        configure(true, true, false);
        Require(liquid.AddElement(l, SimHashes.Water, 8f, 200f, byte.MaxValue, 0) == 8f &&
            gas.AddElement(g, SimHashes.Steam, 0.8f, 300f, byte.MaxValue, 0) == 0.8f, "Cold water and steam injected");
        speed.Unpause(false);
        yield return new WaitForSecondsRealtime(1f);
        speed.Pause(false);
        var cold = liquid.GetContents(l);
        var vapor = gas.GetContents(g);
        Require(cold.element == SimHashes.Water && cold.mass == 8f && cold.temperature < freeze &&
            vapor.element == SimHashes.Steam && vapor.mass == 0.8f && vapor.temperature < condense,
            $"Pipes retain cold water ({cold.temperature} K) and steam ({vapor.temperature} K)");
        liquid.RemoveElement(l, 8f);
        Require(liquid.AddElement(l, SimHashes.Water, 8f, 500f, byte.MaxValue, 0) == 8f, "Hot water injected");
        speed.Unpause(false);
        yield return new WaitForSecondsRealtime(1f);
        speed.Pause(false);
        var hot = liquid.GetContents(l);
        Require(hot.element == SimHashes.Water && hot.mass == 8f && hot.temperature > boil &&
            liquidHP.HitPoints == hp && gasHP.HitPoints == gasHp, $"Hot water retained at {hot.temperature} K without damage");
        Require(water.lowTemp == freeze && water.highTemp == boil && steam.lowTemp == condense,
            "Pipe options leave global transitions unchanged");

        // Repeat threshold events while paused so the spills cannot affect adjacent cells.
        configure(true, false, true);
        liquid.MeltConduitContents(liquid.GetConduit(l).idx);
        gas.FreezeConduitContents(gas.GetConduit(g).idx);
        Require(liquid.GetContents(l).mass == 8f && gas.IsConduitEmpty(g) && gasHP.HitPoints == gasHp,
            "Only liquid protected, gas HP protection still allows a spill");
        configure(false, true, true);
        gas.AddElement(g, SimHashes.Steam, 0.8f, 300f, byte.MaxValue, 0);
        liquid.MeltConduitContents(liquid.GetConduit(l).idx);
        gas.FreezeConduitContents(gas.GetConduit(g).idx);
        Require(liquid.IsConduitEmpty(l) && gas.GetContents(g).mass == 0.8f && liquidHP.HitPoints == hp,
            "Only gas protected, liquid HP protection still allows a spill");
    }

    private static void CheckPaintingLayers(bool drywall, bool plate)
    {
        var wallLayer = Assets.GetBuildingDef(ExteriorWallConfig.ID).SceneLayer;
        var plateLayer = Assets.GetBuildingDef(ThermalBlockConfig.ID).SceneLayer;
        Require(wallLayer == (drywall ? Grid.SceneLayer.InteriorWall : Grid.SceneLayer.Backwall) &&
            plateLayer == (plate ? Grid.SceneLayer.InteriorWall : Grid.SceneLayer.Backwall), "Utility cover layers");
        foreach (string id in new[] { CanvasConfig.ID, CanvasWideConfig.ID, CanvasTallConfig.ID })
        {
            var layer = Assets.GetBuildingDef(id).SceneLayer;
            Require(layer > wallLayer && layer > plateLayer && layer < Grid.SceneLayer.Building &&
                (drywall || plate || layer == Grid.SceneLayer.InteriorWall), $"{id} above backwalls at {layer}");
        }
    }

    private static void CheckPanelOverlap()
    {
        var access = Assets.GetBuildingDef(TravelTubeEntranceConfig.ID);
        var crown = Assets.GetBuildingDef(CrownMouldingConfig.ID);
        var corner = Assets.GetBuildingDef(CornerMouldingConfig.ID);
        Require(access.BuildLocationRule == BuildLocationRule.OnFloor &&
            crown.BuildLocationRule == BuildLocationRule.OnCeiling && corner.BuildLocationRule == BuildLocationRule.InCorner,
            "Panel overlap preserves support requirements");
        Require(crown.BuildingComplete.GetComponent<AnimTileable>().objectLayer == crown.ObjectLayer,
            "Crown moulding connects on its placement layer");
        if (!Enabled)
        {
            Require(new[] { access, crown, corner }.All(d => d.ObjectLayer == ObjectLayer.Building),
                "Default entrance and moulding occupancy");
            return;
        }
        var panel = Assets.GetBuildingDef(ExteriorWallConfig.ID);
        foreach (var def in new[] { access, crown, corner })
            Require(def.ObjectLayer != panel.ObjectLayer && def.ObjectLayer != ObjectLayer.Building &&
                def.SceneLayer > panel.SceneLayer, def.PrefabID + " above background panels");
        Require(access.ObjectLayer != crown.ObjectLayer && crown.ObjectLayer == corner.ObjectLayer,
            "Entrance and trim can coexist, two trims cannot");
    }

    private static IEnumerator CheckSavedPaintings()
    {
        var pairs = (from art in Components.Paintings.Items
                     where art.GetMyWorldId() == ClusterManager.Instance.activeWorldId
                     from cell in art.GetComponent<Building>().PlacementCells
                     let wall = Grid.Objects[cell, (int)ObjectLayer.Backwall]
                     where wall != null && (wall.PrefabID() == ExteriorWallConfig.ID || wall.PrefabID() == ThermalBlockConfig.ID)
                     select (art, wall, cell)).ToArray();
        Require(pairs.Length > 0, $"Loaded {pairs.Select(p => p.art).Distinct().Count()} paintings over {pairs.Length} wall cells");
        var focus = pairs.GroupBy(p => p.art).OrderByDescending(g => g.Count()).First().Key;
        CameraController.Instance.SnapTo(focus.transform.position, 5f);
        yield return new WaitForSecondsRealtime(1f);
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "paintings.png"));
        yield return new WaitForSecondsRealtime(0.4f);
        int rendered = 0;
        foreach (var (art, wall, cell) in pairs)
        {
            var front = art.GetComponent<KBatchedAnimController>();
            var back = wall.GetComponent<KBatchedAnimController>();
            if (front.GetZ() >= back.GetZ()) throw new InvalidOperationException($"Painting depth conflict at {cell}");
            var paintingBatch = front.GetBatch();
            var wallBatch = back.GetBatch();
            if (paintingBatch == null || wallBatch == null) continue;
            if (paintingBatch.position.z + 0.01f >= wallBatch.position.z)
                throw new InvalidOperationException($"Animation batches overlap at {cell}");
            rendered++;
        }
        Require(rendered > 0, $"Checked batch depths for {rendered} wall cells");
    }

    private static IEnumerator CheckCategoryAlignment(System.Action<bool> setAlignment)
    {
        var buttons = Traverse.Create(PlanScreen.Instance).Field("toggleBouncers")
            .GetValue<Dictionary<KToggle, Bouncer>>().Values.Where(b => b.isActiveAndEnabled).ToArray();
        bool Aligned() => buttons.All(b => Mathf.Abs(b.transform.position.y - buttons[0].transform.position.y) < 0.01f);
        Require(buttons.Length > 1, "Visible build categories");
        if (Enabled)
        {
            Require(buttons.All(b => b.bounceTarget == Vector3.zero) && Aligned(), "Categories aligned on load");
            yield break;
        }
        var targets = buttons.Select(b => b.bounceTarget).ToArray();
        Require(targets.All(t => t.y != 0), "Build categories bounce by default");
        // Simulate an animation restoring the position captured before the first grid layout.
        buttons[0].rectTransform().anchoredPosition += Vector2.up * 12;
        buttons[0].Bounce();
        setAlignment(true);
        yield return null;
        Require(Aligned() && buttons.All(b => b.bounceTarget == Vector3.zero), "Grid realigns raised buttons on save");
        buttons[1].Bounce();
        for (float end = Time.unscaledTime + 1f; Time.unscaledTime < end;)
        {
            yield return null;
            if (!Aligned()) throw new InvalidOperationException("Build category moved during bounce");
        }
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "categories.png"));
        yield return new WaitForSecondsRealtime(0.3f);
        setAlignment(false);
        Require(buttons.Select(b => b.bounceTarget).SequenceEqual(targets),
            "Disabling alignment restores each original bounce target");
    }

    private static IEnumerator CheckBuildingGrid(System.Action<int, int> resize)
    {
        var plan = PlanScreen.Instance;
        var fields = Traverse.Create(plan);
        bool list = fields.Field("useSubCategoryLayout").GetValue<bool>();
        bool sandbox = Game.Instance.SandboxModeActive;
        Game.Instance.SandboxModeActive = true;
        if (list) fields.Method("OnClickGridView").GetValue();
        plan.OpenCategoryByName("Base");
        yield return new WaitForSecondsRealtime(0.5f);
        var grid = fields.Field("subCategoryGridCache").GetValue<Dictionary<string, GridLayoutGroup>>()["default"];
        var root = plan.buildingGroupsRoot;
        var scroll = plan.BuildingGroupContentsRect.GetComponent<ScrollRect>();
        var bar = scroll.verticalScrollbar.gameObject;
        var panel = (RectTransform)plan.ProductInfoScreen.transform;
        var buttons = grid.transform.Cast<RectTransform>().Where(t => t.gameObject.activeSelf).ToArray();
        Log($"Base: {buttons.Length} items, {grid.constraintCount} columns, panel size {root.sizeDelta}");
        var ladder = Assets.GetBuildingDef(LadderConfig.ID);
        plan.OnSelectBuilding(plan.activeCategoryBuildingToggles[ladder].gameObject, ladder);
        yield return new WaitForSecondsRealtime(0.4f);
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "columns.png"));
        yield return new WaitForSecondsRealtime(0.3f);
        float wide = root.sizeDelta.x, shortHeight = root.sizeDelta.y;
        Require(grid.constraintCount == 6 && buttons.Length > 6 && buttons[0].position.y == buttons[5].position.y &&
            buttons[6].position.y < buttons[0].position.y && !bar.activeSelf && panel.anchoredPosition.x > wide,
            "Six buttons per row, details to the right, no unnecessary scrollbar");
        resize(3, 4);
        yield return new WaitForSecondsRealtime(0.3f);
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "overflow.png"));
        yield return new WaitForSecondsRealtime(0.2f);
        Require(grid.constraintCount == 3 && root.sizeDelta.x < wide && bar.activeSelf && buttons.Length > 12,
            "Narrow grid scrolls after four rows");
        // Check the exact overflow boundary before the category refresh restores its buttons.
        float capped = root.sizeDelta.y;
        foreach (int count in new[] { 6, 12, 13, buttons.Length })
        {
            for (int i = 6; i < buttons.Length; i++) buttons[i].gameObject.SetActive(i < count);
            plan.ConfigurePanelSize();
            Canvas.ForceUpdateCanvases();
            Traverse.Create(scroll).Method("LateUpdate").GetValue();
            Require(bar.activeSelf == (count > 12) && (count == 6 ? root.sizeDelta.y < capped : root.sizeDelta.y == capped),
                $"Three columns: {count} items, height {root.sizeDelta.y}, scrollbar {bar.activeSelf}");
        }
        scroll.verticalNormalizedPosition = 0;
        yield return null;
        Require(scroll.content.anchoredPosition.y > 0f, "Overflow is scrollable");
        resize(6, 8);
        yield return new WaitForSecondsRealtime(0.3f);
        Require(root.sizeDelta.x == wide && root.sizeDelta.y == shortHeight && !bar.activeSelf &&
            Mathf.Abs(scroll.content.anchoredPosition.y) < 1, "Widening restores compact grid and scroll origin");
        BuildingGroupScreen.Instance.inputField.text = "OvoniNoBuildingMatches";
        plan.RefreshSearch();
        yield return new WaitForSecondsRealtime(0.4f);
        Require(root.sizeDelta.y < shortHeight && !bar.activeSelf && grid.constraintCount == 6,
            "Empty search collapses the grid");
        BuildingGroupScreen.Instance.ClearSearch();
        plan.RefreshSearch();
        yield return new WaitForSecondsRealtime(0.4f);
        Require(root.sizeDelta.y == shortHeight && root.sizeDelta.x == wide, "Clear search restores the category");
        fields.Method("OnClickListView").GetValue();
        yield return null;
        Require(grid.constraintCount == 1 && root.sizeDelta.x < wide, "List layout stays single-column");
        if (!list) fields.Method("OnClickGridView").GetValue();
        plan.CloseCategoryPanel(false);
        Game.Instance.SandboxModeActive = sandbox;
        yield return new WaitForSecondsRealtime(0.3f);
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
        var options = AccessTools.TypeByName("Ovoni.Mods.PiTweak.PiOptions");
        var settings = options.BaseType.BaseType;
        var save = AccessTools.Method(settings, "Save");
        var savedOptions = AccessTools.Property(settings, "Instance").GetValue(null);
        if (Coexist)
        {
            var current = AccessTools.Property(options, "Active").GetValue(null);
            foreach (string feature in new[] { "NoVignette", "TallJobs", "SmallJuicer", "DrywallCover" })
                Require(!(bool)options.GetProperty(feature).GetValue(current), "Delegated " + feature);
            yield break;
        }
        object Saved() => AccessTools.Property(settings, "Instance").GetValue(null);
        object Active() => AccessTools.Property(options, "Active").GetValue(null);
        bool Value(object owner, string name) => (bool)options.GetProperty(name).GetValue(owner);
        CheckPaintingLayers(Value(Active(), "DrywallCover"), Value(Active(), "PlateCover"));
        if (Paintings)
        {
            var art = CheckSavedPaintings();
            while (art.MoveNext()) yield return art.Current;
            yield break;
        }
        CheckPanelOverlap();
        var canvas = GameScreenManager.Instance.ssOverlayCanvas.transform;
        CanvasGroup[] Notices() => canvas.Cast<Transform>().Where(t => t.name == "PiShortcutNotice" && t.gameObject.activeSelf)
            .Select(t => t.GetComponent<CanvasGroup>()).OrderByDescending(g => g.transform.position.y).ToArray();
        var initial = Value(savedOptions, "SolarSafe");
        pressedKey = KeyCode.F11;
        yield return null;
        pressedKey = KeyCode.None;
        Require(Value(Saved(), "SolarSafe") != initial && Value(Active(), "SolarSafe") != initial,
            "Shortcut toggles saved and live setting");
        var first = Notices().Single();
        var focus = new GameObject("PiProbeFocus", typeof(RectTransform));
        focus.SetActive(false);
        focus.AddComponent<TMP_InputField>();
        var events = UnityEngine.EventSystems.EventSystem.current;
        var previousFocus = events.currentSelectedGameObject;
        events.SetSelectedGameObject(focus);
        pressedKey = KeyCode.F11;
        yield return null;
        pressedKey = KeyCode.None;
        events.SetSelectedGameObject(previousFocus);
        Object.Destroy(focus);
        Require(Value(Saved(), "SolarSafe") != initial && Notices().Length == 1, "Text entry suppresses shortcuts");
        foreach (var key in new[] { KeyCode.F9, KeyCode.F10, KeyCode.F11 })
        {
            pressedKey = key;
            yield return null;
            pressedKey = KeyCode.None;
        }
        yield return null;
        var pile = Notices();
        Require(first == null && pile.Length == 3 && pile.All(n => n.alpha == 1 && !n.blocksRaycasts) &&
            pile[0].transform.position.y > pile[1].transform.position.y && pile[1].transform.position.y > pile[2].transform.position.y,
            "Fourth notice evicts oldest, three non-blocking notices remain");
        string Caption(int i) => pile[i].GetComponentInChildren<TextMeshProUGUI>().text;
        Log(string.Join(" | ", Enumerable.Range(0, 3).Select(Caption)));
        Require(Value(Saved(), "SolarSafe") == initial && Value(Active(), "SolarSafe") == initial &&
            Value(Saved(), "SolarClear") != Value(Active(), "SolarClear") &&
            (Caption(2).Contains("重启") || Caption(2).Contains("restart")), "Second press restores state, restart-only switch saved");
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "shortcuts.png"));
        yield return new WaitForSecondsRealtime(4f);
        Require(Notices().Length == 3 && pile[0].alpha == 1, "Notices hold while paused");
        bool fading = false;
        for (float end = Time.unscaledTime + 2f; Time.unscaledTime < end && pile[0] != null;)
        {
            fading |= pile[0].alpha > 0 && pile[0].alpha < 1;
            yield return null;
        }
        Require(fading && Notices().Length == 0 && pile.All(g => g == null), "Fade and destroy notices");
        Require((bool)save.Invoke(null, new[] { savedOptions }), "Restore switches");
        var draft = AccessTools.Method(typeof(object), "MemberwiseClone").Invoke(savedOptions, null);
        var screenSpeed = SpeedControlScreen.Instance;
        var tint = Vignette.Instance.defaultColor;
        float previousSpeed = screenSpeed.ultraSpeed;
        void Change(string name, object value) => options.GetProperty(name).SetValue(draft, value);
        Change("NoVignette", true);
        Change("CustomSpeed", true);
        Change("Speed3", 7);
        Require((bool)save.Invoke(null, new[] { draft }) && Vignette.Instance.defaultColor.a == 0 &&
            screenSpeed.ultraSpeed == 7 && screenSpeed.IsPaused, "Live vignette and speed");
        Require((bool)save.Invoke(null, new[] { savedOptions }) && Vignette.Instance.defaultColor == tint &&
            screenSpeed.ultraSpeed == previousSpeed, "Restored vignette and speed");
        Require(Value(Active(), "AlignBuildCategories") == Enabled, "Initial build category setting");
        var alignment = CheckCategoryAlignment(enabled =>
        {
            var copy = AccessTools.Method(typeof(object), "MemberwiseClone").Invoke(savedOptions, null);
            options.GetProperty("AlignBuildCategories").SetValue(copy, enabled);
            Require((bool)save.Invoke(null, new[] { copy }), "Save category alignment " + enabled);
        });
        while (alignment.MoveNext()) yield return alignment.Current;
        var pad = Components.Telepads.Items.FirstOrDefault();
        Log("Telepad " + (pad != null) + ", live Duplicants " + Components.LiveMinionIdentities.Items.Count);
        if (File.Exists(Path.Combine(folder, "reload")))
        {
            Require(!SaveGame.Instance.sandboxEnabled && !Game.Instance.debugWasUsed, "Cleared sandbox and debug flags on disk");
            var history = SaveGame.Instance.GetComponent("PackageHistory");
            Require(history != null && Traverse.Create(history).Field("id").GetValue<string>() == "Algae",
                "Package history restored from save");
            Require(Immigration.Instance.RandomCarePackage().id == "Algae", "Restored package offered");
            CheckEruption(true);
            CheckSavedPipes();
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
        TimeOfDay.Instance.SetEclipse(true);
        Require(Traverse.Create(TimeOfDay.Instance).Field("isEclipse").GetValue<bool>() != Enabled, "Eclipse event switch");
        TimeOfDay.Instance.SetEclipse(false);
        CheckUtilityPlans();
        if (!Enabled)
        {
            CheckEruption(false);
            Require(!Value(Active(), "PreventLiquidPipePhaseChange") && !Value(Active(), "PreventGasPipePhaseChange"),
                "Both pipe phase settings default off");
            var phases = CheckPipePhases((liquid, gas, damage) =>
            {
                var copy = AccessTools.Method(typeof(object), "MemberwiseClone").Invoke(savedOptions, null);
                options.GetProperty("PreventLiquidPipePhaseChange").SetValue(copy, liquid);
                options.GetProperty("PreventGasPipePhaseChange").SetValue(copy, gas);
                options.GetProperty("LiquidPipe").SetValue(copy, damage);
                options.GetProperty("GasPipe").SetValue(copy, damage);
                Require((bool)save.Invoke(null, new[] { copy }), $"Live pipe settings liquid={liquid} gas={gas} HP={damage}");
            });
            while (phases.MoveNext()) yield return phases.Current;
            Require((bool)save.Invoke(null, new[] { savedOptions }), "Restore pipe settings");
            Require(Assets.GetBuildingDef(JuicerConfig.ID).PlacementOffsets.Length == 12, "Original juicer footprint");
            Require(!TUNING.BUILDINGS.PLANORDER.Any(p => p.buildingAndSubcategoryData != null &&
                p.buildingAndSubcategoryData.Any(b => b.Key == "OvoniWildPlant" || b.Key.StartsWith("OvoniFrame"))),
                "Additional buildings hidden by default");
            yield break;
        }
        var gridTest = CheckBuildingGrid((columns, rows) =>
        {
            var copy = AccessTools.Method(typeof(object), "MemberwiseClone").Invoke(savedOptions, null);
            options.GetProperty("BuildColumns").SetValue(copy, columns);
            options.GetProperty("BuildRows").SetValue(copy, rows);
            Require((bool)save.Invoke(null, new[] { copy }), $"Save grid {columns} x {rows}");
        });
        while (gridTest.MoveNext()) yield return gridTest.Current;
        var digging = CheckDigging(enabled =>
        {
            var copy = AccessTools.Method(typeof(object), "MemberwiseClone").Invoke(savedOptions, null);
            options.GetProperty("DigNeutronium").SetValue(copy, enabled);
            Require((bool)save.Invoke(null, new[] { copy }), "Set neutronium permission " + enabled);
        });
        while (digging.MoveNext()) yield return digging.Current;
        var tile = Assets.GetBuildingDef(TileConfig.ID);
        var trim = tile.DecorBlockTileInfo.decor;
        Require(trim.Any(d => d.name == "tops_center" && d.variants != null && d.variants.Length > 0),
            "Clean floor keeps the continuous tile surface");
        foreach (var name in new[] { "tops", "bottoms" })
            Require(trim.Any(d => d.name == name) && trim.Where(d => d.name == name).All(d => d.variants == null),
                "Clean floor hides " + name);
        Require(tile.DecorBlockTileInfo.decor.Where(d => d.name.StartsWith("inside_"))
            .All(d => d.variants == null && d.sortOrder == -2), "Trim visibility and sorting");
        var plan = PlanScreen.Instance;
        plan.OpenCategoryByName("Food");
        yield return null;
        var grill = Assets.GetBuildingDef(CookingStationConfig.ID);
        plan.OnSelectBuilding(plan.activeCategoryBuildingToggles[grill].gameObject, grill);
        var info = plan.ProductInfoScreen;
        info.ToggleExpandedInfo(true);
        yield return new WaitForSecondsRealtime(0.4f);
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "build.png"));
        yield return new WaitForSecondsRealtime(0.3f);
        var details = info.BGPanel.Find("PiDetails");
        if (details != null)
            Require(info.ProductDescriptionPane.transform.IsChildOf(details) &&
                info.ProductEffectsPane.transform.IsChildOf(details), "Split building details");
        info.ToggleExpandedInfo(false);
        Require(details == null || !info.ProductDescriptionPane.transform.IsChildOf(details),
            "Restored building details");
        plan.CloseCategoryPanel(false);
        foreach (string name in new[] { "jobsInfo", "consumablesInfo", "vitalsInfo", "scheduleInfo" })
        {
            var menu = ManagementMenu.Instance;
            menu.OnButtonClick(Traverse.Create(menu).Field(name).GetValue<ManagementMenu.ManagementMenuToggleInfo>());
            yield return new WaitForSecondsRealtime(0.5f);
            var table = name == "jobsInfo" ? (TableScreen)Object.FindFirstObjectByType<JobsTableScreen>() :
                name == "vitalsInfo" ? (TableScreen)Object.FindFirstObjectByType<VitalsTableScreen>() :
                Object.FindFirstObjectByType<ConsumablesTableScreen>();
            if (name != "scheduleInfo")
            {
                Require(table != null && ((RectTransform)table.transform).rect.height >= 0.7f *
                    Screen.height / table.GetComponentInParent<Canvas>().rootCanvas.scaleFactor &&
                    LayoutUtility.GetFlexibleHeight((RectTransform)table.header_content_transform) == 0,
                    "Expanded list with compact header " + name);
            }
            else Require(Object.FindFirstObjectByType<ScheduleScreen>().GetComponent<LayoutElement>()
                .preferredHeight > 604, "Expanded schedule");
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
            yield return new WaitForSecondsRealtime(0.3f);
            menu.CloseAll();
            yield return null;
        }
        foreach (string kind in new[] { "Wire", "Conductive", "Liquid", "Gas" })
            foreach (int span in new[] { 2, 3 })
            {
                var def = Assets.GetBuildingDef("OvoniFrame" + kind + span);
                Require(def != null && def.WidthInCells == span + 2 &&
                    def.UtilityOutputOffset.x - def.UtilityInputOffset.x == span + 1, kind + " span " + span);
                var link = def.BuildingComplete.GetComponent<WireUtilityNetworkLink>();
                Require(link != null ? link.link2.x - link.link1.x == span + 1 :
                    def.BuildingComplete.GetComponent<ConduitBridge>() != null, "Bridge components");
            }
        Require(Assets.GetBuildingDef(JuicerConfig.ID).PlacementOffsets.Length == 9, "Juicer 3x3");
        Require(Assets.GetBuildingDef(TravelTubeConfig.ID).BuildLocationRule == BuildLocationRule.Anywhere,
            "Transit tube placement");
        var drainer = Build(BottleEmptierConduitLiquidConfig.ID);
        yield return null;
        Require(drainer.GetComponent<Storage>().capacityKg == 1600, "Drainer capacity");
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
        var gasSensor = Build(LogicPressureSensorGasConfig.ID);
        var timer = Build(LogicTimerSensorConfig.ID);
        var loader = Build(SolidConduitInboxConfig.ID);
        yield return new WaitForSecondsRealtime(0.3f);
        SelectTool.Instance.Select(gasSensor.GetComponent<KSelectable>());
        yield return new WaitForSecondsRealtime(0.3f);
        var threshold = Object.FindFirstObjectByType<ThresholdSwitchSideScreen>();
        Require(threshold != null && Traverse.Create(threshold).Field("numberInput").GetValue<KNumberInputField>()
            .maxValue == 999999, "Expanded threshold input");
        Traverse.Create(threshold).Method("ReceiveValueFromInput", 345000f).GetValue();
        var pressure = gasSensor.GetComponent<LogicPressureSensor>();
        Require(Mathf.Approximately(pressure.Threshold, 345f) && pressure.RangeMax == 20f,
            "Mass conversion and original slider range");
        SelectTool.Instance.Select(timer.GetComponent<KSelectable>());
        yield return new WaitForSecondsRealtime(0.3f);
        var timing = Object.FindFirstObjectByType<TimerSideScreen>();
        Require(timing != null && Traverse.Create(timing).Field("maxCycles").GetValue<float>() == 100,
            "100 cycle timer");
        SelectTool.Instance.Select(null);
        var loaderOp = loader.GetComponent<Operational>();
        var storage = Traverse.Create(loader.GetComponent<SolidConduitInbox>()).Field("filteredStorage").GetValue<FilteredStorage>();
        loaderOp.SetFlag(LogicOperationalController.LogicOperationalFlag, false);
        Require(!Traverse.Create(storage).Method("IsFunctional").GetValue<bool>(), "Red disables loader input");
        loaderOp.SetFlag(LogicOperationalController.LogicOperationalFlag, true);
        Require(Traverse.Create(storage).Method("IsFunctional").GetValue<bool>(), "Green restores loader input");
        Change("WideSensors", false);
        Change("LongTimers", false);
        Change("LargeDrainer", false);
        Require((bool)save.Invoke(null, new[] { draft }) && drainer.GetComponent<Storage>().capacityKg == 200,
            "Live capacity reset");
        timing.SetTarget(timer);
        threshold.SetTarget(gasSensor);
        Require(Traverse.Create(timing).Field("maxCycles").GetValue<float>() == 10 &&
            Traverse.Create(threshold).Field("numberInput").GetValue<KNumberInputField>().maxValue == 20000,
            "Restored timer and pressure limits");
        Require((bool)save.Invoke(null, new[] { savedOptions }), "Restore test options");
        var terrain = Assets.GetBuildingDef("OvoniNaturalTile");
        var wild = Assets.GetBuildingDef("OvoniWildPlant");
        Tag mealwood = BasicSingleHarvestPlantConfig.SEED_ID;
        Require(Assets.IsTagCountable(GameTags.Seed) &&
            MaterialSelector.GetValidMaterials(GameTags.Seed).Contains(mealwood), "Plantable seed materials");
        int soil = Enumerable.Range(10 * Grid.WidthInCells, Grid.CellCount - 20 * Grid.WidthInCells)
            .First(c => Grid.WorldIdx[c] == ClusterManager.Instance.activeWorldId && Grid.Visible[c] > 0 &&
                Enumerable.Range(0, 4).All(i => !Grid.Solid[c + i * Grid.WidthInCells] &&
                    Grid.Objects[c + i * Grid.WidthInCells, (int)ObjectLayer.Building] == null &&
                    Grid.Objects[c + i * Grid.WidthInCells, (int)ObjectLayer.Plants] == null));
        terrain.Build(soil, Orientation.Neutral, null, new Tag[] { "Dirt" }, 295f, false);
        screenSpeed.Unpause(false);
        yield return new WaitForSecondsRealtime(1.5f);
        screenSpeed.Pause(false);
        Log($"Terrain {soil} {Grid.Element[soil].id} {Grid.Mass[soil]}");
        Require(Grid.Element[soil].id == SimHashes.Dirt && Mathf.Abs(Grid.Mass[soil] - 100) < 0.1f, "Natural tile");
        var position = Grid.CellToPosCBC(Grid.CellAbove(soil), Grid.SceneLayer.Ore);
        var seed = GameUtil.KInstantiate(Assets.GetPrefab(mealwood), position, Grid.SceneLayer.Ore);
        seed.SetActive(true);
        screenSpeed.Unpause(false);
        yield return new WaitForSecondsRealtime(1.2f);
        screenSpeed.Pause(false);
        bool sandbox = Game.Instance.SandboxModeActive;
        Game.Instance.SandboxModeActive = true;
        yield return null;
        plan.OpenCategoryByName("Farm");
        yield return null;
        plan.OnSelectBuilding(plan.activeCategoryBuildingToggles[wild].gameObject, wild);
        var materials = plan.ProductInfoScreen.materialSelectionPanel;
        yield return null;
        Require(materials.GetComponentInChildren<MaterialSelector>().ElementToggles.ContainsKey(mealwood), "Seed in menu");
        materials.ForceSelectPrimaryTag(mealwood);
        yield return new WaitForSecondsRealtime(0.4f);
        var filter = materials.transform.Find("PiSeedFilter");
        Require(filter != null && filter.gameObject.activeInHierarchy && materials.CurrentSelectedElement == mealwood,
            "Seed variety selection");
        filter.GetComponent<Button>().onClick.Invoke();
        // Place the order with the current selection before the menu can refresh.
        var site = wild.Instantiate(position, Orientation.Neutral, new[] { mealwood });
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "plant.png"));
        yield return new WaitForSecondsRealtime(0.3f);
        var order = site.GetComponent<Constructable>();
        var orderFilter = Traverse.Create(site.GetComponent("SeedOrder")).Field("requested").GetValue<string>();
        Log($"Requested {orderFilter} expected {seed.GetComponent<MutantPlant>().SubSpeciesID}");
        Require(Traverse.Create(order).Field("fetchList").GetValue<FetchList2>().FetchOrders
            .Any(o => o.Tags.Contains(mealwood) && o.TotalAmount == 1 &&
                o.RequiredTag == seed.GetComponent<MutantPlant>().SubSpeciesID), "Order one original seed");
        plan.CloseCategoryPanel(false);
        Game.Instance.SandboxModeActive = sandbox;
        site.GetComponent<Storage>().Store(seed);
        Traverse.Create(order).Method("OnCompleteWork", new[] { typeof(WorkerBase) }).GetValue(dupe.GetComponent<WorkerBase>());
        yield return new WaitForSecondsRealtime(0.5f);
        Require(Object.FindObjectsByType<SeedProducer>(FindObjectsSortMode.None)
            .Any(p => Grid.PosToCell(p) == Grid.CellAbove(soil) && p.PrefabID() == BasicSingleHarvestPlantConfig.ID),
            "Wild mealwood from delivered seed");
        int empty = soil + 3 * Grid.WidthInCells;
        wild.Build(empty, Orientation.Neutral, null, new[] { mealwood }, 295f, false);
        yield return new WaitForSecondsRealtime(0.4f);
        Require(Components.PlantableSeeds.Items.Any(p => Grid.PosToCell(p) == empty && p.PrefabID() == mealwood),
            "Seed refunded on invalid terrain");
        int rail = loader.GetComponent<Building>().GetUtilityOutputCell();
        Place(SolidConduitConfig.ID, rail);
        var bridge = Build("OvoniFrameLiquid3", drainer.GetComponent<Building>().GetUtilityOutputCell()).GetComponent<Building>();
        int inlet = bridge.GetUtilityInputCell(), outlet = bridge.GetUtilityOutputCell();
        Place(LargeLiquid, inlet);
        Place(LiquidConduitConfig.ID, outlet);
        screenSpeed.Unpause(false);
        yield return new WaitForSecondsRealtime(1.2f);
        screenSpeed.Pause(false);
        var pipes = Game.Instance.liquidConduitFlow;
        Require(outlet - inlet == 4 && pipes.AddElement(inlet, SimHashes.Water, 4f, 295, byte.MaxValue, 0) == 4f,
            "Three-cell crossing inlet");
        pipes.FreezeConduitContents(pipes.GetConduit(inlet).idx);
        pipes.MeltConduitContents(pipes.GetConduit(inlet).idx);
        Require(pipes.GetContents(inlet).mass == 4f, "Large pipe retains water on both phase callbacks");
        Traverse.Create(bridge.GetComponent<ConduitBridge>()).Method("ConduitUpdate", 0.2f).GetValue();
        Require(pipes.GetContents(inlet).mass == 0 && pipes.GetContents(outlet).mass == 4f, "Water crossed bridge");
        var utilities = CheckUtilities();
        while (utilities.MoveNext()) yield return utilities.Current;
        var dispenser = loader.GetComponent<SolidConduitDispenser>();
        var freight = Util.KInstantiate(Assets.GetPrefab("Dirt"), loader.transform.position);
        freight.GetComponent<PrimaryElement>().Mass = 1;
        freight.SetActive(true);
        dispenser.storage.Store(freight);
        foreach (var flag in loaderOp.Flags.Keys.ToArray()) loaderOp.SetFlag(flag, true);
        loaderOp.SetFlag(LogicOperationalController.LogicOperationalFlag, false);
        Traverse.Create(dispenser).Method("ConduitUpdate", 0.2f).GetValue();
        Require(dispenser.IsDispensing && !dispenser.alwaysDispense && !Game.Instance.solidConduitFlow.IsConduitEmpty(rail),
            "Red flushes inventory to rail and restores dispenser mode");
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
        Change("CleanSave", true);
        Require((bool)save.Invoke(null, new[] { draft }), "Enable clean save");
        bool priorSandbox = SaveGame.Instance.sandboxEnabled, priorDebug = Game.Instance.debugWasUsed;
        SaveGame.Instance.sandboxEnabled = Game.Instance.debugWasUsed = true;
        SaveLoader.Instance.Save(Path.Combine(folder, "printed.sav"), false, false);
        Require(SaveGame.Instance.sandboxEnabled && Game.Instance.debugWasUsed, "Running sandbox and debug state preserved");
        SaveGame.Instance.sandboxEnabled = priorSandbox;
        Game.Instance.debugWasUsed = priorDebug;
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
