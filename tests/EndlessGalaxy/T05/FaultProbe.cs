using System;
using System.IO;
using System.Linq;
using HarmonyLib;
using Ovoni.Mods.EndlessGalaxy;
using static GalaxyProbe;
using static LayoutProbe;

[HarmonyPatch]
internal static class FaultProbe
{
    private sealed class InjectedFailure : Exception { }
    private static string stage;
    private static int messages;

    [HarmonyPostfix, HarmonyPatch(typeof(Grid), nameof(Grid.GetFreeGridSpace))]
    private static void Allocated(bool __result, Vector2I offset)
    {
        if (stage == null) return;
        Require(__result && offset == new Vector2I(602, 0), "Wrong fault allocation");
        Log($"Allocated offset={offset}");
        Inject("Allocate");
    }

    [HarmonyPrefix, HarmonyPatch(typeof(WorldContainer), nameof(WorldContainer.SetDiscovered))]
    private static void Bound(WorldContainer __instance)
    {
        if (stage == null || __instance.id != 9) return;
        Require(ClusterGrid.Instance.GetAsteroidAtCell(WriteProbe.Target) == __instance.GetComponent<AsteroidGridEntity>(),
            "Missing target binding");
        ValidateOwnership(ClusterManager.Instance.WorldContainers.ToArray());
        Inject("Bind");
    }

    [HarmonyPostfix, HarmonyPatch(typeof(SimMessages), nameof(SimMessages.ModifyCell))]
    private static void Written()
    {
        if (stage != null && ++messages == 3000) Inject("Cells");
    }

    private static void Inject(string point)
    {
        if (stage != point) return;
        WriteProbe.CheckSaving(1);
        Log($"Injected {point} worlds={ClusterManager.Instance.WorldContainers.Count} messages={messages}");
        throw new InjectedFailure();
    }

    internal static void PlaceItems()
    {
        Place(632, SimHashes.Granite, 17f);
        Inject("Objects");
        Place(634, SimHashes.Copper, 23f);
    }

    private static void Place(int x, SimHashes element, float mass)
    {
        int cell = Grid.XYToCell(x, 110);
        Require(Grid.WorldIdx[cell] == 9, "Wrong resource destination");
        var substance = ElementLoader.FindElementByHash(element).substance;
        var item = substance.SpawnResource(Grid.CellToPosCCC(cell, Grid.SceneLayer.Ore), mass, 295f, byte.MaxValue, 0);
        var material = item.GetComponent<PrimaryElement>();
        Require(item.activeSelf && material.Mass == mass && material.ElementID == element && Grid.PosToCell(item) == cell,
            "Invalid resource placement");
        Log($"Placed {element} {mass}kg cell={cell}");
    }

    internal static void Run(string folder)
    {
        string requested = File.ReadAllText(Path.Combine(folder, "stage.txt")).Trim();
        var terrain = LocalTerrain.Generate(SaveLoader.Instance.clusterDetailSave.globalWorldSeed);
        WriteProbe.CheckSaving(0);
        Log($"T05 stage={requested} target=({WriteProbe.Target.r},{WriteProbe.Target.q}) expected id=9 size=64x128");
        var write = WriteProbe.Create();
        stage = requested;
        WriteTrace.Begin(terrain);
        try
        {
            using (write)
            {
                write.Commit(terrain);
                WriteTrace.CheckCounts(1, 5999);
                PlaceItems();
                Inject("Save");
                throw new InvalidOperationException("Fault not injected");
            }
        }
        catch (InjectedFailure)
        {
            Log("Injected failure reached caller");
        }
        finally
        {
            stage = null;
            WriteTrace.End();
        }
        write.Dispose();
        WriteProbe.CheckSaving(0);
        Require(SpeedControlScreen.Instance.IsPaused, "Unpaused incomplete session");
        int expected = requested == "Allocate" || requested == "Bind" ? 0 : requested == "Cells" ? 3000 : 5999;
        Require(messages == expected, "Wrong injection point");
        using (var retry = new AsteroidWrite(WriteProbe.Target))
        {
            try
            {
                retry.Commit(terrain);
                throw new InvalidOperationException("Failed session reused");
            }
            catch (InvalidOperationException error) when (error.Message.StartsWith("Unfinished asteroid write"))
            {
                Log("Retry requires reload");
            }
        }
        CheckSaveGuard(folder);
        Log("T05 Fault verified");
    }

    internal static void CheckSaveGuard(string folder, string reason = "Incomplete asteroid write")
    {
        string input = Path.Combine(folder, "input.sav");
        string manual = Path.Combine(folder, "blocked.sav");
        string automatic = Path.Combine(folder, "auto_save", "blocked.sav");
        try
        {
            SaveLoader.Instance.Save(manual);
            throw new InvalidOperationException("Manual save reported success");
        }
        catch (IOException error) when (error.Message.StartsWith(reason, StringComparison.Ordinal))
        {
            Log("Manual save rejected");
        }
        string result = SaveLoader.Instance.Save(automatic, true, false);
        Require(result == input && SaveLoader.GetActiveSaveFilePath() == input && !File.Exists(manual) &&
            !Directory.Exists(Path.GetDirectoryName(automatic)), "Unsafe save result");
        Log("Automatic save rejected before rotation");
    }
}
