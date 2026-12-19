using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using UnityEngine;

public sealed class SuitProbe : KMod.UserMod2
{
    private static string Folder;
    private static bool started;

    public override void OnLoad(Harmony harmony)
    {
        string marker = Path.Combine(path, "SuitProbe.run");
        if (!File.Exists(marker)) return;
        Folder = File.ReadAllText(marker).Trim();
        File.Delete(marker);
        if (string.IsNullOrEmpty(Folder) || !File.Exists(Path.Combine(Folder, "input.sav")))
            return;
        Log("Loaded");
        base.OnLoad(harmony);
    }

    private static void Log(string message) => File.AppendAllText(Path.Combine(Folder, "result.log"), message + "\n");

    [HarmonyPatch(typeof(MainMenu), "OnSpawn")]
    private static class Menu
    {
        private static void Postfix(MainMenu __instance)
        {
            if (started) return;
            started = true;
            __instance.StartCoroutine(Load());
        }
    }

    private static IEnumerator Load()
    {
        for (int i = 0; i < 45; i++) yield return null;
        Log("Loading copy");
        LoadScreen.DoLoad(Path.Combine(Folder, "input.sav"));
    }

    [HarmonyPatch(typeof(Game), "OnSpawn")]
    private static class Map
    {
        private static void Postfix(Game __instance)
        {
            __instance.OnSpawnComplete += () => __instance.StartCoroutine(Run());
        }
    }

    private static IEnumerator Run()
    {
        SpeedControlScreen.Instance.Pause(false);
        for (int i = 0; i < 30; i++) yield return null;
        var checks = CheckRules();
        while (true)
        {
            try
            {
                if (!checks.MoveNext())
                {
                    Log("PASS");
                    break;
                }
            }
            catch (Exception e)
            {
                Log(e.ToString());
                break;
            }
            yield return checks.Current;
        }
        App.Quit();
    }

    private static void Require(bool condition, string what)
    {
        if (!condition) throw new InvalidOperationException(what);
        Log(what);
    }

    private static FetchChore Fetch(SuitLocker dock) =>
        Traverse.Create(dock).Field("fetchChore").GetValue<FetchChore>();

    private static void CheckDelivery(SuitLocker dock, MinionIdentity dupe, bool manual)
    {
        var job = Fetch(dock);
        var rule = job.GetPreconditions().Single(p => p.condition.id == "IsAllowedByAutomation");
        var state = new ChoreConsumerState(dupe.GetComponent<ChoreConsumer>());
        var context = new Chore.Precondition.Context(job, state, false);
        Require(job.automatable == dock.GetComponent<Automatable>() &&
            rule.condition.fn(ref context, rule.data) == manual, "Manual delivery " + manual);
        state.hasSolidTransferArm = true;
        Require(rule.condition.fn(ref context, rule.data), "Sweeper delivery allowed");
    }

    private static SuitLocker PlacePair()
    {
        var dock = Assets.GetBuildingDef(SuitLockerConfig.ID);
        var marker = Assets.GetBuildingDef(SuitMarkerConfig.ID);
        for (int cell = Grid.WidthInCells * 10; cell < Grid.CellCount - Grid.WidthInCells * 10; cell++)
        {
            if (Grid.WorldIdx[cell] != ClusterManager.Instance.activeWorldId || Grid.Visible[cell] == 0 ||
                !Enumerable.Range(0, 4).All(y => !Grid.Solid[Grid.OffsetCell(cell, 0, y)] &&
                    !Grid.Solid[Grid.OffsetCell(cell, 1, y)]) ||
                Grid.Solid[Grid.OffsetCell(cell, -1, 3)] ||
                !Assets.GetBuildingDef(SolidTransferArmConfig.ID).IsValidPlaceLocation(null,
                    Grid.OffsetCell(cell, 0, 3), Orientation.Neutral, out _) ||
                !dock.IsValidPlaceLocation(null, cell, Orientation.Neutral, out _) ||
                !marker.IsValidPlaceLocation(null, cell + 1, Orientation.Neutral, out _)) continue;
            var go = dock.Build(cell, Orientation.Neutral, null, new[] { SimHashes.Copper.CreateTag() }, 295f, false);
            go.SetActive(true);
            var checkpoint = marker.Build(cell + 1, Orientation.Neutral, null, new[] { SimHashes.Copper.CreateTag() }, 295f, false);
            checkpoint.SetActive(true);
            return go.GetComponent<SuitLocker>();
        }
        throw new Exception("Need space for two docks with checkpoints");
    }

