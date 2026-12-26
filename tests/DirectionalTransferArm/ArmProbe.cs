using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;

public sealed class ArmProbe : KMod.UserMod2
{
    private static string Folder;
    private static bool started;

    public override void OnLoad(Harmony harmony)
    {
        string marker = Path.Combine(path, "ArmProbe.run");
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
        var arms = new List<GameObject>();
        var items = new List<Pickupable>();
        try
        {
            var def = Assets.GetBuildingDef(SolidTransferArmConfig.ID);
            foreach (Orientation rotation in new[] { Orientation.Neutral, Orientation.R90, Orientation.R180, Orientation.R270 })
            {
                int cell = Grid.WidthInCells * 10;
                while (++cell < Grid.CellCount - Grid.WidthInCells * 10)
                {
                    if (Grid.WorldIdx[cell] == ClusterManager.Instance.activeWorldId && Grid.Visible[cell] > 0 &&
                        !Grid.Solid[cell] && !Grid.Solid[cell + 1] && Grid.Solid[cell + 1 - Grid.WidthInCells] &&
                        def.IsValidPlaceLocation(null, cell, rotation, out _))
                        break;
                }
                if (cell >= Grid.CellCount - Grid.WidthInCells * 10) throw new Exception("No space for " + rotation);
                var go = def.Build(cell, rotation, null, new List<Tag> { ElementLoader.FindElementByHash(SimHashes.Copper).tag }, 295f, false);
                go.SetActive(true);
                arms.Add(go);
                var copper = ElementLoader.FindElementByHash(SimHashes.Copper).substance;
                var item = copper.SpawnResource(Grid.CellToPosCCC(cell + 1, Grid.SceneLayer.Ore), 1f, 295f, 255, 0, true);
                items.Add(item.GetComponent<Pickupable>());
                Log("Built " + rotation + " at " + cell);
            }
        }
        catch (Exception e)
        {
            Log(e.ToString());
            App.Quit();
            yield break;
        }
        for (int i = 0; i < 30; i++) yield return null;
        try
        {
            PrepareArms(arms);
        }
        catch (Exception e)
        {
            Log(e.ToString());
            App.Quit();
            yield break;
        }
        SpeedControlScreen.Instance.Unpause(false);
        yield return new WaitForSecondsRealtime(3f);
        SpeedControlScreen.Instance.Pause(false);
        try
        {
            foreach (var go in arms)
            {
                Verify(go, 7, 7, 7, 7, false);
                Check(go, 1, 4, 6, 2, true);
                Check(go, 1, 4, 6, 2, false);
                Check(go, 0, 0, 0, 0, false);
                Check(go, 32, 3, 36, 0, true);
                CheckCachedScan(go);
                Check(go, 36, 3, 32, 0, true);
                Check(go, 36, 3, 32, 0, false);
                CheckCachedScan(go);
            }
            CheckItems(arms, items);
            Check(arms[0], 1, 4, 6, 2, true);
            arms[1].Trigger((int)GameHashes.CopySettings, arms[0]);
            Verify(arms[1], 1, 4, 6, 2, true);
            Log("PASS");
        }
        catch (Exception e) { Log(e.ToString()); }
        App.Quit();
    }

    private static void PrepareArms(List<GameObject> arms)
    {
        foreach (var go in arms)
        {
            var operational = go.GetComponent<Operational>();
            foreach (var flag in new List<Operational.Flag>(operational.Flags.Keys))
                operational.SetFlag(flag, true);
            AccessTools.Method(typeof(SolidTransferArm), "AsyncUpdate").Invoke(go.GetComponent<SolidTransferArm>(), null);
        }
    }

