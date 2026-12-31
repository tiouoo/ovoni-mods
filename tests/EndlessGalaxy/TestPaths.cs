using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using static GalaxyProbe;

[HarmonyPatch]
internal static class TestPaths
{
    private static string root;
    private static bool manual;
    private static readonly HashSet<MethodBase> redirected = new HashSet<MethodBase>();

    internal static void Initialize(string folder)
    {
        root = Path.GetFullPath(folder);
    }

    private static string TestRoot() => root;

    // Keep the game's own summary and timelapse naming, but use this run's directory.
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(RetireColonyUtility), nameof(RetireColonyUtility.SaveColonySummaryData));
        yield return AccessTools.Method(typeof(Timelapser), "BuildScreenshotPath");
    }

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
    {
        var getRoot = AccessTools.Method(typeof(Util), nameof(Util.RootFolder));
        var local = AccessTools.Method(typeof(TestPaths), nameof(TestRoot));
        int calls = 0;
        foreach (var instruction in instructions)
        {
            if (instruction.Calls(getRoot))
            {
                instruction.operand = local;
                calls++;
            }
            yield return instruction;
        }
        if (calls < 1) throw new InvalidOperationException($"No summary path in {original.Name}");
        redirected.Add(original);
    }

    internal static void Check()
    {
        if (!redirected.SetEquals(TargetMethods())) throw new InvalidOperationException("Missing test path hooks");
        Log("Isolated summary and timelapse paths");
    }

    internal static void SaveManual()
    {
        string target = Path.Combine(root, "manual.sav");
        if (File.Exists(target) || !Game.Instance.CanSave()) throw new InvalidOperationException("Manual save unavailable");
        manual = true;
        try
        {
            string saved = SaveLoader.Instance.Save(target);
            if (saved != target || manual) throw new IOException("Manual save failed");
        }
        finally
        {
            manual = false;
        }
    }

    [HarmonyPatch(typeof(SaveLoader), nameof(SaveLoader.SetActiveSaveFilePath))]
    private static class ActivePath
    {
        private static void Prefix(ref string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            if (!string.Equals(Path.GetDirectoryName(Path.GetFullPath(path)), root, StringComparison.OrdinalIgnoreCase))
                path = Path.Combine(root, "input.sav");
        }
    }

    [HarmonyPatch(typeof(SaveLoader), nameof(SaveLoader.Save), new[] { typeof(string), typeof(bool), typeof(bool) })]
    private static class WriteGuard
    {
        private static bool Prefix(string filename, bool isAutoSave, bool updateSavePointer, ref string __result)
        {
            if (manual && !isAutoSave && updateSavePointer && filename == Path.Combine(root, "manual.sav") &&
                !File.Exists(filename) && Game.Instance.CanSave())
            {
                manual = false;
                Log("Manual save permitted");
                return true;
            }
#if T02
            if (isAutoSave && !updateSavePointer && Game.Instance.CanSave() && !File.Exists(filename) &&
                SaveTrial.AllowAutomatic(root, filename)) return true;
#endif
            Log("Unexpected save blocked");
            __result = SaveLoader.GetActiveSaveFilePath();
            return false;
        }
    }
}
