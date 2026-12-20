using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KSerialization;
using UnityEngine;
using Text = Ovoni.Mods.NotificationControl.NotificationStrings.UI.OVONINOTIFICATIONCONTROL;

namespace Ovoni.Mods.NotificationControl
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class AlertRules : KMonoBehaviour
    {
        internal const string All = "*";
        internal const string Damage = "damage";
        [Serialize] private Dictionary<string, string> muted = new();

        private static readonly AccessTools.FieldRef<NotificationScreen, List<Notification>> Visible =
            AccessTools.FieldRefAccess<NotificationScreen, List<Notification>>("notifications");
        private static readonly AccessTools.FieldRef<NotificationScreen, List<Notification>> Queued =
            AccessTools.FieldRefAccess<NotificationScreen, List<Notification>>("pendingNotifications");
        private static readonly AccessTools.FieldRef<NotificationManager, List<Notification>> Active =
            AccessTools.FieldRefAccess<NotificationManager, List<Notification>>("notifications");
        private static readonly AccessTools.FieldRef<NotificationManager, List<Notification>> Pending =
            AccessTools.FieldRefAccess<NotificationManager, List<Notification>>("pendingNotifications");
        private static readonly AccessTools.FieldRef<BuildingHP, BuildingHP.SMInstance> Meter =
            AccessTools.FieldRefAccess<BuildingHP, BuildingHP.SMInstance>("smi");
        private static readonly AccessTools.FieldRef<StatusItemGroup, Vector3> Offset =
            AccessTools.FieldRefAccess<StatusItemGroup, Vector3>("offset");

        internal IReadOnlyDictionary<string, string> Records => muted;
        internal bool Blocks(string key) => muted.ContainsKey(All) || muted.ContainsKey(key);
        internal bool Blocks(StatusItem item) => muted.Count > 0 && Blocks(IconKey(item));
        internal bool Blocks(Notification n) => muted.Count > 0 && Blocks(NoticeKey(n));

        private static string IconKey(StatusItem item) => "icon:" + item.Id;

        private static string NoticeKey(Notification n)
        {
            if (n.tooltipData is StatusItem status)
                return "status:" + status.Id;
            if (!string.IsNullOrEmpty(n.customNotificationID))
                return "custom:" + n.customNotificationID;
            return "notice:" + (int)n.Type + ":" + n.titleText;
        }

        internal static AlertRules Owner(Notification n)
        {
            var source = n.Notifier != null ? n.Notifier.transform : n.clickFocus;
            return source != null ? source.GetComponent<AlertRules>() : null;
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            Subscribe((int)GameHashes.RefreshUserMenu, AddButtons);
            Subscribe((int)GameHashes.CopySettings, CopySettings);
            if (GetComponent<CreatureBrain>() != null)
            {
                Subscribe((int)GameHashes.LayEgg, Inherit);
                Subscribe((int)GameHashes.BabyToAdult, Inherit);
            }
        }

        private void Inherit(object data)
        {
            if (muted.Count > 0 && data is GameObject child && child.TryGetComponent<AlertRules>(out var rules))
                rules.CopyFrom(this);
        }

        private void CopySettings(object data)
        {
            if (data is GameObject source && source.TryGetComponent<AlertRules>(out var rules))
                CopyFrom(rules);
        }

        internal void CopyFrom(AlertRules source)
        {
            if (source.muted.Count != 0 || muted.Count != 0)
                Apply(new Dictionary<string, string>(source.muted));
        }

        private void AddButtons(object data)
        {
            var config = NotificationOptions.Instance;
            var menu = Game.Instance.userMenu;
            if (config.ShowManager)
                menu.AddButton(gameObject, new KIconButtonMenu.ButtonInfo("action_control", Text.MANAGE,
                    () => RuleDialog.Show(this), tooltipText: Text.MANAGE_TIP), 12f);
            if (config.ShowCurrent)
                menu.AddButton(gameObject, new KIconButtonMenu.ButtonInfo("action_building_disabled", Text.CURRENT,
                    MuteCurrent, tooltipText: Text.CURRENT_TIP, is_interactable: !muted.ContainsKey(All)), 13f);
            if (config.ShowAll)
                menu.AddButton(gameObject, new KIconButtonMenu.ButtonInfo("action_cancel", Text.ALL,
                    MuteAll, tooltipText: Text.ALL_TIP, is_interactable: !muted.ContainsKey(All)), 14f);
        }

        internal void MuteAll() => Apply(new Dictionary<string, string>(muted) { [All] = Text.EVERYTHING });

        internal void MuteCurrent()
        {
            if (muted.ContainsKey(All)) return;
            var next = new Dictionary<string, string>(muted);
            var group = GetComponent<KSelectable>().GetStatusItemGroup();
            foreach (var entry in group)
                if (entry.item.ShouldShowIcon() && !Blocks(entry.item))
                    next[IconKey(entry.item)] = string.Format(Text.ICON, entry.GetName());
            foreach (var n in Visible(NotificationScreen.Instance))
                if (Owner(n) == this)
                    next[NoticeKey(n)] = string.Format(Text.NOTICE, string.IsNullOrEmpty(n.titleText) ? Text.UNTYPED.ToString() : n.titleText);
            if (TryGetComponent<BuildingHP>(out var hp) && hp.NeedsRepairs)
                next[Damage] = Text.DAMAGE;
            Apply(next);
        }

        internal void Restore(string key)
        {
            var next = new Dictionary<string, string>(muted);
            if (key == null) next.Clear();
            else next.Remove(key);
            Apply(next);
        }

        // Keep the simulation's status handles intact. Only change what is drawn.
        private void Apply(Dictionary<string, string> next)
        {
            var previous = muted;
            muted = next;
            bool WasMuted(string key) => previous.ContainsKey(All) || previous.ContainsKey(key);
            var group = GetComponent<KSelectable>()?.GetStatusItemGroup();
            if (group != null)
            {
                foreach (var entry in group)
                {
                    var item = entry.item;
                    if (!item.ShouldShowIcon() || WasMuted(IconKey(item)) == Blocks(item)) continue;
                    if (Blocks(item)) Game.Instance.RemoveStatusItem(transform, item);
                    else Game.Instance.AddStatusItem(transform, item);
                }
                Game.Instance.SetStatusItemOffset(transform, Offset(group));
            }
            if (WasMuted(Damage) != Blocks(Damage) && TryGetComponent<BuildingHP>(out var hp) && hp.NeedsRepairs)
                Meter(hp)?.ShowProgressBar(!Blocks(Damage));

            RefreshAlerts(n => Owner(n) == this && WasMuted(NoticeKey(n)) != Blocks(n), Blocks);
        }

        internal static void RefreshGlobal(NotificationOptions previous, NotificationOptions current) =>
            RefreshAlerts(n => previous == null || previous.Hides(n) != current.Hides(n), current.Hides);

        private static void RefreshAlerts(System.Func<Notification, bool> changed, System.Func<Notification, bool> hidden)
        {
            var manager = NotificationManager.Instance;
            var screen = NotificationScreen.Instance;
            if (manager == null || screen == null) return;
            // Persistent notices stay in the manager until their owner clears them.
            // The HUD normally expires temporary notices, so clear those when hidden.
            foreach (var n in Active(manager).Concat(Pending(manager)).Where(changed).ToArray())
            {
                if (hidden(n))
                {
                    if (n.expires) n.Clear();
                    else if (Visible(screen).Contains(n)) screen.RemovePendingNotification(n);
                }
                else if (Active(manager).Contains(n) && !Visible(screen).Contains(n) && !Queued(screen).Contains(n))
                {
                    screen.AddNotification(n);
                }
            }
        }
    }
}
