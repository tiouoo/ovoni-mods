using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using ObjectCloner;
using ProcGen;
using ProcGenGame;

namespace Ovoni.Mods.AsteroidEditor
{
    [HarmonyPatch]
    internal static class ClusterPlan
    {
        // Grid.WorldIdx reserves 255 for unassigned cells.
        internal const int Capacity = byte.MaxValue;
        private static readonly Dictionary<string, Dictionary<string, int>> Edits = new();
        private static readonly ConditionalWeakTable<ClusterLayout, OriginalLayout> Originals = new();

        private sealed class OriginalLayout
        {
            internal readonly List<WorldPlacement> Placements;
            internal readonly int Start, Rings;
            internal List<string> Defaults;

            internal OriginalLayout(ClusterLayout layout)
            {
                Placements = layout.worldPlacements;
                Start = layout.startWorldIndex;
                Rings = layout.numRings;
            }
        }

        [HarmonyPrefix, HarmonyPatch(typeof(NewGameFlow), nameof(NewGameFlow.BeginFlow))]
        private static void Reset() => Edits.Clear();

        internal static List<string> Defaults(ClusterLayout layout)
        {
            if (Originals.TryGetValue(layout, out var original)) return new List<string>(original.Defaults);
            // The game falls back to an unmixed layout when a guarantee is impossible.
            return layout.worldPlacements.Where((_, i) => i != layout.startWorldIndex).Select(p => p.world).ToList();
        }

        internal static void Save(ClusterLayout layout, List<string> selected)
        {
            var defaults = Defaults(layout);
            var counts = new Dictionary<string, int>();
            foreach (string path in defaults.Concat(selected).Distinct())
            {
                int count = selected.Count(p => p == path);
                if (count != defaults.Count(p => p == path)) counts.Add(path, count);
            }
            Edits[layout.filePath] = counts;
        }

        internal static IEnumerable<ProcGen.World> Candidates(ClusterLayout layout)
        {
            var enabled = new HashSet<string>(CustomGameSettings.Instance.GetCurrentDlcMixingIds());
            enabled.UnionWith(layout.requiredDlcIds ?? Array.Empty<string>());
            enabled.Add(DlcManager.EXPANSION1_ID);
            enabled.Add("");
            var satellites = new HashSet<string>();
            foreach (ClusterLayout cluster in SettingsCache.clusterLayouts.clusterCache.Values)
                for (int i = 0; i < cluster.worldPlacements.Count; i++)
                    if (i != cluster.startWorldIndex) satellites.Add(cluster.worldPlacements[i].world);

            foreach (ProcGen.World world in SettingsCache.worlds.worldCache.Values)
            {
                if (world.moduleInterior || world.filePath == layout.GetStartWorld()) continue;
                if (!satellites.Contains(world.filePath) && world.worldTags?.Contains("Mixing") != true) continue;
                if (world.requiredDlcIds != null && !world.requiredDlcIds.All(enabled.Contains)) continue;
                if (world.forbiddenDlcIds != null && world.forbiddenDlcIds.Any(enabled.Contains)) continue;
                if (DlcManager.IsDlcId(world.dlcIdFrom) && !enabled.Contains(world.dlcIdFrom)) continue;
                yield return world;
            }
        }

