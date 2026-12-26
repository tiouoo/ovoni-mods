using System;
using System.Globalization;
using TMPro;
using UnityEngine.UI;
using Text = Ovoni.Mods.DimensionalVault.VaultStrings.BUILDINGS;
using static Ovoni.UI.Widgets;

namespace Ovoni.Mods.DimensionalVault
{
    public sealed partial class VaultTerminal
    {
        private VaultSensor sensor;
        private VaultKind sensorKind;
        private Tag sensorItem;
        private string sensorDisease;
        private VaultComparison comparison;
        private Image[] totals, comparisons;

        private bool TemperatureEditor => sensor != null && sensor.IsTemperature;

        private void BuildTemperatureEditor(int width)
        {
            comparison = sensor.Comparison;
            sensorItem = Tag.Invalid;
            sensorDisease = VaultGerms.Legacy;
            sensorKind = VaultKind.Solid;
            ui.Label(panel, Text.TEMP_CONDITION, 18, 55, 305, 34, 16, true);
            state = ui.Label(panel, "", 326, 55, width - 344, 34, 16);
            state.color = Gold;
            editor = Box(panel, "Editor", 0, 88, width, 82);
            BuildCondition(width, 18);
            UpdateSensorEditor();
        }

        private void BuildSensorEditor()
        {
            sensorKind = sensor.Kind;
            sensorItem = sensor.Item;
            sensorDisease = sensor.Disease;
            comparison = sensor.Comparison;
            int width = options.WindowWidth;
            totals = new Image[4];
            int x = width - 474;
            foreach (var kind in new[] { VaultKind.Solid, VaultKind.Liquid, VaultKind.Gas, VaultKind.Energy })
            {
                totals[(int)kind] = ui.Button(panel, kind.ToString(), VaultSensor.TotalName(kind),
                    x, TabTop, 88, TabHeight, () =>
                    {
                        sensorKind = kind;
                        sensorItem = Tag.Invalid;
                        Refresh(false);
                    }).GetComponent<Image>();
                x += 94;
            }

            editor = Box(panel, "Editor", 0, options.WindowHeight - 82, width, 82);
            Round(Paint(editor, Bar), 8);
            selection = ui.Label(editor, "", 18, 8, 212, 32, 17, true);
            state = ui.Label(editor, "", 18, 40, 212, 28, 14, true);
            state.color = Gold;
            BuildCondition(width, 240);
        }

        private void BuildCondition(int width, int start)
        {
            comparisons = new Image[5];
            for (int i = 0; i < comparisons.Length; i++)
            {
                var op = (VaultComparison)i;
                comparisons[i] = ui.Button(editor, op.ToString(), VaultSensor.Symbol(op),
                    start + i * 48, 23, 42, 34, () =>
                    {
                        comparison = op;
                        UpdateSensorEditor();
                    }).GetComponent<Image>();
            }
            int left = start + 250;
            amount = ui.Field(Box(editor, "Amount", left, 25, width - left - 184, FieldHeight),
                Text.THRESHOLD, TMP_InputField.ContentType.Standard, 0);
            amount.richText = false;
            amount.text = sensor.Threshold.ToString("R");
            amount.onValueChanged.AddListener(_ => invalidAmount = false);
            unit = ui.Label(editor, "", width - 182, 23, 54, 34);
            ui.Button(editor, "Apply", Text.APPLY, width - 120, 23, 102, 34, ApplySensor, true);
        }

        private void UpdateSensorEditor()
        {
            for (int i = 0; i < comparisons.Length; i++)
                comparisons[i].color = (int)comparison == i ? Selected : Slate;
            if (TemperatureEditor)
            {
                unit.text = "°C";
                state.text = invalidAmount ? Text.INVALID_TEMPERATURE.ToString() : vault.TemperatureLabel;
                return;
            }
            for (int i = 0; i < totals.Length; i++)
                totals[i].color = !sensorItem.IsValid && (int)sensorKind == i ? Selected : Slate;
            selection.text = sensorItem.IsValid && sensorKind != VaultKind.Radbolts ? VaultGerms.Name(sensorItem, sensorDisease) : VaultSensor.TotalName(sensorKind);
            unit.text = VaultSensor.Unit(sensorKind, sensorItem);
            if (sensorKind is not (VaultKind.Energy or VaultKind.Radbolts))
                vault.SampleStock();
            double reading = vault.Reading(sensorKind, sensorItem, sensorDisease);
            string display = sensorKind == VaultKind.Radbolts ? VaultInventory.FormatRadbolts(reading) : reading.ToString();
            state.text = invalidAmount ? Text.INVALID.ToString() : string.Format(Text.READING, display, unit.text);
        }

        private void ApplySensor()
        {
            string value = amount.text;
            if ((!double.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out double n) &&
                 !double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out n)) ||
                double.IsInfinity(n) || double.IsNaN(n) ||
                (TemperatureEditor && !VaultNetwork.ValidTemperature(n + 273.15)))
            {
                invalidAmount = true;
                state.text = TemperatureEditor ? Text.INVALID_TEMPERATURE : Text.INVALID;
                return;
            }
            sensor.Configure(sensorKind, sensorItem, comparison, TemperatureEditor ? Math.Round(n, 2) : n, sensorDisease);
            Deactivate();
        }
    }
}
