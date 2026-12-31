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

    internal static IEnumerator Reload(string folder)
    {
        SpeedControlScreen.Instance.Pause(false);
        for (int i = 0; i < 45; i++) yield return null;
        WriteProbe.CheckSaving(0);
        string path = Path.Combine(folder, "input.sav");
        Require(SaveLoader.GetActiveSaveFilePath() == path && SpeedControlScreen.Instance.IsPaused, "Reload isolation");
        CheckHeader(path, false);
        var expected = JsonConvert.DeserializeObject<SaveSnapshot>(File.ReadAllText(Path.Combine(folder, "expected.json")));
        var actual = SaveSnapshot.Capture();
        File.WriteAllText(Path.Combine(folder, "actual.json"), JsonConvert.SerializeObject(actual));
        expected.Compare(actual);

        var manager = ClusterManager.Instance;
        var home = manager.GetStartWorld();
        var planet = manager.GetWorld(9);
        var trial = new RocketTrial(home, planet);
        var operations = trial.CheckReload();
        while (operations.MoveNext()) yield return null;
        WriteProbe.CheckSaving(0);
        Log("T04 Reload verified");
    }

    private static void CheckHeader(string path, bool automatic)
    {
        var info = SaveLoader.LoadHeader(path, out var header);
        var source = SaveLoader.Instance.GameInfo;
        long bytes = new FileInfo(path).Length;
        Log($"Header {Path.GetFileName(path)} auto={info.isAutoSave} cycle={info.numberOfCycles} " +
            $"build={header.buildVersion} bytes={bytes} compressed={header.IsCompressed}");
        Require(header.buildVersion == 766861 && bytes > header.headerSize + 16 && info.isAutoSave == automatic &&
            info.numberOfCycles == GameClock.Instance.GetCycle() && info.numberOfDuplicants == 2 &&
            info.colonyGuid == source.colonyGuid && info.clusterId == source.clusterId &&
            info.dlcIds.SequenceEqual(source.dlcIds), "Save header mismatch");
    }
}
