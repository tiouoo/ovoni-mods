using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Text = Ovoni.Mods.DimensionalVault.VaultStrings.BUILDINGS;
using static Ovoni.UI.Widgets;

namespace Ovoni.Mods.DimensionalVault
{
    public sealed partial class VaultTerminal
    {
        private RectTransform networkField, networkMenu;
        private TextMeshProUGUI networkLabel;
        private VaultInventory Root => SaveGame.Instance.GetComponent<VaultInventory>();

        private void BuildNetworks(int x)
        {
            networkField = ui.Button(panel, "Network", null, x, FieldTop, 152, FieldHeight, ToggleNetworks);
            var face = networkField.GetComponent<Image>();
            face.color = InputColor;
            Round(face, 6);
            networkLabel = ui.Label(networkField, vault.Title, 10, 0, 118, FieldHeight, 15, true);
            networkField.gameObject.AddComponent<ToolTip>().toolTip = Text.NETWORK;
            var arrow = Paint(Box(networkField, "Arrow", 127, 6, 18, 18), Muted);
            arrow.sprite = Assets.GetSprite("dash_arrow_down");
            arrow.raycastTarget = false;
        }

        private void CloseNetworks()
        {
            if (networkMenu == null)
                return;
            networkMenu.gameObject.SetActive(false);
            networkMenu.SetParent(null, false);
            Destroy(networkMenu.gameObject);
            networkMenu = null;
        }

        private void Flyout(int height)
        {
            CloseNetworks();
            int x = (int)networkField.anchoredPosition.x - 116;
            networkMenu = Box(panel, "Networks", x, FieldTop + FieldHeight + 4, 268, height);
            Round(Paint(networkMenu, Menu), 8);
        }

        private void ToggleNetworks()
        {
            if (networkMenu != null)
            {
                CloseNetworks();
                return;
            }
            if (sortMenu != null)
                sortMenu.gameObject.SetActive(false);
            var choices = new List<VaultNetwork>(Root.Networks);
            int rows = Mathf.Min(7, choices.Count);
            int height = rows * 36;
            Flyout(height + 58);
            var view = Box(networkMenu, "View", 8, 8, 252, height);
            Paint(view, Color.clear);
            view.gameObject.AddComponent<RectMask2D>();
            var list = Box(view, "List", 0, 0, 252, choices.Count * 36);
            VaultScrollRect.Attach(view, list);
            list.anchoredPosition = Vector2.up * Mathf.Clamp(choices.IndexOf(vault) - rows + 1, 0, choices.Count - rows) * 36;
            for (int i = 0; i < choices.Count; i++)
            {
                var choice = choices[i];
                var row = ui.Button(list, "Network" + choice.Id, choice.Title, 0, i * 36, 252, 32,
                    () => SwitchNetwork(choice));
                row.GetComponent<Image>().color = choice == vault ? Selected : Inactive;
            }
            int y = height + 14;
            ui.Button(networkMenu, "Add", "+", 8, y, 36, 34, () => EditNetwork(true), true)
                .gameObject.AddComponent<ToolTip>().toolTip = Text.ADD_NETWORK;
            bool custom = vault != Root.Default;
            ui.Button(networkMenu, "Remove", "−", 50, y, 36, 34, DeleteNetwork)
                .GetComponent<Button>().interactable = custom;
            ui.Button(networkMenu, "Rename", Text.RENAME_NETWORK, 92, y, 168, 34, () => EditNetwork(false));
        }

        private void EditNetwork(bool create)
        {
            Flyout(128);
            var caption = ui.Label(networkMenu, create ? Text.ADD_NETWORK : Text.RENAME_NETWORK, 12, 6, 244, 26, 15, true);
            var field = ui.Field(Box(networkMenu, "Name", 10, 37, 248, 34), Text.NETWORK_NAME,
                TMP_InputField.ContentType.Standard, 24);
            field.richText = false;
            if (!create)
                field.text = vault.Title;
            ui.Button(networkMenu, "Cancel", Text.CANCEL_NETWORK, 10, 82, 118, 34, CloseNetworks);
            ui.Button(networkMenu, "Apply", Text.APPLY, 140, 82, 118, 34, () =>
            {
                var saved = Root.SaveName(create ? null : vault, field.text);
                if (saved != null)
                    SwitchNetwork(saved);
                else
                {
                    caption.text = Text.NETWORK_NAME;
                    caption.color = Gold;
                }
            }, true);
            field.ActivateInputField();
        }

