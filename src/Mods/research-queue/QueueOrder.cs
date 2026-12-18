// Adapted from Research Queue and ONIMods PR #756. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Linq;
using Ovoni.Common;

namespace Ovoni.Mods.ResearchQueue
{
    internal static class QueueOrder
    {
        // Only sort newly added prerequisites. A tier tie must never put a child first.
        internal static void Append(Research research, List<TechInstance> queue, Tech target)
        {
            var known = new HashSet<Tech>(queue.Select(item => item.tech));
            var pending = new List<TechInstance>();
            void Collect(Tech tech)
            {
                if (tech == null || !known.Add(tech))
                    return;
                var item = research.GetOrAdd(tech);
                if (item.IsComplete())
                    return;
                pending.Add(item);
                foreach (var parent in tech.requiredTech)
                    Collect(parent);
            }

            Collect(target);
            pending.Sort((a, b) => a.tech.tier != b.tech.tier
                ? a.tech.tier.CompareTo(b.tech.tier)
                : string.CompareOrdinal(a.tech.Id, b.tech.Id));

            int start = queue.Count;
            var waiting = new HashSet<Tech>(pending.Select(item => item.tech));
            while (pending.Count > 0)
            {
                int index = pending.FindIndex(item => !item.tech.requiredTech.Exists(waiting.Contains));
                if (index < 0)
                {
                    queue.RemoveRange(start, queue.Count - start);
                    OvoniMod.Log.Warning("Cyclic research requirements for " + target.Id);
                    return;
                }
                var next = pending[index];
                queue.Add(next);
                waiting.Remove(next.tech);
                pending.RemoveAt(index);
            }
        }

        // Slot is the gap before row k (0 .. Count). Walk only the crossed rows.
        internal static HashSet<Tech> Moving(List<TechInstance> queue, int from, int slot)
        {
            var moving = new HashSet<Tech> { queue[from].tech };
            if (slot < from)
            {
                var required = new HashSet<Tech>(queue[from].tech.requiredTech);
                for (int i = from - 1; i >= slot; i--)
                {
                    var tech = queue[i].tech;
                    if (required.Contains(tech))
                    {
                        moving.Add(tech);
                        required.UnionWith(tech.requiredTech);
                    }
                }
            }
            else
            {
                for (int i = from + 1; i < slot; i++)
                {
                    var tech = queue[i].tech;
                    if (tech.requiredTech.Exists(moving.Contains))
                        moving.Add(tech);
                }
            }
            return moving;
        }

        internal static void Move(List<TechInstance> snapshot, int from, int slot)
        {
            var research = Research.Instance;
            var queue = ResearchPatches.LiveQueue(research);
            if (slot == from || slot == from + 1 || !queue.SequenceEqual(snapshot))
                return;

            var moving = Moving(snapshot, from, slot);
            var block = snapshot.FindAll(item => moving.Contains(item.tech));
            int index = slot < from ? slot : slot - block.Count;
            queue.RemoveAll(item => moving.Contains(item.tech));
            queue.InsertRange(index, block);
            research.SetActiveResearch(queue[queue.Count - 1].tech);
        }

        internal static void Remove(Research research, Tech target)
        {
            var queue = ResearchPatches.LiveQueue(research);
            int index = queue.FindIndex(item => item.tech == target);
            if (index < 0)
                return;
            var removed = Moving(queue, index, queue.Count);
            queue.RemoveAll(item => removed.Contains(item.tech));
            research.SetActiveResearch(research.GetTargetResearch()?.tech);
        }
    }
}
