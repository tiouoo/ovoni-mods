using System;
using Text = Ovoni.Mods.DimensionalVault.VaultStrings.BUILDINGS;

namespace Ovoni.Mods.DimensionalVault
{
    internal sealed partial class VaultNetwork
    {
        internal static bool ValidTemperature(double t) => t >= 1 && t <= 9999;

        // Read the heat-capacity-weighted mean without changing any stored temperature.
        internal double MeanKelvin()
        {
            double total = 0, energy = 0;
            void Include(Element element, double kg, double temperature)
            {
                if (kg <= 0 || element == null || element.disabled || !(element.specificHeatCapacity > 0))
                    return;
                double capacity = kg * element.specificHeatCapacity;
                total += capacity;
                energy += capacity * temperature;
            }

            foreach (var pair in stocks)
            {
                var element = ElementLoader.FindElementByHash((SimHashes)pair.Key);
                foreach (var fluid in pair.Value.Batches)
                    Include(element, fluid.Mass, fluid.Temperature);
            }
            void IncludeStore(Storage storage, bool reserve)
            {
                foreach (var go in storage.items)
                {
                    if (go == null || (reserve && !Owns(go)))
                        continue;
                    var item = go.GetComponent<PrimaryElement>();
                    Include(item.Element, item.Mass, item.Temperature);
                }
            }
            IncludeStore(Reserve, true);
            foreach (var station in Ports)
                if (station.Output)
                    IncludeStore(station.Store, false);

            return total > 0 ? energy / total : double.NaN;
        }

        // Compare the same hundredths of a degree that the player sees in the sidebar.
        internal double TemperatureCelsius
        {
            get
            {
                double mean = MeanKelvin();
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
    }
}
