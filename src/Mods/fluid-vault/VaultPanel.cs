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

    public sealed class VaultPanel : KMonoBehaviour, IRender1000ms
    {
        private const float Width = 290f;
        private const float HeaderHeight = 24f;
        private const float TopMargin = 8f;
        private const float RowGap = 15f;
        private const float RowHeight = 22f;
        private const int MaxRows = 8;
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
            rowPrefab = resources.linePrefab;
            RectTransform root = (RectTransform)transform;
            root.pivot = Vector2.one;
            root.sizeDelta = new Vector2(Width, HeaderHeight + TopMargin);
            layout = gameObject.AddComponent<LayoutElement>();
            layout.preferredWidth = Width;

            LocText label = resources.headerButton.GetComponentInChildren<LocText>(true);
            title = CreateButton("Header", label, 0, Width - 50f, Toggle);
            title.alignment = TMPro.TextAlignmentOptions.MidlineLeft;
            title.transform.parent.gameObject.AddOrGet<ToolTip>().toolTip = VaultStrings.BUILDINGS.VAULT_HINT;
            title.rectTransform.offsetMin = new Vector2(24f, 0f);
            arrow = CreateRect("Arrow", title.transform.parent, 0, 0, 24f, HeaderHeight);
            arrow.pivot = new Vector2(0.5f, 0.5f);
            arrow.anchoredPosition = new Vector2(12f, -12f);
            arrow.gameObject.AddComponent<Image>().sprite = Assets.GetSprite("dash_arrow_down");
            filterLabel = CreateButton("Filter", label, Width - 48f, 48f, ChangeFilter);
            filterLabel.SetText(VaultStrings.BUILDINGS.VAULT_ALL);
            filterLabel.transform.parent.gameObject.AddOrGet<ToolTip>().toolTip = VaultStrings.BUILDINGS.VAULT_FILTER;

            viewport = CreateRect("Viewport", root, 0, HeaderHeight + TopMargin + RowGap, Width, 0);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            content = CreateRect("Entries", viewport, 0, 0, Width, 0);
            KScrollRect scroll = viewport.gameObject.AddComponent<KScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.content = content;
            scroll.viewport = viewport;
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
            LocText text = Util.KInstantiateUI<LocText>(template.gameObject, rect.gameObject, true);
            text.key = string.Empty;
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            text.alignment = TMPro.TextAlignmentOptions.Midline;
            return text;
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
            previousCount = -1;
            Refresh();
        }

        public void Render1000ms(float dt) => Refresh();

        private void Refresh()
        {
            VaultInventory inventory = SaveGame.Instance?.GetComponent<VaultInventory>();
            if (inventory == null)
                return;

            int count = 0;
            foreach (KeyValuePair<int, FluidStock> pair in inventory.Stocks)
            {
                double mass = pair.Value.Mass;
                if (mass <= 0)
                    continue;
                Element element = ElementLoader.FindElementByHash((SimHashes)pair.Key);
                if (element == null || (filter == Filterable.ElementState.Gas && !element.IsGas) ||
                    (filter == Filterable.ElementState.Liquid && !element.IsLiquid))
                    continue;
                if (expanded)
                {
                    // Activate before styling: LocText applies its default color when first awakened.
                    if (count == 0 && !viewport.gameObject.activeSelf)
                        viewport.gameObject.SetActive(true);
                    if (count == rows.Count)
                        rows.Add(new Row(rowPrefab, content, count));
                    rows[count].Show(element, (float)mass);
                }
                count++;
            }
            if (count == previousCount)
                return;
            previousCount = count;
            title.SetText($"{VaultStrings.BUILDINGS.VAULT_TITLE} ({count})");
            for (int i = count; i < rows.Count; i++)
                rows[i].GameObject.SetActive(false);
            float height = expanded ? Mathf.Min(MaxRows, count) * RowHeight : 0f;
            if (height == 0f)
                viewport.gameObject.SetActive(false);
            viewport.sizeDelta = new Vector2(Width, height);
            content.sizeDelta = new Vector2(Width, count * RowHeight);
            layout.preferredHeight = HeaderHeight + TopMargin + (height > 0 ? height + RowGap : 0f);
            ((RectTransform)transform).sizeDelta = new Vector2(Width, layout.preferredHeight);
        }

        private sealed class Row
        {
            internal readonly GameObject GameObject;
            private readonly LocText name;
            private readonly LocText value;
            private readonly Image icon;
            private Element lastElement;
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
                GameObject.GetComponent<ToolTip>().enabled = false;
            }

            internal void Show(Element element, float mass)
            {
                if (!GameObject.activeSelf)
                    GameObject.SetActive(true);
                if (lastElement != element)
                {
                    var sprite = Def.GetUISprite(element.tag);
                    icon.sprite = sprite.first;
                    icon.color = sprite.second;
                    name.SetText(element.tag.ProperNameStripLink());
                    lastElement = element;
                }
                if (lastMass != mass)
                {
                    value.SetText(GameUtil.GetFormattedMass(mass));
                    name.color = value.color = mass < 1f ? new Color32(168, 168, 168, 255) : new Color32(255, 176, 59, 255);
                    lastMass = mass;
                }
            }
        }
    }
}
