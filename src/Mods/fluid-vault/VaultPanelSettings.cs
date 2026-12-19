using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Text = Ovoni.Mods.FluidVault.VaultStrings.BUILDINGS;

namespace Ovoni.Mods.FluidVault
{
    public sealed class VaultScrollRect : KScrollRect
    {
        internal static VaultScrollRect Attach(RectTransform view, RectTransform entries)
        {
            var scroll = view.gameObject.AddComponent<VaultScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = MovementType.Clamped;
            scroll.content = entries;
            scroll.viewport = view;
            scroll.inertia = false;
            return scroll;
        }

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

    public sealed class VaultShadeSlider : Slider
    {
        internal LocText Percent;

        internal void SetPercent(int percent)
        {
            SetValueWithoutNotify(percent);
            Percent.SetText(value + "%");
        }
    }

    public sealed partial class VaultPanel
    {
        private const string RowsKey = "OvoniFluidVault.Rows";
        private const string OpacityKey = "OvoniFluidVault.Opacity";
        private const string VaultKey = "OvoniFluidVault.VaultShade";
        private const string ResourcesKey = "OvoniFluidVault.ResourceShade";
        private const string MeasureKey = "OvoniFluidVault.MeasureRows";
        private const string ColorKey = "OvoniFluidVault.Color";
        private const float SettingsHeight = 344f;
        private int rowLimit;
        private bool shadeVault, shadeResources;
        private RectTransform settings;
        private LocText rowsLabel, autoLabel, vaultToggle, resourcesToggle, compatibility;
        private VaultShadeSlider red, green, blue, gray, opacity;
        private Image preview;
        private float saveAfter;

