using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using Newtonsoft.Json;
using Ovoni.Mods.EndlessGalaxy;
using UnityEngine;
using static GalaxyProbe;
using static LayoutProbe;
using static WriteProbe;

internal static class PipeCopyProbe
{
    internal static Conduit[] Ordered(WorldContainer world) => Components.BuildingCompletes.GetWorldItems(world.id)
        .Select(b => b.GetComponent<Conduit>()).Where(c => c != null).OrderBy(c => c.GetComponent<KPrefabID>().InstanceID).ToArray();

    internal static byte[] Encode(ArchivedPipe pipe)
    {
        using var buffer = new MemoryStream();
        using var writer = new BinaryWriter(buffer);
        pipe.Write(writer);
        writer.Flush();
        return buffer.ToArray();
    }

    private static ArchivedPipe Read(byte[] data)
    {
        using var buffer = new MemoryStream(data, false);
        using var reader = new BinaryReader(buffer);
        var saved = new ArchivedPipe(reader, GameClock.Instance.GetTime());
        Require(buffer.Position == buffer.Length, "Incomplete pipe read");
        return saved;
    }

    private static void CheckDamaged(WorldContainer world, byte[][] data)
    {
        var saved = data.Select(Read).ToArray();
        Reject<InvalidDataException>(() => saved[0].CheckDestination(world), "Occupied pipe ID");
        Reject<EndOfStreamException>(() => Read(data[0].Take(data[0].Length - 1).ToArray()), "");
        void Damage(int offset, byte[] value, string reason, int entry = 0)
        {
            var copy = (byte[])data[entry].Clone();
            value.CopyTo(copy, offset);
            Reject<InvalidDataException>(() =>
            {
                var changed = (ArchivedPipe[])saved.Clone();
                changed[entry] = Read(copy);
                ArchivedPipe.CheckLayout(changed, new HashSet<int>());
            }, reason);
        }
        Damage(0, BitConverter.GetBytes(-1), "Invalid pipe identity");
        Damage(0, BitConverter.GetBytes(saved[0].Id), "Duplicate or unordered pipe", 1);
        Damage(4, BitConverter.GetBytes(saved[1].Index), "Duplicate or unordered pipe");
        Damage(4, BitConverter.GetBytes(8192), "Invalid pipe identity");
        Damage(4, BitConverter.GetBytes(63), "Invalid pipe directions");
        Damage(8, new[] { (byte)ConduitType.Solid }, "Unsupported pipe type");
        Damage(9, new byte[] { 16 }, "Invalid pipe directions");
        Damage(9, new byte[] { 0 }, "Unpaired pipe direction");
        Damage(10, new byte[] { 2 }, "Invalid pipe component flags");
        Damage(11, BitConverter.GetBytes((int)SimHashes.Vacuum), "Invalid pipe material");
        Damage(15, BitConverter.GetBytes(10f), "Invalid pipe material");
        Damage(19, BitConverter.GetBytes(float.NaN), "Invalid pipe material");
        Damage(23, BitConverter.GetBytes(0), "Invalid pipe settings");
        Damage(27, BitConverter.GetBytes(double.NaN), "Invalid pipe settings");
        Damage(27, BitConverter.GetBytes(GameClock.Instance.GetTimeAsDouble() + 1), "Invalid pipe settings");
        Damage(35, BitConverter.GetBytes((int)SimHashes.Oxygen), "Invalid pipe contents");
        Damage(39, BitConverter.GetBytes(10.01f), "Invalid pipe contents");
        Damage(39, BitConverter.GetBytes(1.01f), "Invalid pipe contents", 7);
        Damage(43, BitConverter.GetBytes(1f), "Invalid pipe temperature");
        Damage(43, BitConverter.GetBytes(300f), "Invalid pipe temperature", 1);
        Damage(48, new byte[] { 63 }, "Invalid pipe disease", 3);
        Damage(data[0].Length - 16, BitConverter.GetBytes(1), "Invalid pipe disease");
        Damage(data[7].Length - 16, BitConverter.GetBytes(0), "Invalid pipe disease", 7);
        Damage(data[0].Length - 12, BitConverter.GetBytes((int)SimHashes.Granite), "Invalid pipe contents");
        Damage(data[0].Length - 8, BitConverter.GetBytes(float.PositiveInfinity), "Invalid pipe contents");
        Damage(data[0].Length - 4, BitConverter.GetBytes(-1f), "Invalid pipe contents");
        Damage(data[0].Length - 4, BitConverter.GetBytes(float.NaN), "Invalid pipe contents");
        Reject<InvalidDataException>(() => ArchivedPipe.CheckLayout(saved, new HashSet<int> { saved.Last().Id }), "Duplicate or unordered pipe");
        Log("PipeCopy damaged records rejected");
    }