    private static void CheckCachedScan(GameObject go)
    {
        var arm = go.GetComponent<SolidTransferArm>();
        var control = Traverse.Create(go.GetComponent("DirectionalTransferArmControl"));
        var cache = control.Field("worldIds").GetValue<byte[]>();
        if (cache == null) throw new Exception("Expected a large reach scan");
        var scan = AccessTools.Method(typeof(SolidTransferArm), "AsyncUpdate");
        var cells = Traverse.Create(arm).Field("reachableCells").GetValue<HashSet<int>>();
        var before = new HashSet<int>(cells);
        var items = Traverse.Create(arm).Field("pickupables").GetValue<List<Pickupable>>();
        items.Add(null);
        if ((bool)scan.Invoke(arm, null) || !before.SetEquals(cells) || items.Contains(null))
            throw new Exception("Reused reach must still gather pickups");
        // Simulate an obsolete snapshot without modifying any real world ID.
        byte original = cache[0];
        cache[0] ^= 1;
        scan.Invoke(arm, null);
        if (cache[0] != original || !before.SetEquals(cells)) throw new Exception("Stale world map");
        if (!((ICheckboxControl)go.GetComponent("DirectionalTransferArmControl")).GetCheckboxValue())
        {
            var blockers = control.Field("blockers").GetValue<bool[]>();
            bool first = blockers[0];
            blockers[0] = !first;
            scan.Invoke(arm, null);
            if (blockers[0] != first || !before.SetEquals(cells)) throw new Exception("Stale wall map");
        }
        Log("Cached reach, live pickups and world ID change passed");
    }

    private static void CheckItems(List<GameObject> arms, List<Pickupable> items)
    {
        for (int i = 0; i < arms.Count; i++)
        {
            var arm = arms[i].GetComponent<SolidTransferArm>();
            var candidates = Traverse.Create(arm).Field("pickupables").GetValue<List<Pickupable>>();
            if (Grid.PosToCell(items[i]) != Grid.PosToCell(arm) + 1 ||
                !items[i].CouldBePickedUpByTransferArm(arms[i].GetComponent<KPrefabID>().InstanceID))
                throw new Exception("Test item moved or unavailable");
            Check(arms[i], 3, 2, 0, 1, true);
            if (candidates.Contains(items[i])) throw new Exception("Picked outside right boundary");
            Check(arms[i], 3, 2, 1, 1, true);
            if (!candidates.Contains(items[i])) throw new Exception("Missed item on right boundary");
            Log("Pickup boundary passed " + i);
        }
    }

    private static void Check(GameObject go, int left, int up, int right, int down, bool walls)
    {
        var control = go.GetComponent("DirectionalTransferArmControl");
        var sliders = ((IMultiSliderControl)control).sliderControls;
        int[] ranges = { left, up, right, down };
        for (int i = 0; i < 4; i++) sliders[i].SetSliderValue(ranges[i], i);
        ((ICheckboxControl)control).SetCheckboxValue(walls);
        Verify(go, left, up, right, down, walls);
    }

    private static void Verify(GameObject go, int left, int up, int right, int down, bool walls)
    {
        var arm = go.GetComponent<SolidTransferArm>();
        AccessTools.Method(typeof(SolidTransferArm), "AsyncUpdate").Invoke(arm, null);
        var rotation = go.GetComponent<Rotatable>();
        var view = go.GetComponent<RangeVisualizer>();
        Vector2I a = rotation.GetRotatedOffset(view.RangeMin);
        Vector2I b = rotation.GetRotatedOffset(view.RangeMax);
        if (Math.Min(a.x, b.x) != -left || Math.Max(a.x, b.x) != right ||
            Math.Min(a.y, b.y) != -down || Math.Max(a.y, b.y) != up)
            throw new Exception("Preview bounds " + rotation.Orientation);
        var effect = UnityEngine.Object.FindFirstObjectByType<RangeVisualizerEffect>();
        var pos = Grid.PosToXY(go.transform.position);
        object[] args = { view, pos, 0, Color.white };
        AccessTools.Method(typeof(RangeVisualizerEffect), "RenderRangeVisualizer").Invoke(effect, args);
        var texture = Traverse.Create(effect).Field("OcclusionTex").GetValue<Texture2D>();
        int count = 0;
        for (int y = -Math.Max(8, down + 1); y <= Math.Max(8, up + 1); y++)
        for (int x = -Math.Max(8, left + 1); x <= Math.Max(8, right + 1); x++)
        {
            bool inside = x >= -left && x <= right && y >= -down && y <= up;
            bool preview = inside && texture.GetPixel(x + left, y + down).a > 0.5f;
            int cell = Grid.XYToCell(pos.x + x, pos.y + y);
            bool reachable = arm.IsCellReachable(cell);
            if (preview != reachable || (walls && inside != reachable))
                throw new Exception($"{rotation.Orientation} ({x},{y}) preview={preview} reachable={reachable}");
            if (reachable) count++;
        }
        if (count != (int)args[2]) throw new Exception("Visible cell count");
        Log($"{rotation.Orientation} {left}/{up}/{right}/{down} walls={walls} matched={count}");
    }
}
