using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Text = Ovoni.Mods.DimensionalVault.VaultStrings.BUILDINGS;
using static Ovoni.UI.Widgets;

namespace Ovoni.Mods.DimensionalVault
{
    public sealed partial class VaultTerminal
    {
        private static Sprite transferIcon;
        private VaultTerminal previous;
        private VaultNetwork destination;
        private RectTransform sourceField, targetField;
        private TextMeshProUGUI targetLabel, selectLabel, selectedCount;
        private Button confirmTransfer;
        private bool transferFailed;
        // Blank means the entire available balance, including sub-display precision.
        private Dictionary<VaultEntry, string> transfer;
        private bool Transferring => transfer != null;
        private bool SelectResults => category != 0 || query.Length != 0;

        private void BuildTransferButton(int x)
        {
            if (transferIcon == null)
            {
                using var data = typeof(VaultTerminal).Assembly.GetManifestResourceStream("Vault.Transfer");
                using var reader = new BinaryReader(data);
                const int size = 40;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var pixels = new Color32[size * size];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, reader.ReadByte());
                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                transferIcon = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f);
            }
            var icon = IconButton(panel, "Transfer", Glyph.Ascending, x, OpenTransfer);
            icon.sprite = transferIcon;
            icon.transform.parent.gameObject.AddComponent<ToolTip>().toolTip = Text.TRANSFER;
        }

        private void OpenTransfer()
        {
            CloseNetworks();
            sortMenu.gameObject.SetActive(false);
            var root = Stretch(transform.parent, "DimensionalVaultTransfer");
            var screen = root.gameObject.AddComponent<VaultTerminal>();
            screen.pause = false;
            screen.Overview = true;
            screen.previous = this;
            screen.vault = vault;
            screen.transfer = new Dictionary<VaultEntry, string>();
            screen.Build(Text.TRANSFER);
            panel.gameObject.SetActive(false);
        }

        protected override void OnDeactivate()
        {
            if (previous != null)
            {
                previous.panel.gameObject.SetActive(true);
                previous.ReadInventory();
                previous.Refresh(false);
            }
            base.OnDeactivate();
        }

        private void BuildTransferEditor(int width, int height)
        {
            const int top = TabTop;
            int fieldWidth = Math.Min(264, (width - 464) / 2);
            ui.Label(panel, Text.FROM_NETWORK, Margin, top, 75, FieldHeight, 15, true);
            sourceField = NetworkButton("Source", 88, top, fieldWidth, () => OpenChoices(sourceField), out networkLabel);
            networkLabel.text = vault.Title;
            ui.Label(panel, Text.TO_NETWORK, 108 + fieldWidth, top, 84, FieldHeight, 15, true);
            targetField = NetworkButton("Target", 192 + fieldWidth, top, fieldWidth, () => OpenChoices(targetField), out targetLabel);
            targetLabel.text = Text.CHOOSE_NETWORK;
            targetField.GetComponent<Button>().interactable = new List<VaultNetwork>(Root.Networks).Count > 1;
            selectLabel = ui.Button(panel, "SelectAll", Text.SELECT_ALL, width - 258, top, 124, FieldHeight, () =>
            {
                foreach (var entry in visible)
                    if (entry.Available > 0) transfer[entry] = "";
                FocusTransfer(null);
            }).GetComponentInChildren<TextMeshProUGUI>();
            ui.Button(panel, "Clear", Text.CLEAR_SELECTION, width - 126, top, 113, FieldHeight, ClearTransfer);

            editor = Box(panel, "Editor", 0, height - 82, width, 82);
            Round(Paint(editor, Bar), 8);
            selection = ui.Label(editor, "", 18, 8, width - 505, 32, 16, true);
            amount = ui.Field(Box(editor, "Amount", width - 483, 9, 155, FieldHeight), Text.VAULT_ALL,
                TMP_InputField.ContentType.DecimalNumber, 24);
            unit = ui.Label(editor, "", width - 325, 8, 56, 32);
            amount.onValueChanged.AddListener(value =>
            {
                if (chosen == null) return;
                transferFailed = false;
                transfer[chosen] = value;
                RefreshList(false);
            });
            state = ui.Label(editor, "", 18, 42, width - 420, 30, 14, true);
            selectedCount = ui.Label(editor, "", width - 400, 42, 132, 30, 15);
            selectedCount.color = Mint;
            ui.Button(editor, "Cancel", Text.CANCEL_NETWORK, width - 254, 23, 90, 36, Deactivate);
            confirmTransfer = ui.Button(editor, "Confirm", Text.CONFIRM_TRANSFER, width - 156, 23, 140, 36,
                ConfirmTransfer, true).GetComponent<Button>();
        }

        private void OpenChoices(RectTransform field)
        {
            if (networkField != field) CloseNetworks();
            networkField = field;
            ToggleNetworks();
        }

        private void SelectTransferNetwork(VaultNetwork next)
        {
            if (networkField == targetField)
            {
                if (next == vault) return;
                transferFailed = false;
                destination = next;
                targetLabel.text = next.Title;
                UpdateTransfer();
                return;
            }
            if (vault == next) return;
            if (destination == next)
            {
                destination = vault;
                targetLabel.text = vault.Title;
            }
            vault = next;
            networkLabel.text = vault.Title;
            entries.Clear();
            knownStock = category = 0;
            search.SetTextWithoutNotify("");
            query = "";
            ReadInventory();
            ClearTransfer();
            Refresh();
        }

        private void ClearTransfer()
        {
            transfer.Clear();
            FocusTransfer(null);
        }

        private void PickTransfer(VaultEntry entry)
        {
            if (entry == chosen || entry.Available <= 0)
            {
                transfer.Remove(entry);
                FocusTransfer(null);
                return;
            }
            if (!transfer.ContainsKey(entry)) transfer.Add(entry, "");
            FocusTransfer(entry);
        }

        private void FocusTransfer(VaultEntry entry)
        {
            transferFailed = false;
            chosen = entry;
            amount.SetTextWithoutNotify(entry == null ? "" : transfer[entry]);
            RefreshList(false);
        }

        private string TransferAmount(VaultEntry entry)
        {
            if (transfer.TryGetValue(entry, out string draft) && draft.Length > 0)
                return draft + " " + VaultSensor.Unit(entry.Kind, entry.Tag);
            return entry.Pending > 0 ? entry.Format((float)entry.Available) : entry.Amount;
        }

        private static bool ReadAmount(VaultEntry entry, string draft, out double value)
        {
            value = entry.Available;
            if (draft.Length == 0) return value > 0;
            if (!double.TryParse(draft, NumberStyles.AllowDecimalPoint, CultureInfo.CurrentCulture, out value) ||
                !(value > 0 && value <= entry.Available)) return false;
            return entry.Kind != VaultKind.Solid || value == Math.Floor(value) ||
                (!entry.Countable && FetchChore.GetMassPerUnit(entry.Tag) == 1f);
        }

        private void UpdateTransfer()
        {
            selectLabel.text = SelectResults ? Text.SELECT_RESULTS : Text.SELECT_ALL;
            selectedCount.text = string.Format(Text.TRANSFER_COUNT, transfer.Count);
            amount.gameObject.SetActive(chosen != null);
            selection.text = chosen == null ? Text.TRANSFER_HINT.ToString() : chosen.Name;
            unit.text = chosen == null ? "" : VaultSensor.Unit(chosen.Kind, chosen.Tag);
            state.color = Muted;
            state.text = chosen == null ? "" : string.Format(Text.TRANSFER_AVAILABLE, chosen.DetailedAmount(chosen.Available));
            if (transferFailed)
            {
                state.color = Gold;
                state.text = Text.TRANSFER_FAILED;
            }
            confirmTransfer.interactable = destination != null && vault != destination && transfer.Count > 0;
            if (destination == null)
                state.text = targetField.GetComponent<Button>().interactable ? Text.CHOOSE_NETWORK : Text.SECOND_NETWORK;
            foreach (var pair in transfer)
            {
                if (ReadAmount(pair.Key, pair.Value, out _)) continue;
                confirmTransfer.interactable = false;
                state.color = Gold;
                state.text = string.Format(Text.TRANSFER_INVALID, pair.Key.Name);
                break;
            }
        }

        private void ConfirmTransfer()
        {
            ReadInventory();
            RefreshList(false);
            if (!confirmTransfer.interactable) return;
            var requests = new Dictionary<VaultEntry, double>();
            foreach (var pair in transfer)
            {
                if (!ReadAmount(pair.Key, pair.Value, out double value)) return;
                requests.Add(pair.Key, value);
            }
            if (!Root.Transfer(vault, destination, requests))
            {
                transferFailed = true;
                UpdateTransfer();
                return;
            }
            confirmTransfer.interactable = false;
            PinnedResourcesPanel.Instance.transform.parent.parent.GetComponentInChildren<VaultPanel>(true)?.Render1000ms(0);
            Deactivate();
        }
    }
}
