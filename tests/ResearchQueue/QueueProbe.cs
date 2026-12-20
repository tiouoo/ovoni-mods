using System;
using System.Collections;
using System.IO;
using System.Linq;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public sealed class QueueProbe : KMod.UserMod2
{
    private static string Folder;
    private static bool started;

    public override void OnLoad(Harmony harmony)
    {
        string marker = Path.Combine(path, "QueueProbe.run");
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
        var checks = CheckQueue();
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

    private static string Order() => string.Join(",", Research.Instance.GetResearchQueue().Select(i => i.tech.Id));

    private static IEnumerator CheckQueue()
    {
        var research = Research.Instance;
        var screen = Traverse.Create(ManagementMenu.Instance).Field("researchScreen").GetValue<ResearchScreen>();
        var side = Traverse.Create(screen).Field("sideBar").GetValue<ResearchScreenSideBar>();
        Log("Loaded queue " + Order());
        string expected = Path.Combine(Folder, "expected.txt");
        if (File.Exists(expected))
            Require(Order() == File.ReadAllText(expected).Trim(), "Loaded saved order");
        screen.Show(true);
        Canvas.ForceUpdateCanvases();
        var tabs = side.GetComponentsInChildren<RectTransform>(true).Single(t => t.name == "QueueTabs");
        var list = (RectTransform)tabs.parent.Find("ResearchQueue");
        var scroll = list.GetComponent<ScrollRect>();
        void Open()
        {
            tabs.Find("Queue").GetComponent<Button>().onClick.Invoke();
            Canvas.ForceUpdateCanvases();
            Log(tabs.Find("Queue/Label").GetComponent<TextMeshProUGUI>().text + " " + list.rect);
            Require(list.gameObject.activeInHierarchy && list.rect.height > 200 && list.rect.width > 360
                && tabs.rect.width > 360, "Visible queue");
        }
        var controller = Global.GetInputManager().GetDefaultController();
        void Click(Tech tech, bool shift)
        {
            var mods = Traverse.Create(controller).Field("mActiveModifiers");
            var old = mods.GetValue<Modifier>();
            try
            {
                mods.SetValue(shift ? Modifier.Shift : (Modifier)0);
                Traverse.Create(screen.GetEntry(tech)).Method("OnResearchClicked").GetValue();
            }
            finally { mods.SetValue(old); }
        }
        var all = Db.Get().Techs.resources.Where(t => !t.IsComplete()).ToList();
        var roots = all.Where(t => t.ArePrerequisitesComplete()).ToList();
        var child = all.First(t => t.requiredTech.Count == 1 && roots.Contains(t.requiredTech[0]));
        var parent = child.requiredTech[0];
        var other = roots.First(t => t != parent);
        Click(other, false);
        Click(child, true);
        string ids = $"{other.Id},{parent.Id},{child.Id}";
        Require(Order() == ids, "Shift appends dependencies " + Order());
        Open();
        for (int i = 0; i < 6; i++) yield return null;
        RectTransform Row(Tech tech) => scroll.content.GetComponentsInChildren<RectTransform>().First(t => t.name == tech.Id);
        var data = new PointerEventData(UnityEngine.EventSystems.EventSystem.current);
        var first = Row(other);
        void CheckHit(RectTransform rect)
        {
            var raycaster = rect.GetComponentInParent<GraphicRaycaster>();
            data.position = RectTransformUtility.WorldToScreenPoint(raycaster.eventCamera, rect.TransformPoint(rect.rect.center));
            var hits = new System.Collections.Generic.List<RaycastResult>();
            UnityEngine.EventSystems.EventSystem.current.RaycastAll(data, hits);
            Log($"Pointer {data.position} at {rect.name} depth {rect.GetComponent<Image>().depth} ray {raycaster.name} {raycaster.enabled} hits " +
                string.Join(",", hits.Take(10).Select(hit => hit.gameObject.name + "/" + hit.module.name)));
            Require(hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(rect),
                "Hit test " + rect.name + " " + string.Join(",", hits.Take(4).Select(hit => hit.gameObject.name)));
        }
        CheckHit((RectTransform)tabs.Find("Queue"));
        CheckHit(first);
        var removeButton = (RectTransform)first.Find("Header/Remove");
        Require(removeButton.rect.size == Vector2.one * 36 && removeButton.GetComponent<Image>().color.a == 0 &&
            removeButton.Find("Icon").GetComponent<Image>().sprite.name == "Close", "Transparent remove icon");
        CheckHit(removeButton);
        first.GetComponent<IPointerClickHandler>().OnPointerClick(data);
        Require(Traverse.Create(screen).Field("zoomingToTarget").GetValue<bool>(), "Click zooms");
        first.GetComponent<IPointerEnterHandler>().OnPointerEnter(data);
        var popup = list.Find("QueueProgress");
        Require(popup != null && popup.childCount >= 3, "Hover progress");
        first.GetComponent<IPointerExitHandler>().OnPointerExit(data);
        void Drag(Tech move, Tech destination, bool up)
        {
            Canvas.ForceUpdateCanvases();
            var row = Row(move);
            var target = Row(destination);
            var ray = row.GetComponentInParent<GraphicRaycaster>();
            data.pointerPressRaycast = new RaycastResult { module = ray };
            data.position = RectTransformUtility.WorldToScreenPoint(data.pressEventCamera,
                row.TransformPoint(row.rect.center));
            row.GetComponent<IBeginDragHandler>().OnBeginDrag(data);
            data.position = RectTransformUtility.WorldToScreenPoint(data.pressEventCamera,
                target.TransformPoint(new Vector2(100, up ? -4 : target.rect.yMin + 4)));
            row.GetComponent<IDragHandler>().OnDrag(data);
            row.GetComponent<IEndDragHandler>().OnEndDrag(data);
        }
        Drag(child, other, true);
        Require(Order() == $"{parent.Id},{child.Id},{other.Id}", "Move up with prerequisite " + Order());
        Drag(parent, other, false);
        Require(Order() == ids, "Move down with dependent " + Order());
        var remove = Row(parent);
        remove.Find("Header/Remove").GetComponent<Button>().onClick.Invoke();
        Require(Order() == other.Id, "Removal keeps unrelated items");
        Click(child, true);
        Traverse.Create(screen.GetEntry(parent)).Method("OnResearchCanceled").GetValue();
        Require(Order() == other.Id, "Cancel in tree");
        Click(child, true);
        side.SetSearch(child.Name);
        Require(!list.gameObject.activeSelf, "Search returns to categories");
        Open();
        var presets = Traverse.Create(side).Field("filterButtons").GetValue<System.Collections.Generic.Dictionary<string, GameObject>>();
        presets.Values.First().GetComponent<MultiToggle>().onClick.Invoke();
        Require(!list.gameObject.activeSelf, "Preset returns to categories");
        Open();
        screen.Show(false);
        Require(!list.gameObject.activeSelf, "Hidden on close");
        screen.Show(true);
        Require(list.gameObject.activeSelf, "Restored on reopen");
        Drag(child, other, true);
        foreach (var cost in parent.costsByResearchTypeID.Where(pair => pair.Value > 0))
            research.AddResearchPoints(cost.Key, cost.Value);
        Require(Order() == $"{child.Id},{other.Id}" && research.GetActiveResearch().tech == child,
            "Completion respects order " + Order());
        screen.Show(false);
        File.WriteAllText(Path.Combine(Folder, "ordered.txt"), Order());
        SaveLoader.Instance.Save(Path.Combine(Folder, "ordered.sav"), false, false);
    }
}
