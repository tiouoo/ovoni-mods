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
        internal IReadOnlyList<OptionsScreen.Entry> Entries => entries;
        private OptionsScreen.Section section;
        private bool restart, reload;

        public OvoniOptionsBuilder<T> Section(string title, Func<T, bool> visibleWhen = null)
        {
            if (entries.Count > 0 && section == null)
                throw new InvalidOperationException("Start the first section before adding options");
            section = new OptionsScreen.Section
            {
                Title = title,
                VisibleWhen = visibleWhen == null ? null : draft => visibleWhen((T)draft)
            };
            return this;
        }

        public OvoniOptionsBuilder<T> Add(string property, string title, string tooltip, string category = null,
            Func<T, bool> enabledWhen = null)
        {
            PropertyInfo member = typeof(T).GetProperty(property);
            var range = member?.GetCustomAttribute<OptionAttribute>();
            if (member == null || !member.CanRead || !member.CanWrite ||
                (member.PropertyType != typeof(bool) && member.PropertyType != typeof(KeyCode) &&
                    (member.PropertyType != typeof(int) || range == null)))
                throw new ArgumentException("Expected a writable boolean, KeyCode or integer [Option] property", nameof(property));

            entries.Add(new OptionsScreen.Entry
            {
                Property = member, Title = title, Tooltip = tooltip, Category = category, Section = section, Range = range,
                EnabledWhen = enabledWhen == null ? null : draft => enabledWhen((T)draft)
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
            OptionsScreen.ShowOptions<T>(parent, font, title, entries, categoryTabs,
                requiresRestart: restart, requiresReload: reload);
        }

        public void Register(UserMod2 mod, bool requiresRestart = false, bool categoryTabs = false,
            bool requiresReload = false, Func<string> disabledMessage = null, Func<string, bool> live = null)
        {
            if (entries.Count == 0)
                return;
            if (requiresRestart && live != null)
                foreach (var entry in entries)
                {
                    entry.Live = live(entry.Property.Name);
                    if (!entry.Live) entry.Title += " *";
                }
            restart = requiresRestart;
            reload = requiresReload;
            OptionsMenu.OwnerId = mod.mod.staticID;
            OptionsMenu.Pages[OptionsMenu.OwnerId] = (mod.mod.title, (parent, font, menu, pausePanel) =>
                OptionsScreen.ShowOptions<T>(parent, font, mod.mod.title, entries, categoryTabs,
                    menu, pausePanel, restart, reload, disabledMessage?.Invoke()));
        }
    }

    [HarmonyPatch(typeof(ModsScreen), "BuildDisplay")]
    internal static partial class OptionsMenu
    {
        internal static string OwnerId;

        // DisplayedMod is private. Its index refers to the full list, including hidden mods.
        private static readonly Type Row = AccessTools.Inner(typeof(ModsScreen), "DisplayedMod");
        private static readonly FieldInfo Index = AccessTools.Field(Row, "mod_index");
        private static readonly FieldInfo Rect = AccessTools.Field(Row, "rect_transform");

        private static void Postfix(ModsScreen __instance, IEnumerable ___displayedMods)
        {
            if (OwnerId == null || Index == null || Rect == null || !Pages.TryGetValue(OwnerId, out var page))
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
                OptionsScreen.AddButton(manage, title, () => page.Open(__instance.transform.parent, title, __instance, null));
                break;
            }
        }
    }
}
