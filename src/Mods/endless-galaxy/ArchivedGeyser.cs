using System;
using System.IO;
using System.Linq;
using HarmonyLib;
using Klei.AI;
using UnityEngine;
using static Ovoni.Mods.EndlessGalaxy.FeatureComponents;
using Configuration = GeyserConfigurator.GeyserInstanceConfiguration;

namespace Ovoni.Mods.EndlessGalaxy
{
    internal sealed class ArchivedGeyser
    {
        private enum Phase : byte { Idle, Preparing, Cooling, Dormant }

        private static readonly AccessTools.FieldRef<Geyser, float> Shift = AccessTools.FieldRefAccess<Geyser, float>("serializedTimeShift");
        private static readonly AccessTools.FieldRef<Studyable, bool> Studied = AccessTools.FieldRefAccess<Studyable, bool>("studied");
        private static readonly AccessTools.FieldRef<Studyable, bool> Marked = AccessTools.FieldRefAccess<Studyable, bool>("markedForStudy");
        private static readonly AccessTools.FieldRef<Studyable, Chore> Research = AccessTools.FieldRefAccess<Studyable, Chore>("chore");
        private static readonly AccessTools.FieldRef<SimComponent, int> EmitterHandle = AccessTools.FieldRefAccess<SimComponent, int>("simHandle");
        private readonly Configuration settings;
        private readonly string name;
        private readonly bool studied;
        private readonly bool studyMarked;
        private readonly int studyUses;
        private readonly double lifetime;
        private readonly Phase phase;

        internal ArchivedGeyser(GameObject obj)
        {
            var spring = obj.GetComponent<Geyser>();
            var study = obj.GetComponent<Studyable>();
            if (study.Studying || Research(study) != null || Marked(study) && !study.Studied)
                throw new InvalidDataException("Pending research.");
            if (!obj.GetComponent<Uncoverable>().IsUncovered || spring.configuration == null ||
                spring.configuration.typeId != GeyserGenericConfig.HotWater || spring.modifications.Count != 0 ||
                !spring.configuration.GetModifier().Equals(default(Geyser.GeyserModification)) ||
                spring.GetAmountOfGeotunersPointingOrWillPointAtThisGeyser() != 0 || spring.timeShift != Shift(spring) ||
                spring.smi == null || !spring.smi.IsRunning() ||
                Components.Geysers.GetItems(obj.GetMyWorldId()).Count(item => item == spring) != 1 || obj.GetAmounts().Count != 0)
                throw new InvalidDataException("Unregistered, covered or modified geyser.");
            int machines = 0;
            foreach (var machine in obj.GetComponent<StateMachineController>())
            {
                if (machine != spring.smi) throw new InvalidDataException("Unexpected geyser state machine.");
                machines++;
            }
            if (machines != 1) throw new InvalidDataException("Incorrect geyser state machine count.");
            CheckDisplay(obj);
            CheckCracking(obj, spring.configuration);
            CheckEmitter(obj.GetComponent<ElementEmitter>(), spring.configuration);
            settings = Copy(spring.configuration);
            if (!SameValues(spring.configuration, settings)) throw new InvalidDataException("Modified geyser production.");
            name = obj.GetComponent<UserNameable>().savedName;
            studied = study.Studied;
            studyMarked = Marked(study);
            studyUses = StackSupport.Uses(study);
            lifetime = spring.GetCurrentLifeTimeAsDouble();
            phase = GetPhase(spring);
        }

        private static Phase GetPhase(Geyser spring)
        {
            var machine = spring.smi;
            if (machine.IsInsideState(machine.sm.idle) && spring.RemainingIdleTime() > 0) return Phase.Idle;
            if (machine.IsInsideState(machine.sm.pre_erupt) && spring.RemainingEruptPreTime() > 0) return Phase.Preparing;
            if (machine.IsInsideState(machine.sm.post_erupt) && spring.RemainingEruptPostTime() > 0) return Phase.Cooling;
            if (machine.IsInsideState(machine.sm.dormant) && spring.RemainingDormantTime() > 0) return Phase.Dormant;
            throw new InvalidDataException("Geyser is erupting or changing phase.");
        }

        internal static KPrefabID Meter(GameObject obj) =>
            obj.GetComponent<Studyable>().studiedIndicator?.meterController?.GetComponent<KPrefabID>();

