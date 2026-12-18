using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Text = Ovoni.Mods.FluidVault.VaultStrings.BUILDINGS;

namespace Ovoni.Mods.FluidVault
{
    public sealed class VaultScrollRect : KScrollRect
    {
        public override void OnScroll(PointerEventData data)
        {
            float overflow = content.rect.height - viewport.rect.height;
            if (overflow <= 0 || data.scrollDelta.y == 0)
                return;
            StopMovement();
            float step = Mathf.Min(viewport.rect.height, 3 * VaultPanel.RowHeight);
            float offset = content.anchoredPosition.y - Mathf.Sign(data.scrollDelta.y) * step;
            content.anchoredPosition = new Vector2(0, Mathf.Clamp(offset, 0, overflow));
            data.Use();
        }
    }

    public sealed partial class VaultPanel
    {
        private const string RowsKey = "OvoniFluidVault.Rows";
        private const string OpacityKey = "OvoniFluidVault.Opacity";
        private const string VaultKey = "OvoniFluidVault.VaultShade";
        private const string ResourcesKey = "OvoniFluidVault.ResourceShade";
        private const float SettingsHeight = 174f;
        private int rowLimit, opacity;
        private bool shadeVault, shadeResources;
        private RectTransform settings;
        private Image resourceShade;
        private LocText rowsLabel, autoLabel, opacityLabel, vaultToggle, resourcesToggle;

        private void InitializeSettings(PinnedResourcesPanel resources, LocText template)
        {
            rowLimit = Mathf.Clamp(KPlayerPrefs.GetInt(RowsKey, 0), 0, 100);
            opacity = Mathf.Clamp(KPlayerPrefs.GetInt(OpacityKey, 70), 10, 100);
            shadeVault = KPlayerPrefs.GetInt(VaultKey, 1) != 0;
            shadeResources = KPlayerPrefs.GetInt(ResourcesKey, 1) != 0;

            // QuickLayout counts every active child. Draw on the container, never add a list item.
            if (resources.rowContainer.GetComponent<Graphic>() == null)
            {
                resourceShade = resources.rowContainer.AddComponent<Image>();
                resourceShade.raycastTarget = false;
            }
            var gear = CreateRect("Settings", transform, Width - 26f, TopMargin, 26, HeaderHeight);
            StyleButton(gear, ToggleSettings);
            gear.gameObject.AddComponent<ToolTip>().toolTip = Text.VAULT_DISPLAY;
            var icon = CreateRect("Gear", gear, 4, 4, 18, 16).gameObject.AddComponent<Image>();
            icon.sprite = Assets.GetSprite("OverviewUI_pausemenu_icon");
            icon.raycastTarget = false;
            icon.preserveAspect = true;

            settings = CreateRect("DisplayOptions", transform, -268, TopMargin, 260, SettingsHeight);
            var background = settings.gameObject.AddComponent<Image>();
            background.sprite = Assets.GetSprite("web_rounded");
            background.type = Image.Type.Sliced;
            background.color = new Color32(31, 35, 48, 250);
            LocText Control(string name, string label, float x, float y, float width, UnityEngine.Events.UnityAction click = null)
            {
                var rect = CreateRect(name, settings, x, y, width, HeaderHeight);
                if (click != null)
                    StyleButton(rect, click);
                LocText text = AddText(rect, template);
                FitLabel(text);
                text.SetText(label);
                return text;
            }

            Control("Title", Text.VAULT_DISPLAY, 12, 9, 206).alignment = TMPro.TextAlignmentOptions.MidlineLeft;
            Control("Close", "×", 224, 9, 24, ToggleSettings);
            Control("Rows", Text.VAULT_ROWS, 12, 43, 70);
            Control("Fewer", "−", 86, 43, 26, () => ChangeLimit(-1));
            rowsLabel = Control("Limit", "", 113, 43, 47);
            Control("More", "+", 161, 43, 26, () => ChangeLimit(1));
            autoLabel = Control("Auto", Text.VAULT_AUTO, 193, 43, 55, () => SetLimit(0));
            autoLabel.transform.parent.gameObject.AddComponent<ToolTip>().toolTip = Text.VAULT_FIT;
            Control("Opacity", Text.VAULT_OPACITY, 12, 75, 70);
            Control("Lighter", "−", 86, 75, 26, () => ChangeOpacity(-10));
            opacityLabel = Control("Percent", "", 113, 75, 107);
            Control("Darker", "+", 222, 75, 26, () => ChangeOpacity(10));
            Control("Vault", Text.VAULT_VAULT_BG, 12, 107, 70);
            vaultToggle = Control("VaultToggle", "", 86, 107, 162, () => ToggleShade(true));
            Control("Resources", Text.VAULT_RESOURCES_BG, 12, 139, 70);
            resourcesToggle = Control("ResourceToggle", "", 86, 139, 162, () => ToggleShade(false));
            settings.gameObject.SetActive(false);
            UpdateOptions();
        }

        private void ToggleSettings()
        {
            settings.gameObject.SetActive(!settings.gameObject.activeSelf);
            if (settings.gameObject.activeSelf)
            {
                PositionSettings();
                UpdateOptions();
            }
        }

        private void PositionSettings()
        {
            float space = transform.position.y / Mathf.Max(0.001f, transform.lossyScale.y);
            settings.anchoredPosition = new Vector2(-268, Mathf.Max(-TopMargin, SettingsHeight + 12 - space));
        }

        private void ChangeLimit(int delta)
        {
            int start = rowLimit > 0 ? rowLimit : Mathf.Max(1, visibleRows);
            SetLimit(Mathf.Clamp(start + delta, 1, 100));
        }

        private void SetLimit(int value)
        {
            rowLimit = value;
            KPlayerPrefs.SetInt(RowsKey, value);
            ResizeList();
            UpdateOptions();
        }

        private void ChangeOpacity(int delta)
        {
            opacity = Mathf.Clamp(opacity + delta, 10, 100);
            KPlayerPrefs.SetInt(OpacityKey, opacity);
            UpdateOptions();
        }

        private void ToggleShade(bool vault)
        {
            if (vault)
                shadeVault = !shadeVault;
            else
                shadeResources = !shadeResources;
            KPlayerPrefs.SetInt(vault ? VaultKey : ResourcesKey, (vault ? shadeVault : shadeResources) ? 1 : 0);
            UpdateOptions();
        }

        private void UpdateOptions()
        {
            Color shade = new Color(0.035f, 0.043f, 0.065f, opacity / 100f);
            vaultShade.color = shadeVault ? shade : Color.clear;
            if (resourceShade != null)
                resourceShade.color = shadeResources ? shade : Color.clear;
            rowsLabel.SetText((rowLimit == 0 ? Mathf.Max(0, visibleRows) : rowLimit).ToString());
            autoLabel.color = rowLimit == 0 ? new Color32(102, 227, 255, 255) : Color.white;
            opacityLabel.SetText(opacity + "%");
            vaultToggle.SetText(shadeVault ? Text.VAULT_ON : Text.VAULT_OFF);
            resourcesToggle.SetText(shadeResources ? Text.VAULT_ON : Text.VAULT_OFF);
        }

        protected override void OnCleanUp()
        {
            if (resourceShade != null)
                Destroy(resourceShade);
            base.OnCleanUp();
        }
    }
}
