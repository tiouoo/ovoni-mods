using System;
using System.Collections;
using System.IO;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class VaultProbe : KMod.UserMod2
{
    private static string folder;
    private static bool started;

    public override void OnLoad(Harmony harmony)
    {
        string marker = Path.Combine(path, "VaultProbe.run");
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
            __instance.StartCoroutine(Load());
        }

        private static IEnumerator Load()
        {
            for (int i = 0; i < 45; i++) yield return null;
            LoadScreen.DoLoad(Path.Combine(folder, "input.sav"));
        }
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
        var checks = CheckLayout();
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

    private static float Bottom(Transform transform)
    {
        var corners = new Vector3[4];
        ((RectTransform)transform).GetWorldCorners(corners);
        return corners[0].y;
    }

    private static IEnumerator CheckLayout()
    {
        var panel = PinnedResourcesPanel.Instance;
        var viewport = (RectTransform)panel.transform.parent;
        var vault = viewport.parent.Find("OvoniVaultPanel");
        var rows = panel.rowContainer.transform;
        bool favorite = File.Exists(Path.Combine(folder, "favorite"));
        Require((rows.GetComponent<VerticalLayoutGroup>() != null) == favorite &&
            rows.GetComponent<QuickLayout>().enabled != favorite, "Expected layout, Favorite Resources " + favorite);
        var header = vault.Find("Header");
        var shade = rows.parent.GetComponentsInChildren<Image>(true).Single(i => i.name == "OvoniResourceShade");
        var options = vault.Find("DisplayOptions");
        void Click(string path) => vault.Find(path).GetComponent<Button>().onClick.Invoke();
        Slider Channel(string name) => options.Find(name).GetComponent<Slider>();
        void SetFlag(string key, string control, int desired, int initial)
        {
            if (KPlayerPrefs.GetInt("OvoniFluidVault." + key, initial) != desired)
                Click("DisplayOptions/" + control);
        }

        Click("Settings");
        SetFlag("MeasureRows", "Compatibility", 0, 0);
        SetFlag("ResourceShade", "ResourceToggle", 1, 1);
        SetFlag("VaultShade", "VaultToggle", 1, 1);
        Require(options.gameObject.activeInHierarchy && !string.IsNullOrWhiteSpace(
            options.Find("Compatibility").GetComponentInChildren<LocText>().text), "Compatibility control");
        Click("DisplayOptions/ResetShade");
        Require(!shade.raycastTarget && shade.color == new Color(0, 0, 0, 0.7f), "Black at 70%");
        Channel("Opacity").value = 0;
        Require(shade.color.a == 0, "Transparent");
        Channel("Opacity").value = 100;
        Channel("Gray").value = 100;
        Require(shade.color == Color.white, "White at 100%");
        Channel("Gray").value = 37;
        Require(shade.color == new Color(0.37f, 0.37f, 0.37f), "Grayscale");
        Channel("Red").value = 0;
        Channel("Blue").value = 100;
        Channel("Opacity").value = 61;
        Color custom = new Color(0, 0.37f, 1, 0.61f);
        Require(shade.color == custom, "RGB shade");
        Click("DisplayOptions/ResourceToggle");
        Require(shade.color == Color.clear && vault.Find("Viewport").GetComponent<Image>().color == custom,
            "Independent resource toggle");
        Click("DisplayOptions/ResourceToggle");
        Click("DisplayOptions/Close");
        yield return new WaitForSecondsRealtime(0.6f);
        Require(KPlayerPrefs.GetInt("OvoniFluidVault.Opacity") == 61 &&
            KPlayerPrefs.GetInt("OvoniFluidVault.Color") == (37 << 8 | 100), "Saved preferences");

        if (!rows.gameObject.activeSelf) panel.headerButton.onClick();
        var stock = Traverse.Create(SaveGame.Instance.GetComponent("VaultInventory")).Method("GetStock", SimHashes.Water).GetValue();
        Traverse.Create(stock).Method("GetBatch", string.Empty).GetValue();
        yield return new WaitForSecondsRealtime(1.2f);
        float before = header.position.y;
        if (!favorite)
        {
            var inventory = ClusterManager.Instance.activeWorld.worldInventory;
            inventory.pinnedResources.Clear();
            inventory.notifyResources.Clear();
            var discoveries = DiscoveredResources.Instance.newDiscoveries;
            discoveries.Clear();
            panel.Refresh();
            yield return new WaitForSecondsRealtime(0.3f);
            before = header.position.y;
            var tag = AllResourcesScreen.Instance.units.Keys.First(t => inventory.GetAmount(t, false) > 0 &&
                Traverse.Create(panel).Method("IsDisplayedTag", t).GetValue<bool>());
            discoveries[tag] = Time.time;
            panel.Refresh();
            yield return new WaitForSecondsRealtime(0.3f);
            float bottom = Bottom(panel.seeAllButton.transform);
            Log($"Discovery {tag}, vault {before} -> {header.position.y}, footer {bottom}, shade {Bottom(shade.transform)}");
            Require(panel.clearNewButton.gameObject.activeInHierarchy && before > header.position.y &&
                bottom > header.position.y && Mathf.Abs(Bottom(shade.transform) - bottom) < 1f,
                "Discovery and clear button fit above vault");
            discoveries.Clear();
            panel.Refresh();
            yield return new WaitForSecondsRealtime(0.3f);
            Require(Mathf.Abs(before - header.position.y) < 1f, "Removing discovery releases both rows");
            foreach (var element in ElementLoader.elements.Where(e => !e.disabled && e.IsSolid &&
                !inventory.pinnedResources.Contains(e.tag)).Take(3))
                inventory.pinnedResources.Add(element.tag);
            panel.Populate();
            panel.Refresh();
            yield return new WaitForSecondsRealtime(0.3f);
            Require(header.position.y < before || panel.ConsumeMouseScroll, "New pins move vault down or scroll");
            Require(Bottom(panel.seeAllButton.transform) >= header.position.y || panel.ConsumeMouseScroll,
                "Footer clears vault");
        }

        // Add real row prefabs without editing the player's list of favorites.
        for (int i = 0; i < 80; i++)
            Util.KInstantiateUI(panel.linePrefab, panel.rowContainer, true);
        yield return new WaitForSecondsRealtime(0.5f);
        Require(shade.rectTransform.rect.width > 250 && shade.rectTransform.rect.height > 1500, "Shade spans rows");
        Require(Bottom(viewport) >= header.position.y && Bottom(vault) > 0 && panel.ConsumeMouseScroll &&
            vault.Find("Viewport").gameObject.activeInHierarchy &&
            viewport.GetComponent<RectMask2D>().enabled, "Long list clipped above visible vault");
        var scroll = viewport.GetComponent<ScrollRect>();
        scroll.OnScroll(new PointerEventData(UnityEngine.EventSystems.EventSystem.current) { scrollDelta = Vector2.down });
        Require(scroll.content.anchoredPosition.y > 0, "Resource wheel");
        Click("Settings");
        Click("DisplayOptions/Compatibility");
        yield return new WaitForSecondsRealtime(0.3f);
        Require(KPlayerPrefs.GetInt("OvoniFluidVault.MeasureRows") == 1 && Bottom(viewport) >= header.position.y,
            "Manual measurement");
        float open = header.position.y;
        panel.headerButton.onClick();
        yield return new WaitForSecondsRealtime(0.3f);
        Require(header.position.y > open && shade.rectTransform.rect.height == 0 && !panel.ConsumeMouseScroll,
            "Collapse releases height");
        panel.headerButton.onClick();
        yield return new WaitForSecondsRealtime(0.3f);
        Require(header.position.y < open + 1 && Bottom(viewport) >= header.position.y, "Reopen restores layout");
    }
}
