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
        using (var game = System.Diagnostics.Process.GetCurrentProcess())
            File.WriteAllText(Path.Combine(folder, "process.txt"), game.Id.ToString());
        TestPaths.Initialize(folder);
        Log("T01 loaded");
        base.OnLoad(harmony);
    }

    internal static void Log(string line) => File.AppendAllText(Path.Combine(folder, "result.log"), line + "\n");

    [HarmonyPatch(typeof(SteamAchievementService), nameof(SteamAchievementService.Unlock))]
    private static class TestAchievements
    {
        private static bool Prefix(string achievement_id)
        {
            Log($"Skipped Steam achievement {achievement_id} in test copy");
            return false;
        }
    }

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
                TestPaths.Check();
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
            IEnumerator test = Run();
            while (true)
            {
                try
                {
                    if (!test.MoveNext())
                    {
                        Log("PASS");
                        break;
                    }
                }
                catch (Exception error)
                {
                    Log(error.ToString());
                    break;
                }
                yield return null;
            }
            App.Quit();
        }

        private static IEnumerator Run()
        {
            var content = DlcManager.GetActiveDLCIds();
            var saved = SaveLoader.Instance.GameInfo.dlcIds;
            bool aquatic = Game.IsDlcActiveForCurrentSave(DlcManager.DLC5_ID);
            Log($"DLC runtime={string.Join(",", content)} save={string.Join(",", saved)} aquatic={aquatic}");
            LayoutProbe.Require(aquatic == saved.Contains(DlcManager.DLC5_ID), "Aquatic DLC save mismatch");
#if T02
            string request = File.ReadAllText(Path.Combine(folder, "case.txt")).Trim();
            if (request == "Reload" || request == "Locker")
            {
                IEnumerator reload = SaveTrial.Reload(folder, request);
                while (reload.MoveNext()) yield return null;
                yield break;
            }
            if (request == "Control" || request == "Physics" || request == "Allocation")
            {
                IEnumerator trial = SimulationProbe.Run(folder, request);
                while (trial.MoveNext()) yield return null;
                yield break;
            }
            LayoutProbe.Require(request == "Commit" || request == "Surface" || request == "Rocket" ||
                request == "Board" || request == "Flight" || request == "Return" || request == "Mine" ||
                request == "Build" || request == "Store" || request == "Manual" || request == "Auto" ||
                request == "Fault" || request == "Retry" || request == "Reopen" || request == "Catalog" ||
                request == "Eligibility" || request == "Transport" || request == "Tasks" || request == "Dig" || request == "Survey" || request == "Region" ||
                request == "Freeze" || request == "Thaw" || request == "Passengers" || request == "Access" || request == "Menu" ||
                request == "Reclaim" || request == "Detach" || request == "Rollback" || request == "Isolate" ||
                request == "Dual" || request == "Rebind" || request == "Exchange" || request == "Reswap" ||
                request == "Offload" || request == "Reattach" || request == "Vacate" || request == "Refill" ||
                request == "Stacks" || request == "Materials" || request == "Cargo" || request == "History" || request == "Unpack" || request == "Quarantine" ||
                request == "Freight" || request == "Relocate" || request == "Reverse" ||
                request == "Bins" || request == "Rebuild" || BinExchangeProbe.Handles(request) ||
                PipeProbe.Handles(request) || PipeArchiveProbe.Handles(request) ||
                request == "Nature" || request == "NatureLoad",
                "Missing trial request");
#endif
            for (int frame = 0; frame < 45; frame++) yield return null;
            LayoutProbe.Run();
#if T02
            if (request == "Commit") WriteProbe.Run();
            else if (request == "Fault") FaultProbe.Run(folder);
            else if (request == "Catalog") CatalogProbe.Run(folder);
            else if (request == "Tasks") TaskProbe.Run(folder);
            else if (request == "Nature" || request == "NatureLoad")
            {
                var trial = NatureProbe.Run(folder, request);
                while (trial.MoveNext()) yield return null;
            }
            else if (PipeArchiveProbe.Handles(request))
            {
                var trial = PipeArchiveProbe.Run(folder, request);
                while (trial.MoveNext()) yield return null;
            }
            else if (PipeProbe.Handles(request))
            {
                var trial = PipeProbe.Run(folder, request);
                while (trial.MoveNext()) yield return null;
            }
            else if (BinExchangeProbe.Handles(request))
            {
                var trial = BinExchangeProbe.Run(folder, request);
                while (trial.MoveNext()) yield return null;
            }
            else if (request == "Bins" || request == "Rebuild")
            {
                var trial = BinArchiveProbe.Run(folder, request);
                while (trial.MoveNext()) yield return null;
            }
            else if (request == "Freight" || request == "Relocate" || request == "Reverse")
            {
                var trial = FreightProbe.Run(folder, request);
                while (trial.MoveNext()) yield return null;
            }
            else if (request == "Cargo" || request == "History" || request == "Unpack" || request == "Quarantine")
            {
                var trial = CargoProbe.Run(folder, request);
                while (trial.MoveNext()) yield return null;
            }
            else if (request == "Stacks" || request == "Materials")
            {
                var trial = StackProbe.Run(folder, request);
                while (trial.MoveNext()) yield return null;
            }
            else if (request == "Vacate" || request == "Refill")
            {
                var trial = OffloadProbe.VacateOrRefill(folder, request);
                while (trial.MoveNext()) yield return null;
            }
            else if (request == "Exchange" || request == "Reswap" || request == "Offload" || request == "Reattach")
            {
                var trial = ExchangeProbe.Run(folder, request);
                while (trial.MoveNext()) yield return null;
            }
            else if (request == "Dual" || request == "Rebind")
            {
                var trial = DualProbe.Run(folder, request);
                while (trial.MoveNext()) yield return null;
            }
            else if (request == "Rollback" || request == "Isolate")
            {
                var trial = RollbackProbe.Run(folder, request);
                while (trial.MoveNext()) yield return null;
            }
            else if (request == "Reclaim" || request == "Detach")
            {
                var trial = ReclaimProbe.Run(FreezeProbe.LoadFrozen(folder), request, folder);
                while (trial.MoveNext()) yield return null;
            }
            else if (request == "Freeze" || request == "Thaw" || request == "Access" || request == "Menu")
            {
                var trial = FreezeProbe.Run(folder, request);
                while (trial.MoveNext()) yield return null;
            }
            else if (request == "Dig" || request == "Transport" || request == "Passengers" || request == "Survey" || request == "Region")
            {
                var inspection = request switch
                {
                    "Dig" => DigProbe.Run(folder),
                    "Transport" => TransportProbe.Run(folder),
                    "Passengers" => PassengerProbe.Run(folder),
                    "Region" => RegionProbe.Run(),
                    _ => SurveyProbe.Run()
                };
                while (inspection.MoveNext()) yield return null;
            }
            else if (request == "Retry" || request == "Reopen")
            {
                var recovery = RecoveryProbe.Run(folder, request);
                while (recovery.MoveNext()) yield return null;
            }
            else
            {
                bool save = request == "Manual" || request == "Auto";
                ArchiveProbe.Enabled = request == "Eligibility";
                IEnumerator trial = SurfaceProbe.Run(save || ArchiveProbe.Enabled ? "Store" : request);
                while (trial.MoveNext()) yield return null;
                if (ArchiveProbe.Enabled)
                {
                    var settled = LockerProbe.CheckSettledOre();
                    while (settled.MoveNext()) yield return null;
                    ArchiveProbe.Finish();
                }
                if (save)
                {
                    trial = request == "Manual" ? SaveTrial.Manual(folder) : SaveTrial.Automatic(folder);
                    while (trial.MoveNext()) yield return null;
                }
            }
#endif
        }
    }
}