    private static void CheckLiveRejections(WorldContainer world, ArchivedPipe[] saved, Conduit[] pipes)
    {
        var pipe = pipes.Last();
        var graph = pipe.GetComponent<KAnimGraphTileVisualizer>();
        var damage = Traverse.Create(pipe.GetComponent<ConduitDamageFeedback>()).Field<bool>("isDamageReasonVisible");
        var order = Traverse.Create(pipe.GetComponent<EmptyConduitWorkable>()).Field<float>("elapsedTime");
        var cell = pipe.Cell;
        var flow = pipe.GetFlowManager();
        var packet = flow.GetContents(cell);
        try
        {
            graph.skipCleanup = true;
            Reject<InvalidDataException>(() => new PipeTransfer(world, saved, true), "Unsupported pipe network");
            graph.skipCleanup = false;
            damage.Value = true;
            Reject<InvalidDataException>(() => new PipeTransfer(world, saved, true), "Pending pipe work");
            damage.Value = false;
            order.Value = 0f;
            Reject<InvalidDataException>(() => new PipeTransfer(world, saved, true), "Pending pipe work");
            order.Value = -1f;
            var changed = packet;
            changed.diseaseCount++;
            flow.SetContents(cell, changed);
            Reject<InvalidDataException>(() => new PipeTransfer(world, saved, true), "Changed pipe");
        }
        finally
        {
            graph.skipCleanup = false;
            damage.Value = false;
            order.Value = -1f;
            flow.SetContents(cell, packet);
        }
        for (int i = 0; i < saved.Length; i++) saved[i].Verify(world, pipes[i]);
        Log("PipeCopy invalid live states rejected before removal");
    }

    private static void Describe(Conduit pipe)
    {
        var obj = pipe.gameObject;
        var id = pipe.GetComponent<KPrefabID>();
        var prefab = SaveLoader.Instance.saveManager.GetPrefab(id.PrefabTag).GetComponent<KPrefabID>();
        var element = pipe.GetComponent<PrimaryElement>();
        var building = pipe.GetComponent<BuildingComplete>();
        var flow = pipe.GetFlowManager();
        var data = flow.soaInfo.GetDiseaseData(flow.GetConduit(pipe.Cell).idx);
        Log($"PipeCopy {pipe.type}/{pipe.Cell} added={string.Join(",", id.Tags.Except(StackSupport.PrefabTags(prefab)))} " +
            $"missing={string.Join(",", StackSupport.PrefabTags(prefab).Except(id.Tags))} saved={string.Join(",", StackSupport.SavedTags(id))} " +
            $"units={element.Units}/{element.MassPerUnit} disease={element.DiseaseIdx}/{element.DiseaseCount} cells={building.PlacementCells.Length} " +
            $"position={obj.transform.position}/{Grid.CellToPosCBC(pipe.Cell, building.Def.SceneLayer)} " +
            $"growth={ElementLoader.elements[data.elemIdx].id}/{data.mass:R}/{data.diseaseIdx}/{data.diseaseCount}/{data.accumulatedError:R}");
    }

    private static void CheckEmptySites(WorldContainer world, ArchivedPipe[] saved)
    {
        var last = saved.Last();
        var flow = Conduit.GetFlowManager(last.Type);
        int cell = last.CheckDestination(world);
        var layer = Grid.ObjectLayers[(int)Assets.GetBuildingDef(PipeSupport.TagFor(last.Type)).ReplacementLayer];
        Require(!layer.ContainsKey(cell), "Expected unoccupied replacement layer");
        try
        {
            layer.Add(cell, world.gameObject);
            Reject<InvalidDataException>(() => new PipeTransfer(world, saved, false), "Invalid pipe site");
            layer.Remove(cell);
            flow.SetContents(cell, new ConduitFlow.ConduitContents(SimHashes.Oxygen, 0.1f, 280f, byte.MaxValue, 0));
            Reject<InvalidDataException>(() => new PipeTransfer(world, saved, false), "Occupied pipe network");
        }
        finally
        {
            layer.Remove(cell);
            flow.SetContents(cell, ConduitFlow.ConduitContents.Empty);
        }
        Require(Ordered(world).Length == 0, "Partial pipe placement after refusal");
        foreach (var record in saved) record.CheckDestination(world);
    }

