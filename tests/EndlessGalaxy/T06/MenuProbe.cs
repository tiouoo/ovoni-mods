using System.Collections;
using System.IO;
using System.Linq;
using HarmonyLib;
using Ovoni.Mods.EndlessGalaxy;
using UnityEngine;
using static GalaxyProbe;
using static LayoutProbe;
using Text = Ovoni.Mods.EndlessGalaxy.EndlessGalaxyStrings.UI.OVONIENDLESSGALAXY;

internal static class MenuProbe
{
    private static int Pauses => ArchiveProbe.Pauses;
    private static PlanetCatalog Catalog => PlanetCatalog.Current;
    private static ClusterMapScreen Map => ClusterMapScreen.Instance;
    private static GameObject[] Buttons => Object.FindFirstObjectByType<UserMenuScreen>().buttonObjects;
    private static ConfirmDialogScreen[] Dialogs => Object.FindObjectsByType<ConfirmDialogScreen>(FindObjectsSortMode.None);

    internal static IEnumerator Run(WorldContainer world, string folder)
    {
        AccessProbe.DismissLoadNotice();
        yield return null;
        int pauses = Pauses;
        var home = ClusterManager.Instance.GetStartWorld();
        var record = Catalog.Find(world);
        var bytes = record.snapshot;
        var snapshot = PlanetSnapshot.Read(bytes, Catalog.Colony, record);
        var before = new ColonySnapshot();
        var select = AccessProbe.Select(world);
        while (select.MoveNext()) yield return null;
        // The leftmost cell is visible at the scroll limit, but cannot be centred in a wide viewport.
        var scroll = Traverse.Create(Map).Field<KScrollRect>("mapScrollRect").Value;
        scroll.StopMovement();
        scroll.horizontalNormalizedPosition = 0f;
        for (int i = 0; i < 10; i++) yield return null;
        var viewport = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
        var point = viewport.InverseTransformPoint(Map.GetClusterMapHexAtLocation(record.location).transform.position);
        Log($"Menu selected hex={point} viewport={viewport.rect}");
        Require(viewport.rect.Contains(point), "Selected asteroid outside viewport");
        CheckMenu(world, true);
        Capture(folder, "restore");
        yield return null;
        yield return null;
        var cancel = CheckCancel(world, home, folder);
        while (cancel.MoveNext()) yield return null;
        Require(record.snapshot == bytes && record.archived && Catalog.Pending == null && Pauses == pauses, "Cancelled transition");
        snapshot.Verify(world);
        before.Verify();
        WriteProbe.CheckSaving(0);

        var errors = CheckBlockers(world, folder);
        while (errors.MoveNext()) yield return null;
        errors = CheckDamaged(world, folder);
        while (errors.MoveNext()) yield return null;
        Require(record.snapshot == bytes && record.archived && Catalog.SaveError() == null && Pauses == pauses, "Rejection damaged archive");
        before.Verify();
        var restore = Change(world, false);
        while (restore.MoveNext()) yield return null;
        snapshot.Verify(world);
        Capture(folder, "archive");
        yield return null;
        yield return null;
        var archive = Change(world, true, folder);
        while (archive.MoveNext()) yield return null;
        var captured = PlanetSnapshot.Read(record.snapshot, Catalog.Colony, record);
        Require(Pauses == pauses && captured.Time == GameClock.Instance.GetTimeAsDouble(), "Unexpected pause or snapshot time");
        snapshot.Verify(world);
        captured.Verify(world);
        ManagementMenu.Instance.CloseAll();
        for (int i = 0; i < 4; i++) yield return null;
        var frozen = RegionProbe.Observe(world, true, 150);
        while (frozen.MoveNext()) yield return null;
        var save = FreezeProbe.SaveFrozen(world, folder);
        while (save.MoveNext()) yield return null;

        select = AccessProbe.Select(world);
        while (select.MoveNext()) yield return null;
        restore = Change(world, false, closeMap: true);
        while (restore.MoveNext()) yield return null;
        var change = SurfaceProbe.Switch(world);
        while (change.MoveNext()) yield return null;
        select = AccessProbe.Select(world);
        while (select.MoveNext()) yield return null;
        var prompt = Open(true);
        Click(prompt, "confirmButton");
        yield return null;
        yield return null;
        var blocked = Dialogs.Single();
        Require(Title(blocked) == Text.ARCHIVE_BLOCKED && Message(blocked).Contains(Text.CURRENT_VIEW) &&
            !record.archived && Catalog.Pending == null, "Current world accepted or missing reason");
        Click(blocked, "confirmButton");
        yield return null;
        ManagementMenu.Instance.CloseAll();
        change = SurfaceProbe.Switch(home);
        while (change.MoveNext()) yield return null;
        SurfaceProbe.Resume();
        select = AccessProbe.Select(world);
        while (select.MoveNext()) yield return null;
        Require(Pauses == 0, "Expected running map");
        archive = Change(world, true);
        while (archive.MoveNext()) yield return null;
        Require(Pauses == 0 && record.archived, "Running archive left a pause");
        ManagementMenu.Instance.CloseAll();
        var active = RegionProbe.Observe(world, true, 10);
        while (active.MoveNext()) yield return null;
        PlanetSnapshot.Read(record.snapshot, Catalog.Colony, record).Verify(world);
        WriteProbe.CheckSaving(0);
        Log("Menu current-world refusal and running archive verified");
    }

