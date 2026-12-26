using System;
using System.Collections.Generic;
using HarmonyLib;
using HexiGeyserCracking;
using UnityEngine;

namespace Ovoni.Mods.GeyserCracking
{
    [HarmonyPatch(typeof(OilWellConfig), nameof(OilWellConfig.CreatePrefab))]
    internal static class OilReservoirPatch
    {
        private static void Postfix(GameObject __result) => GeyserPatch.AddCracking(__result);
    }

    [HarmonyPatch(typeof(OilWellCapConfig), nameof(OilWellCapConfig.DoPostConfigureComplete))]
    internal static class OilWellPatch
    {
        private static void Postfix(GameObject go)
        {
            if (!GeyserPatch.Disabled)
                go.AddOrGet<OilWellOutput>();
        }
    }

    // Only the reservoir owns the order and saved ratio. Rebuilding the well replaces this adapter.
    [SkipSaveFileSerialization]
    internal sealed class OilWellOutput : KMonoBehaviour, IGameObjectEffectDescriptor
    {
        private Crackable reservoir;
        private ElementConverter converter;
        private ConduitConsumer inlet;
        private int water, oil;
        private float waterRate, oilRate, intakeRate, capacity;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            var point = GetComponent<AttachableBuilding>().GetAttachedTo();
            if (point != null)
                Bind(point.GetComponent<Crackable>());
            Subscribe((int)GameHashes.RefreshUserMenu, _ =>
            {
                if (reservoir != null)
                    reservoir.AddButtons(gameObject);
            });
        }

        internal void Bind(Crackable source)
        {
            if (source == null || reservoir != null) return;
            converter = GetComponent<ElementConverter>();
            inlet = GetComponent<ConduitConsumer>();
            Tag waterTag = SimHashes.Water.CreateTag();
            water = Array.FindIndex(converter.consumedElements, e => e.Tag == waterTag);
            oil = Array.FindIndex(converter.outputElements, e => e.elementHash == SimHashes.CrudeOil);
            if (water < 0 || oil < 0) return;

            // Capture unmodified rates once per well, even when the reservoir spawns first.
            waterRate = converter.consumedElements[water].MassConsumptionRate;
            oilRate = converter.outputElements[oil].massGenerationRate;
            intakeRate = inlet.consumptionRate;
            capacity = inlet.capacityKG;
            reservoir = source;
            reservoir.BindWell(this);
        }

        internal void ApplyRatio(float ratio)
        {
            converter.consumedElements[water].MassConsumptionRate = waterRate * ratio;
            converter.outputElements[oil].massGenerationRate = oilRate * ratio;
            inlet.consumptionRate = intakeRate * ratio;
            inlet.capacityKG = capacity * ratio;
        }

        public List<Descriptor> GetDescriptors(GameObject go)
        {
            var descriptors = new List<Descriptor>();
            CollectDescriptors(go, descriptors);
            return descriptors;
        }

        public void CollectDescriptors(GameObject go, List<Descriptor> descriptors)
        {
            if (reservoir != null)
                reservoir.AddProgress(descriptors);
        }
    }
}
