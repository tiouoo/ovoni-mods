// Adapted from the sidebar interactions in ONIMods PR #756. See LICENSE.txt.
using System.Collections.Generic;
using Ovoni.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Text = Ovoni.Mods.ResearchQueue.QueueStrings.UI.OVONIRESEARCHQUEUE;

namespace Ovoni.Mods.ResearchQueue
{
    internal sealed class QueueRow : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler,
        IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        internal int Index { get; private set; }
        internal Image Background { get; private set; }
        private QueuePanel panel;

        internal void Init(QueuePanel owner, int index, Image background)
        {
            panel = owner;
            Index = index;
            Background = background;
        }

        public void OnPointerClick(PointerEventData data)
        {
            if (!data.dragging && data.button == PointerEventData.InputButton.Left)
                panel.Zoom(Index);
        }

        public void OnPointerEnter(PointerEventData data)
        {
            if (!data.dragging)
                panel.Hover(this);
        }

        public void OnPointerExit(PointerEventData data) => panel.HideProgress(this);

        public void OnBeginDrag(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Left)
                panel.Begin(this, data);
        }

        public void OnDrag(PointerEventData data) => panel.Drag(this, data, false);
        public void OnEndDrag(PointerEventData data) => panel.Drag(this, data, true);
    }

    internal sealed partial class QueuePanel
    {
        private QueueRow source, hovered;
        private RectTransform line, ghost, popup;
        private PointerEventData pointer;
        private int slot;
        private readonly List<System.Action> progress = new List<System.Action>();

        internal void Zoom(int index) => screen.ZoomToTech(order[index].tech.Id);

        internal void Hover(QueueRow row)
        {
            if (source != null || hovered == row)
                return;
            HideProgress();
            hovered = row;
            var item = order[row.Index];
            var tech = item.tech;
            popup = Widgets.Strip(list, "QueueProgress", 0, 0);
            popup.anchorMin = popup.anchorMax = Vector2.one;
            Widgets.Round(Widgets.Paint(popup, Widgets.Menu), 7);
            popup.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            var canvas = popup.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 100;
            Label(Widgets.Strip(popup, "Title", 4, 30), tech.Name, 17).color = Widgets.Mint;

            float y = 36;
            var research = Research.Instance;
            foreach (var type in research.researchTypes.Types)
            {
                if (!tech.costsByResearchTypeID.TryGetValue(type.id, out float cost) || cost <= 0)
                    continue;
                var bar = Widgets.Strip(popup, type.id, y, 28);
                var icon = Widgets.Stretch(bar, "Icon", 12, 2, 280, 2).gameObject.AddComponent<Image>();
                icon.sprite = type.sprite;
                icon.preserveAspect = true;
                var track = Widgets.Stretch(bar, "Track", 44, 8, 94, 8);
                track.gameObject.AddComponent<Image>().color = Widgets.Slate;
                var fill = Widgets.Stretch(track, "Fill");
                fill.gameObject.AddComponent<Image>().color = type.color;
                var label = Label(Widgets.Stretch(bar, "Points", 224, 0, 6, 0), "", 15);
                float last = -1;
                progress.Add(() =>
                {
                    var inventory = research.UseGlobalPointInventory ? research.globalPointInventory : item.progressInventory;
                    inventory.PointsByTypeID.TryGetValue(type.id, out float have);
                    if (last == have)
                        return;
                    last = have;
                    fill.anchorMax = new Vector2(Mathf.Clamp01(have / cost), 1);
                    label.text = $"{have:0.##}/{cost:0.##}";
                });
                y += 28;
            }
            Label(Widgets.Strip(popup, "Hint", y, 34), Text.HINT, 14);
            popup.sizeDelta = new Vector2(316, y + 36);
            UpdateProgress();
        }

        private void UpdateProgress()
        {
            float top = list.InverseTransformPoint(hovered.transform.position).y - list.rect.yMax;
            popup.anchoredPosition = new Vector2(8, Mathf.Clamp(top, popup.rect.height - list.rect.height, 0));
            foreach (var update in progress)
                update();
        }

        internal void HideProgress(QueueRow row = null)
        {
            if (row != null && row != hovered)
                return;
            if (popup != null)
            {
                popup.gameObject.SetActive(false);
                Destroy(popup.gameObject);
                popup = null;
            }
            hovered = null;
            progress.Clear();
        }

        internal void Begin(QueueRow row, PointerEventData data)
        {
            CancelDrag();
            scroll.StopMovement();
            source = row;
            pointer = data;
            slot = -1;
            ghost = Widgets.Strip(list, "Dragging", 0, 36);
            Widgets.Round(Widgets.Paint(ghost, Widgets.Accent), 6);
            ghost.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            Label(ghost, order[row.Index].tech.Name, 17);
            line = Widgets.Strip(scroll.content, "Drop", 0, 3);
            var indicator = line.gameObject.AddComponent<Image>();
            indicator.color = Widgets.Mint;
            indicator.raycastTarget = false;
            Drag(row, data, false);
        }

        private void Update()
        {
            if (hovered != null)
                UpdateProgress();
            if (source == null)
                return;
            var view = scroll.viewport;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(view, pointer.position,
                pointer.pressEventCamera, out var point))
                return;
            float direction = point.y > view.rect.yMax - 32 ? 1 : point.y < view.rect.yMin + 32 ? -1 : 0;
            float overflow = scroll.content.rect.height - view.rect.height;
            if (direction != 0 && overflow > 0)
                scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition +
                    direction * 500 * Time.unscaledDeltaTime / overflow);
            Drag(source, pointer, false);
        }

        internal void Drag(QueueRow row, PointerEventData data, bool release)
        {
            if (row != source || data.pointerId != pointer.pointerId)
                return;
            var camera = data.pressEventCamera;
            var content = scroll.content;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(content, data.position, camera, out var point))
            {
                CancelDrag();
                return;
            }
            int next = 0;
            while (next < rows.Count)
            {
                var rect = rows[next].Background.rectTransform;
                if (point.y >= rect.anchoredPosition.y - rect.rect.height / 2)
                    break;
                next++;
            }
            if (release)
            {
                int from = row.Index;
                CancelDrag();
                if (RectTransformUtility.RectangleContainsScreenPoint(scroll.viewport, data.position, camera))
                    QueueOrder.Move(order, from, next);
                return;
            }

            ghost.anchoredPosition = new Vector2(0, Mathf.Clamp(point.y + content.anchoredPosition.y + 18,
                36 - list.rect.height, 0));
            if (slot == next)
                return;
            slot = next;
            float edge = slot == rows.Count ? -content.rect.height : rows[slot].Background.rectTransform.anchoredPosition.y;
            line.anchoredPosition = new Vector2(0, edge + 3);
            line.gameObject.SetActive(slot != row.Index && slot != row.Index + 1);
            var moving = QueueOrder.Moving(order, row.Index, slot);
            for (int i = 0; i < rows.Count; i++)
                rows[i].Background.color = moving.Contains(order[i].tech)
                    ? Widgets.Accent : i == 0 ? Widgets.Selected : Widgets.Slate;
        }

        private void CancelDrag()
        {
            HideProgress();
            if (source == null)
                return;
            source = null;
            pointer = null;
            Destroy(line.gameObject);
            Destroy(ghost.gameObject);
            for (int i = 0; i < rows.Count; i++)
                rows[i].Background.color = i == 0 ? Widgets.Selected : Widgets.Slate;
        }
    }
}
