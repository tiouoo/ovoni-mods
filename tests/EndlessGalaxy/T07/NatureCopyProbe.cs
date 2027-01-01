using System;
using System.Collections;
using System.IO;
using System.Linq;
using HarmonyLib;
using Ovoni.Mods.EndlessGalaxy;
using UnityEngine;
using static GalaxyProbe;
using static LayoutProbe;

internal static class NatureCopyProbe
{
    internal static byte[] Encode(ArchivedFeature feature)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        feature.Write(writer);
        writer.Flush();
        return stream.ToArray();
    }

    private static ArchivedFeature Decode(byte[] data)
    {
        using var reader = new BinaryReader(new MemoryStream(data));
        var copy = new ArchivedFeature(reader, GameClock.Instance.GetTimeAsDouble());
        Require(reader.BaseStream.Position == data.Length && Encode(copy).SequenceEqual(data), "Unstable nature snapshot");
        return copy;
    }

    private static void Reject(System.Action invalid, string subject)
    {
        try { invalid(); }
        catch (InvalidDataException error)
        {
            Log($"Copy rejected {subject} ({error.Message})");
            return;
        }
        throw new InvalidOperationException("Accepted " + subject);
    }

    private static void CheckDamage(byte[] plant, byte[] spring)
    {
        void Corrupt(byte[] original, int index, byte[] replacement, string label)
        {
            var changed = (byte[])original.Clone();
            replacement.CopyTo(changed, index);
            Reject(() => Decode(changed), label);
        }

        // The two IDs, kind, extension mask, priority and temperature precede either payload.
        const int payload = 2 * sizeof(int) + 3 + sizeof(float);
        Corrupt(plant, 0, BitConverter.GetBytes(KPrefabID.NextUniqueID), "unassigned ID");
        Corrupt(spring, sizeof(int), BitConverter.GetBytes(LocalTerrain.Width), "clipped footprint");
        Corrupt(plant, 8, new byte[] { 2 }, "unknown feature kind");
        Corrupt(spring, 9, new byte[] { 255 }, "missing dependency");
        Corrupt(spring, 10, new byte[] { 0 }, "invalid priority");
        Corrupt(plant, 11, BitConverter.GetBytes(float.NaN), "bad material temperature");
        Corrupt(plant, payload, BitConverter.GetBytes(3f), "mature plant");
        Corrupt(plant, payload + sizeof(float), BitConverter.GetBytes(float.NaN), "invalid pressure");
        Corrupt(plant, payload + 12, new byte[] { 2 }, "invalid harvest setting");
        Corrupt(plant, payload + 13, new byte[] { 3 }, "invalid automatic harvest setting");
        Corrupt(plant, plant.Length - sizeof(int), BitConverter.GetBytes(-1), "negative harvest count");
        int phase = spring.Length - 10 * sizeof(float) - 1;
        Corrupt(spring, phase - sizeof(double) - sizeof(int), BitConverter.GetBytes(1), "unfinished research");
        Corrupt(spring, phase - sizeof(double), BitConverter.GetBytes(double.NaN), "invalid clock");
        Corrupt(spring, phase, new byte[] { 0 }, "clock and phase mismatch");
        Corrupt(spring, phase + 1, BitConverter.GetBytes(-1f), "invalid roll");
        Corrupt(spring, spring.Length - sizeof(float), BitConverter.GetBytes(0f), "modified production cycle");
    }

    private static IEnumerator Rejections(WorldContainer world, KPrefabID plant, KPrefabID spring)
    {
        var extra = plant.gameObject.AddComponent<UnknownArchiveComponent>();
        Reject(() => new ArchivedFeature(world, plant), "added plant component");
        UnityEngine.Object.Destroy(extra);
        var child = new GameObject("T07 extra child");
        child.transform.SetParent(spring.transform, false);
        Reject(() => new ArchivedFeature(world, spring), "added geyser child");
        UnityEngine.Object.Destroy(child);
        yield return null;
        var study = spring.GetComponent<Studyable>();
        study.OnSidescreenButtonPressed();
        try { Reject(() => new ArchivedFeature(world, spring), "study order"); }
        finally { study.OnSidescreenButtonPressed(); }
        var emitter = spring.GetComponent<ElementEmitter>();
        float frequency = emitter.emissionFrequency;
        emitter.emissionFrequency = frequency + 1;
        try { Reject(() => new ArchivedFeature(world, spring), "changed emitter"); }
        finally { emitter.emissionFrequency = frequency; }
        var settings = plant.GetComponent<HarvestDesignatable>();
        settings.SetHarvestWhenReady(false);
        var changed = new ArchivedFeature(world, plant);
        settings.SetHarvestWhenReady(true);
        Reject(() => changed.Verify(world, plant), "changed harvest setting");
    }

    private static IEnumerator RoundTrip(WorldContainer world, int pass, bool variant = false)
    {
        string before = NatureProbe.DescribeNature(world, harvestWhenReady: !variant, studied: variant);
        var plant = NatureProbe.Crop(world);
        var spring = NatureProbe.Spring(world);
        var owners = new[] { plant.GetComponent<KPrefabID>(), spring.GetComponent<KPrefabID>() };
        var roots = owners.Select(id => id.GetComponent<SaveLoadRoot>()).ToArray();
        var handles = owners.Select(id => StackSupport.RegisteredHandle(id)).ToArray();
        var uproot = plant.GetComponent<Uprootable>();
        var harvest = plant.GetComponent<HarvestDesignatable>();
        var crop = plant.GetComponent<Crop>();
        var work = plant.GetComponent<Harvestable>();
        var mutant = plant.GetComponent<MutantPlant>();
        var meter = ArchivedGeyser.Meter(spring.gameObject);
        var zero = KPrefabIDTracker.Get().GetInstance(0);
        int next = KPrefabID.NextUniqueID;
        Log($"Copy phase {spring.smi.GetCurrentState().name} studied={spring.GetComponent<Studyable>().Studied} " +
            $"ready={harvest.HarvestWhenReady} harvestUses={StackSupport.Uses(work)}");
        var bytes = owners.Select(id => Encode(new ArchivedFeature(world, id))).ToArray();
        var copies = bytes.Select(Decode).ToArray();
        Require(copies[0].Footprint().Count() == 2 && copies[1].Footprint().Count() == 8 &&
            copies.SelectMany(c => c.Footprint()).Distinct().Count() == 10, "Unexpected feature area");
        if (pass == 1)
        {
            CheckDamage(bytes[0], bytes[1]);
            foreach (var feature in copies) Reject(() => feature.Create(world), "occupied ID");
            var reject = Rejections(world, owners[0], owners[1]);
            while (reject.MoveNext()) yield return null;
            Require(before == NatureProbe.DescribeNature(world), "Preflight changed objects");
        }
        for (int i = 0; i < owners.Length; i++) copies[i].Remove(world, owners[i]);
        var wait = ReclaimProbe.WaitForReadback();
        while (wait.MoveNext()) yield return null;
        var blockers = ArchiveEligibility.Check(world);
        Log($"Copy pass={pass} removed oldHeat={string.Join(",", handles)} blockers={string.Join(",", blockers)}");
        Require(owners.All(id => id == null) && plant == null && spring == null && meter == null &&
            !Components.Geysers.GetItems(world.id).Any(g => ReferenceEquals(g, spring)) &&
            !Components.Uprootables.Items.Any(p => ReferenceEquals(p, uproot)) && !Components.MutantPlants.Items.Any(p => ReferenceEquals(p, mutant)) &&
            !Components.Crops.Items.Any(p => ReferenceEquals(p, crop)) && !Components.Harvestables.Items.Any(p => ReferenceEquals(p, work)) &&
            !Components.HarvestDesignatables.Items.Any(p => ReferenceEquals(p, harvest)) &&
            !SaveLoader.Instance.saveManager.GetLists().Values.SelectMany(list => list).Any(r => roots.Any(old => ReferenceEquals(r, old))) &&
            !handles.Any(StackSupport.HasHeat) && blockers.Count == 0, "Nature transfer left objects");
        Require(next == KPrefabID.NextUniqueID && ReferenceEquals(zero, KPrefabIDTracker.Get().GetInstance(0)), "Retirement broke ID allocation");
        foreach (var feature in copies) feature.CheckDestination(world);
        var recreated = copies.Select(feature => feature.Create(world)).ToArray();
        wait = ReclaimProbe.WaitForReadback();
        while (wait.MoveNext()) yield return null;
        for (int i = 0; i < recreated.Length; i++)
        {
            var id = recreated[i];
            Log($"Copy pass={pass} restored {id.PrefabTag} id={id.InstanceID} heat={StackSupport.RegisteredHandle(id)} bytes={bytes[i].Length}");
            copies[i].Verify(world, id);
            Require(Encode(new ArchivedFeature(world, id)).SequenceEqual(bytes[i]), "Restored feature data changed");
        }
        Require(next == KPrefabID.NextUniqueID && ReferenceEquals(zero, KPrefabIDTracker.Get().GetInstance(0)) &&
            before == NatureProbe.DescribeNature(world, harvestWhenReady: !variant, studied: variant), "Reconstruction changed allocator, colony, clock or production");
    }

    // Exercise non-default serialized work history without generating the rewards for a second study or harvest.
    private static void SetHistory(WorldContainer world, bool completed)
    {
        var plant = NatureProbe.Crop(world);
        var study = NatureProbe.Spring(world).GetComponent<Studyable>();
        Traverse.Create(study).Field<bool>("studied").Value = completed;
        Traverse.Create(study).Field<bool>("markedForStudy").Value = completed;
        StackSupport.Uses(study) = completed ? 2 : 0;
        study.Refresh();
        StackSupport.Uses(plant.GetComponent<Harvestable>()) = completed ? 3 : 0;
        plant.GetComponent<HarvestDesignatable>().SetHarvestWhenReady(!completed);
        var auto = FeatureComponents.Optional(plant.gameObject, FeatureComponents.HarvestType);
        if (auto == null) return;
        var field = FeatureComponents.Field(auto, "choice");
        field.SetValue(auto, Enum.ToObject(field.FieldType, completed ? 2 : 0));
    }

    private static IEnumerator OtherPhases(WorldContainer world)
    {
        var spring = NatureProbe.Spring(world);
        float initial = spring.timeShift;
        double now = GameClock.Instance.GetTimeAsDouble();
        var config = spring.configuration;
        SetHistory(world, true);
        // In the first cycle AlterTime compares two differently rounded estimates of the same elapsed time.
        double secondEruptionEnd = (double)config.GetIterationLength() + config.GetOnDuration();
        spring.AlterTime((float)(secondEruptionEnd + config.GetOffDuration() * 0.5 - now), true);
        Require(spring.smi.IsInsideState(spring.smi.sm.idle), $"Expected idle, got {spring.smi.GetCurrentState().name} at {spring.GetCurrentLifeTimeAsDouble():R}");
        var transfer = RoundTrip(world, 3, true);
        while (transfer.MoveNext()) yield return null;
        spring = NatureProbe.Spring(world);
        spring.AlterTime((float)(secondEruptionEnd + config.GetOffDuration() * 0.025 - now), true);
        spring.smi.GoTo(spring.smi.sm.post_erupt);
        Require(spring.RemainingEruptPostTime() > 0, "Missing cooling phase");
        transfer = RoundTrip(world, 4, true);
        while (transfer.MoveNext()) yield return null;
        spring = NatureProbe.Spring(world);
        spring.AlterTime((float)(config.GetYearOnDuration() + config.GetYearOffDuration() * 0.5 - now), true);
        Require(spring.smi.IsInsideState(spring.smi.sm.dormant), "Missing dormant phase");
        transfer = RoundTrip(world, 5, true);
        while (transfer.MoveNext()) yield return null;
        SetHistory(world, false);
        NatureProbe.Spring(world).AlterTime(initial, true);
    }

    internal static void RejectEruption(WorldContainer world) =>
        Reject(() => new ArchivedFeature(world, NatureProbe.Spring(world).GetComponent<KPrefabID>()), "erupting geyser");

    internal static IEnumerator Run(WorldContainer world)
    {
        int guard = ClusterManager.Instance.AddSaveBlocker("T07 isolated nature transfer");
        try
        {
            var settle = ReclaimProbe.WaitForReadback();
            while (settle.MoveNext()) yield return null;
            string before = NatureProbe.DescribeNature(world);
            var transfer = RoundTrip(world, 1);
            while (transfer.MoveNext()) yield return null;
            transfer = RoundTrip(world, 2);
            while (transfer.MoveNext()) yield return null;
            transfer = OtherPhases(world);
            while (transfer.MoveNext()) yield return null;
            transfer = RoundTrip(world, 6);
            while (transfer.MoveNext()) yield return null;
            Require(before == NatureProbe.DescribeNature(world), "Changed baseline after phase probes");
        }
        finally
        {
            ClusterManager.Instance.RemoveSaveBlocker(guard);
        }
    }
}
