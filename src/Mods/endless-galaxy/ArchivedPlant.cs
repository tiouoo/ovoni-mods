using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Klei.AI;
using UnityEngine;
using static Ovoni.Mods.EndlessGalaxy.FeatureComponents;

namespace Ovoni.Mods.EndlessGalaxy
{
    internal sealed class ArchivedPlant
    {
        private readonly float maturity;
        private readonly float airPressure;
        private readonly float sensedTemperature;
        private readonly bool harvestWhenReady;
        private readonly byte harvestChoice;
        private readonly int harvests;

        internal ArchivedPlant(GameObject obj)
        {
            var plant = obj.GetComponent<Growing>();
            var mutant = obj.GetComponent<MutantPlant>();
            var harvest = obj.GetComponent<Harvestable>();
            var settings = obj.GetComponent<HarvestDesignatable>();
            var uproot = obj.GetComponent<Uprootable>();
            var traits = obj.GetComponent<Traits>();
            var effects = obj.GetComponent<Effects>();
            var amounts = obj.GetAmounts();
            var crop = obj.GetComponent<Crop>();
            if (amounts.Count != 5 || amounts.Get("Maturity") == null || amounts.Get("Fertilization") == null ||
                amounts.Get("AirPressure") == null || amounts.Get("Temperature") == null || amounts.Get("OldAge") == null)
                throw new InvalidDataException("Changed plant amounts.");
            if (obj.transform.childCount != 0 || !plant.IsWildPlanted() || !plant.IsGrowing() || plant.IsGrown() ||
                plant.GetMaxMaturity() != 3f || amounts.Get(Db.Get().Amounts.Maturity).GetDelta() != plant.WILD_GROWTH_RATE ||
                !mutant.IsOriginal || Field(mutant, "analyzed").GetValue(mutant) is not true ||
                harvest.CanBeHarvested || harvest.HasChore() || harvest.completed_by != null || settings.MarkedForHarvest || settings.InPlanterBox ||
                !uproot.CanUproot() || uproot.IsMarkedForUproot || uproot.HasChore() || uproot.GetPlanterStorage != null ||
                obj.GetComponent<ReceptacleMonitor>().HasReceptacle() || obj.GetComponent<WiltCondition>().IsWilting() ||
                !uproot.partitionerEntry.IsValid() || Components.Uprootables.Items.Count(p => p == uproot) != 1 ||
                Components.MutantPlants.Items.Count(p => p == mutant) != 1 || Components.Crops.Items.Count(p => p == crop) != 1 ||
                Components.Harvestables.Items.Count(p => p == harvest) != 1 ||
                Components.HarvestDesignatables.Items.Count(p => p == settings) != 1)
                throw new InvalidDataException("Pending work or unsupported wild plant.");
            if (amounts.GetValue("Fertilization") != 0f || amounts.GetValue("OldAge") != 0f ||
                traits.GetTraitIds().Count != 0 || traits.TraitList.Count != 1 || traits.TraitList[0].Id != "BasicSingleHarvestPlantOriginal" ||
                effects.GetAllEffectsForSerialization().Count != 0 || effects.GetAllImmunitiesForSerialization().Count != 0)
                throw new InvalidDataException("Unsupported plant modifiers.");
            CheckMachines(obj);
            maturity = amounts.GetValue("Maturity");
            airPressure = amounts.GetValue("AirPressure");
            sensedTemperature = amounts.GetValue("Temperature");
            harvestWhenReady = settings.HarvestWhenReady;
            harvests = StackSupport.Uses(harvest);
            var auto = Optional(obj, HarvestType);
            if (auto != null)
            {
                if (Field(auto, "<Collecting>k__BackingField").GetValue(auto) is not false)
                    throw new InvalidDataException("Plant is being harvested.");
                harvestChoice = Convert.ToByte(Field(auto, "choice").GetValue(auto));
            }
        }

        private static void CheckMachines(GameObject obj)
        {
            var expected = new Dictionary<Type, string>
            {
                [typeof(PollinationVFXMonitor.Instance)] = "root.idle",
                [typeof(RadiationVulnerable.StatesInstance)] = "root.comfortable",
                [typeof(FertilizationMonitor.Instance)] = "root.wild",
                [typeof(ReceptacleMonitor.StatesInstance)] = "root.wild",
                [typeof(PressureVulnerable.StatesInstance)] = "root.normal",
                [typeof(TemperatureVulnerable.StatesInstance)] = "root.normal",
                [typeof(Growing.StatesInstance)] = "root.growing.wild",
                [typeof(StandardCropPlant.StatesInstance)] = "root.alive.idle"
            };
            foreach (var machine in obj.GetComponent<StateMachineController>())
            {
                if (machine == null || !machine.IsRunning() || !expected.TryGetValue(machine.GetType(), out string name) ||
                    name != machine.GetCurrentState()?.name) throw new InvalidDataException(
                        $"Unsupported plant state {machine?.GetType().Name} {machine?.GetCurrentState()?.name}.");
                expected.Remove(machine.GetType());
            }
            if (expected.Count != 0) throw new InvalidDataException("Missing plant state.");
        }

        internal void Write(BinaryWriter writer)
        {
            writer.Write(maturity);
            writer.Write(airPressure);
            writer.Write(sensedTemperature);
            writer.Write(harvestWhenReady);
            writer.Write(harvestChoice);
            writer.Write(harvests);
        }

        internal ArchivedPlant(BinaryReader reader)
        {
            maturity = reader.ReadSingle();
            airPressure = reader.ReadSingle();
            sensedTemperature = reader.ReadSingle();
            byte ready = reader.ReadByte();
            if (ready > 1) throw new InvalidDataException("Invalid harvest setting.");
            harvestWhenReady = ready == 1;
            harvestChoice = reader.ReadByte();
            harvests = reader.ReadInt32();
        }

        internal void Validate(GameObject prefab)
        {
            if (!(maturity >= 0f && maturity < 3f && airPressure >= 0 && airPressure < float.PositiveInfinity &&
                sensedTemperature > 0 && sensedTemperature <= 10000f) || harvests < 0 || harvests == int.MaxValue ||
                harvestChoice > 2 ||
                (harvestChoice != 0 && Optional(prefab, HarvestType) == null))
                throw new InvalidDataException("Invalid plant amounts or settings.");
        }

        internal void Restore(GameObject obj)
        {
            var amounts = obj.GetAmounts();
            amounts.SetValue("Maturity", maturity);
            amounts.SetValue("AirPressure", airPressure);
            amounts.SetValue("Temperature", sensedTemperature);
            StackSupport.Uses(obj.GetComponent<Harvestable>()) = harvests;
            obj.GetComponent<HarvestDesignatable>().SetHarvestWhenReady(harvestWhenReady);
            if (harvestChoice != 0)
            {
                var auto = Optional(obj, HarvestType);
                var field = Field(auto, "choice");
                field.SetValue(auto, Enum.ToObject(field.FieldType, harvestChoice));
            }
        }

        internal bool Matches(ArchivedPlant other) => maturity == other.maturity && airPressure == other.airPressure &&
            sensedTemperature == other.sensedTemperature && harvestWhenReady == other.harvestWhenReady &&
            harvests == other.harvests && harvestChoice == other.harvestChoice;
    }
}
