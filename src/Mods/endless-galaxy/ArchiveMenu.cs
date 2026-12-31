using System.Collections;
using System.Collections.Generic;
using System.Text;
using Ovoni.Common;
using Text = Ovoni.Mods.EndlessGalaxy.EndlessGalaxyStrings.UI.OVONIENDLESSGALAXY;

namespace Ovoni.Mods.EndlessGalaxy
{
    internal sealed partial class AsteroidVisit
    {
        private ConfirmDialogScreen dialog;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            Subscribe((int)GameHashes.RefreshUserMenu, AddArchiveButton);
        }

        private bool Selected()
        {
            var map = ClusterMapScreen.Instance;
            return this != null && world != null && Game.Instance != null && !Game.IsQuitting() &&
                map != null && map.IsScreenActive() && map.GetMode() == ClusterMapScreen.Mode.Default &&
                RootMenu.Instance != null && RootMenu.Instance.selectedGO == gameObject &&
                ClusterMapSelectTool.Instance != null && ClusterMapSelectTool.Instance.GetSelected() == GetComponent<KSelectable>();
        }

        private void AddArchiveButton(object data)
        {
            var catalog = PlanetCatalog.Current;
            if (catalog == null || !Selected()) return;
            bool archive = !catalog.IsFrozen(world);
            bool busy = catalog.Restoring || catalog.Pending?.Target == world;
            var label = busy ? Text.CHECKING : archive ? Text.ARCHIVE : Text.RESTORE;
            var tip = busy ? Text.CHECKING_TIP : archive ? Text.ARCHIVE_TIP : Text.RESTORE_TIP;
            Game.Instance.userMenu.AddButton(gameObject, new KIconButtonMenu.ButtonInfo("action_switch_toggle", label,
                () => Confirm(catalog, archive), tooltipText: tip, is_interactable: !busy));
        }

        private ConfirmDialogScreen OpenDialog()
        {
            var manager = GameScreenManager.Instance;
            dialog = (ConfirmDialogScreen)manager.StartScreen(ScreenPrefabs.Instance.ConfirmDialogScreen.gameObject,
                manager.ssOverlayCanvas.gameObject);
            return dialog;
        }

        private void Confirm(PlanetCatalog catalog, bool archive)
        {
            if (!Selected() || catalog == null || catalog != PlanetCatalog.Current || (dialog != null && dialog.IsScreenActive())) return;
            var entity = GetComponent<AsteroidGridEntity>();
            string name = string.Format(Text.TARGET, entity.Name, entity.Location.r, entity.Location.q);
            if (catalog.Restoring || catalog.Pending != null)
            {
                ShowBlockers(archive, name, new[] { (ArchiveBlock.Busy, "") });
                return;
            }
            var record = catalog.LoadError == null ? catalog.Find(world) : null;
            if (record == null || record.archived == archive)
            {
                ShowBlockers(archive, name, new[] { (record == null ? ArchiveBlock.InvalidBinding : ArchiveBlock.WrongState, "") });
                return;
            }

            var prompt = OpenDialog();
            prompt.PopupConfirmDialog(name + "\n\n" + (archive ? Text.ARCHIVE_PROMPT : Text.RESTORE_PROMPT), () =>
            {
                // The dialog closes before this callback. A second click must not submit the same request twice.
                if (!ReferenceEquals(dialog, prompt)) return;
                dialog = null;
                if (!Selected() || catalog == null || catalog != PlanetCatalog.Current) return;
                if (catalog.LoadError != null || catalog.Find(world) != record || record.archived == archive)
                {
                    RootMenu.Instance.Refresh();
                    ShowBlockers(archive, name, new[] { (ArchiveBlock.WrongState, "") });
                    return;
                }
                var request = new ArchiveRequest(world, archive);
                request.Start();
                StartCoroutine(ShowResult(request, archive, name));
            }, () => dialog = null, title_text: archive ? Text.ARCHIVE : Text.RESTORE,
                confirm_text: archive ? Text.ARCHIVE : Text.RESTORE);
        }

