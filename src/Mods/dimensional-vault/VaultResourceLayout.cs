using UnityEngine;
using UnityEngine.UI;

namespace Ovoni.Mods.DimensionalVault
{
    public sealed partial class VaultPanel
    {
        private PinnedResourcesPanel resources;
        private RectTransform resourceRows, resourceViewport;
        private LayoutElement resourceLayout, measuredRows;
        private VerticalLayoutGroup resourceGroup;
        private Image resourceShade;
        private bool measureRows;

        private void InitializeResources(PinnedResourcesPanel panel)
        {
            resources = panel;
            resourceRows = (RectTransform)panel.rowContainer.transform;
            resourceGroup = resourceRows.GetComponent<VerticalLayoutGroup>();
            measuredRows = resourceRows.gameObject.AddComponent<LayoutElement>();

            // Keep Resources/EntryContainer intact. Favorite Resources looks up both by direct child name.
            var pinned = (RectTransform)panel.transform;
            resourceViewport = Ovoni.UI.Widgets.Box(pinned.parent, "OvoniResourceViewport", 0, 0, Width, 0);
            resourceViewport.pivot = Vector2.one;
            resourceViewport.SetSiblingIndex(pinned.GetSiblingIndex());
            resourceLayout = resourceViewport.gameObject.AddComponent<LayoutElement>();
            resourceLayout.preferredWidth = Width;
            resourceViewport.gameObject.AddComponent<RectMask2D>();
            pinned.SetParent(resourceViewport, false);
            pinned.anchorMin = pinned.anchorMax = pinned.pivot = Vector2.one;
            pinned.anchoredPosition = Vector2.zero;
            VaultScrollRect.Attach(resourceViewport, pinned);

            // QuickLayout counts every active child and places vanilla rows to the left of a
            // zero-width container. Draw behind it, spanning the width of the parent instead.
            // Ony's optional opaque background must stay underneath the adjustable shade.
            Transform background = resourceRows.Find("BG_BLUE");
            var shade = Ovoni.UI.Widgets.Box(background ?? resourceRows.parent, "OvoniResourceShade", 0, 0, 0, 0);
            shade.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            if (background == null)
                shade.SetSiblingIndex(resourceRows.GetSiblingIndex());
            shade.anchorMin = shade.pivot = Vector2.zero;
            shade.anchorMax = Vector2.right;
            resourceShade = shade.gameObject.AddComponent<Image>();
            resourceShade.raycastTarget = false;
        }

        private float MeasureRows()
        {
            // Both layouts order visible rows from top to bottom, including the footer buttons.
            for (int i = resourceRows.childCount - 1; i >= 0; i--)
            {
                var row = (RectTransform)resourceRows.GetChild(i);
                if (row.gameObject.activeSelf)
                    return Mathf.Max(0, row.pivot.y * row.rect.height - row.anchoredPosition.y);
            }
            return 0;
        }

        private void ResizeResources()
        {
            if (resources == null)
                return;

            bool open = resourceRows.gameObject.activeInHierarchy;
            bool useGroup = resourceGroup != null && resourceGroup.enabled && !measureRows;
            measuredRows.preferredHeight = open && !useGroup ? MeasureRows() : -1f;
            float height = open ? resourceRows.rect.height : 0f;
            resourceShade.rectTransform.sizeDelta = new Vector2(0, height);

            // Reserve the vault header and at least one entry, even with a very long pinned list.
            float top = resourceViewport.position.y / Mathf.Max(0.001f, resourceViewport.lossyScale.y);
            float reserve = BottomClearance + TopMargin + HeaderHeight;
            if (expanded && previousCount > 0)
                reserve += RowGap + RowHeight;
            float available = Mathf.Max(HeaderHeight + TopMargin + RowHeight, top - reserve);
            var pinned = (RectTransform)resources.transform;
            float fullHeight = resources.gameObject.activeSelf ? pinned.rect.height : 0;
            resourceLayout.preferredHeight = Mathf.Min(fullHeight, available);
            float overflow = Mathf.Max(0, fullHeight - available);
            resources.ConsumeMouseScroll = overflow > 0;
            float offset = pinned.anchoredPosition.y;
            if (offset < 0 || offset > overflow)
                pinned.anchoredPosition = new Vector2(0, Mathf.Clamp(offset, 0, overflow));
        }
    }
}
