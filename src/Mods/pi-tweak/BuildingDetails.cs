using System.Collections.Generic;
using HarmonyLib;
using Ovoni.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Ovoni.Mods.PiTweak
{
    // Preserve the game's own labels, hover targets and material controls.
    [HarmonyPatch]
    internal sealed class BuildingDetails : MonoBehaviour
    {
        private readonly List<(RectTransform Pane, int Index)> panes = new();
        private RectTransform source, column;
        private ProductInfoScreen owner;
        private int settle;
        private float lastLimit;
        private bool expanded;

        [HarmonyPostfix, HarmonyPatch(typeof(ProductInfoScreen), nameof(ProductInfoScreen.ConfigureScreen),
            typeof(BuildingDef), typeof(string))]
        private static void Configure(ProductInfoScreen __instance) => Refresh(__instance, true);

        [HarmonyPostfix, HarmonyPatch(typeof(ProductInfoScreen), nameof(ProductInfoScreen.ToggleExpandedInfo))]
        private static void Refresh(ProductInfoScreen __instance, bool state)
        {
            var layout = __instance.GetComponent<BuildingDetails>();
            if (layout == null && PiOptions.Active.SplitPanel)
                layout = __instance.gameObject.AddComponent<BuildingDetails>();
            if (layout == null) return;
            layout.owner = __instance;
            layout.Restore();
            layout.expanded = state;
            layout.settle = 2;
        }

        private void OnDisable() => Restore();

        private void Restore()
        {
            if (column == null) return;
            if (source != null)
                foreach (var item in panes)
                    if (item.Pane != null)
                    {
                        item.Pane.SetParent(source, false);
                        item.Pane.SetSiblingIndex(item.Index);
                    }
            panes.Clear();
            column.gameObject.SetActive(false);
            Destroy(column.gameObject);
            column = null;
        }

        private void LateUpdate()
        {
            if (owner == null || owner.BGPanel == null) return;
            if (!PiOptions.Active.SplitPanel || !expanded)
            {
                Restore();
                return;
            }
            var bg = owner.BGPanel;
            float scale = Mathf.Max(0.01f, bg.lossyScale.y);
            float limit = (Screen.height - bg.position.y) / scale - 120;
            if (Mathf.Abs(limit - lastLimit) > 1)
            {
                Restore();
                lastLimit = limit;
                settle = 2;
            }
            if (settle-- > 0 || column != null || limit < 200 || bg.rect.height <= limit ||
                bg.position.x + (2 * bg.rect.width + 8) * scale > Screen.width) return;
            source = (RectTransform)owner.ProductDescriptionPane.transform.parent;
            var effects = (RectTransform)owner.ProductEffectsPane.transform;
            foreach (var child in new[] { owner.ProductDescriptionPane, owner.ProductRequirementsPane.gameObject,
                owner.ProductEffectsPane.gameObject, owner.RoomConstrainsPanel?.gameObject, owner.ProductFlavourPane })
                if (child != null && child.transform.parent == source)
                    panes.Add(((RectTransform)child.transform, child.transform.GetSiblingIndex()));
            panes.Sort((a, b) => a.Index.CompareTo(b.Index));
            float other = 16;
            foreach (var item in panes)
                if (item.Pane != effects && item.Pane.gameObject.activeSelf) other += item.Pane.rect.height + 2;
            float width = bg.rect.width;
            float height = Mathf.Min(limit, other + effects.rect.height);
            column = Widgets.Box(bg, "PiDetails", width + 4, 0, width, height);
            column.anchorMin = column.anchorMax = column.pivot = Vector2.zero;
            Widgets.Round(Widgets.Paint(column, bg.GetComponent<Image>().color));
            var group = column.gameObject.AddComponent<VerticalLayoutGroup>();
            group.padding = new RectOffset(1, 1, 6, 6);
            group.spacing = 2;
            group.childForceExpandHeight = false;
            bool scrollAll = other > limit - 100;
            RectTransform target = scrollAll ? Scroll(column, height - 14) : column;
            foreach (var item in panes)
            {
                if (!scrollAll && item.Pane == effects && effects.rect.height > limit - other)
                    effects.SetParent(Scroll(column, limit - other), false);
                else item.Pane.SetParent(target, false);
            }
        }

        private RectTransform Scroll(RectTransform parent, float height)
        {
            var viewport = Widgets.Box(parent, "PiScroll", 0, 0, parent.rect.width - 2, height);
            viewport.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            viewport.gameObject.AddComponent<RectMask2D>();
            Widgets.Paint(viewport, Color.clear);
            var content = Widgets.Strip(viewport, "Content", 0, 0);
            content.gameObject.AddComponent<VerticalLayoutGroup>().childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.scrollSensitivity = 50;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            return content;
        }
    }
}