        // The preview remixes the same instance several times. Always let the game
        // roll against the original slots, including ones the player later removes.
        [HarmonyPrefix, HarmonyPatch(typeof(WorldgenMixing), "DoWorldMixingInternal")]
        private static void BeforeMix(MutatedClusterLayout mutatedClusterLayout)
        {
            var layout = mutatedClusterLayout.layout;
            if (!Originals.TryGetValue(layout, out var original)) return;
            layout.worldPlacements = original.Placements;
            layout.startWorldIndex = original.Start;
            layout.numRings = original.Rings;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(WorldgenMixing), "DoWorldMixingInternal")]
        private static void AfterMix(MutatedClusterLayout __result)
        {
            if (__result == null || !DlcManager.FeatureClusterSpaceEnabled()) return;
            var layout = __result.layout;
            var original = Originals.GetValue(layout, l => new OriginalLayout(l));
            var mixed = new List<string>();
            foreach (var slot in original.Placements)
            {
                if (!slot.worldMixing.mixingWasApplied) continue;
                mixed.Add(slot.world);
                slot.UndoWorldMixing();
            }
            var home = original.Placements[original.Start];
            original.Defaults = original.Placements.Where(p => p != home).Select(p => p.world).Concat(mixed).ToList();
            var placements = new List<WorldPlacement>(original.Placements);
            // Additional rules on a substitution slot compensate for a missing
            // planet's unique POIs. Those POIs already live on the retained world.
            foreach (string path in mixed) placements.Add(Extra(path));
            if (Edits.TryGetValue(layout.filePath, out var changes) && changes.Count > 0)
                ApplyEdits(layout, home, placements, changes);
            layout.worldPlacements = placements;
            layout.startWorldIndex = placements.IndexOf(home);
            int added = placements.Count(p => !original.Placements.Contains(p));
            if (added == 0) return;

            // Keep the inner resource fields clear. Each additional ring has 6r
            // hexes. Allow for the two-hex buffer around each new asteroid.
            int inner = Math.Max(3, original.Rings - 3);
            layout.numRings = Math.Max(original.Rings + 1, 2 + (int)Math.Ceiling(Math.Sqrt(inner * inner + added * 7)));
            foreach (var placement in placements.Skip(placements.Count - added))
                placement.allowedRings = new MinMaxI(inner, layout.numRings - 1);
        }

        private static void ApplyEdits(ClusterLayout layout, WorldPlacement home, List<WorldPlacement> placements,
            Dictionary<string, int> changes)
        {
            var remaining = new Dictionary<string, int>(changes);
            placements.RemoveAll(slot =>
            {
                if (slot == home || !remaining.TryGetValue(slot.world, out int count)) return false;
                if (count == 0) return true;
                remaining[slot.world] = count - 1;
                return false;
            });
            var available = new HashSet<string>(Candidates(layout).Select(w => w.filePath));
            foreach (var extra in remaining)
            {
                if (!available.Contains(extra.Key)) continue;
                for (int i = 0; i < extra.Value && placements.Count < Capacity; i++)
                    placements.Add(Extra(extra.Key));
            }
        }

        private static WorldPlacement Extra(string path) => new WorldPlacement
        {
            world = path,
            buffer = 2
        };

        // DLC POIs are appended in the constructor and may reference shared settings.
        // Expand only this cluster's placement copies and allow the game's normal
        // fallback that relaxes POI spacing when all preferred hexes are occupied.
        [HarmonyPostfix, HarmonyPatch(typeof(Cluster), MethodType.Constructor,
            new[] { typeof(string), typeof(int), typeof(List<string>), typeof(bool), typeof(bool), typeof(bool) })]
        private static void ExpandPoiRings(Cluster __instance)
        {
            var layout = __instance.clusterLayout;
            if (layout.poiPlacements == null || !Originals.TryGetValue(layout, out var original)) return;
            int extraRings = layout.numRings - original.Rings;
            if (extraRings <= 0) return;
            layout.poiPlacements = SerializingCloner.Copy(layout.poiPlacements);
            foreach (var poi in layout.poiPlacements)
            {
                int max = Math.Min(poi.allowedRings.max, original.Rings - 1);
                poi.allowedRings = new MinMaxI(poi.allowedRings.min, max + extraRings);
                poi.guarantee = true;
            }
        }

        // AssignClusterLocations reads placements from the YAML cache even though
        // InitializeWorlds has already created the worlds from the mutated layout.
        [HarmonyTranspiler, HarmonyPatch(typeof(Cluster), nameof(Cluster.AssignClusterLocations))]
        private static IEnumerable<CodeInstruction> UseGeneratedLayout(IEnumerable<CodeInstruction> instructions)
        {
            var placements = AccessTools.PropertyGetter(typeof(ClusterLayout), nameof(ClusterLayout.worldPlacements));
            foreach (var instruction in instructions)
            {
                if (instruction.Calls(placements))
                {
                    yield return new CodeInstruction(OpCodes.Pop).MoveLabelsFrom(instruction);
                    yield return new CodeInstruction(OpCodes.Ldarg_0);
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.PropertyGetter(typeof(Cluster), nameof(Cluster.clusterLayout)));
                }
                yield return instruction;
            }
        }
    }
}