    private static IEnumerator CheckCancel(WorldContainer world, WorldContainer home, string folder)
    {
        int pauses = Pauses;
        var prompt = Open(false);
        for (int i = 0; i < 5; i++) yield return null;
        var layout = CheckText(prompt, folder, "restore-confirm", "Resume surface simulation, visits and deliveries?");
        while (layout.MoveNext()) yield return null;
        Click(prompt, "cancelButton");
        yield return null;
        Require(Dialogs.Length == 0 && Pauses == pauses && Catalog.Pending == null, "Cancel left modal or operation");
        Open(false);
        KScreenManager.Instance.OnKeyDown(new KButtonEvent(null, InputEventType.KeyDown, Action.Escape));
        yield return null;
        Require(Dialogs.Length == 0 && Pauses == pauses && Catalog.Pending == null && Map.IsScreenActive(), "Escape leaked to starmap");
        prompt = Open(false);
        Map.SelectHex(Map.GetClusterMapHexAtLocation(home.GetComponent<AsteroidGridEntity>().Location));
        yield return null;
        Require(RootMenu.Instance.selectedGO == home.gameObject && Buttons?.Any(IsAction) != true, "Home has archive button");
        Click(prompt, "confirmButton");
        for (int i = 0; i < 5; i++) yield return null;
        Require(Dialogs.Length == 0 && Catalog.Pending == null && Pauses == pauses && Catalog.IsFrozen(world), "Obsolete selection submitted");
        var select = AccessProbe.Select(world);
        while (select.MoveNext()) yield return null;
        CheckMenu(world, true);
        Log("Menu cancel, Escape, repeated click, stale selection and home verified");
    }

    private static IEnumerator CheckBlockers(WorldContainer world, string folder)
    {
        int pauses = Pauses;
        var markers = Enumerable.Range(0, 5).Select(_ => world.gameObject.AddComponent<UnknownArchiveComponent>()).ToArray();
        var prompt = Open(false);
        Click(prompt, "confirmButton");
        for (int i = 0; i < 5; i++) yield return null;
        var first = Dialogs.Single();
        Log($"Menu blockers {Title(first)} {Message(first)}");
        Require(Title(first) == Text.RESTORE_BLOCKED && Message(first).Contains(Text.UNKNOWN_COMPONENT) &&
            CountMarkers(first) == 4 && Pauses == pauses + 1, "Missing first page of blocked objects");
        Capture(folder, "blocked");
        yield return null;
        Click(first, "configurableButton");
        yield return null;
        yield return null;
        var last = Dialogs.Single();
        Require(CountMarkers(last) == 1 && !Field<GameObject>(last, "configurableButton").activeSelf && Pauses == pauses + 1,
            "Incorrect last page of blocked objects");
        Click(last, "confirmButton");
        foreach (var marker in markers)
        {
            Require(marker.Value == 37, "Blocker was changed");
            Object.Destroy(marker);
        }
        yield return null;
        Require(Dialogs.Length == 0 && Catalog.Pending == null && Pauses == pauses, "Rejected restore left modal or lock");
        Log("Menu blocker pages 4 + 1 verified");
    }

