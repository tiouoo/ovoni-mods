using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Ovoni.Common;
using ProcGen;
using UnityEngine;
using Text = Ovoni.Mods.AsteroidEditor.EditorStrings.UI.OVONIASTEROIDEDITOR;

namespace Ovoni.Mods.AsteroidEditor
{
    [HarmonyPatch]
    internal static class TraitPreview
    {
        private const string Namespace = "Ony.OxygenNotIncluded.WGSM.";
        private static readonly MethodInfo Clone = AccessTools.Method(typeof(object), "MemberwiseClone");
        private static readonly ConditionalWeakTable<ColonyDestinationAsteroidBeltData, Dictionary<(string, int), ProcGen.World>> Copies = new();
        private static PropertyInfo instance, currentCluster;
        private static MethodInfo createButtons;

        internal static void Connect(Harmony harmony)
        {
            var wgsm = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "WGSM");
            var seed = wgsm?.GetType(Namespace + "World_Extensions")?.GetMethod("GetWorldSeed");
            var visual = wgsm?.GetType(Namespace + "BeltVisual");
            if (seed == null || visual == null) return;
            harmony.Patch(seed, postfix: new HarmonyMethod(typeof(TraitPreview), nameof(WorldSeed)));
            instance = visual.GetProperty("Instance");
            currentCluster = visual.GetProperty("Cluster");
            createButtons = visual.GetMethod("CreateSettingsButtons");
            OvoniMod.Log.Info("WGSM trait preview connected");
        }

        // The game's asteroid row dictionary uses the ProcGen.World object as its key.
        // Give each duplicate a stable preview identity without changing its file path.
        [HarmonyPostfix, HarmonyPatch(typeof(ColonyDestinationAsteroidBeltData), nameof(ColonyDestinationAsteroidBeltData.RemixClusterLayout))]
        private static void SeparateCopies(ColonyDestinationAsteroidBeltData __instance)
        {
            var worlds = __instance.worlds;
            var counts = new Dictionary<string, int>();
            for (int i = 0; i < worlds.Count; i++)
            {
                var world = worlds[i];
                counts.TryGetValue(world.filePath, out int count);
                counts[world.filePath] = count + 1;
                if (count == 0) continue;
                var copies = Copies.GetOrCreateValue(__instance);
                var key = (world.filePath, count);
                if (!copies.TryGetValue(key, out var copy))
                    copies[key] = copy = (ProcGen.World)Clone.Invoke(world, null);
                worlds[i] = copy;
            }
        }

        private static int Index(ColonyDestinationAsteroidBeltData cluster, ProcGen.World world)
        {
            int start = cluster.Layout.startWorldIndex;
            if (world == cluster.GetStartWorld) return start;
            int index = cluster.worlds.IndexOf(world);
            return index < start ? index : index + 1;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(AsteroidDescriptorPanel), nameof(AsteroidDescriptorPanel.RefreshAsteroidLines))]
        private static void NumberCopies(ColonyDestinationAsteroidBeltData cluster,
            Dictionary<ProcGen.World, GameObject> ___asteroidLines)
        {
            foreach (var group in cluster.worlds.GroupBy(w => w.filePath).Where(g => g.Count() > 1))
            {
                int number = 0;
                foreach (var world in group)
                {
                    if (!___asteroidLines.TryGetValue(world, out var row)) continue;
                    var label = row.GetComponent<HierarchyReferences>().GetReference<LocText>("Label");
                    label.SetText(string.Format(Text.COPY, world.GetProperName(), ++number));
                }
            }
        }

        private static void WorldSeed(ProcGen.World world, ColonyDestinationAsteroidBeltData cluster, ref int __result)
        {
            int index = Index(cluster, world);
            if (index >= 0) __result = cluster.seed + index;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(ColonyDestinationAsteroidBeltData), nameof(ColonyDestinationAsteroidBeltData.GetWorldTraits))]
        private static bool DuplicateTraits(ColonyDestinationAsteroidBeltData __instance, ProcGen.World singleWorld,
            ref List<WorldTrait> __result)
        {
            if (singleWorld == SettingsCache.worlds.GetWorldData(singleWorld.filePath)) return true;
            int index = Index(__instance, singleWorld);
            if (index < 0) return true;
            int seed = __instance.seed;
            if (seed > 0) seed += index;
            __result = SettingsCache.GetRandomTraits(seed, singleWorld)
                .Select(path => SettingsCache.GetCachedWorldTrait(path, true)).ToList();
            return false;
        }

        // A native refresh destroys every row, including WGSM's gear buttons.
        [HarmonyPostfix, HarmonyPatch(typeof(ColonyDestinationSelectScreen), nameof(ColonyDestinationSelectScreen.RefreshRowsAndDescriptions))]
        private static void RestoreButtons()
        {
            object visual = instance?.GetValue(null);
            if (visual == null || currentCluster?.GetValue(visual) is not ColonyDestinationAsteroidBeltData cluster) return;
            if (cluster.beltPath == CustomGameSettings.Instance.GetCurrentClusterLayout().filePath)
                createButtons?.Invoke(visual, null);
        }
    }
}
