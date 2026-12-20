using System;
using System.Collections;
using System.IO;
using System.Linq;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public sealed class SweepProbe : KMod.UserMod2
{
    private static string Folder;
    private static bool started;

    public override void OnLoad(Harmony harmony)
    {
        string marker = Path.Combine(path, "SweepProbe.run");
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
        yield return new WaitForSecondsRealtime(2f);
        var checks = CheckSweep();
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

    private static IEnumerator CheckSweep()
    {
        // Only close the one-button mod mismatch notice for the save copy.
        foreach (var dialog in UnityEngine.Object.FindObjectsByType<ConfirmDialogScreen>(FindObjectsSortMode.None))
        {
            var ui = Traverse.Create(dialog);
            string message = ui.Field("popupMessage").GetValue<LocText>().text;
            if (!ui.Field("cancelButton").GetValue<GameObject>().activeSelf &&
                !ui.Field("configurableButton").GetValue<GameObject>().activeSelf &&
                (message.Contains("Research Queue") || message.Contains("Sweep Presets")))
                dialog.Deactivate();
        }
        yield return new WaitForSecondsRealtime(1f);
        var pos = Components.LiveMinionIdentities.Items.First().transform.position;
        Clearable Drop(SimHashes type)
        {
            var element = ElementLoader.FindElementByHash(type);
            DiscoveredResources.Instance.Discover(element.tag, element.materialCategory);
            return element.substance.SpawnResource(pos, 10f, 295f, byte.MaxValue, 0, true).GetComponent<Clearable>();
        }
        string expected = Path.Combine(Folder, "expected.txt");
        bool reload = File.Exists(expected);
        var target = reload ? null : Drop(SimHashes.SandStone);
        var other = reload ? null : Drop(SimHashes.Granite);
        ClearTool.Instance.Activate();
        for (int i = 0; i < 12; i++) yield return null;
        var root = (RectTransform)ToolMenu.Instance.transform.Find("SweepPresets");
        var side = root.Find("Sidebar");
        var details = root.Find("Details/Content");
        var list = side.Find("Presets").GetComponentInChildren<ScrollRect>(true);
        var materials = details.Find("Materials").GetComponentInChildren<ScrollRect>(true);
        var title = details.Find("Edit/NameBar/Name").GetComponentInChildren<TMP_InputField>(true);
        var query = details.Find("Find/Search").GetComponentInChildren<TMP_InputField>(true);
        var pinned = side.Find("Pinned/All");
        void Click(Transform t)
        {
            if (t.GetComponentInChildren<MultiToggle>() is MultiToggle check)
                check.onClick.Invoke();
            else if (t.GetComponentInChildren<KToggle>() is KToggle arrow)
                arrow.isOn = !arrow.isOn;
            else
                t.GetComponentInChildren<Button>().onClick.Invoke();
        }
        bool HasIcon(Transform row) => row.GetComponentsInChildren<Image>().Any(x => x.name == "Image" && x.sprite != null);
        void CheckHit(Transform target)
        {
            var rect = (RectTransform)target;
            var raycaster = rect.GetComponentInParent<GraphicRaycaster>();
            var pointer = new PointerEventData(UnityEngine.EventSystems.EventSystem.current);
            pointer.position = RectTransformUtility.WorldToScreenPoint(raycaster.eventCamera, rect.TransformPoint(rect.rect.center));
            var hits = new System.Collections.Generic.List<RaycastResult>();
            UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer, hits);
            Require(hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(rect),
                "Hit test " + rect.name + " " + string.Join(",", hits.Take(4).Select(hit => hit.gameObject.name)));
        }
        void Shot(string name)
        {
            Canvas.ForceUpdateCanvases();
            var corners = new Vector3[4];
            root.GetWorldCorners(corners);
            Log(name + " " + root.rect + " " + corners[0] + " - " + corners[2]);
            ScreenCapture.CaptureScreenshot(Path.Combine(Folder, name + ".png"));
        }
        Shot("default");
        yield return null;
        Require(root.gameObject.activeInHierarchy && pinned.gameObject.activeInHierarchy &&
            !details.gameObject.activeInHierarchy, "Pinned default");
        if (reload)
        {
            Require(list.content.childCount == 9, "Saved preset count");
            Click(list.content.GetChild(8));
            Require(title.text == File.ReadAllText(expected) &&
                list.content.GetChild(8).Find("Button/Count/Label").GetComponent<TextMeshProUGUI>().text == "1",
                "Reloaded name and selected item");
            query.text = SimHashes.SandStone.CreateTag().ProperNameStripLink();
            yield return null;
            var saved = materials.content.Find("Item/Select");
            Require(saved.GetComponentInChildren<MultiToggle>().CurrentState == 1 &&
                !HasIcon(saved), "Reloaded sandstone and hidden icons");
            yield break;
        }
        Require(list.content.childCount == 0 && !list.gameObject.activeInHierarchy &&
            root.rect.height < 100 && root.rect.width < 160, "Compact default with All only");
        CheckHit(pinned);
        CheckHit(side.Find("Pinned/Add"));
        for (int i = 0; i < 4; i++) Click(side.Find("Pinned/Add"));
        for (int i = 0; i < 4; i++)
        {
            Click(list.content.GetChild(0));
            Click(details.Find("Edit/NameBar/Delete"));
            Click(details.Find("Edit/Confirm/Accept"));
            yield return null;
        }
        Require(list.content.childCount == 0 && !details.gameObject.activeInHierarchy &&
            pinned.gameObject.activeInHierarchy, "Delete all four including the last");
        for (int i = 0; i < 10; i++) Click(side.Find("Pinned/Add"));
        for (int i = 0; i < 6; i++) yield return null;
        Shot("added");
        CheckHit(title.transform);
        CheckHit(details.Find("Find/Search"));
        Require(details.Find("Find/Reset") == null && ((RectTransform)query.transform).rect.height == 30 &&
            query.GetComponent<Image>().color == (Color)new Color32(18, 21, 32, 255),
            "Compact search without a clear button");
        query.text = "test";
        ExecuteEvents.Execute(query.gameObject, new PointerEventData(UnityEngine.EventSystems.EventSystem.current)
            { button = PointerEventData.InputButton.Right }, ExecuteEvents.pointerClickHandler);
        Require(query.text == "" && title.text.Length > 0, "Right click clears only search");
        yield return null;
        CheckHit(details.Find("Edit/NameBar/Delete"));
        CheckHit(list.content.GetChild(9));
        yield return null;
        Require(list.verticalScrollbar.gameObject.activeInHierarchy && list.verticalNormalizedPosition < 0.01f &&
            list.viewport.rect.height > 120 && pinned.gameObject.activeInHierarchy, "Scrollbar and pinned row");
        Click(details.Find("Edit/NameBar/Delete"));
        Click(details.Find("Edit/Confirm/Cancel"));
        Require(list.content.childCount == 10 && title.gameObject.activeInHierarchy, "Cancel deletion");
        Click(details.Find("Edit/NameBar/Delete"));
        Click(details.Find("Edit/Confirm/Accept"));
        yield return null;
        Require(list.content.childCount == 9 && !details.gameObject.activeInHierarchy, "Delete and reset");
        Click(list.content.GetChild(8));
        title.Select();
        title.ActivateInputField();
        yield return null;
        yield return null;
        Require(title.isFocused, "Name field accepts focus");
        title.text = "基地清理 - 只清扫这一种材料的长名称示例";
        title.DeactivateInputField();
        var name = list.content.GetChild(8).Find("Button/Name/Label").GetComponent<TextMeshProUGUI>();
        Require(name.text == title.text, "Rename");
        yield return null;
        Require(name.isTextTruncated, "Long name ellipsis");
        title.text = "可食用物";
        title.onEndEdit.Invoke(title.text);
        yield return null;
        var group = materials.content.Find("Category");
        Click(group.Find("Toggle"));
        Click(group.Find("Expand"));
        for (int i = 0; i < 6; i++) yield return null;
        Shot("materials");
        Require(side.position.x < details.position.x, "Preset tabs left of material filter");
        CheckHit(materials.content.Find("Category/Expand"));
        Require(root.GetComponentsInChildren<ToolTip>(true).Length == 0, "No hover tooltips");
        Require(root.rect.width < 440 && root.rect.height < 310, "Compact expanded size");
        CheckHit(materials.content.Find("Item/Select"));
        CheckHit(materials.content.Find("Category/Toggle"));
        var check = materials.content.Find("Item/Select").GetComponentInChildren<MultiToggle>();
        Require(check.CurrentState == 1 && check.toggle_image.sprite != null, "Visible checkbox mark");
        yield return null;
        Require(HasIcon(materials.content.Find("Item/Select")), "Item icon");
        Click(details.Find("Tools/Icons"));
        yield return null;
        Require(!HasIcon(materials.content.Find("Item/Select")), "Hide icons");
        title.text = "砂岩";
        title.onEndEdit.Invoke(title.text);
        var all = details.Find("Tools/All").GetComponentInChildren<MultiToggle>();
        Require(all.CurrentState == 2, "Partial selection");
        Click(details.Find("Tools/All"));
        Require(all.CurrentState == 1, "Select all");
        Click(details.Find("Tools/All"));
        Require(all.CurrentState == 0, "Clear selection");
        bool Marked(Clearable c) => Traverse.Create(c).Field("isMarkedForClear").GetValue<bool>();
        void Sweep(Clearable c) => Traverse.Create(ClearTool.Instance).Method("OnDragTool", Grid.PosToCell(c), 0).GetValue();
        Require(Grid.PosToCell(target) == Grid.PosToCell(other), "Two materials on the same tile");
        Sweep(target);
        Require(!Marked(target), "Empty preset");
        string material = target.gameObject.PrefabID().ProperNameStripLink();
        Log("Search " + material);
        query.text = material;
        yield return null;
        Log("Visible " + string.Join(" ", materials.content.GetComponentsInChildren<TextMeshProUGUI>().Select(t => t.text)));
        var item = materials.content.GetComponentsInChildren<MultiToggle>()
            .First(b => b.transform.parent.name == "Select" && b.GetComponentInChildren<LocText>().text == material);
        Click(item.transform);
        Sweep(target);
        Sweep(other);
        Require(Marked(target) && !Marked(other), "Filter " + material + " vs " + other.gameObject.PrefabID());
        Click(pinned);
        Sweep(other);
        Require(Marked(other), "All restores original sweep");
        File.WriteAllText(Path.Combine(Folder, "presets.txt"), name.text);
        SaveLoader.Instance.Save(Path.Combine(Folder, "presets.sav"), false, false);
    }
}
