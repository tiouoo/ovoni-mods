using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ovoni.Mods.EndlessGalaxy;
using static GalaxyProbe;
using static LayoutProbe;

internal static class PipeDamageProbe
{
    internal static IEnumerator Check(WorldContainer world, string folder, PlanetSnapshot saved)
    {
        var catalog = PlanetCatalog.Current;
        var record = catalog.Find(world);
        var valid = record.snapshot;
        var original = new ColonySnapshot();
        var outside = PipeProbe.Outside(world);
        var bytes = saved.Pipes.Select(PipeCopyProbe.Encode).ToArray();
        int first = valid.Length - 32 - bytes.Sum(row => row.Length);
        int second = first + bytes[0].Length;
        int gas = first + bytes.Take(4).Sum(row => row.Length);
        Require(BitConverter.ToInt32(valid, first - 4) == bytes.Length && BitConverter.ToInt32(valid, first) == saved.Pipes[0].Id &&
            BitConverter.ToInt32(valid, gas) == saved.Pipes[4].Id, "Wrong pipe offsets");
        var cases = new List<(int offset, byte[] change, string reason)>
        {
            (0, BitConverter.GetBytes(6), "Unsupported planet snapshot version"),
            (first - 4, BitConverter.GetBytes(0), "Invalid planet pipe count"),
            (first - 4, BitConverter.GetBytes(16385), "Invalid planet pipe count"),
            (first, BitConverter.GetBytes(world.GetComponent<KPrefabID>().InstanceID), "Occupied pipe ID"),
            (second, BitConverter.GetBytes(saved.Pipes[0].Id), "Duplicate or unordered pipe"),
            (second + 4, BitConverter.GetBytes(saved.Pipes[0].Index), "Duplicate or unordered pipe"),
            (first + 4, BitConverter.GetBytes(8192), "Invalid pipe identity"),
            (first + 8, new byte[] { 0 }, "Unsupported pipe type"),
            (first + 9, new byte[] { 0 }, "Unpaired pipe direction"),
            (gas + 9, new byte[] { 128 }, "Invalid pipe directions"),
            (gas + 10, new byte[] { 2 }, "Invalid pipe component flags"),
            (gas + 15, BitConverter.GetBytes(100f), "Invalid pipe material"),
            (first + 23, BitConverter.GetBytes(10), "Invalid pipe settings"),
            (first + 27, BitConverter.GetBytes(saved.Time + 1), "Invalid pipe settings"),
            (first + 35, BitConverter.GetBytes((int)SimHashes.Oxygen), "Invalid pipe contents"),
            (gas + 39, BitConverter.GetBytes(1.001f), "Invalid pipe contents"),
            (second + 43, BitConverter.GetBytes(290f), "Invalid pipe temperature"),
            (second - 16, BitConverter.GetBytes(1), "Invalid pipe disease"),
            (second - 4, BitConverter.GetBytes(float.NaN), "Invalid pipe contents")
        };
        if (saved.Lockers.Length == 0)
        {
            Require(BitConverter.ToInt32(valid, first - 8) == 0 && BitConverter.ToInt32(valid, first - 12) == 0, "Expected empty sections");
            cases.Add((0, BitConverter.GetBytes(4), "Invalid planet locker count"));
        }
        else
        {
            int bin = first - 4 - saved.Lockers.Sum(box => BinArchiveProbe.Encode(box).Length);
            int stored = bin + BinArchiveProbe.Encode(saved.Lockers[0]).Length - 1 - CargoProbe.Encode(saved.Lockers[0].Contents).Length;
            int loose = bin - 4 - CargoProbe.Encode(saved.Stacks.Single()).Length;
            Require(BitConverter.ToInt32(valid, bin) == saved.Lockers[0].Id && BitConverter.ToInt32(valid, stored) == saved.Lockers[0].Contents.Id &&
                BitConverter.ToInt32(valid, loose) == saved.Stacks[0].Id, "Wrong mixed section offsets");
            cases.Add((0, BitConverter.GetBytes(4), "Unexpected trailing planet data"));
            foreach (int index in new[] { bin, stored, loose })
                cases.Add((index, BitConverter.GetBytes(saved.Pipes[0].Id), "Duplicate or unordered pipe"));
        }
        foreach (var (offset, change, reason) in cases)
        {
            var damaged = (byte[])valid.Clone();
            change.CopyTo(damaged, offset);
            var reject = CargoProbe.RejectDamage(world, folder, damaged, reason, "PipeArchive");
            while (reject.MoveNext()) yield return null;
        }
        var last = saved.Pipes.Last();
        int cell = last.CheckVacancy(world);
        var flow = Conduit.GetFlowManager(last.Type);
        var open = new ArchiveRequest(world, false);
        open.Start();
        Require(open.IsPending && !open.ChangingObjects, "Missing pipe preflight");
        var element = last.Type == ConduitType.Gas ? SimHashes.Oxygen : SimHashes.Water;
        var extra = new ConduitFlow.ConduitContents(element, 0.5f, 295f, byte.MaxValue, 0);
        try
        {
            flow.SetContents(cell, extra);
            while (open.IsPending) yield return null;
            Require(!open.Succeeded && !open.ChangingObjects && !catalog.RecoveryRequired &&
                open.Blockers.Single().source.StartsWith("Occupied pipe network", StringComparison.Ordinal) &&
                flow.GetContents(cell).Equals(extra) && record.archived && record.snapshot == valid, "Late packet changed or overwritten");
            FaultProbe.CheckSaveGuard(folder, "Occupied pipe network");
        }
        finally
        {
            flow.SetContents(cell, ConduitFlow.ConduitContents.Empty);
        }
        original.Verify();
        Require(outside == PipeProbe.Outside(world) && catalog.SaveError() == null, "Pipe refusal altered another network");
        PipeArchiveProbe.Compare(saved, PipeArchiveProbe.Frozen(world, saved.Lockers.Length > 0));
        WriteProbe.CheckSaving(0);
        Log($"PipeArchive rejected damaged={cases.Count} late=1");
    }
}
