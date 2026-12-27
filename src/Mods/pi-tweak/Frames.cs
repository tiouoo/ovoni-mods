using System;
using System.Collections.Generic;
using HarmonyLib;
using TUNING;
using UnityEngine;
using static Ovoni.Mods.PiTweak.PiOptions;

namespace Ovoni.Mods.PiTweak
{
    [HarmonyPatch(typeof(GeneratedBuildings), nameof(GeneratedBuildings.LoadGeneratedBuildings))]
    internal static class Construction
    {
        internal static void Declare(string id, string title, string effect, string category, string after, bool show)
        {
            string key = "STRINGS.BUILDINGS.PREFABS." + id.ToUpperInvariant();
            Strings.Add(key + ".NAME", title);
            Strings.Add(key + ".DESC", effect);
            Strings.Add(key + ".EFFECT", effect);
            if (!show) return;
            var plan = BUILDINGS.PLANORDER.Find(p => p.category == new HashedString(category));
            string group = plan.buildingAndSubcategoryData.Find(p => p.Key == after).Value;
            if (BUILDINGS.PLANSUBCATEGORYSORTING.TryGetValue(after, out string source)) group = source;
            BUILDINGS.PLANSUBCATEGORYSORTING[id] = group ?? "uncategorized";
            ModUtil.AddBuildingToPlanScreen(category, id, BUILDINGS.PLANSUBCATEGORYSORTING[id], after);
        }

        private static void Prefix(ref List<Type> types)
        {
            // Parameterized configs are registered here only, once per span and utility.
            types = new List<Type>(types);
            types.Remove(typeof(Frame));
            types.Remove(typeof(NaturalSite));
            types.Remove(typeof(LargePipe));
            LargePipe.Register();
            Declare(BackgroundLadderConfig.LadderId, PiStrings.BackgroundLadder, PiStrings.BackgroundLadderTip,
                "Base", LadderConfig.ID, Active.BackgroundLadder);
            if (DlcManager.IsExpansion1Active())
                Declare(FuelPortConfig.PortId, PiStrings.FuelPort, PiStrings.FuelPortTip, "Plumbing",
                    ModularLaunchpadPortLiquidConfig.ID, Active.RocketFuelPort);
            NaturalSite.Register();
            foreach (int span in new[] { 3, 2 })
            {
                Register(new Frame(span, ConduitType.Liquid), Active.LiquidFrames, "Plumbing", LiquidConduitBridgeConfig.ID);
                Register(new Frame(span, ConduitType.Gas), Active.GasFrames, "HVAC", GasConduitBridgeConfig.ID);
                Register(new Frame(span, ConduitType.None), Active.WireFrames, "Power", WireBridgeConfig.ID);
                Register(new Frame(span, ConduitType.None, true), Active.RefinedFrames, "Power", WireRefinedBridgeConfig.ID);
            }
        }

        private static void Register(Frame frame, bool show, string category, string after)
        {
            Declare(frame.Id, PiStrings.BridgeName(after, frame.Span), PiStrings.BridgeTip(frame.Span),
                category, after, show);
            // Existing bridges must still load after disabling their menu entry.
            BuildingConfigManager.Instance.RegisterBuilding(frame);
        }
    }

    [HarmonyPatch(typeof(Database.Techs), nameof(Database.Techs.Init))]
    internal static class UtilityResearch
    {
        private static void Postfix(Database.Techs __instance)
        {
            if (Active.BigPipes)
            {
                __instance.TryGetTechForTechItem(LiquidConduitConfig.ID)?.AddUnlockedItemIDs(LargePipe.Liquid);
                __instance.TryGetTechForTechItem(GasConduitConfig.ID)?.AddUnlockedItemIDs(LargePipe.Gas);
            }
            if (Active.RocketFuelPort && DlcManager.IsExpansion1Active())
                __instance.TryGetTechForTechItem(ModularLaunchpadPortLiquidConfig.ID)?.AddUnlockedItemIDs(FuelPortConfig.PortId);
        }
    }

    [HarmonyPatch(typeof(PlanBuildingToggle), nameof(PlanBuildingToggle.Config))]
    internal static class UtilityColors
    {
        private static readonly Color32 Pipe = new(110, 233, 255, 255);
        private static readonly Color32 Fuel = new(255, 175, 76, 255);

        internal static void Tint(GameObject go) =>
            go.GetComponent<KBatchedAnimController>().TintColour = go.PrefabID() == FuelPortConfig.PortId ? Fuel : Pipe;

