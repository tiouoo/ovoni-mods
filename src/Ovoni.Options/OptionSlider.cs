using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ovoni.Options
{
    // TMP can miss the parent ScrollRect when instantiated in a collapsed group.
    internal sealed class OptionInput : TMP_InputField
    {
        public override void OnScroll(PointerEventData e)
        {
            var scroll = GetComponentInParent<ScrollRect>();
            if (scroll != null) scroll.OnScroll(e);
            else base.OnScroll(e);
        }
    }

    public sealed class OptionSlider : Slider, IScrollHandler, IUpdateSelectedHandler
    {
        private TMP_InputField input;
        private OptionAttribute range;

        internal void Bind(TMP_InputField field, OptionAttribute limits)
        {
            input = field;
            range = limits;
            wholeNumbers = true;
            minValue = limits.Min;
            maxValue = limits.Max;
            onValueChanged.AddListener(number => field.text = Mathf.RoundToInt(number).ToString());
            field.onValueChanged.AddListener(text =>
            {
                // Keep partial input editable. Only the thumb is clamped while typing.
                if (int.TryParse(text, out int number))
                    SetValueWithoutNotify(number);
            });
        }

        internal static int NextValue(int number, int direction, int min, int max)
        {
            // About 1% of the value, capped by the span. Round to one significant digit
            // so a few ticks around 100000 move in even increments of 1000.
            long span = (long)max - min;
            long basis = Math.Min(Math.Abs((long)number), span);
            long unit = 1;
            while (basis >= unit * 1000)
                unit *= 10;
            long step = Math.Max(1, (basis + 50 * unit) / (100 * unit) * unit);
            return (int)Math.Max(min, Math.Min(max, number + direction * step));
        }

        private void Step(int direction)
        {
            if (!int.TryParse(input.text, out int number))
                number = Mathf.RoundToInt(value);
            number = Mathf.Clamp(number, range.Min, range.Max);
            input.text = NextValue(number, direction, range.Min, range.Max).ToString();
        }

        public void OnScroll(PointerEventData e)
        {
            var scroll = GetComponentInParent<ScrollRect>();
            if (scroll != null)
            {
                scroll.OnScroll(e);
                return;
            }
            if (!IsInteractable() || e.scrollDelta.y == 0)
                return;
            Select();
            Step(e.scrollDelta.y > 0 ? 1 : -1);
            e.Use();
        }

        public override void OnPointerDown(PointerEventData e)
        {
            base.OnPointerDown(e);
            if (e.button == PointerEventData.InputButton.Left)
                Select();
        }

        // ONI can suppress Unity navigation events. Consume the key before a second move is sent.
        public void OnUpdateSelected(BaseEventData e)
        {
            if (!IsInteractable()) return;
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.RightArrow))
                Step(1);
            else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.LeftArrow))
                Step(-1);
            else
                return;
            e.Use();
        }

        public override void OnMove(AxisEventData e)
        {
            if (!IsInteractable()) return;
            if (e.moveDir == MoveDirection.Up || e.moveDir == MoveDirection.Right)
                Step(1);
            else if (e.moveDir == MoveDirection.Down || e.moveDir == MoveDirection.Left)
                Step(-1);
            e.Use();
        }
    }
}