        private static void CheckDisplay(GameObject obj)
        {
            var display = Meter(obj);
            if (display == null || display.InstanceID != 0 || display.pendingDestruction || display.conflicted ||
                ReferenceEquals(KPrefabIDTracker.Get().GetInstance(0), display) || StackSupport.SavedTags(display).Count != 0 ||
                display.transform.parent != obj.transform || display.transform.childCount != 0 || obj.transform.childCount != 1 ||
                display.GetComponents<Component>().Length != 5 || display.GetComponent<KBatchedAnimTracker>() == null ||
                display.GetComponent<LoopingSounds>() == null || display.gameObject.activeSelf != obj.GetComponent<Studyable>().Studied)
                throw new InvalidDataException("Unknown geyser child or meter.");
        }

        private static void CheckCracking(GameObject obj, Configuration config)
        {
            var component = Optional(obj, CrackType);
            if (component == null) return;
            float rate = config.geyserType.maxRatePerCycle;
            // Mono can keep a division in double precision until the value is explicitly rounded to Single.
            float original = (float)(config.scaledRate / rate);
            var ratio = (float)Field(component, "curP").GetValue(component);
            if (Field(component, "markedForCracking").GetValue(component) is not false ||
                Field(component, "repeatUntilLimit").GetValue(component) is not false || Field(component, "chore").GetValue(component) != null ||
                (float)Field(component, "baseRate").GetValue(component) != rate ||
                ratio != original || obj.GetComponent<Storage>().items.Count != 0)
                throw new InvalidDataException($"Pending or modified geyser cracking {ratio:R}/{original:R}.");
        }

        private static void CheckEmitter(ElementEmitter emitter, Configuration config)
        {
            var output = emitter.outputElement;
            if (emitter.IsSimActive || emitter.isEmitterBlocked || !Sim.IsValidHandle(EmitterHandle(emitter)) ||
                emitter.emitRange != 2 || emitter.emissionFrequency != 1f || emitter.maxPressure != config.GetMaxPressure() ||
                output.elementHash != SimHashes.Water || output.massGenerationRate != config.GetEmitRate() ||
                output.minOutputTemperature != config.GetTemperature() || output.addedDiseaseCount != 0 ||
                output.addedDiseaseIdx != config.GetDiseaseIdx() || output.outputElementOffset.x != 0 || output.outputElementOffset.y != 1)
                throw new InvalidDataException("Active, blocked or modified geyser emitter.");
        }

        // The normal factory rolls a new configuration from global coordinates, which change after relocation.
        private static Configuration Copy(Configuration source)
        {
            var config = new Configuration
            {
                typeId = GeyserGenericConfig.HotWater,
                rateRoll = source.rateRoll,
                iterationLengthRoll = source.iterationLengthRoll,
                iterationPercentRoll = source.iterationPercentRoll,
                yearLengthRoll = source.yearLengthRoll,
                yearPercentRoll = source.yearPercentRoll
            };
            config.Init();
            return config;
        }

        private static bool SameValues(Configuration a, Configuration b) => a.scaledRate == b.scaledRate &&
            a.scaledIterationLength == b.scaledIterationLength && a.scaledIterationPercent == b.scaledIterationPercent &&
            a.scaledYearLength == b.scaledYearLength && a.scaledYearPercent == b.scaledYearPercent;

        internal void Write(BinaryWriter writer)
        {
            writer.Write(name);
            writer.Write(studied);
            writer.Write(studyMarked);
            writer.Write(studyUses);
            writer.Write(lifetime);
            writer.Write((byte)phase);
            writer.Write(settings.rateRoll);
            writer.Write(settings.iterationLengthRoll);
            writer.Write(settings.iterationPercentRoll);
            writer.Write(settings.yearLengthRoll);
            writer.Write(settings.yearPercentRoll);
            writer.Write(settings.scaledRate);
            writer.Write(settings.scaledIterationLength);
            writer.Write(settings.scaledIterationPercent);
            writer.Write(settings.scaledYearLength);
            writer.Write(settings.scaledYearPercent);
        }

        internal ArchivedGeyser(BinaryReader reader, double capturedAt)
        {
            name = reader.ReadString();
            byte analyzed = reader.ReadByte();
            byte marked = reader.ReadByte();
            studied = analyzed == 1;
            studyMarked = marked == 1;
            studyUses = reader.ReadInt32();
            lifetime = reader.ReadDouble();
            phase = (Phase)reader.ReadByte();
            if (analyzed > 1 || marked > 1 || phase > Phase.Dormant || !(lifetime >= 0 && lifetime <= double.MaxValue) ||
                capturedAt + (float)(lifetime - capturedAt) != lifetime)
                throw new InvalidDataException("Invalid geyser clock or state.");
            settings = new Configuration
            {
                typeId = GeyserGenericConfig.HotWater,
                rateRoll = reader.ReadSingle(),
                iterationLengthRoll = reader.ReadSingle(),
                iterationPercentRoll = reader.ReadSingle(),
                yearLengthRoll = reader.ReadSingle(),
                yearPercentRoll = reader.ReadSingle()
            };
            settings.Init();
            if (settings.scaledRate != reader.ReadSingle() || settings.scaledIterationLength != reader.ReadSingle() ||
                settings.scaledIterationPercent != reader.ReadSingle() || settings.scaledYearLength != reader.ReadSingle() ||
                settings.scaledYearPercent != reader.ReadSingle()) throw new InvalidDataException("Changed geyser configuration.");
        }

