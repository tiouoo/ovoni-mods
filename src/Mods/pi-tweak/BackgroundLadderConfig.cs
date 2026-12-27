using UnityEngine;

namespace Ovoni.Mods.PiTweak
{
    internal sealed class BackgroundLadderConfig : LadderConfig
    {
        internal const string LadderId = "OvoniBackgroundLadder";

        public override BuildingDef CreateBuildingDef()
        {
            var def = base.CreateBuildingDef();
            def.name = def.PrefabID = LadderId;
            def.InitDef();
            // Reserve only the ladder slot. Normal ladders also occupy the foreground building slot.
            def.ObjectLayer = ObjectLayer.LadderTile;
            def.TileLayer = def.ReplacementLayer = ObjectLayer.NumLayers;
            def.ReplacementTags = null;
            def.EquivalentReplacementLayers = null;
            def.BuildLocationRule = BuildLocationRule.NotInTiles;
            def.SceneLayer = Grid.SceneLayer.BuildingBack;
            return def;
        }

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag)
        {
            base.ConfigureBuildingTemplate(go, prefab_tag);
            go.GetComponent<AnimTileable>().objectLayer = ObjectLayer.LadderTile;
        }

        public override void DoPostConfigureComplete(GameObject go)
        {
            base.DoPostConfigureComplete(go);
            go.GetComponent<KPrefabID>().prefabSpawnFn += UtilityColors.Tint;
        }
    }
}
