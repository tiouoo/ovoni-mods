using System.Linq;
using Ovoni.Options;
using Ovoni.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Ovoni.UI.Widgets;
using Text = Ovoni.Mods.NotificationControl.NotificationStrings.UI.OVONINOTIFICATIONCONTROL;

namespace Ovoni.Mods.NotificationControl
{
    internal static class RuleDialog
    {
        private const int PageSize = 7, Width = 740, RowHeight = 50;
        private const int Footer = TabTop + PageSize * RowHeight + 8;

        internal static void Show(AlertRules rules)
        {
            var font = NotificationScreen.Instance.LabelPrefab.GetComponentInChildren<LocText>(true);
            var parent = GameScreenManager.Instance.ssOverlayCanvas.transform;
            string title = Text.MANAGE + " · " + rules.GetComponent<KSelectable>().GetName();
            var ui = new Widgets(font.font);
            var screen = Dialog<OptionsScreen>(parent, "OvoniDialog");
            if (screen == null)
                return;
            var panel = ui.Window(screen.transform, "Panel", title, Width, Footer + 36 + Margin, screen.Deactivate);
            int page = 0;
            var labels = new TextMeshProUGUI[PageSize];
            var buttons = new Button[PageSize];
            string[] keys = null;
            RectTransform reset = null, prev = null, next = null;
            TextMeshProUGUI count = null;
            for (int i = 0; i < PageSize; i++)
            {
                int index = i;
                int y = TabTop + RowHeight * i;
                labels[i] = ui.Label(panel, "", Margin, y, Width - 2 * Margin - 136, 36, 17, true);
                buttons[i] = ui.Button(panel, "Remove" + i, Text.RESTORE, Width - Margin - 120, y, 120, 36,
                    () => Remove(keys[page * PageSize + index])).GetComponent<Button>();
            }
            Paint(Box(panel, "Divider", Margin, Footer - 12, Width - 2 * Margin, 1), Slate);
            reset = ui.Button(panel, "Clear", Text.RESET, Margin, Footer, 140, 36, () => Remove(null));
            prev = ui.Button(panel, "Previous", Text.PREVIOUS, Width - Margin - 316, Footer, 106, 36, () => { page--; Refresh(); });
            count = ui.Label(panel, "", Width - Margin - 210, Footer, 104, 36, 16);
            next = ui.Button(panel, "Next", Text.NEXT, Width - Margin - 106, Footer, 106, 36, () => { page++; Refresh(); });

            void Remove(string key)
            {
                if (rules == null)
                {
                    screen.Deactivate();
                    return;
                }
                rules.Restore(key);
                Game.Instance.userMenu.Refresh(rules.gameObject);
                Refresh();
            }

            void Refresh()
            {
                if (rules == null)
                {
                    screen.Deactivate();
                    return;
                }
                keys = rules.Records.Keys.OrderBy(k => k != AlertRules.All).ThenBy(k => rules.Records[k]).ToArray();
                int last = Mathf.Max(0, (keys.Length - 1) / PageSize);
                page = Mathf.Clamp(page, 0, last);
                for (int i = 0; i < PageSize; i++)
                {
                    int index = page * PageSize + i;
                    buttons[i].gameObject.SetActive(index < keys.Length);
                    labels[i].text = index < keys.Length ? rules.Records[keys[index]] : "";
                }
                if (keys.Length == 0) labels[0].text = Text.EMPTY;
                count.text = last > 0 ? $"{page + 1} / {last + 1}" : "";
                prev.gameObject.SetActive(page > 0);
                next.gameObject.SetActive(page < last);
                reset.gameObject.SetActive(keys.Length > 0);
            }

            Refresh();
            screen.Activate();
        }
    }
}
