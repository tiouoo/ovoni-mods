using System;
using System.Collections.Generic;
using UnityEngine;
using Text = Ovoni.Mods.DimensionalVault.VaultStrings.BUILDINGS;

namespace Ovoni.Mods.DimensionalVault
{
    // Temperatures in K. Use kg and kDTU throughout, including for countable items.
    internal sealed partial class VaultNetwork
    {
        private const double MinimumBufferKg = 1;
        private readonly List<HeatSink> sinks = new List<HeatSink>();

        private struct HeatSink
        {
            internal FluidBatch Batch;
            internal PrimaryElement Item;
            internal Element Element;
            internal double Capacity, Before, After;
        }

        internal static bool ValidTemperature(double t) => t >= 1 && t <= 9999;

        private static double Low(Element element) =>
            element.lowTempTransition == null || element.lowTempTransition == element ? 0 : element.lowTemp;

        private static double High(Element element) =>
            element.highTempTransition == null || element.highTempTransition == element ||
            element.highTempTransitionTarget == SimHashes.Unobtanium ? 10000 : element.highTemp;

        // No conversion or latent heat is simulated inside the vault. An already
        // superheated/supercooled legacy stack can only move back towards stability.
        private static bool Stable(Element element, double value, double prior) =>
            ValidTemperature(value) && (value > Low(element) || value > prior) &&
            (value < High(element) || value < prior);

        // Exclude the outbound mass. It cannot absorb its own heat difference.
        private (double Mass, double Capacity, double Mean) Measure(List<HeatSink> plan,
            float mass = 0, FluidBatch batch = null, PrimaryElement solid = null)
        {
            double total = 0, energy = 0, remaining = 0;
            void Include(Element element, double kg, double temperature, FluidBatch fluid, PrimaryElement item)
            {
                if (kg <= 0 || element == null || element.disabled || !(element.specificHeatCapacity > 0))
                    return;
                double capacity = kg * element.specificHeatCapacity;
                total += capacity;
                energy += capacity * temperature;
                remaining += kg;
                plan?.Add(new HeatSink { Element = element, Capacity = capacity, Before = temperature,
                    Batch = fluid, Item = item });
            }

            foreach (var pair in stocks)
            {
                var element = ElementLoader.FindElementByHash((SimHashes)pair.Key);
                foreach (var fluid in pair.Value.Batches)
                    Include(element, fluid.Mass - (fluid == batch ? mass : 0), fluid.Temperature, fluid, null);
            }
            void IncludeStore(Storage storage, bool reserve)
            {
                foreach (var go in storage.items)
                {
                    if (go == null || (reserve && !Owns(go)))
                        continue;
                    var item = go.GetComponent<PrimaryElement>();
                    Include(item.Element, (double)item.Mass - (item == solid ? mass : 0), item.Temperature, null, item);
                }
            }
            IncludeStore(Reserve, true);
            // Already conditioned orders must still be at the promised temperature on pickup.
            foreach (var station in Ports)
                if (station.Output && station.Link.TargetKelvin == 0)
                    IncludeStore(station.Store, false);

            return (remaining, total, total > 0 ? energy / total : 0);
        }

        internal double BufferTemperature => Measure(null).Mean;

        // Compare the same hundredths of a degree that the player sees in the sidebar.
        internal double TemperatureCelsius
        {
            get
            {
                double mean = BufferTemperature;
                return ValidTemperature(mean) ? Math.Round(mean - 273.15, 2) : double.NaN;
            }
        }

        internal string TemperatureLabel
        {
            get
            {
                double celsius = TemperatureCelsius;
                return double.IsNaN(celsius) ? Text.NO_TEMPERATURE.ToString() :
                    string.Format(Text.BUFFER_TEMP, celsius.ToString("0.##"));
            }
        }

        internal bool PlanHeat(VaultLink link, Element material, double source, float mass, out float output,
            FluidBatch batch = null, PrimaryElement solid = null)
        {
            sinks.Clear();
            link.HeatBlocked = false;
            output = (float)source;
            float target = link.TargetKelvin;
            if (target == 0)
                return true;
            link.HeatBlocked = true;
            if (!(mass > 0) || !ValidTemperature(source) || !Stable(material, target, target) ||
                !Stable(material, source, source) ||
                !(material.specificHeatCapacity > 0))
                return false;

            // Match the setpoint field's 0.001 °C precision, including Kelvin conversion
            // roundoff. Keep the native packet temperature so no heat is created or lost.
            if (Math.Round(output - 273.15, 3) == Math.Round(target - 273.15, 3))
            {
                link.HeatBlocked = false;
                return true;
            }

            var buffer = Measure(sinks, mass, batch, solid);
            if (buffer.Mass < MinimumBufferKg || !(buffer.Capacity > 0) || !ValidTemperature(buffer.Mean))
                return false;
            double heat = (double)mass * material.specificHeatCapacity * (source - target);
            double delta = heat / buffer.Capacity;
            if (!Stable(material, buffer.Mean + delta, buffer.Mean))
                return false;

            // Validate the whole transaction before changing even one stack. Carry
            // float rounding forward and reject unrepresentable transfers.
            // Process a double-precision fluid last so large float stacks do not
            // swallow small transfers. Never let a rounding error reverse heat flow.
            int last = sinks.Count - 1;
            int anchor = last;
            for (int i = 0; i < last; i++)
                if (sinks[i].Batch != null && (sinks[anchor].Batch == null || sinks[i].Capacity > sinks[anchor].Capacity))
                    anchor = i;
            if (anchor != last)
                (sinks[anchor], sinks[last]) = (sinks[last], sinks[anchor]);
            double error = 0;
            for (int i = 0; i < sinks.Count; i++)
            {
                var sink = sinks[i];
                double change = delta + error / sink.Capacity;
                double next = sink.Before + (change * heat < 0 ? 0 : change);
                sink.After = sink.Batch == null ? (double)(float)next : next;
                if (!ValidTemperature(sink.Before) || !Stable(sink.Element, sink.After, sink.Before) ||
                    (sink.After - sink.Before) * heat < 0)
                    return false;
                error += (delta - (sink.After - sink.Before)) * sink.Capacity;
                sinks[i] = sink;
            }
            if (!(Math.Abs(error) <= Math.Abs(heat) * 0.0001))
                return false;
            output = target;
            link.HeatBlocked = false;
            return true;
        }

        internal void ApplyHeat()
        {
            foreach (var sink in sinks)
                if (sink.Batch != null)
                    sink.Batch.Temperature = sink.After;
                else
                    sink.Item.Temperature = (float)sink.After;
            sinks.Clear();
        }

        internal Pickupable PrepareSolid(VaultLink link, Pickupable item, float mass)
        {
            var source = item.PrimaryElement;
            bool split = mass < source.Mass && item.OnTake != null;
            float amount = split ? mass : source.Mass;
            if (!PlanHeat(link, source.Element, source.Temperature, amount, out float output, solid: source))
                return null;
            if (split)
            {
                item = VaultGerms.Take(item, mass);
                if (item == null)
                    return null;
                // The native splitter rounds countable items to whole units.
                if (item.PrimaryElement.Mass != amount &&
                    !PlanHeat(link, item.PrimaryElement.Element, item.PrimaryElement.Temperature,
                        item.PrimaryElement.Mass, out output, solid: item.PrimaryElement))
                {
                    Mark(item.gameObject);
                    Reserve.Store(item.gameObject, hide_popups: true);
                    return null;
                }
            }
            Release(item);
            if (link.TargetKelvin != 0)
            {
                ApplyHeat();
                item.PrimaryElement.Temperature = output;
            }
            return item;
        }
    }
}
