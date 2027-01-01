using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;
using Links = UtilityConnections;
using Flow = ConduitFlow.FlowDirections;
using NetworkManager = UtilityNetworkManager<FlowUtilityNetwork, Vent>;

namespace Ovoni.Mods.EndlessGalaxy
{
    internal static class PipeSupport
    {
        private static readonly Type[] Required =
        {
            typeof(Conduit), typeof(ConduitDamageFeedback), typeof(EmptyConduitWorkable),
            typeof(KAnimGraphTileVisualizer), typeof(ConduitFlowKAnimVisualizer)
        };
        private static readonly AccessTools.FieldRef<EmptyConduitWorkable, Chore> Drain =
            AccessTools.FieldRefAccess<EmptyConduitWorkable, Chore>("chore");
        private static readonly AccessTools.FieldRef<EmptyConduitWorkable, float> Elapsed =
            AccessTools.FieldRefAccess<EmptyConduitWorkable, float>("elapsedTime");
        private static readonly AccessTools.FieldRef<ConduitDamageFeedback, bool> Damage =
            AccessTools.FieldRefAccess<ConduitDamageFeedback, bool>("isDamageReasonVisible");
        private static readonly AccessTools.FieldRef<ConduitDamageFeedback, bool> Boiling =
            AccessTools.FieldRefAccess<ConduitDamageFeedback, bool>("isDamageReasonDueToBoiling");
        private static readonly AccessTools.FieldRef<Conduit, System.Action> FirstFrame =
            AccessTools.FieldRefAccess<Conduit, System.Action>("firstFrameCallback");
        private static readonly AccessTools.FieldRef<ConduitFlowKAnimVisualizer, int> VisualIndex =
            AccessTools.FieldRefAccess<ConduitFlowKAnimVisualizer, int>("instanceIndex");
        private static readonly List<ConduitFlowKAnimVisualizer> Visualizers =
            AccessTools.StaticFieldRefAccess<ConduitFlowKAnimVisualizer, List<ConduitFlowKAnimVisualizer>>("instances");

        // UtilityConnections and FlowDirections use different bit orders.
        internal static readonly (Links link, Flow direction, int offset)[] Directions =
        {
            (Links.Left, Flow.Left, -1), (Links.Right, Flow.Right, 1),
            (Links.Up, Flow.Up, LocalTerrain.Width), (Links.Down, Flow.Down, -LocalTerrain.Width)
        };

        internal static bool HasVisualizer(ConduitFlowKAnimVisualizer visual) => Visualizers.Contains(visual);

        internal static string TagFor(ConduitType type)
        {
            if (type == ConduitType.Liquid) return LiquidConduitConfig.ID;
            if (type == ConduitType.Gas) return GasConduitConfig.ID;
            throw new InvalidDataException($"Unsupported pipe type {type}.");
        }

        internal static bool CheckComponents(GameObject obj)
        {
            var missing = BuildingSupport.CommonComponents();
            missing.UnionWith(Required);
            bool alerts = false;
            foreach (var component in obj.GetComponents<Component>())
            {
                if (component == null || (component is KMonoBehaviour script && !script.enabled))
                    throw new InvalidDataException("Missing or disabled pipe component.");
                if (missing.Remove(component.GetType())) continue;
                if (alerts || !ArchiveEligibility.SupportedAlertRules(component, requireEmpty: true))
                    throw new InvalidDataException($"Unsupported pipe component {component.GetType().FullName}.");
                alerts = true;
            }
            if (missing.Count != 0 || obj.transform.childCount != 0) throw new InvalidDataException("Invalid pipe components or children.");
            return alerts;
        }

        internal static GameObject Prefab(ConduitType type, bool alerts)
        {
            string tag = TagFor(type);
            var prefab = SaveLoader.Instance.saveManager.GetPrefab(tag);
            if (prefab == null || prefab.activeSelf || CheckComponents(prefab) != alerts ||
                prefab.GetComponent<KPrefabID>().PrefabTag != tag || prefab.GetComponent<Conduit>().type != type ||
                prefab.GetComponent<BuildingComplete>().Def != Assets.GetBuildingDef(tag))
                throw new InvalidDataException($"Missing or changed pipe prefab {tag}.");
            var def = prefab.GetComponent<BuildingComplete>().Def;
            bool gas = type == ConduitType.Gas;
            if (def == null || def.ObjectLayer != (gas ? ObjectLayer.GasConduit : ObjectLayer.LiquidConduit) ||
                def.TileLayer != (gas ? ObjectLayer.GasConduitTile : ObjectLayer.LiquidConduitTile) ||
                def.ReplacementLayer != (gas ? ObjectLayer.ReplacementGasConduit : ObjectLayer.ReplacementLiquidConduit))
                throw new InvalidDataException($"Changed pipe layers {tag}.");
            var graph = prefab.GetComponent<KAnimGraphTileVisualizer>();
            if (!graph.isPhysicalBuilding || graph.skipCleanup || graph.skipRefresh || graph.ConnectionManager != Conduit.GetNetworkManager(type))
                throw new InvalidDataException($"Invalid pipe connection source {tag}.");
            return prefab;
        }