        private void InitializeSettings(LocText template)
        {
            rowLimit = Mathf.Clamp(KPlayerPrefs.GetInt(RowsKey, 0), 0, 100);
            shadeVault = KPlayerPrefs.GetInt(VaultKey, 1) != 0;
            shadeResources = KPlayerPrefs.GetInt(ResourcesKey, 1) != 0;
            measureRows = KPlayerPrefs.GetInt(MeasureKey, 0) != 0;
            var gear = CreateRect("Settings", transform, Width - 26f, TopMargin, 26, HeaderHeight);
            StyleButton(gear, ToggleSettings);
            gear.gameObject.AddComponent<ToolTip>().toolTip = Text.VAULT_DISPLAY;
            var icon = CreateRect("Gear", gear, 4, 4, 18, 16).gameObject.AddComponent<Image>();
            icon.sprite = Assets.GetSprite("OverviewUI_pausemenu_icon");
            icon.raycastTarget = false;
            icon.preserveAspect = true;

            settings = CreateRect("DisplayOptions", transform, -308, TopMargin, 300, SettingsHeight);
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

            Control("Title", Text.VAULT_DISPLAY, 12, 9, 230).alignment = TMPro.TextAlignmentOptions.MidlineLeft;
            Control("Close", "×", 264, 9, 24, ToggleSettings);
            Control("Rows", Text.VAULT_ROWS, 12, 43, 82);
            Control("Fewer", "−", 102, 43, 26, () => ChangeLimit(-1));
            rowsLabel = Control("Limit", "", 128, 43, 54);
            Control("More", "+", 182, 43, 26, () => ChangeLimit(1));
            autoLabel = Control("Auto", Text.VAULT_AUTO, 216, 43, 72, () => SetLimit(0));
            autoLabel.transform.parent.gameObject.AddComponent<ToolTip>().toolTip = Text.VAULT_FIT;
            Control("Layout", Text.VAULT_LAYOUT, 12, 75, 82);
            compatibility = Control("Compatibility", "", 102, 75, 186, () =>
            {
                measureRows = !measureRows;
                KPlayerPrefs.SetInt(MeasureKey, measureRows ? 1 : 0);
                UpdateOptions();
            });
            compatibility.transform.parent.gameObject.AddComponent<ToolTip>().toolTip = Text.VAULT_LAYOUT_HINT;
            Control("Resources", Text.VAULT_RESOURCES_BG, 12, 107, 82);
            resourcesToggle = Control("ResourceToggle", "", 102, 107, 186, () => ToggleShade(false));
            Control("Vault", Text.VAULT_VAULT_BG, 12, 139, 82);
            vaultToggle = Control("VaultToggle", "", 102, 139, 186, () => ToggleShade(true));

            VaultShadeSlider Channel(string name, string label, int y, Color tint)
            {
                Control(name + "Label", label, 12, y, 82);
                LocText percent = Control(name + "Value", "", 240, y, 48);
                var track = CreateRect(name, settings, 102, y, 134, HeaderHeight);
                track.gameObject.AddComponent<Image>().color = Color.clear;
                var rail = CreateRect("Rail", track, 6, 9, 122, 6);
                rail.gameObject.AddComponent<Image>().color = tint;
                var knob = CreateRect("Knob", rail, 0, -6, 12, 18);
                knob.pivot = new Vector2(0.5f, 0.5f);
                knob.anchoredPosition = Vector2.zero;
                var slider = track.gameObject.AddComponent<VaultShadeSlider>();
                slider.Percent = percent;
                slider.targetGraphic = knob.gameObject.AddComponent<Image>();
                slider.handleRect = knob;
                slider.maxValue = 100;
                slider.wholeNumbers = true;
                slider.onValueChanged.AddListener(value =>
                {
                    percent.SetText(value + "%");
                    if (slider == gray)
                        SetChannels((int)value, (int)value, (int)value);
                    else if (slider != opacity)
                        UpdateGray();
                    UpdateShade();
                    saveAfter = Time.unscaledTime + 0.4f;
                });
                return slider;
            }

            red = Channel("Red", Text.VAULT_RED, 173, new Color32(226, 100, 100, 255));
            green = Channel("Green", Text.VAULT_GREEN, 201, new Color32(106, 203, 147, 255));
            blue = Channel("Blue", Text.VAULT_BLUE, 229, new Color32(101, 162, 230, 255));
            gray = Channel("Gray", Text.VAULT_GRAY, 257, Color.gray);
            gray.gameObject.AddComponent<ToolTip>().toolTip = Text.VAULT_GRAY_HINT;
            opacity = Channel("Opacity", Text.VAULT_OPACITY, 285, Color.white);
            preview = CreateRect("Preview", settings, 18, 316, 76, 16).gameObject.AddComponent<Image>();
            Control("ResetShade", Text.VAULT_RESET, 102, 312, 186, () =>
            {
                SetChannels(0, 0, 0);
                opacity.SetPercent(70);
                UpdateShade();
                SaveShade();
            });
            int rgb = KPlayerPrefs.GetInt(ColorKey, 0);
            SetChannels((rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);
            opacity.SetPercent(KPlayerPrefs.GetInt(OpacityKey, 70));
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
            else if (saveAfter > 0)
                SaveShade();
        }

        private void PositionSettings()
        {
            float space = transform.position.y / Mathf.Max(0.001f, transform.lossyScale.y);
            settings.anchoredPosition = new Vector2(-308, Mathf.Max(-TopMargin, SettingsHeight + 12 - space));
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

        private void SetChannels(int r, int g, int b)
        {
            red.SetPercent(r);
            green.SetPercent(g);
            blue.SetPercent(b);
            UpdateGray();
        }

        private void UpdateGray()
        {
            gray.SetPercent(Mathf.RoundToInt(new Color(red.value, green.value, blue.value).grayscale));
        }

        private void UpdateShade()
        {
            Color shade = new Color(red.value / 100f, green.value / 100f, blue.value / 100f, opacity.value / 100f);
            preview.color = shade;
            vaultShade.color = shadeVault ? shade : Color.clear;
            resourceShade.color = shadeResources ? shade : Color.clear;
        }

        // KPlayerPrefs.SetInt writes the entire file. Batch slider changes while dragging.
        private void SaveShadeIfDue()
        {
            if (saveAfter > 0 && Time.unscaledTime >= saveAfter)
                SaveShade();
        }

        private void SaveShade()
        {
            saveAfter = 0;
            KPlayerPrefs.instance.ints[ColorKey] = ((int)red.value << 16) | ((int)green.value << 8) | (int)blue.value;
            KPlayerPrefs.SetInt(OpacityKey, (int)opacity.value);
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
            UpdateShade();
            compatibility.SetText(measureRows ? Text.VAULT_MEASURE :
                resourceGroup != null && resourceGroup.enabled ? Text.VAULT_FAVORITE : Text.VAULT_VANILLA);
            rowsLabel.SetText((rowLimit == 0 ? Mathf.Max(0, visibleRows) : rowLimit).ToString());
            autoLabel.color = rowLimit == 0 ? new Color32(102, 227, 255, 255) : Color.white;
            vaultToggle.SetText(shadeVault ? Text.VAULT_ON : Text.VAULT_OFF);
            resourcesToggle.SetText(shadeResources ? Text.VAULT_ON : Text.VAULT_OFF);
        }

        protected override void OnCleanUp()
        {
            if (saveAfter > 0 && red != null)
                SaveShade();
            base.OnCleanUp();
        }
    }
}
