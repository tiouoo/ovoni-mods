using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Links = UtilityConnections;

namespace Ovoni.Mods.EndlessGalaxy
{
    // Editing even one pipe rebuilds the entire flow table of that type, including other worlds.
    internal sealed class PipeTransfer
    {
        private readonly WorldContainer world;
        private readonly ArchivedPipe[] saved;
        private readonly Conduit[] pipes;
        private readonly ConduitFlowKAnimVisualizer[] removed;
        private readonly Dictionary<ConduitType, int> expectedCounts = new Dictionary<ConduitType, int>();
        private readonly List<OtherPipe> others = new List<OtherPipe>();

        internal PipeTransfer(WorldContainer world, ArchivedPipe[] saved, bool archive)
        {
            this.world = world;
            this.saved = saved;
            ArchivedPipe.CheckLayout(saved, new HashSet<int>());
            var present = LivePipes();
            if (archive)
            {
                pipes = present;
                CheckLive();
                removed = pipes.Select(pipe => pipe.GetComponent<ConduitFlowKAnimVisualizer>()).ToArray();
            }
            else
            {
                if (present.Length != 0) throw new InvalidDataException("Nonempty pipe destination.");
                foreach (var record in saved) record.CheckDestination(world);
                pipes = new Conduit[saved.Length];
            }
            foreach (var group in saved.GroupBy(record => record.Type))
            {
                var flow = Conduit.GetFlowManager(group.Key);
                int local = 0;
                for (int i = 0; i < flow.soaInfo.NumEntries; i++)
                {
                    int cell = flow.soaInfo.GetCell(i);
                    if (Grid.WorldIdx[cell] == world.id) local++;
                    else others.Add(new OtherPipe(flow, cell, i));
                }
                if (local != (archive ? group.Count() : 0)) throw new InvalidDataException("Unaccounted local pipe.");
                expectedCounts.Add(group.Key, flow.soaInfo.NumEntries - local + (archive ? 0 : group.Count()));
            }
        }

        private Conduit[] LivePipes() => Components.BuildingCompletes.GetWorldItems(world.id)
            .Select(building => building.GetComponent<Conduit>()).Where(pipe => pipe != null)
            .OrderBy(pipe => pipe.GetComponent<KPrefabID>().InstanceID).ToArray();

        private void CheckLive()
        {
            if (pipes.Length != saved.Length) throw new InvalidDataException("Changed pipe count.");
            var networks = new Dictionary<FlowUtilityNetwork, int>();
            for (int i = 0; i < pipes.Length; i++)
            {
                var pipe = pipes[i];
                saved[i].Verify(world, pipe);
                var network = (FlowUtilityNetwork)pipe.GetNetworkManager().GetNetworkForCell(pipe.Cell);
                networks.TryGetValue(network, out int count);
                networks[network] = count + 1;
            }
            foreach (var pair in networks)
                if (pair.Key.conduitCount != pair.Value) throw new InvalidDataException("Pipe network crosses the surface.");
        }

        internal void Begin()
        {
            for (int i = 0; i < saved.Length; i++)
            {
                if (removed != null) saved[i].Remove(pipes[i]);
                else pipes[i] = saved[i].Create(world);
            }
        }

        internal void Verify()
        {
            foreach (var pair in expectedCounts)
                if (Conduit.GetFlowManager(pair.Key).soaInfo.NumEntries != pair.Value)
                    throw new InvalidDataException($"Changed {pair.Key} flow count.");
            foreach (var other in others) other.CheckAndRestoreGrowth();
            if (removed == null)
            {
                if (!pipes.SequenceEqual(LivePipes())) throw new InvalidDataException("Changed pipe owners.");
                for (int i = 0; i < pipes.Length; i++) saved[i].RestoreContents(world, pipes[i]);
                CheckLive();
                return;
            }
            for (int i = 0; i < pipes.Length; i++)
            {
                saved[i].CheckDestination(world);
                if (pipes[i] != null || PipeSupport.HasVisualizer(removed[i]))
                    throw new InvalidDataException($"Retained pipe or overlay {saved[i].Id}.");
            }
        }

        private readonly struct OtherPipe
        {
            private readonly ConduitFlow flow;
            private readonly int cell;
            private readonly GameObject owner;
            private readonly Links physical;
            private readonly Links displayed;
            private readonly ConduitFlow.ConduitContents contents;
            private readonly ConduitDiseaseManager.Data growth;

            internal OtherPipe(ConduitFlow flow, int cell, int slot)
            {
                this.flow = flow;
                this.cell = cell;
                var manager = PipeSupport.Manager(flow.conduitType);
                owner = flow.soaInfo.GetConduitGO(slot);
                if (owner == null || flow.GetConduit(cell).idx != slot)
                    throw new InvalidDataException($"Unsettled external pipe at {cell}.");
                physical = manager.GetConnections(cell, true);
                displayed = manager.GetConnections(cell, false);
                contents = flow.GetContents(cell);
                growth = flow.soaInfo.GetDiseaseData(slot);
            }

            internal void CheckAndRestoreGrowth()
            {
                var manager = PipeSupport.Manager(flow.conduitType);
                int slot = flow.GetConduit(cell).idx;
                if (slot < 0 || owner == null || flow.soaInfo.GetConduitGO(slot) != owner ||
                    manager.GetConnections(cell, true) != physical || manager.GetConnections(cell, false) != displayed ||
                    !flow.GetContents(cell).Equals(contents))
                    throw new InvalidDataException($"External pipe changed at {cell}.");
                PipeContents.SetGrowth(flow, slot, growth);
            }
        }
    }
}
