using System.Collections.Generic;
using HarmonyLib;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Ovoni.Options;
using Ovoni.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Text = Ovoni.Mods.PiTweak.PiStrings.UI.OVONIPITWEAK;

namespace Ovoni.Mods.PiTweak
{
    public sealed partial class PiOptions : IToggleShortcuts
    {
        [JsonProperty("Shortcuts", ItemConverterType = typeof(StringEnumConverter), NullValueHandling = NullValueHandling.Ignore)]
        private readonly Dictionary<string, KeyCode> shortcuts = new();

        KeyCode IToggleShortcuts.Shortcut(string property) =>
            shortcuts.TryGetValue(property, out var key) ? key : KeyCode.None;

        void IToggleShortcuts.Bind(string property, KeyCode key)
        {
            if (key == KeyCode.None)
                shortcuts.Remove(property);
            else
                shortcuts[property] = key;
        }

        internal Dictionary<string, KeyCode> Bindings => shortcuts;

        internal bool Toggle(OptionsScreen.Entry entry, out bool enabled)
        {
            // Bindings are only edited in the options dialog's separate draft.
            var next = (PiOptions)MemberwiseClone();
            enabled = !(bool)entry.Property.GetValue(this);
            entry.Property.SetValue(next, enabled);
            return Save(next);
        }
    }

    [HarmonyPatch(typeof(Game), "OnSpawn")]
    internal static class ShortcutPatch
    {
        private static void Postfix(Game __instance) => __instance.gameObject.AddOrGet<PiShortcuts>();
    }

    public sealed class PiShortcuts : MonoBehaviour
    {
        private const int MaxNotices = 3;
        private const float HoldSeconds = 5f, FadeSeconds = 0.5f;
        private static readonly Dictionary<string, OptionsScreen.Entry> toggles = new();
        private readonly List<(CanvasGroup Group, float Start)> notices = new(MaxNotices);

        internal static void Register(IReadOnlyList<OptionsScreen.Entry> entries)
        {
            toggles.Clear();
            foreach (var entry in entries)
                if (entry.Property.PropertyType == typeof(bool))
                    toggles.Add(entry.Property.Name, entry);
        }

        private void Update()
        {
            if (notices.Count > 0)
                Fade();
            var settings = PiOptions.Instance;
            if (settings.Bindings.Count == 0 || !Input.anyKeyDown || Input.GetKey(KeyCode.LeftControl) ||
                Input.GetKey(KeyCode.RightControl) || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ||
                Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt))
                return;
            foreach (var binding in settings.Bindings)
            {
                if (binding.Value <= KeyCode.None || binding.Value > KeyCode.ScrollLock || binding.Value == KeyCode.Escape ||
                    !Input.GetKeyDown(binding.Value) || !toggles.TryGetValue(binding.Key, out var entry))
                    continue;
                if (Blocked())
                    return;
                var current = PiOptions.Instance;
                if (entry.EnabledWhen?.Invoke(current) == false || entry.Section?.VisibleWhen?.Invoke(current) == false)
                    continue;
                bool saved = current.Toggle(entry, out bool enabled);
                string title = entry.Live ? entry.Title : entry.Title.TrimEnd(' ', '*');
                string caption = string.Format(!saved ? Text.SAVE_FAILED : enabled ? Text.ENABLED : Text.DISABLED, title);
                if (saved && !entry.Live && !Equals(entry.Property.GetValue(PiOptions.Active), enabled))
                    caption += Text.RESTART;
                Show(caption, saved && enabled);
            }
        }

        private static bool Blocked()
        {
            if (GameScreenManager.Instance == null || PinnedResourcesPanel.Instance == null || KScreenManager.Instance == null)
                return true;
            var focus = UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject;
            if (focus != null && (focus.GetComponent<TMP_InputField>() != null || focus.GetComponent<InputField>() != null))
                return true;
            var stack = Traverse.Create(KScreenManager.Instance).Field("screenStack").GetValue<List<KScreen>>();
            return stack == null || stack.Exists(s => s != null && s.IsScreenActive() && s.IsModal());
        }

        private void Show(string caption, bool enabled)
        {
            if (notices.Count == MaxNotices)
                Remove(MaxNotices - 1);
            var canvas = GameScreenManager.Instance.ssOverlayCanvas.transform;
            var ui = new Widgets(PinnedResourcesPanel.Instance.headerButton.GetComponentInChildren<LocText>(true).font);
            var row = Widgets.Box(canvas, "PiShortcutNotice", 0, 0, 0, 36);
            row.anchorMin = row.anchorMax = row.pivot = new Vector2(0.5f, 1);
            var group = row.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = group.interactable = false;
            var background = Widgets.Paint(row, Widgets.Ink);
            background.raycastTarget = false;
            Widgets.Round(background, 7);
            var label = ui.Text(Widgets.Stretch(row, "Label", 16, 0, 16), caption, 17);
            label.color = enabled ? Widgets.Mint : Widgets.Gold;
            float width = Mathf.Ceil(label.GetPreferredValues(caption).x) + 36;
            row.sizeDelta = new Vector2(Mathf.Min(width, ((RectTransform)canvas).rect.width * 0.9f), 36);
            notices.Insert(0, (group, Time.unscaledTime));
            for (int i = 0; i < notices.Count; i++)
                ((RectTransform)notices[i].Group.transform).anchoredPosition = Vector2.down * (84 + 42 * i);
        }

        private void Fade()
        {
            float now = Time.unscaledTime;
            for (int i = notices.Count - 1; i >= 0; i--)
            {
                var (group, start) = notices[i];
                if (group == null)
                {
                    notices.RemoveAt(i);
                    continue;
                }
                float elapsed = now - start - HoldSeconds;
                if (elapsed <= 0)
                    continue;
                group.alpha = Mathf.Clamp01(1 - elapsed / FadeSeconds);
                if (elapsed >= FadeSeconds)
                    Remove(i);
            }
        }

        private void Remove(int index)
        {
            var group = notices[index].Group;
            notices.RemoveAt(index);
            if (group == null)
                return;
            group.gameObject.SetActive(false);
            Destroy(group.gameObject);
        }

        private void OnDisable()
        {
            while (notices.Count != 0)
                Remove(notices.Count - 1);
        }
    }
}
