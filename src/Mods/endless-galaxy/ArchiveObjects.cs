using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace Ovoni.Mods.EndlessGalaxy
{
    internal static partial class ArchiveEligibility
    {
        private static IEnumerable<(ArchiveBlock, string)> ObjectReferences(WorldContainer world, List<Pickupable> accepted)
        {
            foreach (var blocker in RootComponents(world)) yield return blocker;

            var objects = new Dictionary<GameObject, int>();
            var registered = new HashSet<GameObject>();
            var pickupables = new HashSet<GameObject>();
            var mismatched = new HashSet<GameObject>();
            int registrations = 0;
            foreach (var group in SaveLoader.Instance.saveManager.GetLists())
            foreach (var root in group.Value)
            {
                if (root == null) continue;
                if (root.gameObject == world.gameObject) registrations++;
                else if (world.ContainsPoint(root.transform.position))
                {
                    objects[root.gameObject] = Grid.PosToCell(root);
                    var identity = root.GetComponent<KPrefabID>();
                    if (!registered.Add(root.gameObject) || identity == null || identity.GetSaveLoadTag() != group.Key)
                        mismatched.Add(root.gameObject);
                }
            }
            if (registrations != 1)
                yield return (ArchiveBlock.InvalidRoot, $"{Describe(world)} registrations={registrations}");

            foreach (var item in Components.Pickupables.GetWorldItems(world.id))
            {
                objects[item.gameObject] = Grid.PosToCell(item);
                if (!pickupables.Add(item.gameObject)) mismatched.Add(item.gameObject);
            }

            for (int layer = 0; layer < Grid.ObjectLayers.Length; layer++)
            foreach (var entry in Grid.ObjectLayers[layer])
            {
                if (!InWorld(entry.Key, world)) continue;
                if (entry.Value == null) yield return (ArchiveBlock.UnsupportedObject, $"Missing object at cell={entry.Key}");
                else
                {
                    // Reinserting a multi-cell building can reverse the grid dictionary's iteration order.
                    if (!objects.TryGetValue(entry.Value, out int cell) || entry.Key < cell)
                        objects[entry.Value] = entry.Key;
                    if (layer != (int)ObjectLayer.Pickupables || entry.Key != Grid.PosToCell(entry.Value)) mismatched.Add(entry.Value);
                }
            }
            // Camera and selection nodes follow the active world, which is already blocked.
            // Elsewhere check for objects still waiting for their first spawn and registration.
            if (ClusterManager.Instance.activeWorld != world)
            {
                foreach (var node in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (node is RectTransform || node == world.transform || !world.ContainsPoint(node.position)) continue;
                    if (objects.ContainsKey(node.gameObject) || node.GetComponent<MonoBehaviour>() == null) continue;
                    var owner = node.GetComponentInParent<SaveLoadRoot>(true);
                    if (owner != null && objects.ContainsKey(owner.gameObject)) continue;
                    objects.Add(node.gameObject, Grid.PosToCell(node.gameObject));
                }
            }
            foreach (var entry in objects)
            {
                if (accepted != null && registered.Contains(entry.Key) && pickupables.Contains(entry.Key) &&
                    !mismatched.Contains(entry.Key) && AcceptStack(world, entry.Key.GetComponent<Pickupable>(), accepted)) continue;
                // An unopened ancient tank only creates its duplicant when opened.
                var tank = entry.Key.GetComponent<CryoTank>();
                if (tank != null && tank.smi != null && tank.HasDefrostedFriend())
                    yield return (ArchiveBlock.StoredResident, Describe(tank));
                var prefab = entry.Key.GetComponent<KPrefabID>();
                string name = prefab == null ? entry.Key.name : Describe(prefab);
                yield return (ArchiveBlock.UnsupportedObject, $"{name} cell={entry.Value}");
            }
        }

        private static bool AcceptStack(WorldContainer world, Pickupable item, List<Pickupable> accepted)
        {
            try
            {
                // Refuse the specific object before taking the archive lock if any state is unsupported.
                _ = new ArchivedStack(world, item);
                accepted.Add(item);
                return true;
            }
            catch (InvalidDataException)
            {
                return false;
            }
        }

        internal static IEnumerable<(ArchiveBlock, string)> RootComponents(WorldContainer world)
        {
            var required = new HashSet<Type>
            {
                typeof(Transform), typeof(KPrefabID), typeof(KSelectable), typeof(SaveLoadRoot), typeof(WorldInventory),
                typeof(WorldContainer), typeof(AsteroidGridEntity), typeof(OrbitalMechanics), typeof(StateMachineController),
                typeof(InfoDescription), typeof(AsteroidVisit)
            };
            string name = Describe(world);
            bool foundRules = false;
            foreach (var component in world.GetComponentsInChildren<Component>(true))
            {
                if (component == null)
                {
                    yield return (ArchiveBlock.UnknownComponent, $"{name} missing script");
                    continue;
                }
                var type = component.GetType();
                if (component.gameObject == world.gameObject)
                {
                    if (required.Remove(type)) continue;
                    if (!foundRules && SupportedAlertRules(component))
                    {
                        foundRules = true;
                        continue;
                    }
                }
                yield return (ArchiveBlock.UnknownComponent, $"{name}/{component.name} {type.FullName}");
            }
            foreach (var missing in required) yield return (ArchiveBlock.InvalidRoot, $"{name} missing {missing.FullName}");

            var controller = world.GetComponent<StateMachineController>();
            if (controller == null) yield break;
            var machines = new HashSet<Type> { typeof(GameplaySeasonManager.Instance), typeof(AlertStateManager.Instance) };
            foreach (var machine in controller)
            {
                if (machine == null || !machines.Remove(machine.GetType()))
                    yield return (ArchiveBlock.UnknownMachine, $"{name} {machine?.GetType().FullName ?? "missing state machine"}");
                else if (machine is GameplaySeasonManager.Instance seasons &&
                    (seasons.activeSeasons.Count != 0 || world.GetSeasonIds().Count != 0))
                    yield return (ArchiveBlock.ActiveSeason, name);
                else if (machine is AlertStateManager.Instance alert && alert.IsOn())
                    yield return (ArchiveBlock.ActiveAlert, name);
            }
            foreach (var missing in machines) yield return (ArchiveBlock.InvalidRoot, $"{name} missing {missing.FullName}");
        }

        internal static bool SupportedAlertRules(Component component, bool requireEmpty = false)
        {
            var type = component.GetType();
            if (type.FullName != "Ovoni.Mods.NotificationControl.AlertRules" || type.Assembly.GetName().Name != "OvoniNotificationControl")
                return false;
            // The starmap can change these labels while the surface is frozen. The live asteroid root saves them.
            var fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (fields.Length != 1 || fields[0].Name != "muted" || !(fields[0].GetValue(component) is Dictionary<string, string> rules))
                return false;
            if (requireEmpty) return rules.Count == 0;
            foreach (var rule in rules)
                if (string.IsNullOrEmpty(rule.Key) || rule.Value == null) return false;
            return true;
        }
    }
}