        private IEnumerator ShowResult(ArchiveRequest request, bool archive, string name)
        {
            if (request.IsPending)
            {
                RootMenu.Instance.Refresh();
                while (request.IsPending) yield return null;
            }
            if (!Selected()) yield break;
            RootMenu.Instance.Refresh();
            if (!request.Succeeded) ShowBlockers(archive, name, request.Blockers);
        }

        private void ShowBlockers(bool archive, string name, IReadOnlyList<(ArchiveBlock reason, string source)> reasons, int start = 0)
        {
            if (!Selected()) return;
            const int pageSize = 4;
            int end = System.Math.Min(start + pageSize, reasons.Count);
            var message = new StringBuilder(name).AppendLine();
            for (int i = start; i < end; i++)
            {
                var (reason, source) = reasons[i];
                message.AppendLine().Append(Reason(reason).ToString());
                if (reason == ArchiveBlock.InvalidBinding || reason == ArchiveBlock.InvalidSnapshot)
                {
                    if (!string.IsNullOrEmpty(source)) OvoniMod.Log.Warning($"{name} {reason} {source}");
                }
                else if (!string.IsNullOrEmpty(source) && reason != ArchiveBlock.Cancelled &&
                    (reason == ArchiveBlock.ChildWorld || !source.StartsWith("world=", System.StringComparison.Ordinal)))
                    message.Append("  ").Append(source);
            }
            System.Action more = null;
            if (end < reasons.Count) more = () => ShowBlockers(archive, name, reasons, end);
            OpenDialog().PopupConfirmDialog(message.ToString(), null, null, Text.MORE, more,
                title_text: archive ? Text.ARCHIVE_BLOCKED : Text.RESTORE_BLOCKED);
        }

        private static LocString Reason(ArchiveBlock reason) => reason switch
        {
            ArchiveBlock.MissingWorld or ArchiveBlock.WrongState => Text.CHANGED,
            ArchiveBlock.Home or ArchiveBlock.Interior or ArchiveBlock.Original => Text.INVALID_TARGET,
            ArchiveBlock.Current => Text.CURRENT_VIEW,
            ArchiveBlock.Resident => Text.CREW,
            ArchiveBlock.StoredResident => Text.STORED_CREW,
            ArchiveBlock.ChildWorld => Text.CHILD_WORLD,
            ArchiveBlock.Docked => Text.DOCKED,
            ArchiveBlock.Orbit => Text.ORBIT,
            ArchiveBlock.Destination => Text.DESTINATION,
            ArchiveBlock.ReturnRoute => Text.RETURN_ROUTE,
            ArchiveBlock.Inbound => Text.INBOUND,
            ArchiveBlock.LinkedPad => Text.LINKED_PAD,
            ArchiveBlock.UnresolvedRocket => Text.UNKNOWN_ROCKET,
            ArchiveBlock.Payload => Text.PAYLOAD,
            ArchiveBlock.DeliveryTarget => Text.DELIVERY,
            ArchiveBlock.TeleportLink => Text.TELEPORT,
            ArchiveBlock.WarpDevice => Text.WARP,
            ArchiveBlock.MoveOrder => Text.MOVE,
            ArchiveBlock.PendingChore => Text.TASK,
            ArchiveBlock.FetchOrder => Text.FETCH,
            ArchiveBlock.InvalidRoot => Text.BAD_ROOT,
            ArchiveBlock.InvalidSnapshot => Text.BAD_SNAPSHOT,
            ArchiveBlock.UnknownComponent => Text.UNKNOWN_COMPONENT,
            ArchiveBlock.UnknownMachine => Text.UNKNOWN_MACHINE,
            ArchiveBlock.ActiveSeason => Text.SEASON,
            ArchiveBlock.ActiveAlert => Text.ALERT,
            ArchiveBlock.UnsupportedObject => Text.OBJECT,
            ArchiveBlock.Busy => Text.BUSY,
            ArchiveBlock.Cancelled => Text.CANCELLED,
            _ => Text.BAD_DATA
        };
    }
}
