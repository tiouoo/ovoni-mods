using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Ovoni.Mods.FluidVault
{
    [HarmonyPatch(typeof(PinnedResourcesPanel), "OnSpawn")]
    internal static class VaultPanelPatch
    {
        private static void Postfix(PinnedResourcesPanel __instance)
        {
            Transform hud = __instance.transform.parent;
            if (hud.GetComponentInChildren<VaultPanel>(true) != null)
                return;

            // Share the HUD layout and the row template only. Never clone the resource screen or its listeners.
            GameObject root = new GameObject("OvoniVaultPanel", typeof(RectTransform));
            root.SetActive(false);
            root.transform.SetParent(hud, false);
            root.transform.SetSiblingIndex(__instance.transform.GetSiblingIndex() + 1);
            root.AddComponent<VaultPanel>().Initialize(__instance);
            root.SetActive(true);
        }
    }

    public sealed partial class VaultPanel : KScreen, IRender1000ms
    {
        private const float Width = 290f;
        private const float HeaderHeight = 24f;
        private const float TopMargin = 8f;
        private const float RowGap = 15f;
        internal const float RowHeight = 22f;
        private const float BottomClearance = 96f;
        private VaultScrollRect scroll;
        private RectTransform thumb;
        private Image vaultShade;
        private int visibleRows = -1;
        private readonly List<Row> rows = new List<Row>();
        private GameObject rowPrefab;
        private LayoutElement layout;
        private RectTransform content;
        private RectTransform viewport;
        private RectTransform arrow;
        private LocText title;
        private LocText filterLabel;
        private Filterable.ElementState filter;
        private int previousCount = -1;
        private bool expanded = true;

        internal void Initialize(PinnedResourcesPanel resources)
        {
            activateOnSpawn = true;
            rowPrefab = resources.linePrefab;
            RectTransform root = (RectTransform)transform;
            root.pivot = Vector2.one;
            root.sizeDelta = new Vector2(Width, HeaderHeight + TopMargin);
            layout = gameObject.AddComponent<LayoutElement>();
            layout.preferredWidth = Width;

            LocText label = resources.headerButton.GetComponentInChildren<LocText>(true);
            title = CreateButton("Header", label, 0, Width - 78f, Toggle);
            title.alignment = TMPro.TextAlignmentOptions.MidlineLeft;
            title.transform.parent.gameObject.AddOrGet<ToolTip>().toolTip = VaultStrings.BUILDINGS.VAULT_HINT;
            title.rectTransform.offsetMin = new Vector2(24f, 0f);
            arrow = CreateRect("Arrow", title.transform.parent, 0, 0, 24f, HeaderHeight);
            arrow.pivot = new Vector2(0.5f, 0.5f);
            arrow.anchoredPosition = new Vector2(12f, -12f);
            arrow.gameObject.AddComponent<Image>().sprite = Assets.GetSprite("dash_arrow_down");
            filterLabel = CreateButton("Filter", label, Width - 76f, 48f, ChangeFilter);
            FitLabel(filterLabel);
            filterLabel.SetText(VaultStrings.BUILDINGS.VAULT_ALL);
            filterLabel.transform.parent.gameObject.AddOrGet<ToolTip>().toolTip = VaultStrings.BUILDINGS.VAULT_FILTER;

            viewport = CreateRect("Viewport", root, 0, HeaderHeight + TopMargin + RowGap, Width, 0);
            viewport.gameObject.AddComponent<RectMask2D>();
            vaultShade = viewport.gameObject.AddComponent<Image>();
            content = CreateRect("Entries", viewport, 0, 0, Width, 0);
            scroll = viewport.gameObject.AddComponent<VaultScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.inertia = false;
            thumb = CreateRect("ScrollPosition", viewport, Width - 5f, 0, 3f, 0);
            var bar = thumb.gameObject.AddComponent<Image>();
            bar.color = new Color32(211, 221, 242, 200);
            bar.raycastTarget = false;
            scroll.onValueChanged.AddListener(_ => PositionThumb());
            InitializeSettings(resources, label);
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            Refresh();
        }

        private static RectTransform CreateRect(string name, Transform parent, float x, float y, float width, float height)
        {
            RectTransform rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        private LocText CreateButton(string name, LocText template, float x, float width, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform rect = CreateRect(name, transform, x, TopMargin, width, HeaderHeight);
            StyleButton(rect, onClick);
            return AddText(rect, template);
        }

        private static void StyleButton(RectTransform rect, UnityEngine.Events.UnityAction onClick)
        {
            Image background = rect.gameObject.AddComponent<Image>();
            background.sprite = Assets.GetSprite("web_rounded");
            background.type = Image.Type.Sliced;
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            ColorBlock colors = button.colors;
            colors.normalColor = colors.selectedColor = new Color32(62, 67, 87, 255);
            colors.highlightedColor = new Color32(117, 124, 156, 255);
            colors.pressedColor = new Color32(48, 52, 67, 255);
            button.colors = colors;
            button.onClick.AddListener(onClick);
        }

        private static LocText AddText(RectTransform rect, LocText template)
        {
            LocText text = Util.KInstantiateUI<LocText>(template.gameObject, rect.gameObject, true);
            text.key = string.Empty;
            text.raycastTarget = false;
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            text.alignment = TMPro.TextAlignmentOptions.Midline;
            return text;
        }

        private static void FitLabel(LocText text)
        {
            text.fontSizeMax = text.fontSize;
            text.fontSizeMin = 10;
            text.enableAutoSizing = true;
        }

        private void ChangeFilter()
        {
            if (filter == Filterable.ElementState.None)
            {
                filter = Filterable.ElementState.Gas;
                filterLabel.SetText(VaultStrings.BUILDINGS.VAULT_GAS);
            }
            else if (filter == Filterable.ElementState.Gas)
            {
                filter = Filterable.ElementState.Liquid;
                filterLabel.SetText(VaultStrings.BUILDINGS.VAULT_LIQUID);
            }
            else
            {
                filter = Filterable.ElementState.None;
                filterLabel.SetText(VaultStrings.BUILDINGS.VAULT_ALL);
            }
            content.anchoredPosition = Vector2.zero;
            Refresh();
        }

        private void Toggle()
        {
            expanded = !expanded;
            arrow.localRotation = Quaternion.Euler(0, 0, expanded ? 0 : 90);
            Refresh();
        }

        public void Render1000ms(float dt) => Refresh();

        private void Refresh()
        {
            VaultInventory inventory = SaveGame.Instance?.GetComponent<VaultInventory>();
            if (inventory == null)
                return;

            int count = 0;
            foreach (VaultEntry entry in inventory.GetEntries())
            {
                if (!entry.Matches(filter))
                    continue;
                if (expanded)
                {
                    // Activate before styling: LocText applies its default color when first awakened.
                    if (count == 0 && !viewport.gameObject.activeSelf)
                        viewport.gameObject.SetActive(true);
                    if (count == rows.Count)
                        rows.Add(new Row(rowPrefab, content, count));
                    rows[count].Show(entry);
                }
                count++;
            }
            if (count != previousCount)
            {
                previousCount = count;
                title.SetText($"{VaultStrings.BUILDINGS.VAULT_TITLE} ({count})");
                for (int i = count; i < rows.Count; i++)
                    rows[i].GameObject.SetActive(false);
                content.sizeDelta = new Vector2(Width, count * RowHeight);
                visibleRows = -1;
            }
            ResizeList();
        }

        private void LateUpdate()
        {
            // The panels above us can move without a resolution or inventory change.
            if (previousCount >= 0)
                ResizeList();
            if (settings != null && settings.gameObject.activeSelf)
                PositionSettings();
        }

        private void ResizeList()
        {
            if (previousCount < 0)
                return;
            float scale = Mathf.Max(0.001f, viewport.lossyScale.y);
            float space = viewport.position.y / scale - BottomClearance;
            int capacity = Mathf.Max(1, Mathf.FloorToInt(space / RowHeight));
            int limit = rowLimit == 0 ? capacity : Mathf.Min(rowLimit, capacity);
            int count = expanded ? Mathf.Min(previousCount, limit) : 0;
            if (count == visibleRows)
                return;
            visibleRows = count;
            if (rowLimit == 0 && settings.gameObject.activeSelf)
                rowsLabel.SetText(count.ToString());
            float height = count * RowHeight;
            viewport.gameObject.SetActive(count > 0);
            viewport.sizeDelta = new Vector2(Width, height);
            layout.preferredHeight = HeaderHeight + TopMargin + (height > 0 ? height + RowGap : 0f);
            ((RectTransform)transform).sizeDelta = new Vector2(Width, layout.preferredHeight);
            ConsumeMouseScroll = count > 0 && previousCount > count;
            thumb.gameObject.SetActive(ConsumeMouseScroll);
            if (count > 0)
            {
                float offset = Mathf.Clamp(content.anchoredPosition.y, 0, content.sizeDelta.y - height);
                content.anchoredPosition = new Vector2(0, offset);
                PositionThumb();
            }
        }

        private void PositionThumb()
        {
            if (!ConsumeMouseScroll)
                return;
            float height = viewport.sizeDelta.y;
            float length = Mathf.Max(8f, height * visibleRows / previousCount);
            float fraction = Mathf.Clamp01(content.anchoredPosition.y / (content.sizeDelta.y - height));
            thumb.sizeDelta = new Vector2(3, length);
            thumb.anchoredPosition = new Vector2(Width - 5f, -fraction * (height - length));
        }

        private sealed class Row
        {
            internal readonly GameObject GameObject;
            private readonly LocText name;
            private readonly LocText value;
            private readonly Image icon;
            private VaultEntry current;
            private float lastMass = -1f;

            internal Row(GameObject prefab, RectTransform parent, int index)
            {
                GameObject = Util.KInstantiateUI(prefab, parent.gameObject);
                RectTransform rect = (RectTransform)GameObject.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
                rect.sizeDelta = new Vector2(Width, RowHeight);
                rect.anchoredPosition = new Vector2(0, -index * RowHeight);
                GameObject.GetComponent<HorizontalLayoutGroup>().padding.left = 7;
                HierarchyReferences refs = GameObject.GetComponent<HierarchyReferences>();
                name = refs.GetReference<LocText>("NameLabel");
                value = refs.GetReference<LocText>("ValueLabel");
                value.rectTransform.offsetMax = new Vector2(-13f, value.rectTransform.offsetMax.y);
                icon = refs.GetReference<Image>("Icon");
                refs.GetReference<MultiToggle>("PinToggle").gameObject.SetActive(false);
                refs.GetReference<MultiToggle>("NotifyToggle").gameObject.SetActive(false);
                refs.GetReference<MultiToggle>("NewLabel").gameObject.SetActive(false);
                GameObject.GetComponent<MultiToggle>().enabled = false;
                GameObject.AddOrGet<Image>().color = Color.clear;
                VaultEntry.AttachTooltip(GameObject, () => current.Tooltip());
            }

            internal void Show(VaultEntry entry)
            {
                if (!GameObject.activeSelf)
                    GameObject.SetActive(true);
                if (current != entry)
                {
                    var sprite = Def.GetUISprite(entry.Element.tag);
                    icon.sprite = sprite.first;
                    icon.color = sprite.second;
                    name.SetText(entry.Name);
                    current = entry;
                }
                float mass = (float)entry.Mass;
                if (lastMass != mass)
                {
                    value.SetText(entry.Amount);
                    name.color = value.color = mass < 1f ? new Color32(168, 168, 168, 255) : new Color32(255, 176, 59, 255);
                    lastMass = mass;
                }
            }
        }
    }
}
