using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using DisplaySetting = ColonyDiagnosticUtility.DisplaySetting;

namespace Ovoni.Mods.EndlessGalaxy
{
    // These settings live on global services keyed by world ID or by absolute camera position.
    internal sealed partial class SurfaceSettings
    {
        private readonly Dictionary<string, DisplaySetting> display;
        private readonly Dictionary<string, List<string>> criteria;
        private readonly List<Dictionary<Tag, Tag>> selections;
        private readonly List<View> views = new List<View>();

        private static UserNavigation Navigation => SaveGame.Instance.GetComponent<UserNavigation>();
        private static IDictionary Cameras => (IDictionary)WorldCameras.GetValue(Navigation);
        private static IList Hotkeys => (IList)NavPoints.GetValue(Navigation);
        private static List<Dictionary<Tag, Tag>>[] Selections => Elements(SaveGame.Instance.materialSelectorSerializer);
        private static readonly AccessTools.FieldRef<MaterialSelectorSerializer, List<Dictionary<Tag, Tag>>[]> Elements =
            AccessTools.FieldRefAccess<MaterialSelectorSerializer, List<Dictionary<Tag, Tag>>[]>("previouslySelectedElementsPerWorld");
        private static readonly FieldInfo WorldCameras = AccessTools.Field(typeof(UserNavigation), "worldCameraPositions");
        private static readonly FieldInfo NavPoints = AccessTools.Field(typeof(UserNavigation), "hotkeyNavPoints");
        private static readonly Type PointType = NavPoints.FieldType.GetGenericArguments()[0];
        private static readonly FieldInfo Position = AccessTools.Field(PointType, "pos");
        private static readonly FieldInfo Zoom = AccessTools.Field(PointType, "orthoSize");

        private sealed class View
        {
            internal int key;
            internal Vector3 relative;
            internal float zoom;
        }

        internal SurfaceSettings(WorldContainer world)
        {
            int id = world.id;
            var diagnostics = ColonyDiagnosticUtility.Instance;
            display = diagnostics.diagnosticDisplaySettings[id];
            criteria = diagnostics.diagnosticCriteriaDisabled[id];
            selections = Selections[id];
            if (Cameras.Contains(id)) Capture(world, -1, Cameras[id]);
            var hotkeys = Hotkeys;
            for (int i = 0; i < hotkeys.Count; i++)
            {
                object point = hotkeys[i];
                if ((float)Zoom.GetValue(point) != 0 && world.ContainsPoint((Vector3)Position.GetValue(point)))
                    Capture(world, i, point);
            }
        }

        private void Capture(WorldContainer world, int key, object point)
        {
            Vector3 position = (Vector3)Position.GetValue(point);
            float zoom = (float)Zoom.GetValue(point);
            if (!world.ContainsPoint(position) || !(zoom > 0 && zoom < float.PositiveInfinity))
                throw new InvalidDataException($"Unresolved camera reference for world {world.id}.");
            views.Add(new View { key = key, relative = position - Origin(world), zoom = zoom });
        }

        private static Vector3 Origin(WorldContainer world) => new Vector3(world.WorldOffset.x, world.WorldOffset.y);

        internal void Remove(int id)
        {
            // WorldRemoved cleans up diagnosticDisplaySettings but leaves the disabled criteria behind.
            ColonyDiagnosticUtility.Instance.diagnosticCriteriaDisabled.Remove(id);
            Cameras.Remove(id);
            SaveGame.Instance.materialSelectorSerializer.WipeWorldSelectionData(id);
            foreach (var view in views)
                if (view.key >= 0) Hotkeys[view.key] = Activator.CreateInstance(PointType);
        }

        internal static void CheckFree(int id)
        {
            var diagnostics = ColonyDiagnosticUtility.Instance;
            if (diagnostics.diagnosticDisplaySettings.ContainsKey(id) || diagnostics.diagnosticCriteriaDisabled.ContainsKey(id) ||
                Cameras.Contains(id) || Selections[id] != null || WorldSelector.Instance.worldRows.ContainsKey(id))
                throw new InvalidDataException($"Stale world settings for {id}.");
        }

        internal void Restore(WorldContainer world)
        {
            int id = world.id;
            var diagnostics = ColonyDiagnosticUtility.Instance;
            diagnostics.diagnosticDisplaySettings.Add(id, display);
            diagnostics.diagnosticCriteriaDisabled.Add(id, criteria);
            Selections[id] = selections;
            foreach (var view in views)
            {
                var point = Activator.CreateInstance(PointType);
                Position.SetValue(point, Origin(world) + view.relative);
                Zoom.SetValue(point, view.zoom);
                if (view.key < 0) Cameras.Add(id, point);
                else if ((float)Zoom.GetValue(Hotkeys[view.key]) == 0) Hotkeys[view.key] = point;
            }
        }
    }
}
