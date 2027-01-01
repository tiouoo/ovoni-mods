using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using HarmonyLib;
using Newtonsoft.Json;
using UnityEngine;
using static GalaxyProbe;
using static LayoutProbe;

internal static class SaveTrial
{
    private static int cycle = -1;
    private static bool requested;
    private static string automaticPath;
    private static SaveSnapshot atSave;
    private static SaveSnapshot synchronized;
    private static Exception failure;

    [HarmonyPatch(typeof(GameClock), "DoAutoSave")]
    private static class CycleRequest
    {
        private static void Prefix(int day)
        {
            if (day != cycle) return;
            Log($"Native auto request day={day} time={GameClock.Instance.GetTimeAsDouble():R}");
            requested = true;
        }
    }

    internal static bool AllowAutomatic(string folder, string filename)
    {
        var directory = Path.Combine(folder, "auto_save");
        if (!requested || cycle != GameClock.Instance.GetCycle() || automaticPath != null ||
            filename != Path.Combine(directory, $"input Cycle {cycle + 1}.sav") ||
            SaveLoader.GetActiveAutoSavePath() != directory || SaveLoader.GetActiveSaveFilePath() != Path.Combine(folder, "input.sav"))
            return false;
        requested = false;
        try
        {
            atSave = SaveSnapshot.Capture();
            File.WriteAllText(Path.Combine(folder, "at-save.json"), JsonConvert.SerializeObject(atSave));
            automaticPath = filename;
            Log($"Auto save permitted {Path.GetFileName(filename)}");
            return true;
        }
        catch (Exception error)
        {
            failure = error;
            return false;
        }
    }

    [HarmonyPatch(typeof(SaveLoader), nameof(SaveLoader.Save), new[] { typeof(string), typeof(bool), typeof(bool) })]
    private static class AfterSave
    {
        private static void Postfix(string filename)
        {
            if (automaticPath != null && filename == automaticPath) SpeedControlScreen.Instance.Pause(false);
        }
    }

    [HarmonyPatch(typeof(Game), "UnsafeSim200ms")]
    private static class FirstReadback
    {
        private static void Postfix(float dt)
        {
            if (automaticPath == null || synchronized != null || failure != null) return;
            try
            {
                Log($"First readback after auto save dt={dt:R} time={GameClock.Instance.GetTimeAsDouble():R}");
                Require(dt == 0 && SpeedControlScreen.Instance.IsPaused && GameClock.Instance.GetTimeAsDouble() == atSave.Time,
                    "Simulation advanced after automatic save");
                synchronized = SaveSnapshot.Capture();
                atSave.CompareObjects(synchronized);
            }
            catch (Exception error)
            {
                failure = error;
            }
        }
    }

    internal static IEnumerator Automatic(string folder)
    {
        string input = Path.Combine(folder, "input.sav");
        string directory = Path.Combine(folder, "auto_save");
        Require(Game.Instance.CanSave() && SaveLoader.GetActiveSaveFilePath() == input &&
            SaveLoader.GetActiveAutoSavePath() == directory && !Directory.Exists(directory), "Unsafe rotation directory");
        var clock = GameClock.Instance;
        Require(!Klei.GenericGameSettings.instance.disableAutosave, "Automatic saving disabled");
        SaveGame.Instance.AutoSaveCycleInterval = 1;
        cycle = clock.GetCycle() + 1;
        Log($"Waiting for natural cycle={cycle} from t={clock.GetTimeAsDouble():R}");
        SurfaceProbe.Resume();
        float deadline = Time.realtimeSinceStartup + 90;
        while (synchronized == null && failure == null)
        {
            if (Time.realtimeSinceStartup > deadline || clock.GetTimeAsDouble() > cycle * 600.0 + 30)
                throw new InvalidOperationException($"No auto save at t={clock.GetTimeAsDouble():R} requested={requested}");
            yield return null;
        }
        if (failure != null) throw new InvalidOperationException("Auto capture failed", failure);
        File.WriteAllText(Path.Combine(folder, "expected.json"), JsonConvert.SerializeObject(synchronized));
        Require(SaveLoader.GetActiveSaveFilePath() == input && File.Exists(automaticPath), "Auto output or pointer");
        CheckHeader(automaticPath, true);
        for (int i = 0; i < 15; i++) yield return null;
        Require(Directory.GetFiles(directory, "*.sav").Length == 1, "Duplicate automatic save");
        WriteProbe.CheckSaving(0);
        Log("T04 Auto verified");
    }

    private static SaveSnapshot WriteExpected(string folder)
    {
        var snapshot = SaveSnapshot.Capture();
        File.WriteAllText(Path.Combine(folder, "expected.json"), JsonConvert.SerializeObject(snapshot));
        return snapshot;
    }

