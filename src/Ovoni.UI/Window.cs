using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Ovoni.UI
{
    internal sealed partial class Widgets
    {
        // KModalScreen already supplies its own backdrop. Only plain KScreen dialogs need this.
        internal static T Dialog<T>(Transform parent, string name) where T : KScreen
        {
            // Deactivate can leave the old GameObject alive until the end of the frame.
            foreach (var screen in parent.GetComponentsInChildren<T>())
                if (screen.IsActive())
                    return null;
            var root = Stretch(parent, name);
            Paint(root, new Color32(0, 0, 0, 160));
            return root.gameObject.AddComponent<T>();
        }

        internal RectTransform Window(Transform parent, string name, string title, int width, int height,
            UnityAction close = null, int titleWidth = 0)
        {
            var panel = Box(parent, name, 0, 0, width, height);
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one * 0.5f;
            Round(Paint(panel, Ink), 8);
            Round(Paint(Box(panel, "Bar", 0, 0, width, HeaderHeight), Bar), 8);
            Round(Paint(Box(panel, "Accent", Margin, (HeaderHeight - 20) / 2, 4, 20), Accent), 2);
            int right = close == null ? Margin : CloseOffset + 4;
            if (titleWidth == 0)
                titleWidth = width - 2 * Margin - right;
            Label(panel, title, 2 * Margin, 0, titleWidth, HeaderHeight, 20, true);
            if (close != null)
                IconButton(panel, "Close", Glyph.Close, width - CloseOffset, close);
            if (height > 0)
                Fit(panel);
            return panel;
        }

        internal static void Fit(RectTransform panel)
        {
            var canvas = ((RectTransform)panel.parent).rect;
            float scale = Mathf.Min(1, Mathf.Min((canvas.width - 20) / panel.sizeDelta.x,
                (canvas.height - 20) / panel.sizeDelta.y));
            panel.localScale = Vector3.one * Mathf.Max(0, scale);
        }

        internal List<Image> Tabs(Transform panel, IReadOnlyList<string> captions, int available,
            System.Action<int> select)
        {
            const int gap = 6;
            int x = Margin;
            var tabs = new List<Image>();
            for (int i = 0; i < captions.Count; i++)
            {
                int index = i;
                var rect = Box(panel, "Tab" + i, x, TabTop, 0, TabHeight);
                var tab = AddButton(rect, captions[i], () => select(index), Inactive, 7);
                var label = tab.GetComponentInChildren<TextMeshProUGUI>(true);
                int preferred = Mathf.CeilToInt(label.GetPreferredValues(captions[i]).x) + 30;
                int width = Mathf.Min(Mathf.Max(58, preferred), available / captions.Count - gap);
                rect.sizeDelta = new Vector2(width, TabHeight);
                tabs.Add(tab);
                x += width + gap;
            }
            return tabs;
        }
    }
}
