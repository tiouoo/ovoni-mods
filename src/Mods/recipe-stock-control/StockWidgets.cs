using System;
using System.Globalization;
using Ovoni.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static Ovoni.UI.Widgets;

namespace Ovoni.Mods.RecipeStockControl
{
    public sealed partial class StockDialog
    {
        private Widgets ui;

        internal static Widgets CreateWidgets() => new Widgets(Localization.FontAsset ??
            PinnedResourcesPanel.Instance.headerButton.GetComponentInChildren<LocText>(true).font);

        private TextMeshProUGUI Label(Transform parent, string text, int x, int y, int width, int size = 16,
            TextAlignmentOptions alignment = TextAlignmentOptions.Midline) =>
            ui.Text(Box(parent, "Label", x, y, width, FieldHeight), text, size, alignment);

        private void Button(Transform parent, string name, string text, int x, int y,
            int width, UnityAction click, bool active = false, string tip = null)
        {
            var rect = Box(parent, name, x, y, width, FieldHeight);
            ui.AddButton(rect, text, click, active ? Selected : Slate);
            if (tip != null)
                rect.gameObject.AddComponent<ToolTip>().toolTip = tip;
        }

        internal static string Format(float value) => value.ToString("0.######", CultureInfo.InvariantCulture);

        private void Number(Transform parent, int x, float value, bool percent, bool tons,
            Color tint, Action<float> change)
        {
            var field = ui.Field(Box(parent, "Value", x, 7, 102, FieldHeight), "",
                TMP_InputField.ContentType.DecimalNumber, 13);
            var slider = AddSlider<Slider>(Box(parent, "Slider", x - 29, 41, 172, 24), 12, tint);
            float maximum = percent ? 100f : StockLimit.MaxMass / (tons ? 1000 : 1);
            void Set(float number)
            {
                value = Mathf.Clamp(number, 0, maximum);
                slider.maxValue = percent ? 100 : Mathf.Min(maximum, Mathf.Max(tons ? 10 : 1000, value * 2));
                slider.SetValueWithoutNotify(value);
                field.text = Format(value);
            }
            Set(value);
            field.onEndEdit.AddListener(input =>
            {
                if (float.TryParse(input.Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture, out float number))
                {
                    Set(number);
                    change(value);
                }
                else field.text = Format(value);
            });
            slider.onValueChanged.AddListener(number =>
            {
                value = tons && !percent ? Mathf.Round(number * 1000) / 1000 : Mathf.Round(number);
                field.text = Format(value);
                change(value);
            });
        }
    }
}
