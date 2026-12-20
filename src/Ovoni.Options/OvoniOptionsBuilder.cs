using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using KMod;
using UnityEngine;

namespace Ovoni.Options
{
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class OptionAttribute : Attribute
    {
        internal readonly int Min, Max;

        public OptionAttribute(int min, int max)
        {
            Min = min;
            Max = max;
        }
    }

    public sealed class OvoniOptionsBuilder<T> where T : OvoniOptions<T>, new()
    {
        private readonly List<OptionsScreen.Entry> entries = new();

        public OvoniOptionsBuilder<T> Add(string property, string title, string tooltip, string category = null)
        {
            PropertyInfo member = typeof(T).GetProperty(property);
            var range = member?.GetCustomAttribute<OptionAttribute>();
            if (member == null || !member.CanRead || !member.CanWrite ||
                (member.PropertyType != typeof(bool) && member.PropertyType != typeof(KeyCode) &&
                    (member.PropertyType != typeof(int) || range == null)))
                throw new ArgumentException("Expected a writable boolean, KeyCode or integer [Option] property", nameof(property));

            entries.Add(new OptionsScreen.Entry
            {
                Property = member, Title = title, Tooltip = tooltip, Category = category, Range = range
            });
            return this;
        }

        public OvoniOptionsBuilder<T> AddToggle(string property, string title, string category,
            (string Label, string Tooltip) whenFalse, (string Label, string Tooltip) whenTrue)
        {
            if (typeof(T).GetProperty(property)?.PropertyType != typeof(bool))
                throw new ArgumentException("Expected a boolean property", nameof(property));

            Add(property, title, whenFalse.Tooltip, category);
            var entry = entries[entries.Count - 1];
            entry.ToggleText = value => value ? whenTrue : whenFalse;
            return this;
        }

        public void Show(Transform parent, LocText font, string title, bool categoryTabs = false)
        {
            OptionsScreen.ShowOptions<T>(parent, font, title, entries, categoryTabs);
        }

        public void Register(UserMod2 mod, bool requiresRestart = false, bool categoryTabs = false)
        {
            // Each mod compiles its own copy of this shared project.
            OptionsMenu.OwnerId = mod.mod.staticID;
            OptionsMenu.Open = (screen, font) =>
                OptionsScreen.ShowOptions<T>(screen.transform.parent, font, mod.mod.title, entries, categoryTabs,
                    requiresRestart ? screen : null);
        }
    }

    [HarmonyPatch(typeof(ModsScreen), "BuildDisplay")]
    internal static class OptionsMenu
    {
        internal static string OwnerId;
        internal static Action<ModsScreen, LocText> Open;

        // DisplayedMod is private. Its index refers to the full list, including hidden mods.
        private static readonly Type Row = AccessTools.Inner(typeof(ModsScreen), "DisplayedMod");
        private static readonly FieldInfo Index = AccessTools.Field(Row, "mod_index");
        private static readonly FieldInfo Rect = AccessTools.Field(Row, "rect_transform");

        private static void Postfix(ModsScreen __instance, IEnumerable ___displayedMods)
        {
            if (Open == null || Index == null || Rect == null)
                return;

            var mods = Global.Instance.modManager.mods;
            foreach (object row in ___displayedMods)
            {
                int index = (int)Index.GetValue(row);
                if (index < 0 || index >= mods.Count || mods[index].staticID != OwnerId)
                    continue;

                var rect = (RectTransform)Rect.GetValue(row);
                var refs = rect.GetComponent<HierarchyReferences>();
                var manage = refs.GetReference<KButton>("ManageButton");
                var title = refs.GetReference<LocText>("Title");
                OptionsScreen.AddButton(manage, title, () => Open(__instance, title));
                break;
            }
        }
    }
}