        internal static void CheckSite(WorldContainer world, int cell, BuildingDef def, GameObject expected)
        {
            if (!Grid.IsValidCell(cell) || Grid.WorldIdx[cell] != world.id ||
                !ReferenceEquals(Grid.Objects[cell, (int)def.ObjectLayer], expected) ||
                !ReferenceEquals(Grid.Objects[cell, (int)def.TileLayer], expected) ||
                !ReferenceEquals(Grid.Objects[cell, (int)def.ReplacementLayer], null))
                throw new InvalidDataException($"Invalid pipe site {cell}.");
        }

        internal static void Check(WorldContainer world, Conduit pipe, GameObject prefab)
        {
            var obj = pipe.gameObject;
            var empty = obj.GetComponent<EmptyConduitWorkable>();
            var damage = obj.GetComponent<ConduitDamageFeedback>();
            if (Drain(empty) != null || Elapsed(empty) != -1 || Damage(damage) || Boiling(damage) || FirstFrame(pipe) != null)
                throw new InvalidDataException($"Pending pipe work or damage at {pipe.Cell}.");
            BuildingSupport.Check(world, obj, prefab);
            var building = obj.GetComponent<BuildingComplete>();
            var visual = obj.GetComponent<ConduitFlowKAnimVisualizer>();
            int slot = VisualIndex(visual);
            if (building.PlacementCells.Length != 1 || Grid.PosToCell(pipe) != pipe.Cell || slot < 0 ||
                slot >= Visualizers.Count || Visualizers[slot] != visual)
                throw new InvalidDataException($"Invalid pipe registration at {pipe.Cell}.");
            CheckSite(world, pipe.Cell, building.Def, obj);
            CheckLinks(world, pipe);
        }

        internal static NetworkManager Manager(ConduitType type)
        {
            var manager = (NetworkManager)Conduit.GetNetworkManager(type);
            if (manager.IsDirty) throw new InvalidDataException($"Pending {type} network rebuild.");
            return manager;
        }

        private static void CheckLinks(WorldContainer world, Conduit pipe)
        {
            int cell = pipe.Cell;
            var manager = Manager(pipe.type);
            var graph = pipe.GetComponent<KAnimGraphTileVisualizer>();
            var flow = pipe.GetFlowManager();
            var segment = flow.GetConduit(cell);
            if (pipe.IsDisconnected() || !graph.isPhysicalBuilding || graph.skipCleanup || graph.skipRefresh ||
                graph.connectionManager != manager || graph.ConnectionManager != manager ||
                manager.GetConnections(cell, true) != graph.Connections || manager.GetConnections(cell, false) != graph.Connections ||
                !(manager.GetNetworkForCell(cell) is FlowUtilityNetwork network) || network.sources.Count != 0 || network.sinks.Count != 0 ||
                manager.GetEndpoint(cell) != null || !flow.HasConduit(cell) || segment.GetCell(flow) != cell ||
                flow.soaInfo.GetConduitGO(segment.idx) != pipe.gameObject || flow.GetNetwork(segment) != network ||
                flow.GetPermittedFlow(cell) != Flow.None)
                throw new InvalidDataException($"Unsupported pipe network at {cell}.");
            var adjacent = flow.soaInfo.GetConduitConnections(segment.idx);
            foreach (var (link, direction, _) in Directions)
            {
                int expected = -1;
                if ((graph.Connections & link) != 0)
                {
                    int other = link.CellInDirection(cell);
                    if (!Grid.IsValidCell(other) || Grid.WorldIdx[other] != world.id || manager.GetNetworkForCell(other) != network ||
                        (manager.GetConnections(other, true) & link.InverseDirection()) == 0 || !flow.HasConduit(other))
                        throw new InvalidDataException($"Invalid pipe neighbor at {cell}.");
                    expected = flow.GetConduit(other).idx;
                }
                if (adjacent.GetConnection(direction) != expected) throw new InvalidDataException($"Wrong flow adjacency at {cell}.");
            }
        }
    }
}
