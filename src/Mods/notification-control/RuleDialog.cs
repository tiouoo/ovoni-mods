using System.Linq;
using Ovoni.Options;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Text = Ovoni.Mods.NotificationControl.NotificationStrings.UI.OVONINOTIFICATIONCONTROL;

namespace Ovoni.Mods.NotificationControl
{
    internal static class RuleDialog
    {
        private const int PageSize = 7;

        internal static void Show(AlertRules rules)
        {
            var font = NotificationScreen.Instance.LabelPrefab.GetComponentInChildren<LocText>(true);
            var parent = GameScreenManager.Instance.ssOverlayCanvas.transform;
            string title = Text.MANAGE + " · " + rules.GetComponent<KSelectable>().GetName();
            var screen = OptionsScreen.CreateDialog(parent, font, title, out var panel);
            int page = 0;
            var labels = new TextMeshProUGUI[PageSize];
            var buttons = new Button[PageSize];
            string[] keys = null;
            RectTransform reset = null, prev = null, next = null;
            TextMeshProUGUI count = null;
            for (int i = 0; i < PageSize; i++)
            {
                int index = i;
                int y = 72 + 50 * i;
                labels[i] = OptionsScreen.Label(panel, font, "", 24, y, 540, 17, TextAlignmentOptions.MidlineLeft);
                buttons[i] = OptionsScreen.ButtonAt(panel, font, "Remove" + i, Text.RESTORE, 596, y, 120,
                    () => Remove(keys[page * PageSize + index])).GetComponent<Button>();
            }
            reset = OptionsScreen.ButtonAt(panel, font, "Clear", Text.RESET, 24, 438, 140, () => Remove(null));
            prev = OptionsScreen.ButtonAt(panel, font, "Previous", Text.PREVIOUS, 194, 438, 106, () => { page--; Refresh(); });
            count = OptionsScreen.Label(panel, font, "", 300, 440, 104, 16);
            next = OptionsScreen.ButtonAt(panel, font, "Next", Text.NEXT, 404, 438, 106, () => { page++; Refresh(); });
            OptionsScreen.ButtonAt(panel, font, "Close", Text.CLOSE, 596, 438, 120, screen.Deactivate, true);
            OptionsScreen.Fit(panel, 496);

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
