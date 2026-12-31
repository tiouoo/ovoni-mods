using System;
using System.Collections;
using System.IO;
using HarmonyLib;
using UnityEngine;

public sealed class GalaxyProbe : KMod.UserMod2
{
    private static string folder;
    private static bool loading;

    public override void OnLoad(Harmony harmony)
    {
        string marker = Path.Combine(path, "GalaxyProbe.run");
        if (!File.Exists(marker)) return;
        folder = File.ReadAllText(marker).Trim();
        File.Delete(marker);
        if (!File.Exists(Path.Combine(folder, "input.sav"))) return;
        Log("T01 loaded");
        base.OnLoad(harmony);
    }

    internal static void Log(string line) => File.AppendAllText(Path.Combine(folder, "result.log"), line + "\n");

    [HarmonyPatch(typeof(MainMenu), "OnSpawn")]
    private static class Menu
    {
        private static void Postfix(MainMenu __instance)
        {
            if (loading) return;
            loading = true;
            __instance.StartCoroutine(LoadCopy());
        }

        private static IEnumerator LoadCopy()
        {
            for (int frame = 0; frame < 45; frame++) yield return null;
            try
            {
                Log("Loading input.sav");
                LoadScreen.DoLoad(Path.Combine(folder, "input.sav"));
            }
            catch (Exception error)
            {
                Log(error.ToString());
                App.Quit();
            }
        }
    }

    [HarmonyPatch(typeof(Game), "OnSpawn")]
    private static class Map
    {
        private static void Postfix(Game __instance)
        {
            if (loading) __instance.OnSpawnComplete += () => __instance.StartCoroutine(Check());
        }

        private static IEnumerator Check()
        {
            for (int frame = 0; frame < 45; frame++) yield return null;
            try
            {
                LayoutProbe.Run();
#if T02
                LayoutProbe.Require(File.ReadAllText(Path.Combine(folder, "case.txt")).Trim() == "Commit", "Missing T02 request");
                WriteProbe.Run();
#endif
                Log("PASS");
            }
            catch (Exception error)
            {
                Log(error.ToString());
            }
            App.Quit();
        }
    }
}
