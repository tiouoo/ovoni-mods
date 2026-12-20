using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Ovoni.Mods.DimensionalVault
{
    [HarmonyPatch(typeof(PinnedResourcesPanel), "OnSpawn")]
    internal static class VaultPanelPatch
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(PinnedResourcesPanel __instance)
        {
            Transform hud = __instance.transform.parent;
            if (hud.GetComponentInChildren<VaultPanel>(true) != null)
                return;

            // Share the HUD layout and the row template only. Never clone the resource screen or its listeners.
            GameObject root = new GameObject("OvoniDimensionalVaultPanel", typeof(RectTransform));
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
        private static float RowGap => VaultOptions.Instance.HeaderGap;
        internal static float RowHeight => VaultOptions.Instance.RowHeight;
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
            var details = CreateButton("Details", label, Width - 76f, 48f, () => VaultTerminal.Open());
            FitLabel(details);
            details.SetText(VaultStrings.BUILDINGS.DETAILS);
            VaultEntry.AttachTooltip(details.transform.parent.gameObject, () =>
                $"{VaultStrings.BUILDINGS.WINDOW}  ({Options.OptionsScreen.KeyName(VaultOptions.Instance.TerminalKey)})");

            viewport = CreateRect("Viewport", root, 0, HeaderHeight + TopMargin + RowGap, Width, 0);
            viewport.gameObject.AddComponent<RectMask2D>();
            vaultShade = viewport.gameObject.AddComponent<Image>();
            content = CreateRect("Entries", viewport, 0, 0, Width, 0);
            scroll = VaultScrollRect.Attach(viewport, content);
            thumb = CreateRect("ScrollPosition", viewport, Width - 5f, 0, 3f, 0);
            var bar = thumb.gameObject.AddComponent<Image>();
            bar.color = new Color32(211, 221, 242, 200);
            bar.raycastTarget = false;
            scroll.onValueChanged.AddListener(_ => PositionThumb());
            InitializeResources(resources);
            InitializeSettings(label);
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            Refresh();
        }

        public override void ScreenUpdate(bool topLevel)
        {
            if (!Input.GetKeyDown(VaultOptions.Instance.TerminalKey) ||
                Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) ||
                Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ||
                Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt))
                return;

            // KScreenManager counts hidden modal screens when computing topLevel.
            if (!topLevel)
            {
                var screens = Traverse.Create(KScreenManager.Instance).Field("screenStack").GetValue<List<KScreen>>();
                if (screens == null || screens.Exists(s => s != null && s.IsScreenActive() && s.IsModal()))
                    return;
            }
            var focus = UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject;
            if (focus != null && (focus.GetComponent<TMP_InputField>() != null || focus.GetComponent<InputField>() != null))
                return;
            VaultTerminal.Open();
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
            foreach (VaultEntry entry in inventory.Pinned())
            {
                if (expanded)
                {
                    // Activate before styling: LocText applies its default color when first awakened.
                    if (count == 0 && !viewport.gameObject.activeSelf)
                        viewport.gameObject.SetActive(true);
                    if (count == rows.Count)
                        rows.Add(new Row(this, rowPrefab, content, count));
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
            if (settings != VaultOptions.Instance)
                ApplySettings();
            ResizeResources();
            // The panels above us can move without a resolution or inventory change.
            if (previousCount >= 0)
                ResizeList();
        }

        private void ResizeList()
        {
            if (previousCount < 0)
                return;
            float scale = Mathf.Max(0.001f, viewport.lossyScale.y);
            float space = viewport.position.y / scale - BottomClearance;
            int capacity = Mathf.Max(1, Mathf.FloorToInt(space / RowHeight));
            int limit = settings.Rows == 0 ? capacity : Mathf.Min(settings.Rows, capacity);
            int count = expanded ? Mathf.Min(previousCount, limit) : 0;
            if (count == visibleRows)
                return;
            visibleRows = count;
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

        internal int Drag(int source, PointerEventData data)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(content, data.position,
                data.pressEventCamera, out var point) || source >= previousCount)
                return source;
            int target = Mathf.Clamp(Mathf.FloorToInt(-point.y / RowHeight), 0, previousCount - 1);
            if (target == source)
                return source;
            var inventory = SaveGame.Instance.GetComponent<VaultInventory>();
            inventory.MovePin(rows[source].current.Key, rows[target].current.Key);
            Refresh();
            float top = content.anchoredPosition.y;
            content.anchoredPosition = Vector2.up * Mathf.Clamp(top, (target + 1 - visibleRows) * RowHeight, target * RowHeight);
            return target;
        }

        private sealed class Row
        {
            internal readonly GameObject GameObject;
            private readonly LocText name;
            private readonly LocText value;
            private readonly Image icon;
            internal VaultEntry current;
            private float lastMass = -1f;

            internal Row(VaultPanel panel, GameObject prefab, RectTransform parent, int index)
            {
                GameObject = Util.KInstantiateUI(prefab, parent.gameObject);
                RectTransform rect = (RectTransform)GameObject.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
                GameObject.GetComponent<HorizontalLayoutGroup>().padding.left = 7;
                HierarchyReferences refs = GameObject.GetComponent<HierarchyReferences>();
                name = refs.GetReference<LocText>("NameLabel");
                value = refs.GetReference<LocText>("ValueLabel");
                // The vanilla text boxes auto-shrink to their original height. Use the full row
                // and give the amount its own column so long item names cannot cover it.
                PlaceLabel(name, 36, 166, TMPro.TextAlignmentOptions.MidlineLeft);
                PlaceLabel(value, 168, Width - 13, TMPro.TextAlignmentOptions.MidlineRight);
                icon = refs.GetReference<Image>("Icon");
                refs.GetReference<MultiToggle>("PinToggle").gameObject.SetActive(false);
                refs.GetReference<MultiToggle>("NotifyToggle").gameObject.SetActive(false);
                refs.GetReference<MultiToggle>("NewLabel").gameObject.SetActive(false);
                GameObject.GetComponent<MultiToggle>().enabled = false;
                GameObject.AddOrGet<Image>().color = Color.clear;
                GameObject.AddComponent<VaultPinDrag>().Bind(panel, index);
                GameObject.SetActive(true);
                Layout(index);
                VaultEntry.AttachTooltip(GameObject, () => current.Tooltip() + "\n" + VaultStrings.BUILDINGS.DRAG);
            }

            private void PlaceLabel(LocText label, float left, float right, TMPro.TextAlignmentOptions alignment)
            {
                var rect = label.rectTransform;
                rect.SetParent(GameObject.transform, false);
                label.gameObject.AddOrGet<LayoutElement>().ignoreLayout = true;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.up;
                rect.offsetMin = new Vector2(left, 0);
                rect.offsetMax = new Vector2(right, 0);
                label.margin = Vector4.zero;
                label.alignment = alignment;
            }

            internal void Layout(int index)
            {
                var rect = (RectTransform)GameObject.transform;
                rect.sizeDelta = new Vector2(Width, RowHeight);
                rect.anchoredPosition = new Vector2(0, -index * RowHeight);
                name.color = value.color = Color.white;
                name.enableAutoSizing = value.enableAutoSizing = true;
                name.fontSizeMax = value.fontSizeMax = VaultOptions.Instance.FontSize;
                name.fontSizeMin = value.fontSizeMin = 10;
                name.textWrappingMode = value.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                name.overflowMode = value.overflowMode = TMPro.TextOverflowModes.Ellipsis;
            }

            internal void Show(VaultEntry entry)
            {
                if (!GameObject.activeSelf)
                    GameObject.SetActive(true);
                if (current != entry)
                {
                    var sprite = Def.GetUISprite(entry.Tag);
                    icon.sprite = sprite.first;
                    icon.color = sprite.second;
                    name.SetText(entry.Name);
                    current = entry;
                    lastMass = -1;
                }
                float mass = (float)entry.Quantity;
                if (lastMass != mass)
                {
                    value.SetText(entry.Amount);
                    lastMass = mass;
                }
            }
        }
    }

    public sealed class VaultPinDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private VaultPanel panel;
        private int index;
        private int source;

        internal void Bind(VaultPanel owner, int position)
        {
            panel = owner;
            index = position;
        }

        public void OnBeginDrag(PointerEventData data) => source = index;
        public void OnDrag(PointerEventData data) => source = panel.Drag(source, data);
        public void OnEndDrag(PointerEventData data) => source = index;
    }
}