    private static void Copy(SuitLocker source, SuitLocker target)
    {
        Require(CopyBuildingSettings.ApplyCopy(target.GetComponent<KPrefabID>(), source.gameObject,
            source.GetComponent<KPrefabID>(), source.GetComponent<CopyBuildingSettings>()), "Copy settings");
    }

    private static void ReturnAt(SuitLocker dock, MinionIdentity dupe)
    {
        var marker = Grid.Objects[Grid.CellRight(Grid.PosToCell(dock)), (int)ObjectLayer.Building].GetComponent<SuitMarker>();
        var attached = new List<SuitLocker>();
        marker.GetAttachedLockers(attached);
        Require(attached.Count == 1 && attached[0] == dock, "Separate checkpoint at " + Grid.PosToCell(marker));
        var reactable = Traverse.Create(marker).Field("unequipReactable").GetValue<Reactable>();
        AccessTools.Field(typeof(Reactable), "reactor").SetValue(reactable, dupe.gameObject);
        AccessTools.Method(reactable.GetType(), "Run").Invoke(reactable, null);
        AccessTools.Field(typeof(Reactable), "reactor").SetValue(reactable, null);
    }

    private static GameObject Supply(SuitLocker dock)
    {
        var suit = Util.KInstantiate(Assets.GetPrefab(GameTags.AtmoSuit), dock.transform.position);
        suit.SetActive(true);
        dock.GetComponent<Storage>().Store(suit);
        return suit;
    }

    // Keep just the test arm powered between simulation ticks without building a grid.
    private static Operational testPower;

    [HarmonyPatch(typeof(Operational), nameof(Operational.SetFlag))]
    private static class TestPower
    {
        private static void Prefix(Operational __instance, ref bool value)
        {
            if (ReferenceEquals(__instance, testPower)) value = true;
        }
    }

    private static IEnumerator CheckSweeper(SuitLocker dock)
    {
        Require(Assets.IsTagSolidTransferArmConveyable(GameTags.AtmoSuit), "Suit is conveyable");
        var def = Assets.GetBuildingDef(SolidTransferArmConfig.ID);
        int origin = Grid.PosToCell(dock);
        int cell = Grid.OffsetCell(origin, 0, 3);
        var arm = def.Build(cell, Orientation.Neutral, null, new[] { SimHashes.Copper.CreateTag() }, 295f, false);
        arm.SetActive(true);
        var suit = Util.KInstantiate(Assets.GetPrefab(GameTags.AtmoSuit), Grid.CellToPosCCC(origin + 1, Grid.SceneLayer.Ore));
        suit.SetActive(true);
        yield return null;
        var op = arm.GetComponent<Operational>();
        testPower = op;
        foreach (var flag in op.Flags.Keys.ToList()) op.SetFlag(flag, true);
        var sweeper = arm.GetComponent<SolidTransferArm>();
        AccessTools.Method(typeof(SolidTransferArm), "AsyncUpdate").Invoke(sweeper, null);
        Require(sweeper.IsCellReachable(origin) && sweeper.IsCellReachable(origin + 1) && op.IsOperational,
            "Sweeper reaches dock and suit");
        var speed = SpeedControlScreen.Instance;
        speed.SetSpeed(0);
        float deadline = Time.realtimeSinceStartup + 15f;
        bool claimed = false;
        while (dock.GetStoredOutfit() == null && Time.realtimeSinceStartup < deadline)
        {
            if (speed.IsPaused) speed.Unpause(false);
            if (Fetch(dock)?.fetcher == arm) claimed = true;
            yield return null;
        }
        speed.Pause(false);
        Require(claimed, "Sweeper claimed the request");
        Require(dock.GetStoredOutfit() != null && Fetch(dock) == null, "Sweeper delivered loose suit");
    }