    internal static IEnumerator Manual(string folder)
    {
        SpeedControlScreen.Instance.Pause(false);
        for (int i = 0; i < 5; i++) yield return null;
        WriteProbe.CheckSaving(0);
        Require(SpeedControlScreen.Instance.IsPaused && Game.Instance.CanSave() &&
            SaveLoader.GetActiveSaveFilePath() == Path.Combine(folder, "input.sav"), "Unsafe manual save state");
        var snapshot = WriteExpected(folder);
        TestPaths.SaveManual();
        string path = Path.Combine(folder, "manual.sav");
        Require(SaveLoader.GetActiveSaveFilePath() == path, "Save pointer mismatch");
        CheckHeader(path, false);
        for (int i = 0; i < 15; i++) yield return null;
        Require(GameClock.Instance.GetTimeAsDouble() == snapshot.Time, "Simulation advanced during manual save");
        Log("T04 Manual verified");
    }

    // Mono and Moono print different round-trip decimals for the same double.
    // Compare the saved clock bit for bit, then retain the rest of the checkpoint verbatim.
    internal static string ReadCheckpoint(string path)
    {
        const string prefix = "{\"Time\":";
        string json = File.ReadAllText(path);
        int end = json.IndexOf(',');
        Require(json.StartsWith(prefix, StringComparison.Ordinal) && end > prefix.Length, "Missing checkpoint clock");
        var token = json.Substring(prefix.Length, end - prefix.Length);
        double time = double.Parse(token, NumberStyles.Float, CultureInfo.InvariantCulture);
        double clock = GameClock.Instance.GetTimeAsDouble();
        Require(BitConverter.DoubleToInt64Bits(time) == BitConverter.DoubleToInt64Bits(clock),
            $"Checkpoint clock changed from {token} to {clock:R}");
        string local = JsonConvert.ToString(time);
        if (local == token) return json;
        Log($"Checkpoint clock {token} = {local} bits={BitConverter.DoubleToInt64Bits(time)}");
        return prefix + local + json.Substring(end);
    }

    // The native pipe and live terrain checkpoints also contain Single values.
    // Keep identifiers, clock, labels and the encoded object payloads exact.
    internal static bool MatchesSurface(string path, string actual)
    {
        string expected = ReadCheckpoint(path);
        if (expected == actual) return true;
        using var saved = new JsonTextReader(new StringReader(expected)) { DateParseHandling = DateParseHandling.None };
        using var loaded = new JsonTextReader(new StringReader(actual)) { DateParseHandling = DateParseHandling.None };
        string field = null;
        int reformatted = 0;
        while (saved.Read())
        {
            if (!loaded.Read() || saved.TokenType != loaded.TokenType) return false;
            if (saved.TokenType == JsonToken.PropertyName) field = (string)saved.Value;
            if (Equals(saved.Value, loaded.Value)) continue;
            if (saved.TokenType != JsonToken.Float ||
                !(field is "creationTime" or "Mass" or "mass" or "Temperature" or "temperature" or "Item2" or "Item3"))
                return false;
            float before = (float)(double)saved.Value;
            float after = (float)(double)loaded.Value;
            if (float.IsInfinity(before) || BitConverter.DoubleToInt64Bits(before) != BitConverter.DoubleToInt64Bits(after))
                return false;
            reformatted++;
        }
        if (loaded.Read() || reformatted == 0) return false;
        Log($"Checkpoint matched {reformatted} single-precision values with different decimal text");
        return true;
    }

    internal static IEnumerator Reload(string folder, string request)
    {
        SpeedControlScreen.Instance.Pause(false);
        for (int i = 0; i < 45; i++) yield return null;
        WriteProbe.CheckSaving(0);
        string path = Path.Combine(folder, "input.sav");
        Require(SaveLoader.GetActiveSaveFilePath() == path && SpeedControlScreen.Instance.IsPaused, "Reload isolation");
        string mode = File.ReadAllText(Path.Combine(folder, "source.txt")).Trim();
        Require(mode == "Manual" || mode == "Auto", "Unknown checkpoint type");
        CheckHeader(path, mode == "Auto");
        var expected = JsonConvert.DeserializeObject<SaveSnapshot>(File.ReadAllText(Path.Combine(folder, "expected.json")));
        var actual = SaveSnapshot.Capture();
        WriteProbe.CheckMigration(folder);
        File.WriteAllText(Path.Combine(folder, "actual.json"), JsonConvert.SerializeObject(actual));
        expected.Compare(actual);

        var manager = ClusterManager.Instance;
        var home = manager.GetStartWorld();
        var planet = manager.GetWorld(9);
        if (request == "Locker")
        {
            var test = LockerProbe.RoundTrip(planet);
            while (test.MoveNext()) yield return null;
            actual.Compare(SaveSnapshot.Capture());
        }
        var trial = new RocketTrial(home, planet);
        var operations = trial.CheckReload();
        while (operations.MoveNext()) yield return null;
        WriteProbe.CheckSaving(0);
        Log(request == "Locker" ? "T07 Locker verified" : "T04 Reload verified");
    }

    internal static void CheckHeader(string path, bool automatic)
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