    private static int CountMarkers(ConfirmDialogScreen screen) =>
        Message(screen).Split('\n').Count(line => line.Contains(nameof(UnknownArchiveComponent)));

    private static IEnumerator CheckDamaged(WorldContainer world, string folder)
    {
        int pauses = Pauses;
        var record = Catalog.Find(world);
        byte[] valid = record.snapshot;
        byte[] damaged = (byte[])valid.Clone();
        damaged[damaged.Length / 2] ^= 1;
        try
        {
            record.snapshot = damaged;
            Click(Open(false), "confirmButton");
            var request = Catalog.Pending;
            Require(request != null && Pauses == pauses + 1, "Missing readback lock");
            while (request.IsPending) yield return null;
            for (int i = 0; i < 5; i++) yield return null;
            var error = Dialogs.Single();
            Require(!request.Succeeded && request.Blockers.Single().reason == ArchiveBlock.InvalidSnapshot &&
                Title(error) == Text.RESTORE_BLOCKED && Message(error).Contains(Text.BAD_SNAPSHOT) &&
                record.archived && record.snapshot == damaged && Pauses == pauses + 1, "Missing snapshot rejection");
            Capture(folder, "damaged");
            yield return null;
            Click(error, "confirmButton");
            yield return null;
            CheckMenu(world, true);
            Require(Dialogs.Length == 0 && Pauses == pauses, "Snapshot error leaked pause");
            WriteProbe.CheckSaving(0);
            Log("Menu damaged snapshot preserved and reason verified");
        }
        finally
        {
            record.snapshot = valid;
        }
    }

    internal static IEnumerator Change(WorldContainer world, bool archive, string folder = null, bool closeMap = false)
    {
        int pauses = Pauses;
        var prompt = Open(archive);
        if (folder != null)
        {
            for (int i = 0; i < 5; i++) yield return null;
            var layout = CheckText(prompt, folder, "archive-confirm",
                "Pause surface simulation, visits and deliveries?\nChoose Restore on the starmap to resume");
            while (layout.MoveNext()) yield return null;
        }
        var submit = Field<System.Action>(prompt, "confirmAction");
        Click(prompt, "confirmButton");
        var pending = Catalog.Pending;
        Require(pending != null && pending.Target == world && Pauses == pauses + 1, "Missing archive request");
        submit();
        var busy = Button(Text.CHECKING);
        Require(!busy.isInteractable, "Busy action enabled");
        busy.SignalClick(KKeyCode.Mouse0);
        Require(pending == Catalog.Pending && Pauses == pauses + 1, "Duplicate submission");
        WriteProbe.CheckSaving(1);
        if (closeMap) ManagementMenu.Instance.CloseAll();
        float deadline = Time.realtimeSinceStartup + 18f;
        while (pending.IsPending)
        {
            Require(Time.realtimeSinceStartup < deadline, "Menu request timed out");
            yield return null;
        }
        for (int i = 0; i < 4; i++) yield return null;
        Log($"Menu archive={archive} success={pending.Succeeded} pauses={pauses}->{Pauses} {string.Join(", ", pending.Blockers)}");
        Require(Dialogs.Length == 0 && Pauses == pauses && pending.Succeeded && Catalog.IsFrozen(world) == archive,
            "Wrong menu transition result");
        if (closeMap)
        {
            Require(!Map.IsScreenActive() && ClusterManager.Instance.activeWorld.IsStartWorld, "Request reopened starmap");
            AccessProbe.CheckRow(world, archive);
            Log("Menu closed during pending transition verified");
        }
        else CheckMenu(world, archive);
        WriteProbe.CheckSaving(0);
    }

    private static bool IsAction(GameObject button) => button.name == Text.ARCHIVE + "Button" ||
        button.name == Text.RESTORE + "Button" || button.name == Text.CHECKING + "Button";

