using Ovoni.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Text = Ovoni.Mods.DimensionalVault.VaultStrings.BUILDINGS;

namespace Ovoni.Mods.DimensionalVault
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

    public sealed partial class VaultPanel
    {
        private VaultOptions settings;
        private void InitializeSettings(LocText template)
        {
            var gear = Widgets.Box(transform, "Settings", Width - 26f, TopMargin, 26, HeaderHeight);
            new Widgets(template.font).AddButton(gear, null, () => VaultOptions.Menu.Show(GameScreenManager.Instance.ssOverlayCanvas.transform,
                template, Text.VAULT_DISPLAY, categoryTabs: true), Widgets.Slate);
            gear.gameObject.AddComponent<ToolTip>().toolTip = Text.VAULT_DISPLAY;
            var icon = Widgets.Box(gear, "Gear", 4, 4, 18, 16).gameObject.AddComponent<Image>();
            icon.sprite = Assets.GetSprite("OverviewUI_pausemenu_icon");
            icon.raycastTarget = false;
            icon.preserveAspect = true;
            ApplySettings();
        }

        private void ApplySettings()
        {
            settings = VaultOptions.Instance;
            var shade = new Color(settings.Red / 100f, settings.Green / 100f, settings.Blue / 100f,
                settings.Opacity / 100f);
            vaultShade.color = settings.VaultShade ? shade : Color.clear;
            resourceShade.color = settings.ResourceShade ? shade : Color.clear;
            measureRows = settings.MeasureRows;
            viewport.anchoredPosition = Vector2.down * (HeaderHeight + TopMargin + RowGap);
            for (int i = 0; i < rows.Count; i++)
                rows[i].Layout(i);
            content.sizeDelta = new Vector2(Width, Mathf.Max(0, previousCount) * RowHeight);
            visibleRows = -1;
        }
    }
}
