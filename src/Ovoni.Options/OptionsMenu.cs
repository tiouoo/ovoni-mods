using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using static Ovoni.Common.OvoniLanguage;
using OpenPage = System.Action<UnityEngine.Transform, LocText, ModsScreen, UnityEngine.Transform>;

namespace Ovoni.Options
{
    internal static class OptionsMenu
    {
        internal static string OwnerId;
        internal static readonly string Caption = Current.Text("Ovoni Options", ("zh", "Ovoni 选项"));
        private const string LastPage = "Ovoni.Options.LastMod";

        // The shared sources are compiled into separate DLLs. Only framework and game
        // types can cross that boundary. The owner keeps its own entries and save logic.
        internal static readonly SortedDictionary<string, (string Title, OpenPage Open)> Pages = GetPages();

        private static SortedDictionary<string, (string, OpenPage)> GetPages()
        {
            const string key = "Ovoni.Options.Pages.v1";
            var domain = AppDomain.CurrentDomain;
            if (domain.GetData(key) is SortedDictionary<string, (string, OpenPage)> pages)
                return pages;

            pages = new SortedDictionary<string, (string, OpenPage)>(StringComparer.Ordinal);
            domain.SetData(key, pages);
            return pages;
        }

        // Only an explicit selection changes the preference. A mod row or gear
        // still opens its own page, even when another mod is the default.
        internal static void Select(string id)
        {
            if (KPlayerPrefs.GetString(LastPage) != id)
                KPlayerPrefs.SetString(LastPage, id);
        }

        internal static void Open(Transform parent, LocText font, Transform pausePanel = null)
        {
            if (Pages.Count == 0) return;
            string id = KPlayerPrefs.GetString(LastPage);
            if (string.IsNullOrEmpty(id) || !Pages.TryGetValue(id, out var page))
                page = Pages.First().Value;
            page.Open(parent, font, null, pausePanel);
        }
    }

    [HarmonyPatch(typeof(MainMenu), "OnSpawn")]
    internal static class MainMenuOptions
    {
        // Let other menu extensions finish first. Use the live Mods position and
        // instantiate the game's clean prefab so no other click handlers are copied.
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(MainMenu __instance, GameObject ___buttonParent, KButton ___buttonPrefab)
        {
            const string name = "OvoniOptions";
            if (OptionsMenu.Pages.Count == 0 || ___buttonParent == null || ___buttonPrefab == null ||
                ___buttonParent.transform.Find(name) != null)
                return;

            KButton anchor = null;
            LocText mods = null;
            foreach (Transform child in ___buttonParent.transform)
            {
                if (!child.TryGetComponent<KButton>(out var button)) continue;
                var label = button.GetComponentInChildren<LocText>();
                if (label == null) continue;
                if (label.text == OptionsMenu.Caption) return;
                if (label.text == STRINGS.UI.FRONTEND.MODS.TITLE.ToString())
                {
                    anchor = button;
                    mods = label;
                }
            }
            if (anchor == null || !anchor.TryGetComponent<KImage>(out var style)) return;

            var entry = Util.KInstantiateUI<KButton>(___buttonPrefab.gameObject, ___buttonParent, true);
            entry.name = name;
            var image = entry.GetComponent<KImage>();
            image.colorStyleSetting = style.colorStyleSetting;
            image.ApplyColorStyleSetting();
            var text = entry.GetComponentInChildren<LocText>();
            text.text = OptionsMenu.Caption;
            text.fontSize = mods.fontSize;
            entry.onClick += () => OptionsMenu.Open(__instance.transform.parent, text);
            entry.transform.SetSiblingIndex(anchor.transform.GetSiblingIndex() + 1);
        }
    }

    [HarmonyPatch(typeof(PauseScreen), "ConfigureButtonInfos")]
    internal static class PauseOptions
    {
        // RefreshButtons instantiates the same native prefab for every entry, including
        // ours. ConfigureButtonInfos runs again on show and after a successful save.
        // Install before older builds that always open the first registered page.
        [HarmonyPriority(Priority.First)]
        private static void Postfix(PauseScreen __instance, ref IList<KButtonMenu.ButtonInfo> ___buttons,
            LocText ___title, GameObject ___panelRoot)
        {
            if (OptionsMenu.Pages.Count == 0 || ___buttons.Any(b => b.text == OptionsMenu.Caption))
                return;

            var buttons = new List<KButtonMenu.ButtonInfo>(___buttons);
            int index = buttons.FindIndex(b => b.text == STRINGS.UI.FRONTEND.PAUSE_SCREEN.OPTIONS.ToString());
            if (index < 0)
                return;

            // panelRoot can be just the button column. Hide its whole layout, leaving
            // the PauseScreen background and pause state intact.
            var layout = ___panelRoot.transform;
            while (layout.parent != null && layout.parent != __instance.transform && layout != __instance.transform)
                layout = layout.parent;
            buttons.Insert(index + 1, new KButtonMenu.ButtonInfo(OptionsMenu.Caption, Action.NumActions, () =>
                OptionsMenu.Open(__instance.transform.parent, ___title, layout)));
            ___buttons = buttons;
        }
    }

    [HarmonyPatch(typeof(ModsScreen), "BuildDisplay")]
    internal static class ModListOptions
    {
        // DisplayedMod is private. Its index refers to the full list, including hidden mods.
        private static readonly Type Row = AccessTools.Inner(typeof(ModsScreen), "DisplayedMod");
        private static readonly FieldInfo Index = AccessTools.Field(Row, "mod_index");
        private static readonly FieldInfo Rect = AccessTools.Field(Row, "rect_transform");

        private static void Postfix(ModsScreen __instance, IEnumerable ___displayedMods)
        {
            string id = OptionsMenu.OwnerId;
            if (id == null || Index == null || Rect == null || !OptionsMenu.Pages.TryGetValue(id, out var page))
                return;

            var mods = Global.Instance.modManager.mods;
            foreach (object row in ___displayedMods)
            {
                int index = (int)Index.GetValue(row);
                if (index < 0 || index >= mods.Count || mods[index].staticID != id)
                    continue;

                var rect = (RectTransform)Rect.GetValue(row);
                var refs = rect.GetComponent<HierarchyReferences>();
                var manage = refs.GetReference<KButton>("ManageButton");
                var title = refs.GetReference<LocText>("Title");
                OptionsScreen.AddButton(manage, title, () => page.Open(__instance.transform.parent, title, __instance, null));
                break;
            }
        }
    }
}