        private static void Postfix(BuildingDef def, UnityEngine.UI.Image ___buildingIcon, UnityEngine.UI.Image ___buildingIcon_listView)
        {
            if (def.PrefabID is LargePipe.Liquid or LargePipe.Gas or FuelPortConfig.PortId or BackgroundLadderConfig.LadderId)
                ___buildingIcon.color = ___buildingIcon_listView.color = def.PrefabID == FuelPortConfig.PortId ? Fuel : Pipe;
        }
    }

    internal sealed class Frame : IBuildingConfig
    {
        internal readonly string Id;
        internal readonly int Span;
        private readonly ConduitType type;
        private readonly bool refined;
        private bool Electrical => type == ConduitType.None;
        private CellOffset Start => new CellOffset(BuildingDef.GetXOffset(Span + 2), 0);
        private CellOffset End => new CellOffset(Start.x + Span + 1, 0);

        internal Frame(int span, ConduitType type, bool refined = false)
        {
            this.type = type;
            this.refined = refined;
            Span = span;
            Id = "OvoniFrame" + (refined ? "Conductive" : Electrical ? "Wire" : type.ToString()) + span;
        }

        public override BuildingDef CreateBuildingDef()
        {
            bool gas = type == ConduitType.Gas;
            string anim = Electrical ? (refined ? "utilityelectricbridgeconductive_kanim" : "utilityelectricbridge_kanim")
                : gas ? "utilitygasbridge_kanim" : "utilityliquidbridge_kanim";
            var def = BuildingTemplates.CreateBuildingDef(Id, Span + 2, 1, anim, Electrical ? 30 : 10, 3,
                Electrical ? BUILDINGS.CONSTRUCTION_MASS_KG.TIER0 : gas ? BUILDINGS.CONSTRUCTION_MASS_KG.TIER1 :
                BUILDINGS.CONSTRUCTION_MASS_KG.TIER2,
                Electrical ? (refined ? MATERIALS.REFINED_METALS : MATERIALS.ALL_METALS) : MATERIALS.RAW_MINERALS,
                1600, Electrical ? BuildLocationRule.WireBridge : BuildLocationRule.Conduit,
                BUILDINGS.DECOR.NONE, NOISE_POLLUTION.NONE);
            def.Floodable = def.Entombable = def.Overheatable = false;
            def.PermittedRotations = PermittedRotations.R360;
            def.BaseTimeUntilRepair = -1;
            def.AudioCategory = "Metal";
            def.AudioSize = "small";
            def.ObjectLayer = Electrical ? ObjectLayer.WireConnectors :
                gas ? ObjectLayer.GasConduitConnection : ObjectLayer.LiquidConduitConnection;
            def.SceneLayer = Electrical ? Grid.SceneLayer.WireBridges :
                gas ? Grid.SceneLayer.GasConduitBridges : Grid.SceneLayer.LiquidConduitBridges;
            def.ViewMode = Electrical ? OverlayModes.Power.ID : gas ? OverlayModes.GasConduits.ID : OverlayModes.LiquidConduits.ID;
            if (!Electrical) def.InputConduitType = def.OutputConduitType = type;
            def.UtilityInputOffset = Start;
            def.UtilityOutputOffset = End;
            GeneratedBuildings.RegisterWithOverlay(Electrical ? OverlayScreen.WireIDs :
                gas ? OverlayScreen.GasVentIDs : OverlayScreen.LiquidVentIDs, Id);
            return def;
        }

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag)
        {
            GeneratedBuildings.MakeBuildingAlwaysOperational(go);
            BuildingConfigManager.Instance.IgnoreDefaultKComponent(typeof(RequiresFoundation), prefab_tag);
            if (!Electrical) go.AddOrGet<ConduitBridge>().type = type;
        }

        public override void DoPostConfigurePreview(BuildingDef def, GameObject go) => Setup(go, true);
        public override void DoPostConfigureUnderConstruction(GameObject go) => Setup(go, true);
        public override void DoPostConfigureComplete(GameObject go) => Setup(go, false);

        private void Setup(GameObject go, bool preview)
        {
            var anim = go.GetComponent<KBatchedAnimController>();
            if (anim != null) anim.transform.localScale = new Vector3((Span + 1) / 2f, 1, 1);
            if (Electrical)
            {
                var link = go.AddOrGet<WireUtilityNetworkLink>();
                link.link1 = Start;
                link.link2 = End;
                link.maxWattageRating = refined ? Wire.WattageRating.Max2000 : Wire.WattageRating.Max1000;
                link.visualizeOnly = preview;
                go.AddOrGet<BuildingCellVisualizer>();
            }
            else if (!preview)
            {
                UnityEngine.Object.DestroyImmediate(go.GetComponent<RequireInputs>());
                UnityEngine.Object.DestroyImmediate(go.GetComponent<ConduitConsumer>());
                UnityEngine.Object.DestroyImmediate(go.GetComponent<ConduitDispenser>());
            }
        }
    }
}
