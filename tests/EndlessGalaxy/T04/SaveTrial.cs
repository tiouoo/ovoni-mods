using System;
using System.Collections;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using static GalaxyProbe;
using static LayoutProbe;

internal static class SaveTrial
{
    internal static IEnumerator Manual(string folder)
    {
        SpeedControlScreen.Instance.Pause(false);
        for (int i = 0; i < 5; i++) yield return null;
        WriteProbe.CheckSaving(0);
        Require(SpeedControlScreen.Instance.IsPaused && Game.Instance.CanSave() &&
            SaveLoader.GetActiveSaveFilePath() == Path.Combine(folder, "input.sav"), "Unsafe manual save state");
        var snapshot = SaveSnapshot.Capture();
        File.WriteAllText(Path.Combine(folder, "expected.json"), JsonConvert.SerializeObject(snapshot));
        TestPaths.SaveManual();
        string path = Path.Combine(folder, "manual.sav");
        Require(SaveLoader.GetActiveSaveFilePath() == path, "Save pointer mismatch");
        CheckHeader(path, false);
        for (int i = 0; i < 15; i++) yield return null;
        Require(GameClock.Instance.GetTimeAsDouble() == snapshot.Time, "Simulation advanced during manual save");
        Log("T04 Manual verified");
    }

    private static void CheckHeader(string path, bool automatic)
    {
        var info = SaveLoader.LoadHeader(path, out var header);
        var source = SaveLoader.Instance.GameInfo;
        long bytes = new FileInfo(path).Length;
        Log($"Saved {Path.GetFileName(path)} auto={info.isAutoSave} cycle={info.numberOfCycles} " +
            $"build={header.buildVersion} bytes={bytes} compressed={header.IsCompressed}");
        Require(header.buildVersion == 766861 && bytes > header.headerSize + 16 && info.isAutoSave == automatic &&
            info.numberOfCycles == GameClock.Instance.GetCycle() && info.numberOfDuplicants == 2 &&
            info.colonyGuid == source.colonyGuid && info.clusterId == source.clusterId &&
            info.dlcIds.SequenceEqual(source.dlcIds), "Save header mismatch");
    }
}