    internal static IEnumerator RoundTrip(WorldContainer world, bool faults, Func<WorldContainer, string> describe)
    {
        var pipes = Ordered(world);
        string before = describe(world);
        string external = PipeProbe.Outside(world);
        int next = KPrefabID.NextUniqueID;
        var roots = pipes.Select(p => p.GetComponent<SaveLoadRoot>()).ToArray();
        var heat = pipes.Select(p => BuildingSupport.RegisteredHandle(p.gameObject)).ToArray();
        var colony = new ColonySnapshot(roots);
        foreach (var pipe in pipes) Describe(pipe);
        var native = pipes.Select(p => LockerProbe.Serialize(p.gameObject)).ToArray();
        var bytes = pipes.Select(p => Encode(new ArchivedPipe(world, p))).ToArray();
        var saved = bytes.Select(Read).ToArray();
        CargoProbe.Compare(bytes, saved.Select(Encode).ToArray());
        if (faults)
        {
            CheckDamaged(world, bytes);
            CheckLiveRejections(world, saved, pipes);
        }
        var removal = new PipeTransfer(world, saved, true);
        removal.Begin();
        var wait = ReclaimProbe.WaitForReadback();
        while (wait.MoveNext()) yield return null;
        removal.Verify();
        colony.Verify();
        Require(roots.All(r => r == null) && heat.All(h => !BuildingSupport.HasHeat(h)) &&
            ArchiveEligibility.Check(world).Count == 0 && external == PipeProbe.Outside(world), "Retained registered pipes");
        if (faults) CheckEmptySites(world, saved);
        var restore = new PipeTransfer(world, bytes.Select(Read).ToArray(), false);
        restore.Begin();
        wait = ReclaimProbe.WaitForReadback();
        while (wait.MoveNext()) yield return null;
        restore.Verify();
        var current = Ordered(world);
        Require(current.Length == saved.Length && KPrefabID.NextUniqueID == next && before == describe(world) &&
            external == PipeProbe.Outside(world), "Pipe restore changed colony or IDs");
        colony.Verify(inspected: current.Select(c => c.GetComponent<SaveLoadRoot>()));
        CargoProbe.Compare(bytes, current.Select(p => Encode(new ArchivedPipe(world, p))).ToArray());
        for (int i = 0; i < pipes.Length; i++)
        {
            var actual = LockerProbe.Serialize(current[i].gameObject);
            if (!native[i].SequenceEqual(actual)) LockerProbe.CompareComponents(native[i], actual);
            Require(native[i].SequenceEqual(actual), $"Changed building save at {current[i].Cell}");
        }
        Log($"PipeCopy verified native={native.Sum(b => b.Length)} bytes={bytes.Sum(b => b.Length)} next={next}");
    }

    private static void SavePhysics(WorldContainer world, string folder)
    {
        var pipes = PipeProbe.Inspect(world);
        var counters = Ordered(world).Select(pipe =>
        {
            var flow = pipe.GetFlowManager();
            var data = flow.soaInfo.GetDiseaseData(flow.GetConduit(pipe.Cell).idx);
            return new { pipe.Cell, pipe.type, data.elemIdx, data.mass, data.diseaseIdx, data.diseaseCount, data.accumulatedError };
        });
        string result = JsonConvert.SerializeObject(new { pipes, counters });
        File.WriteAllText(Path.Combine(folder, "pipe-physics.json"), result);
        Log($"PipeCopy physics comparison={result.Length}");
    }

    internal static IEnumerator Run(WorldContainer world, string folder, bool copy)
    {
        int guard = ClusterManager.Instance.AddSaveBlocker("T07 pipe round trip");
        try
        {
            if (copy)
            {
                var first = RoundTrip(world, true, PipeProbe.DescribePipes);
                while (first.MoveNext()) yield return null;
            }
            var full = Ordered(world).Where(pipe => pipe.GetFlowManager().IsConduitFull(pipe.Cell)).ToArray();
            var before = full.Select(pipe => pipe.GetFlowManager().GetContents(pipe.Cell)).ToArray();
            var advance = RegionProbe.Observe(world, false, 25);
            while (advance.MoveNext()) yield return null;
            Require(full.Length == 2, "Wrong number of full pipes");
            for (int i = 0; i < full.Length; i++)
            {
                var pipe = full[i];
                var flow = pipe.GetFlowManager();
                var now = flow.GetContents(pipe.Cell);
                var growth = flow.soaInfo.GetDiseaseData(flow.GetConduit(pipe.Cell).idx);
                Require(now.mass == before[i].mass && now.element == before[i].element && now.diseaseIdx == before[i].diseaseIdx &&
                    now.diseaseCount < before[i].diseaseCount && now.temperature != before[i].temperature && growth.accumulatedError != 0,
                    $"Restored pipe did not update {pipe.type}");
                Log($"PipeCopy physics {pipe.type} temperature={before[i].temperature:R}->{now.temperature:R} " +
                    $"germs={before[i].diseaseCount}->{now.diseaseCount} carry={growth.accumulatedError:R}");
            }
            SavePhysics(world, folder);
            if (copy)
            {
                var second = RoundTrip(world, false, PipeProbe.DescribePipes);
                while (second.MoveNext()) yield return null;
            }
        }
        finally
        {
            ClusterManager.Instance.RemoveSaveBlocker(guard);
        }
    }
}