        internal void Validate(GameObject prefab, float temperature)
        {
            if (studyUses < 0 || studyUses == int.MaxValue || (!studied && (studyMarked || studyUses != 0)) ||
                string.IsNullOrEmpty(name) || name.Length > 1024 || name.Contains("\0") ||
                prefab.GetComponent<GeyserConfigurator>().presetType != settings.typeId || temperature != settings.geyserType.geyserTemperature ||
                !(Valid(settings.rateRoll) && Valid(settings.iterationLengthRoll) && Valid(settings.iterationPercentRoll) &&
                Valid(settings.yearLengthRoll) && Valid(settings.yearPercentRoll))) throw new InvalidDataException("Invalid geyser settings.");
            CheckPhase(prefab.GetComponent<Geyser>(), lifetime);
        }

        // Use the native phase calculation with the duration fractions used by Geyser in this game build.
        private void CheckPhase(Geyser template, double age)
        {
            float off = settings.GetOffDuration();
            var expected = phase switch
            {
                Phase.Preparing => Geyser.Phase.Pre,
                Phase.Cooling => Geyser.Phase.Pst,
                _ => Geyser.Phase.Off
            };
            float remaining = phase == Phase.Dormant
                ? template.RemainingPhaseTimeFrom2(settings.GetYearOnDuration(), settings.GetYearOffDuration(), age, Geyser.Phase.Off)
                : template.RemainingPhaseTimeFrom4(settings.GetOnDuration(), off * 0.05f, off * 0.84999996f, off * 0.1f, age, expected);
            bool idleInDormancy = phase == Phase.Idle && template.RemainingPhaseTimeFrom2(
                settings.GetYearOnDuration(), settings.GetYearOffDuration(), age, Geyser.Phase.On) <= 0f;
            if (!(remaining > 0f) || idleInDormancy) throw new InvalidDataException("Geyser clock outside saved phase.");
        }

        private static bool Valid(float value) => value >= 0f && value <= 1f;

        internal float CheckClock()
        {
            double now = GameClock.Instance.GetTimeAsDouble();
            float offset = (float)(lifetime - now);
            if (!(Math.Abs(now + offset - lifetime) < 0.1)) throw new InvalidDataException("Geyser clock lost precision.");
            if (now + offset != lifetime)
                CheckPhase(SaveLoader.Instance.saveManager.GetPrefab(ArchivedFeature.SpringTag).GetComponent<Geyser>(), now + offset);
            return offset;
        }

        internal void Configure(GameObject obj)
        {
            var spring = obj.GetComponent<Geyser>();
            spring.configuration = Copy(settings);
            Shift(spring) = CheckClock();
            var study = obj.GetComponent<Studyable>();
            Studied(study) = studied;
            Marked(study) = studyMarked;
            StackSupport.Uses(study) = studyUses;
        }

        internal void Restore(GameObject obj)
        {
            var label = obj.GetComponent<UserNameable>();
            label.savedName = name;
            var spring = obj.GetComponent<Geyser>();
            spring.Spawn();
            if (label.savedName != name) label.SetName(name);
            var machine = spring.smi;
            var destination = phase switch
            {
                Phase.Preparing => machine.sm.pre_erupt,
                Phase.Cooling => machine.sm.post_erupt,
                Phase.Dormant => machine.sm.dormant,
                _ => machine.sm.idle
            };
            if (!machine.IsInsideState(destination)) machine.GoTo(destination);
        }

        internal bool Matches(ArchivedGeyser other) => name == other.name && studied == other.studied && phase == other.phase &&
            studyMarked == other.studyMarked && studyUses == other.studyUses &&
            Math.Max(0, GameClock.Instance.GetTimeAsDouble() + CheckClock()) == other.lifetime &&
            settings.rateRoll == other.settings.rateRoll && settings.iterationLengthRoll == other.settings.iterationLengthRoll &&
            settings.iterationPercentRoll == other.settings.iterationPercentRoll && settings.yearLengthRoll == other.settings.yearLengthRoll &&
            settings.yearPercentRoll == other.settings.yearPercentRoll && SameValues(settings, other.settings);
    }
}