    private static KButton Button(LocString label)
    {
        var button = Buttons.Single(IsAction);
        Require(button.name == label + "Button" && button.activeInHierarchy, $"Unexpected action {button.name}");
        return button.GetComponent<KButton>();
    }

    private static void CheckMenu(WorldContainer world, bool archived)
    {
        AccessProbe.CheckRow(world, archived);
        var button = Button(archived ? Text.RESTORE : Text.ARCHIVE);
        var label = button.GetComponentInChildren<LocText>();
        float width = label.rectTransform.rect.width;
        float needed = Mathf.Max(label.GetPreferredValues(archived ? "Restore" : "Archive").x,
            label.GetPreferredValues(archived ? "恢复星球" : "封存星球").x);
        Log($"Menu label={label.text} width={width} needed={needed} icon={button.fgImage?.sprite?.name}");
        Require(button.isInteractable && button.fgImage.gameObject.activeInHierarchy && width >= needed &&
            button.GetComponentInChildren<ToolTip>().GetMultiString(0) == (archived ? Text.RESTORE_TIP : Text.ARCHIVE_TIP), "Menu layout or tooltip");
        var side = Object.FindFirstObjectByType<ClusterGridWorldSideScreen>();
        Require(side != null && side.viewButton.isInteractable != archived, "Stale view button");
    }

    private static IEnumerator CheckText(ConfirmDialogScreen dialog, string folder, string image, string english)
    {
        var message = Field<LocText>(dialog, "popupMessage");
        string original = message.text;
        Require(!message.isTextOverflowing && message.rectTransform.rect.width > 0, "Confirmation text overflow");
        Capture(folder, image);
        yield return null;
        // Exercise the existing layout with the fallback copy, keeping the game's language setting intact.
        message.text = "OvoniEndlessGalaxy  (r=-11, q=0)\n\n" + english;
        for (int i = 0; i < 5; i++) yield return null;
        var area = message.rectTransform.rect;
        float height = message.GetPreferredValues(message.text, area.width, 1000f).y;
        Log($"Menu popup English sample area={area} needed height={height}");
        Require(!message.isTextOverflowing && height > 0 && height <= area.height + 1f && height < Screen.height / 2,
            "Unexpected English sample layout");
        Capture(folder, image + "-sample");
        yield return null;
        message.text = original;
        yield return null;
    }

    private static ConfirmDialogScreen Open(bool archive)
    {
        int pauses = Pauses;
        var label = archive ? Text.ARCHIVE : Text.RESTORE;
        var action = Button(label);
        action.SignalClick(KKeyCode.Mouse0);
        action.SignalClick(KKeyCode.Mouse0);
        var popup = Dialogs.Single();
        Log($"Menu confirmation {Title(popup)} pauses={pauses}->{Pauses} text={Message(popup)}");
        Require(Title(popup) == label && Message(popup).Contains("OvoniEndlessGalaxy") && Message(popup).Contains("r=-11, q=0") &&
            Message(popup).Contains(archive ? Text.ARCHIVE_PROMPT : Text.RESTORE_PROMPT) && Pauses == pauses + 1 &&
            Field<GameObject>(popup, "confirmButton").GetComponentInChildren<LocText>().text == label && Catalog.Pending == null,
            "Missing target, action or pause");
        return popup;
    }

    private static T Field<T>(ConfirmDialogScreen dialog, string name) => Traverse.Create(dialog).Field<T>(name).Value;
    private static string Title(ConfirmDialogScreen dialog) => Field<LocText>(dialog, "titleText").text;
    private static string Message(ConfirmDialogScreen dialog) => Field<LocText>(dialog, "popupMessage").text;

    private static void Click(ConfirmDialogScreen dialog, string field)
    {
        var button = Field<GameObject>(dialog, field).GetComponent<KButton>();
        Require(button.gameObject.activeInHierarchy && button.isInteractable, $"Unavailable {field}");
        button.SignalClick(KKeyCode.Mouse0);
    }

    private static void Capture(string folder, string name) => ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
}