    private static IEnumerator CheckRules()
    {
        var dupe = Components.LiveMinionIdentities.Items.First(m => !m.GetEquipment().IsSlotOccupied(Db.Get().AssignableSlots.Suit));
        if (File.Exists(Path.Combine(Folder, "reload")))
        {
            var docks = Components.BuildingCompletes.Items.Where(x => x.Def.PrefabID == SuitLockerConfig.ID)
                .Select(x => x.GetComponent<SuitLocker>()).ToList();
            var waiting = docks.Single(d => d.GetComponent<Automatable>().GetAutomationOnly());
            Require(waiting.CanDropOffSuit() && Fetch(waiting) != null &&
                Traverse.Create(waiting.returnSuitWorkable).Field("urgentChore").GetValue<Chore>() != null,
                "Reloaded waiting dock accepts returns");
            CheckDelivery(waiting, dupe, false);
            Require(docks.Single(d => d != waiting).GetStoredOutfit() != null, "Reloaded other dock with suit");
            var delivery = CheckSweeper(waiting);
            while (delivery.MoveNext()) yield return delivery.Current;
            yield break;
        }

        foreach (string id in new[] { SuitLockerConfig.ID, JetSuitLockerConfig.ID, LeadSuitLockerConfig.ID, OxygenMaskLockerConfig.ID })
        {
            var def = Assets.GetBuildingDef(id);
            if (def != null)
                Require(!def.BuildingComplete.GetComponent<Automatable>().GetAutomationOnly(), id + " allows manual by default");
        }
        var a = PlacePair();
        var b = PlacePair();
        for (int i = 0; i < 10; i++) yield return null;
        Require(!a.CanDropOffSuit() && Fetch(a) == null, "Unconfigured dock unchanged");
        a.ConfigRequestSuit();
        CheckDelivery(a, dupe, true);
        SelectTool.Instance.Select(a.GetComponent<KSelectable>());
        for (int i = 0; i < 10; i++) yield return null;
        var panel = DetailsScreen.Instance.GetComponentInChildren<AutomatableSideScreen>();
        Require(panel != null && panel.allowManualToggle.isOn && panel.allowManualToggleCheckMark.enabled,
            STRINGS.UI.UISIDESCREENS.AUTOMATABLE_SIDE_SCREEN.ALLOWMANUALBUTTON);
        Fetch(a).fetcher = dupe.gameObject;
        var claimed = Fetch(a);
        panel.allowManualToggle.isOn = false;
        Require(!panel.allowManualToggleCheckMark.enabled && Fetch(a) != claimed, "Manual claim released");
        CheckDelivery(a, dupe, false);
        Require(!b.GetComponent<Automatable>().GetAutomationOnly(), "Independent settings");
        Copy(a, b);
        CheckDelivery(b, dupe, false);
        panel.allowManualToggle.isOn = true;
        Copy(a, b);
        CheckDelivery(b, dupe, true);
        SelectTool.Instance.Select(null);
        b.ConfigNoSuit();
        b.EquipTo(dupe.GetEquipment());
        Require(Fetch(b) == null && b.CanDropOffSuit(), "Cancelled request and empty equip");
        var outfit = Supply(a);
        yield return null;
        a.EquipTo(dupe.GetEquipment());
        yield return null;
        Require(a.CanDropOffSuit() && Fetch(a) != null && a.GetStoredOutfit() == null, "Equip requests replacement");
        b.ConfigRequestSuit();
        b.GetComponent<Automatable>().SetAutomationOnly(true);
        ReturnAt(b, dupe);
        yield return null;
        Require(b.GetStoredOutfit()?.gameObject == outfit && Fetch(b) == null && !b.CanDropOffSuit(),
            "Cross-exit return beats delivery, even with manual off");
        Require(!FetchManager.IsFetchablePickup(outfit.GetComponent<Pickupable>(), Fetch(a), a.GetComponent<Storage>()),
            "Other exit cannot fetch docked suit");
        b.DropSuit();
        Require(Fetch(b) == null, "Manual drop does not request a suit");
        b.GetComponent<Storage>().Store(outfit);
        yield return null;
        dupe = Components.LiveMinionIdentities.Items.First(m => m != dupe &&
            !m.GetEquipment().IsSlotOccupied(Db.Get().AssignableSlots.Suit));
        b.EquipTo(dupe.GetEquipment());
        yield return null;
        CheckDelivery(b, dupe, false);
        var replacement = Supply(a);
        yield return null;
        ReturnAt(a, dupe);
        yield return null;
        Require(a.GetStoredOutfit()?.gameObject == replacement && outfit.GetComponent<Pickupable>().storage == null &&
            !dupe.GetEquipment().IsSlotOccupied(Db.Get().AssignableSlots.Suit), "Full checkpoint drops suit");
        var entries = Traverse.Create(NotificationScreen.Instance).Field("entriesByMessage").GetValue<IDictionary>();
        Require(!entries.Contains((string)STRINGS.MISC.NOTIFICATIONS.SUIT_DROPPED.NAME), "No dock alert suppressed");
        var notifier = outfit.GetComponent<Notifier>();
        var alert = new Notification("SuitProbe", NotificationType.Neutral);
        notifier.Add(alert);
        Require(alert.Notifier == notifier, "Other alerts unaffected");
        notifier.Remove(alert);
        SaveLoader.Instance.Save(Path.Combine(Folder, "docks.sav"), false, false);
        yield return new WaitForSecondsRealtime(1f);
    }
}
