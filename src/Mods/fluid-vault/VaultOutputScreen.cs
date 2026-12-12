using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ovoni.Mods.FluidVault
{
    [HarmonyPatch(typeof(DetailsScreen), "OnPrefabInit")]
    internal static class VaultScreenPatch
    {
        private static void Postfix(DetailsScreen __instance, List<DetailsScreen.SideScreenRef> ___sideScreens)
        {
            const DetailsScreen.SidescreenTabTypes tab = DetailsScreen.SidescreenTabTypes.Config;
            var root = new GameObject("OvoniVaultOutput", typeof(RectTransform));
            root.SetActive(false);
            root.transform.SetParent(__instance.GetTabOfType(tab).bodyInstance.transform, false);
            var screen = root.AddComponent<VaultOutputScreen>();
            screen.ContentContainer = root;
            ___sideScreens.Add(new DetailsScreen.SideScreenRef
            {
                name = root.name,
                tab = tab,
                screenPrefab = screen,
                screenInstance = screen
            });
        }
    }

    public sealed class VaultOutputScreen : SideScreenContent, IRender1000ms
    {
        private const float Header = 42f;
        private const float RowHeight = 48f;
        private const int VisibleRows = 7;
        private readonly Dictionary<VaultEntry, Choice> rows = new Dictionary<VaultEntry, Choice>();
        // Retain the original saved selection and copy-settings support, without using FilterSideScreen.
        private Filterable output;
        private LayoutElement layout;
        private LocText template;
        private LocText current;
        private LocText empty;
        private Button clear;
        private RectTransform content;
        private KScrollRect scroll;
        private int previousCount = -1;

        public override bool IsValidForTarget(GameObject target) => target != null &&
            target.GetComponent<VaultPort>() != null && target.GetComponent<Filterable>() != null;

        public override string GetTitle() => output != null && output.filterElementState == Filterable.ElementState.Gas
            ? VaultStrings.BUILDINGS.VAULT_SELECT_GAS : VaultStrings.BUILDINGS.VAULT_SELECT_LIQUID;

        public override void SetTarget(GameObject target)
        {
            ClearTarget();
            output = target.GetComponent<Filterable>();
            output.onFilterChanged += Selected;
            foreach (var pair in rows)
                pair.Value.Root.SetActive(pair.Key.Matches(output.filterElementState));
            if (content != null)
            {
                scroll.StopMovement();
                content.anchoredPosition = Vector2.zero;
            }
        }

        public override void ClearTarget()
        {
            if (output != null)
                output.onFilterChanged -= Selected;
            output = null;
        }

        protected override void OnCleanUp()
        {
            ClearTarget();
            base.OnCleanUp();
        }

        protected override void OnShow(bool show)
        {
            if (show && output != null)
            {
                if (content == null)
                    Build();
                Refresh(true);
                Selected(output.SelectedTag);
            }
            base.OnShow(show);
        }

        public void Render1000ms(float dt)
        {
            if (isActiveAndEnabled && output != null && content != null)
                Refresh(false);
        }

        private void Select(Tag tag)
        {
            if (output != null && output.SelectedTag != tag)
                output.SelectedTag = tag;
        }

        private void Selected(Tag tag)
        {
            if (current == null)
                return;
            Element element = ElementLoader.GetElement(tag);
            clear.interactable = element != null;
            current.SetText(string.Format(VaultStrings.BUILDINGS.VAULT_CURRENT,
                element == null ? VaultStrings.BUILDINGS.VAULT_IDLE.ToString() : element.tag.ProperNameStripLink()));
            foreach (Choice row in rows.Values)
                row.Mark(tag);
        }

        private void Refresh(bool force)
        {
            int count = 0;
            foreach (VaultEntry entry in SaveGame.Instance.GetComponent<VaultInventory>().GetEntries(force))
            {
                if (!entry.Matches(output.filterElementState))
                    continue;
                // Keep the button bound to its element even when the sort order changes mid-click.
                if (!rows.TryGetValue(entry, out Choice row))
                {
                    if (!scroll.gameObject.activeSelf)
                        scroll.gameObject.SetActive(true);
                    row = new Choice(this, entry);
                    rows.Add(entry, row);
                }
                row.Show(count++);
            }
            if (previousCount == count)
                return;
            previousCount = count;
            empty.gameObject.SetActive(count == 0);
            scroll.gameObject.SetActive(count > 0);
            content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, count * RowHeight);
            float height = Mathf.Clamp(count, 1, VisibleRows) * RowHeight;
            scroll.viewport.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            layout.minHeight = layout.preferredHeight = Header + height + 4;
            ((RectTransform)transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, layout.preferredHeight);
        }

        private void Build()
        {
            template = PinnedResourcesPanel.Instance.headerButton.GetComponentInChildren<LocText>(true);
            layout = gameObject.AddOrGet<LayoutElement>();
            layout.preferredWidth = 280;
            ((RectTransform)transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, layout.preferredWidth);
            current = Label(transform, "Current", 10, 3, 85, 32);
            clear = MakeButton(Box(transform, "Stop", -78, 5, 6, 28, 1, 1));
            Label(clear.transform, "Label", 0, 0, 0, 28, TextAlignmentOptions.Midline).SetText(VaultStrings.BUILDINGS.VAULT_CLEAR);
            empty = Label(transform, "Empty", 0, Header, 0, RowHeight, TextAlignmentOptions.Midline);
            empty.SetText(VaultStrings.BUILDINGS.VAULT_EMPTY);
            clear.onClick.AddListener(() => Select(GameTags.Void));
            RectTransform view = Box(transform, "List", 4, Header, 4, 0);
            view.gameObject.AddComponent<RectMask2D>();
            view.gameObject.AddComponent<Image>().color = Color.clear;
            content = Box(view, "Choices", 0, 0, 0, 0);
            scroll = view.gameObject.AddComponent<KScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.viewport = view;
            scroll.content = content;
        }

        private static RectTransform Box(Transform parent, string name, float left, float top, float right,
            float height, float start = 0f, float end = 1f)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(start, 1);
            rect.anchorMax = new Vector2(end, 1);
            rect.pivot = Vector2.up;
            rect.offsetMin = new Vector2(left, -top - height);
            rect.offsetMax = new Vector2(-right, -top);
            return rect;
        }

        private LocText Label(Transform parent, string name, float left, float top, float right, float height,
            TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, float start = 0, float end = 1)
        {
            var rect = Box(parent, name, left, top, right, height, start, end);
            LocText text = Util.KInstantiateUI<LocText>(template.gameObject, rect.gameObject, true);
            text.key = string.Empty;
            text.alignment = align;
            text.raycastTarget = false;
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            text.enableAutoSizing = true;
            text.fontSizeMin = 10;
            text.fontSizeMax = 14;
            return text;
        }

        private static Button MakeButton(RectTransform rect)
        {
            Image background = rect.gameObject.AddComponent<Image>();
            background.sprite = Assets.GetSprite("web_rounded");
            background.type = Image.Type.Sliced;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            var colors = button.colors;
            colors.normalColor = colors.selectedColor = new Color32(66, 73, 94, 255);
            colors.highlightedColor = new Color32(104, 121, 150, 255);
            colors.pressedColor = new Color32(46, 58, 80, 255);
            colors.disabledColor = new Color32(54, 58, 72, 160);
            button.colors = colors;
            return button;
        }

        private sealed class Choice
        {
            internal readonly GameObject Root;
            private readonly LocText name, amount, stats;
            private readonly Image marker;
            private readonly VaultEntry entry;
            private readonly RectTransform row;

            internal Choice(VaultOutputScreen screen, VaultEntry entry)
            {
                this.entry = entry;
                row = Box(screen.content, "Choice", 0, 0, 0, RowHeight - 2);
                Root = row.gameObject;
                Button button = MakeButton(row);
                button.onClick.AddListener(() => screen.Select(entry.Element.tag));
                VaultEntry.AttachTooltip(Root, () => entry.Tooltip());
                marker = Box(row, "Selected", 0, 2, -4, 42, 0, 0).gameObject.AddComponent<Image>();
                marker.color = new Color32(109, 229, 187, 255);
                Image icon = Box(row, "Icon", 9, 11, -33, 24, 0, 0).gameObject.AddComponent<Image>();
                icon.preserveAspect = true;
                name = screen.Label(row, "Name", 39, 2, 0, 22, end: 0.62f);
                amount = screen.Label(row, "Mass", 0, 2, 9, 22, TextAlignmentOptions.MidlineRight, 0.62f);
                stats = screen.Label(row, "Details", 39, 23, 8, 20);
                stats.fontSizeMax = 12;
                var sprite = Def.GetUISprite(entry.Element.tag);
                icon.sprite = sprite.first;
                icon.color = sprite.second;
                name.SetText(entry.Name);
                Mark(screen.output.SelectedTag);
            }

            internal void Show(int index)
            {
                if (row.anchoredPosition.y != -index * RowHeight)
                    row.anchoredPosition = new Vector2(row.anchoredPosition.x, -index * RowHeight);
                if (amount.text != entry.Amount)
                    amount.SetText(entry.Amount);
                if (stats.text != entry.Stats)
                    stats.SetText(entry.Stats);
                amount.color = entry.Mass > 0 ? new Color32(255, 191, 91, 255) : Color.gray;
                stats.color = new Color32(201, 209, 224, 255);
            }

            internal void Mark(Tag selected)
            {
                bool active = entry.Element.tag == selected;
                marker.enabled = active;
                name.color = active ? marker.color : Color.white;
            }
        }
    }
}