        private void DeleteNetwork()
        {
            Flyout(96);
            var caption = ui.Label(networkMenu, Text.DELETE_NETWORK, 10, 8, 248, 30);
            ui.Button(networkMenu, "Cancel", Text.CANCEL_NETWORK, 10, 50, 118, 34, CloseNetworks);
            ui.Button(networkMenu, "Apply", Text.APPLY, 140, 50, 118, 34, () =>
            {
                if (Root.Remove(vault))
                    SwitchNetwork(Root.Default);
                else
                {
                    caption.color = Gold;
                    caption.text = Text.NETWORK_IN_USE;
                }
            }, true);
        }

        private void SwitchNetwork(VaultNetwork next)
        {
            CloseNetworks();
            if (link == null)
                Root.Select(next);
            else
                link.Connect(next);
            vault = next;
            networkLabel.text = next.Title;
            if (power != null)
                return;
            if (TemperatureEditor)
            {
                UpdateSensorEditor();
                return;
            }
            if (Overview)
            {
                sort = vault.Sort;
                descending = vault.Descending;
            }
            chosen = null;
            if (solid != null)
                editor.gameObject.SetActive(false);
            entries.Clear();
            portIndices.Clear();
            knownStock = knownDiscoveries = 0;
            ReadInventory();
            Refresh();
            PinnedResourcesPanel.Instance.transform.parent.parent.GetComponentInChildren<VaultPanel>(true)?.Render1000ms(0);
        }
    }

    public sealed partial class VaultOutputScreen
    {
        private void BuildConnection()
        {
            networkRow = Box(body, "Network", 0, 0, 256, 36);
            ui.Label(networkRow, Text.NETWORK, 4, 0, 76, 30, 15, true).color = Ink;
            networkLabel = ui.Button(networkRow, "Select", "", 84, 0, 167, 30,
                () => VaultTerminal.ShowTerminal(target, true)).GetComponentInChildren<TextMeshProUGUI>(true);
            temperatureRow = Box(body, "Temperature", 0, 0, 256, 58);
            ui.Label(temperatureRow, Text.OUTPUT_TEMP, 4, 0, 90, 30, 14, true).color = Ink;
            temperature = ui.Field(Box(temperatureRow, "Celsius", 96, 0, 92, 30), Text.NATIVE_TEMP,
                TMP_InputField.ContentType.Standard, 12);
            temperature.richText = false;
            ui.Button(temperatureRow, "Apply", Text.APPLY, 193, 0, 58, 30, ApplyTemperature, true);
            temperatureStatus = ui.Label(temperatureRow, "", 4, 31, 246, 23, 13, true);
            temperatureStatus.color = Ink;
            temperatureRow.gameObject.AddComponent<ToolTip>().toolTip = Text.TEMP_HINT;
        }

        private void ApplyTemperature()
        {
            string value = temperature.text.Trim();
            float kelvin = 0;
            if (value.Length != 0)
            {
                if ((!float.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out float celsius) &&
                     !float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out celsius)) ||
                    !VaultNetwork.ValidTemperature(celsius + 273.15f))
                {
                    temperatureStatus.text = Text.INVALID_TEMPERATURE;
                    return;
                }
                kelvin = celsius + 273.15f;
            }
            link.SetTemperature(kelvin);
            RefreshConnection();
        }

        private void RefreshConnection()
        {
            networkLabel.text = link.Network.Title;
            if (displayedNetwork != link.Network)
            {
                displayedNetwork = link.Network;
                if (solid != null && solid.FilterMode)
                    LoadMaterials(true);
            }
            if (!temperatureRow.gameObject.activeSelf)
                return;
            string value = link.TargetKelvin == 0 ? "" : (link.TargetKelvin - 273.15f).ToString("0.###");
            if (displayedTarget != link.TargetKelvin)
            {
                displayedTarget = link.TargetKelvin;
                temperature.SetTextWithoutNotify(value);
            }
            string mode = value.Length == 0 ? Text.NATIVE_TEMP.ToString() : value + " °C";
            temperatureStatus.text = link.HeatBlocked ? Text.TEMP_BLOCKED.ToString() :
                mode + "    " + link.Network.TemperatureLabel;
        }
    }
}
