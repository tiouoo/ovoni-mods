using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Ovoni.Mods.NotificationControl;
using Ovoni.Options;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public sealed class NotificationProbe : KMod.UserMod2
{
    private static string Folder;
    private static bool started;

    public override void OnLoad(Harmony harmony)
    {
        string marker = Path.Combine(path, "NotificationProbe.run");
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
        var menu = UnityEngine.Object.FindFirstObjectByType<MainMenu>();
        var mods = Util.KInstantiateUI<ModsScreen>(ScreenPrefabs.Instance.modsMenu.gameObject, menu.transform.parent.gameObject);
        for (int i = 0; i < 15; i++) yield return null;
        var options = CheckOptions(mods);
        while (true)
        {
            try { if (!options.MoveNext()) break; }
            catch (Exception e) { Log(e.ToString()); App.Quit(); yield break; }
            yield return options.Current;
        }
        yield return null;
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

    private static void Click(Transform panel, string path) =>
        panel.Find(path).GetComponent<Button>().onClick.Invoke();

    private static IEnumerator CheckOptions(ModsScreen mods)
    {
        Canvas.ForceUpdateCanvases();
        var rows = Traverse.Create(mods).Field("displayedMods").GetValue<IEnumerable>();
        Log("Mod rows " + rows.Cast<object>().Count());
        var row = rows.Cast<object>().Single(r => Global.Instance.modManager.mods[Traverse.Create(r).Field("mod_index")
            .GetValue<int>()].staticID == "OvoniNotificationControl");
        Log("Found mod");
        var open = Traverse.Create(row).Field("rect_transform").GetValue<RectTransform>()
            .GetComponentsInChildren<Button>(true).Single(b => b.name == "OvoniOptions");
        Transform Open()
        {
            open.onClick.Invoke();
            Canvas.ForceUpdateCanvases();
            var dialog = mods.transform.parent.GetComponentsInChildren<OptionsScreen>().Last();
            return dialog.transform.Find("Panel");
        }
        var manage = open.GetComponentInParent<HierarchyReferences>().GetReference<KButton>("ManageButton");
        var background = manage.bgImage != null ? manage.bgImage : manage.GetComponent<Image>();
        Require(open.transform.GetSiblingIndex() + 1 == manage.transform.GetSiblingIndex() &&
            open.image.sprite == background.overrideSprite && open.image.type == background.type &&
            open.image.pixelsPerUnitMultiplier == background.pixelsPerUnitMultiplier &&
            open.colors.normalColor == (Color)new Color32(19, 124, 129, 255) &&
            open.GetComponentInChildren<TextMeshProUGUI>(true).fontSizeMax == 16,
            "Original mod list button next to subscription button");
        var panel = Open();
        Require(Open() == panel, "Opening the active options twice keeps one draft");
        for (int i = 0; i < 5; i++) yield return null;
        Require(panel.GetComponentsInChildren<Button>(true).Count(b => b.name == "Toggle") == 31 &&
            panel.Find("Close") == null && ((RectTransform)panel.Find("Bar")).rect.height == 42 &&
            ((RectTransform)panel.Find("Tab0")).rect.height == 29, "31 switches and compact options header");
        var last = (RectTransform)panel.Find("Page3/Reports");
        var footer = (RectTransform)panel.Find("Cancel");
        Require(-last.parent.GetComponent<RectTransform>().anchoredPosition.y - last.anchoredPosition.y +
            last.rect.height < -footer.anchoredPosition.y &&
            -footer.anchoredPosition.y + footer.rect.height <= ((RectTransform)panel).rect.height,
            "Last row and footer fit");
        Click(panel, "Reset");
        string Caption(string path) => panel.Find(path + "/Toggle/Label").GetComponent<TextMeshProUGUI>().text;
        var language = Ovoni.Common.OvoniLanguage.Current;
        string shown = language.Text("Shown", ("zh", "正常显示"));
        string disabled = language.Text("Disabled", ("zh", "已禁用"));
        const string oxygen = "Page1/LowOxygen";
        string Tooltip() => panel.Find(oxygen).GetComponent<ToolTip>().GetMultiString(0);
        Require(Caption("Page0/HideTutorials") == shown && Caption("Page0/ShowAll") == language.Text("Yes", ("zh", "是")),
            "Tutorial and button visibility labels");
        CheckHit(panel.Find("Page0/ShowAll/Toggle"));
        Click(panel, "Page0/ShowAll/Toggle");
        Click(panel, "Tab1");
        Require(panel.Find("Page1").gameObject.activeSelf && !panel.Find("Page0").gameObject.activeSelf, "Tab switch");
        Require(Caption(oxygen) == shown && Tooltip().Contains(language.Text("Click to disable", ("zh", "点击禁用"))) &&
            Tooltip().Contains(panel.Find(oxygen + "/Label").GetComponent<TextMeshProUGUI>().text), shown + " / " + Tooltip());
        Click(panel, oxygen + "/Toggle");
        Require(Caption(oxygen) == disabled && Tooltip().Contains(language.Text("Click to show", ("zh", "点击恢复显示"))) &&
            Caption("Page1/NoDocks") == shown, disabled + " / " + Tooltip());
        Require(Caption("Page2/Broken") == shown && Caption("Page3/Reports") == shown, "Other categories show default state");
        Click(panel, "Save");
        Require(!NotificationOptions.Instance.ShowAll && NotificationOptions.Instance.LowOxygen, "Save across pages");
        panel = Open();
        Require(Caption(oxygen) == disabled, "Disabled label survives reopening");
        Click(panel, "Reset");
        Require(Caption(oxygen) == shown, "Defaults restore the shown label");
        Click(panel, "Cancel");
        Require(!NotificationOptions.Instance.ShowAll, "Cancel keeps saved values");
        panel = Open();
        Click(panel, "Reset");
        Click(panel, "Save");
        Require(NotificationOptions.Instance.ShowAll && !NotificationOptions.Instance.LowOxygen, "Default settings");
        var builder = new OvoniOptionsBuilder<NumericProbe>().Add(nameof(NumericProbe.Limit), "Limit", "Limit");
        builder.Show(mods.transform.parent, open.GetComponentInParent<HierarchyReferences>().GetReference<LocText>("Title"), "Number");
        var numeric = mods.transform.parent.GetComponentsInChildren<OptionsScreen>().Last();
        var input = numeric.GetComponentInChildren<TMP_InputField>();
        Require(input.text == "4" && numeric.GetComponentInChildren<Slider>() != null, "Existing numeric option layout");
        numeric.Deactivate();
        mods.Deactivate();
    }

    public sealed class NumericProbe : OvoniOptions<NumericProbe>
    {
        [Option(1, 8)] public int Limit { get; set; } = 4;
    }

    private static Dictionary<string, string> Records(AlertRules target) =>
        Traverse.Create(target).Field("muted").GetValue<Dictionary<string, string>>();

    private static List<Notification> Visible =>
        Traverse.Create(NotificationScreen.Instance).Field("notifications").GetValue<List<Notification>>();

    private static List<KIconButtonMenu.ButtonInfo> Buttons(KMonoBehaviour target)
    {
        var buttons = Traverse.Create(Game.Instance.userMenu).Field("buttons")
            .GetValue<List<KeyValuePair<KIconButtonMenu.ButtonInfo, float>>>();
        buttons.Clear();
        target.Trigger((int)GameHashes.RefreshUserMenu);
        return buttons.Where(p => p.Value >= 12 && p.Value <= 14).OrderBy(p => p.Value).Select(p => p.Key).ToList();
    }

    private static bool Icon(Transform owner, StatusItem item)
    {
        var renderer = Traverse.Create(Game.Instance.statusItemRenderer);
        var handles = renderer.Field("handleTable").GetValue<Dictionary<int, int>>();
        return handles.TryGetValue(owner.GetInstanceID(), out int index) &&
            renderer.Field("entries").GetValue<StatusItemRenderer.Entry[]>()[index].statusItems.Contains(item);
    }

    private static IEnumerator CheckGeyser()
    {
        const string saltWater = "GeyserGeneric_salt_water";
        Require(Assets.GetPrefab(saltWater).GetComponent<AlertRules>() != null, "Salt water geyser prefab");
        var geyser = UnityEngine.Object.FindObjectsByType<Geyser>(FindObjectsSortMode.None)
            .OrderByDescending(g => g.GetComponent<KPrefabID>().PrefabTag == new Tag(saltWater))
            .First();
        var selectable = geyser.GetComponent<KSelectable>();
        var actions = Buttons(geyser);
        Require(actions.Count == 3, selectable.GetName() + " buttons: " + string.Join(", ", actions.Select(b => b.text)));

        var shortage = Db.Get().BuildingStatusItems.MaterialsUnavailable;
        var handle = Guid.Empty;
        if (!selectable.HasStatusItem(shortage))
            handle = selectable.AddStatusItem(shortage, new Dictionary<Tag, float> { [SimHashes.Sulfur.CreateTag()] = 1000f });
        yield return null;
        yield return null;
        var entry = StatusItemGroup.Entry.EmptyEntry;
        foreach (var status in selectable.GetStatusItemGroup())
            if (status.item == shortage) entry = status;
        Require(Visible.Contains(entry.notification) && Icon(geyser.transform, shortage), entry.GetName());
        actions[1].onClick();
        Require(!Visible.Contains(entry.notification) && !Icon(geyser.transform, shortage) && selectable.HasStatusItem(shortage),
            "Geyser shortage muted, details preserved");
        actions[0].onClick();
        var panel = UnityEngine.Object.FindFirstObjectByType<OptionsScreen>().transform.Find("Panel");
        Click(panel, "Clear");
        Click(panel, "Close");
        Require(Visible.Contains(entry.notification) && Icon(geyser.transform, shortage), "Geyser shortage restored");
        if (handle != Guid.Empty) selectable.RemoveStatusItem(handle);
    }

    private static IEnumerator CheckRules()
    {
        // An informational dialog can cover the HUD after loading the test copy.
        var dialog = UnityEngine.Object.FindFirstObjectByType<ConfirmDialogScreen>();
        if (dialog != null)
        {
            Log("Load dialog " + Traverse.Create(dialog).Field("popupMessage").GetValue<LocText>().text);
            dialog.Deactivate();
            yield return null;
        }
        var buildings = Components.BuildingCompletes.Items.Where(b => b.GetComponent<AlertRules>() != null).ToList();
        Require(buildings.Count > 0, "Loaded buildings " + buildings.Count);
        var saved = buildings.FirstOrDefault(b => Records(b.GetComponent<AlertRules>()).ContainsKey("*"));
        if (File.Exists(Path.Combine(Folder, "reload")))
        {
            Require(saved != null && Records(saved.GetComponent<AlertRules>()).Count >= 2, "Reloaded wildcard and individual rules");
            var fresh = new Notification("New after reload", 0, expires: false);
            saved.gameObject.AddOrGet<Notifier>().Add(fresh);
            yield return null;
            yield return null;
            Require(!Visible.Contains(fresh), "Still muted on reload");
            yield break;
        }
        Require(saved == null, "Old save defaults");
        Require(Components.LiveMinionIdentities.Items.All(m => m.GetComponent<AlertRules>() != null), "Duplicant controls");
        var missing = Assets.Prefabs.Where(p => p.GetComponent<KSelectable>() != null && p.GetComponent<AlertRules>() == null)
            .Select(p => p.PrefabTag.ToString()).ToList();
        Require(missing.Count == 0, "Selectable prefabs missing controls: " + missing.Count + " " + string.Join(", ", missing.Take(8)));
        foreach (string id in new[] { "Hatch", "HatchEgg", "BasicSingleHarvestPlant" })
            Require(Assets.GetPrefab(id).GetComponent<AlertRules>() != null, "Prefab " + id);
        var geyserChecks = CheckGeyser();
        while (geyserChecks.MoveNext()) yield return geyserChecks.Current;
        var pair = buildings.GroupBy(b => b.Def.PrefabID).First(g => g.Count() > 1);
        var first = pair.First();
        var other = pair.Skip(1).First();
        var target = first.GetComponent<AlertRules>();
        var source = first.gameObject.AddOrGet<Notifier>();
        var options = NotificationOptions.Instance;
        var actions = Buttons(first);
        Require(actions.Count == 3 && actions.All(b => !string.IsNullOrWhiteSpace(b.text)), string.Join(", ", actions.Select(b => b.text)));
        options.ShowManager = false;
        Require(Buttons(first).Count == 2, "Hide management button");
        options.ShowCurrent = false;
        Require(Buttons(first).Count == 1, "Hide current button");
        options.ShowAll = false;
        Require(Buttons(first).Count == 0, "Hide all buttons");
        options.ShowManager = options.ShowCurrent = options.ShowAll = true;
        var item = Db.Get().BuildingStatusItems.Broken;
        var select = first.GetComponent<KSelectable>();
        var handle = select.AddStatusItem(item);
        var one = new Notification("Probe A", 0, expires: false);
        var two = new Notification("Probe A", 0, expires: false);
        source.Add(one);
        other.gameObject.AddOrGet<Notifier>().Add(two);
        yield return null;
        yield return null;
        Require(Visible.Contains(one) && Visible.Contains(two) && Icon(first.transform, item), "Before muting");
        actions[1].onClick();
        Require(!Visible.Contains(one) && Visible.Contains(two) && !Icon(first.transform, item) &&
            select.HasStatusItem(item), "Current: isolated object, status preserved");
        var late = new Notification("Probe B", 0, expires: false);
        var repeat = new Notification("Probe A", 0, expires: false);
        source.Add(late);
        source.Add(repeat);
        yield return null;
        yield return null;
        Require(Visible.Contains(late) && !Visible.Contains(repeat), "New kind visible, repeated kind muted");
        actions[2].onClick();
        var future = new Notification("Probe C", 0, expires: false);
        source.Add(future);
        var transient = new Notification("Probe D", 0);
        source.Add(transient);
        yield return null;
        yield return null;
        Require(!Visible.Contains(future) && !Visible.Contains(late) && Records(target).ContainsKey("*"), "All including future untyped");
        Require(!Visible.Contains(transient) && transient.Notifier == null, "Temporary alert is not retained");
        var otherRules = other.GetComponent<AlertRules>();
        CopyBuildingSettings.ApplyCopy(other.GetComponent<KPrefabID>(), first.gameObject, first.GetComponent<KPrefabID>(),
            first.GetComponent<CopyBuildingSettings>());
        Require(Records(otherRules).ContainsKey("*") && !Visible.Contains(two), "Copy settings");
        actions[0].onClick();
        for (int i = 0; i < 5; i++) yield return null;
        var panel = UnityEngine.Object.FindFirstObjectByType<OptionsScreen>().transform.Find("Panel");
        Require(panel.Find("Close/Icon") != null && ((RectTransform)panel.Find("Bar")).rect.height == 42,
            "Rule dialog uses the shared close icon");
        CheckHit(panel.Find("Close"));
        CheckHit(panel.Find("Remove0"));
        Click(panel, "Remove0");
        Require(!Records(target).ContainsKey("*") && Visible.Contains(late) && !Visible.Contains(one), "Remove wildcard separately");
        Click(panel, "Clear");
        Require(Records(target).Count == 0 && Visible.Contains(one) && Icon(first.transform, item) && !Visible.Contains(two), "Restore without affecting copy");
        Click(panel, "Close");
        source.Add(transient);
        yield return null;
        yield return null;
        Require(Visible.Contains(transient), "Temporary alert can recur after restore");
        transient.Clear();
        select.RemoveStatusItem(handle);
        one.Clear();
        two.Clear();
        repeat.Clear();
        future.Clear();
        late.Clear();
        var damaged = buildings.First(b => b != other && Grid.IsVisible(Grid.PosToCell(b)) &&
            b.TryGetComponent<BuildingHP>(out var h) && !h.invincible && h.HitPoints > 1 && !h.NeedsRepairs && !h.destroyOnDamaged);
        var hp = damaged.GetComponent<BuildingHP>();
        var meter = Traverse.Create(hp).Field("smi").GetValue<BuildingHP.SMInstance>();
        bool HasBar() => Traverse.Create(meter).Field("progressBar").GetValue<ProgressBar>() != null;
        hp.DoDamage(1);
        yield return null;
        Require(HasBar(), "Damage bar appeared");
        Buttons(damaged)[1].onClick();
        Require(!HasBar() && hp.NeedsRepairs, "Damage hidden, repairs still required");
        Traverse.Create(damaged.GetComponent<AlertRules>()).Method("Restore", "damage").GetValue();
        Require(HasBar(), "Damage bar restored");
        hp.Repair(1);
        options.HideTutorials = true;
        var tutorial = new TutorialMessage(Tutorial.TutorialMessages.TM_Power, "Test", "Test", "Test");
        Messenger.Instance.QueueMessage(tutorial);
        Require(!Messenger.Instance.Messages.Contains(tutorial), "Tutorial suppressed");
        var oxygen = new Notification(STRINGS.MISC.NOTIFICATIONS.INSUFFICIENTOXYGENLASTCYCLE.NAME, NotificationType.Tutorial);
        source.Add(oxygen);
        yield return null;
        yield return null;
        Require(Visible.Contains(oxygen), "Tutorial switch preserves oxygen warning");
        oxygen.Clear();
        options.LowOxygen = options.NoDocks = options.Commute = options.Rot = true;
        var filtered = new[] { oxygen, new Notification(STRINGS.MISC.NOTIFICATIONS.SUIT_DROPPED.NAME, NotificationType.BadMinor),
            new Notification(STRINGS.UI.ENDOFDAYREPORT.TRAVELTIMEWARNING.WARNING_TITLE, NotificationType.BadMinor),
            new Notification(STRINGS.MISC.NOTIFICATIONS.FOODROT.NAME, NotificationType.BadMinor) };
        foreach (var n in filtered) source.Add(n);
        var keep = new Notification("Keep", NotificationType.BadMinor);
        source.Add(keep);
        yield return null;
        yield return null;
        Require(filtered.All(n => !Visible.Contains(n)) && Visible.Contains(keep), "Oxygen, docks, commute and rot only");
        CheckResearch(options);
        SaveLoader.Instance.Save(Path.Combine(Folder, "muted.sav"), false, false);
        var hatch = Util.KInstantiate(Assets.GetPrefab("Hatch"), Components.LiveMinionIdentities.Items.First().transform.position);
        hatch.SetActive(true);
        yield return null;
        Traverse.Create(hatch.GetComponent<AlertRules>()).Method("MuteAll").GetValue();
        var fertility = hatch.GetSMI<FertilityMonitor.Instance>();
        fertility.LayEgg();
        var egg = Traverse.Create(fertility).Field("egg").GetValue<GameObject>();
        fertility.ShowEgg();
        Require(Records(egg.GetComponent<AlertRules>()).ContainsKey("*"), "Egg inherited rules");
        yield return null;
        var previous = new HashSet<CreatureBrain>(UnityEngine.Object.FindObjectsByType<CreatureBrain>(FindObjectsSortMode.None));
        AccessTools.Method(typeof(IncubationMonitor), "SpawnBaby").Invoke(null, new object[] { egg.GetSMI<IncubationMonitor.Instance>() });
        var baby = UnityEngine.Object.FindObjectsByType<CreatureBrain>(FindObjectsSortMode.None).Single(b => !previous.Contains(b));
        Require(Records(baby.GetComponent<AlertRules>()).ContainsKey("*"), "Baby inherited rules");
        yield return null;
        previous.Add(baby);
        baby.gameObject.GetSMI<BabyMonitor.Instance>().SpawnAdult();
        var adult = UnityEngine.Object.FindObjectsByType<CreatureBrain>(FindObjectsSortMode.None).Single(b => !previous.Contains(b));
        Require(Records(adult.GetComponent<AlertRules>()).ContainsKey("*"), "Adult inherited rules");
    }

    private static void CheckResearch(NotificationOptions options)
    {
        var plan = PlanScreen.Instance;
        var entries = Traverse.Create(plan).Field("toggleEntries").GetValue<IEnumerable>().Cast<object>().ToList();
        List<Tag> Badges(object e) => Traverse.Create(e).Field("pendingResearchAttentions").GetValue<List<Tag>>();
        var station = Assets.GetBuildingDef("ResearchCenter");
        plan.OnResearchComplete(station);
        var category = entries.First(e => Badges(e).Contains(station.Tag));
        var toggle = Traverse.Create(category).Field("toggleInfo").GetValue<KIconToggleMenu.ToggleInfo>();
        plan.OpenCategoryByName(HashCache.Get().Get((HashedString)toggle.userData));
        options.FastClear = true;
        plan.CloseCategoryPanel(false);
        Require(Badges(category).Count == 0, "Fast clear");
        options.HideResearch = true;
        var tech = Db.Get().Techs.resources.First(t => !t.IsComplete() && t.ArePrerequisitesComplete() &&
            t.unlockedItems.Any(i => Assets.GetBuildingDef(i.Id) != null));
        Research.Instance.SetActiveResearch(tech, true);
        int CompletionCount()
        {
            int count = 0;
            foreach (var m in Messenger.Instance.Messages)
                if (m is ResearchCompleteMessage) count++;
            return count;
        }
        int before = CompletionCount();
        foreach (var cost in tech.costsByResearchTypeID.Where(p => p.Value > 0))
            Research.Instance.AddResearchPoints(cost.Key, cost.Value);
        Require(tech.IsComplete() && entries.All(e => Badges(e).Count == 0) &&
            CompletionCount() == before, "Research unlocked without badges or message");
    }
}
