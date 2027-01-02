using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json;
using Ovoni.Options;
using Ovoni.Mods.DimensionalVault;
using TMPro;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class VaultProbe : KMod.UserMod2
{
    private static string folder;
    private static bool started;
    private static KeyCode pressedKey;
    private static bool englishTabs;

    [HarmonyPatch]
    private static class TabLabels
    {
        private static System.Reflection.MethodBase TargetMethod() =>
            AccessTools.Method(typeof(VaultTerminal).Assembly.GetType("Ovoni.UI.Widgets"), "Tabs");

        private static void Prefix(ref IReadOnlyList<string> captions)
        {
            if (englishTabs)
                captions = captions.Count == 8 ?
                    new[] { "All", "Power", "Solid", "Liquid", "Gas", "Radbolts", "Pinned", "In stock" } :
                    new[] { "All", "Power", "Solid", "Liquid", "Gas", "Pinned", "In stock" };
        }
    }

    // Supply a single key to the mod only. The game still drives its normal screen stack.
    [HarmonyPatch]
    private static class Shortcut
    {
        private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(VaultPanel), nameof(VaultPanel.ScreenUpdate));
            yield return AccessTools.Method(typeof(OptionsScreen), nameof(OptionsScreen.ScreenUpdate));
        }

        private static bool AnyKeyDown() => pressedKey != KeyCode.None;
        private static bool KeyDown(KeyCode key) => pressedKey == key;

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) =>
            instructions.MethodReplacer(AccessTools.PropertyGetter(typeof(Input), nameof(Input.anyKeyDown)),
                AccessTools.Method(typeof(Shortcut), nameof(AnyKeyDown)))
                .MethodReplacer(AccessTools.Method(typeof(Input), nameof(Input.GetKeyDown), new[] { typeof(KeyCode) }),
                    AccessTools.Method(typeof(Shortcut), nameof(KeyDown)));
    }

    public override void OnLoad(Harmony harmony)
    {
        string marker = Path.Combine(path, "VaultProbe.run");
        if (!File.Exists(marker)) return;
        folder = File.ReadAllText(marker).Trim();
        File.Delete(marker);
        if (!File.Exists(Path.Combine(folder, "input.sav"))) return;
        Log("Loaded");
        base.OnLoad(harmony);
        if (File.Exists(Path.Combine(folder, "profile")))
            InstallTimers(harmony);
    }

    private static void Log(string line) => File.AppendAllText(Path.Combine(folder, "result.log"), line + "\n");

    private static void Require(bool condition, string step)
    {
        if (!condition) throw new InvalidOperationException(step);
        Log(step);
    }

    // A transient empty Steam subscription list during an automated launch can
    // otherwise remove installed assets between DLL loading and map spawn.
    [HarmonyPatch(typeof(KMod.Manager), nameof(KMod.Manager.Unsubscribe))]
    private static class KeepTestInstallation
    {
        private static bool Prefix() => false;
    }

    [HarmonyPatch(typeof(MainMenu), "OnSpawn")]
    private static class Menu
    {
        private static void Postfix(MainMenu __instance)
        {
            if (started) return;
            started = true;
            __instance.StartCoroutine(Load());
        }

        private static IEnumerator Load()
        {
            for (int i = 0; i < 45; i++) yield return null;
            if (File.Exists(Path.Combine(folder, "profile")) || File.Exists(Path.Combine(folder, "solid-supply")))
            {
                LoadScreen.DoLoad(Path.Combine(folder, "input.sav"));
                yield break;
            }
            var menu = UnityEngine.Object.FindFirstObjectByType<MainMenu>();
            var mods = Util.KInstantiateUI<ModsScreen>(ScreenPrefabs.Instance.modsMenu.gameObject, menu.transform.parent.gameObject);
            for (int i = 0; i < 15; i++) yield return null;
            try
            {
                var rows = Traverse.Create(mods).Field("displayedMods").GetValue<IEnumerable>();
                var row = rows.Cast<object>().Single(r => Global.Instance.modManager.mods[Traverse.Create(r)
                    .Field("mod_index").GetValue<int>()].staticID == "OvoniDimensionalVault");
                Traverse.Create(row).Field("rect_transform").GetValue<RectTransform>().GetComponentsInChildren<Button>(true)
                    .Single(b => b.name == "OvoniOptions").onClick.Invoke();
                var panel = mods.transform.parent.Find("OvoniDialog/Panel");
                Require(((RectTransform)panel.Find("Bar")).rect.height == 42 && panel.Find("Close") == null &&
                    panel.Find("Cancel") != null && ((RectTransform)panel.Find("Tab0")).rect.height == 29 &&
                    ((RectTransform)panel.Find("Page0/WindowWidth/Value")).rect.height == 30,
                    "Compact options with footer cancel only");
                Require(panel.Find("Page0/WindowWidth") != null && panel.Find("Page3/VaultShade") != null &&
                    panel.Find("Page0/TerminalKey/Bind") != null,
                    "Mod menu display options");
                Require(JsonConvert.DeserializeObject<VaultOptions>("{\"Dimmer\":0}").Dimmer == 63 &&
                    JsonConvert.DeserializeObject<VaultOptions>("{\"Dimmer\":38}").Dimmer == 38, "Legacy dimmer migration");
                Press(panel, "Reset");
                Press(panel, "Save");
            }
            catch (Exception e) { Log(e.ToString()); App.Quit(); yield break; }
            yield return null;
            LoadScreen.DoLoad(Path.Combine(folder, "input.sav"));
        }
    }

    [HarmonyPatch(typeof(Game), "OnSpawn")]
    private static class Map
    {
        private static void Postfix(Game __instance)
        {
            __instance.OnSpawnComplete += () => __instance.StartCoroutine(CheckMap());
        }
    }

    private static IEnumerator CheckMap()
    {
        SpeedControlScreen.Instance.Pause(false);
        yield return new WaitForSecondsRealtime(2f);
        var checks = CheckMapAndLayout();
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

    private static GameObject Build(string id, bool reservePower = false, int avoidCell = -1, int minRange = 0, Navigator reachableBy = null)
    {
        BuildingDef def = Assets.GetBuildingDef(id);
        int origin = Grid.PosToCell(Components.LiveMinionIdentities.Items.First().gameObject);
        foreach (int cell in Enumerable.Range(0, Grid.CellCount).Where(c => Grid.Visible[c] > 0 && Grid.WorldIdx[c] ==
            ClusterManager.Instance.activeWorldId).OrderBy(c => Math.Abs(Grid.CellColumn(c) - Grid.CellColumn(origin)) + Math.Abs(Grid.CellRow(c) - Grid.CellRow(origin))))
        {
            bool power = reservePower || id == PowerInConfig.ID || id == PowerOutConfig.ID;
            if (minRange > 0 && Grid.GetCellRange(origin, cell) < minRange) continue;
            if (reachableBy != null && !reachableBy.CanReach(cell)) continue;
            // Planter boxes can be built underwater, but Mealwood drowns after delivery.
            if (id == PlanterBoxConfig.ID && (!MinionGroupProber.Get().IsReachable(cell) ||
                !Grid.Element[cell].IsGas || !Grid.Element[Grid.CellAbove(cell)].IsGas ||
                !Grid.Element[Grid.CellAbove(Grid.CellAbove(cell))].IsGas)) continue;
            if (def.BuildingComplete.GetComponent<VaultSolidPort>() != null &&
                !MinionGroupProber.Get().IsReachable(cell)) continue;
            if (Math.Abs(cell - avoidCell) <= 1 ||
                power && Grid.Objects[cell, (int)ObjectLayer.WireConnectors] != null) continue;
            if (id == PowerOutConfig.ID && Components.BuildingCompletes.Items.Any(b => b.Def.PrefabID == PowerInConfig.ID &&
                Math.Abs(Grid.PosToCell(b) - cell) == 1)) continue;
            if (Grid.WorldIdx[cell] != ClusterManager.Instance.activeWorldId || Grid.Visible[cell] == 0 ||
                power && (Grid.Objects[cell, (int)ObjectLayer.Wire] != null ||
                Grid.Objects[Grid.CellLeft(cell), (int)ObjectLayer.Wire] != null ||
                Grid.Objects[Grid.CellRight(cell), (int)ObjectLayer.Wire] != null) || Grid.Solid[cell] || Grid.Solid[Grid.CellAbove(cell)] || !Grid.Solid[Grid.CellBelow(cell)] || !def.IsValidPlaceLocation(null, cell, Orientation.Neutral, out _)) continue;
            var go = def.Build(cell, Orientation.Neutral, null, new List<Tag> { SimHashes.Copper.CreateTag() }, 295f, false);
            go.SetActive(true);
            Log($"Built {id} at {cell}");
            return go;
        }
        throw new Exception("No space for " + id);
    }

    private static GameObject Spawn(string id, float units, float temperature)
    {
        var item = Util.KInstantiate(Assets.GetPrefab(id), Components.LiveMinionIdentities.Items.First().transform.position);
        item.GetComponent<PrimaryElement>().Units = units;
        item.GetComponent<PrimaryElement>().Temperature = temperature;
        item.GetComponent<Pickupable>().prevent_absorb_until_stored = true;
        item.SetActive(true);
        return item;
    }

    private static Transform Terminal() => GameScreenManager.Instance.ssOverlayCanvas.transform
        .Find("DimensionalVaultTerminal/Window");
    private static void Press(Transform parent, string path) => parent.Find(path).GetComponent<Button>().onClick.Invoke();
    private static Traverse DefaultNetwork(VaultInventory vault) => Traverse.Create(Traverse.Create(vault).Field("Default").GetValue());

    private static List<string> Pins(VaultInventory vault) => DefaultNetwork(vault).Field("Pins").GetValue<List<string>>();
    private static void Open(GameObject target) => AccessTools.Method(typeof(VaultTerminal), "Open").Invoke(null, new object[] { target });
    private static void Configure(VaultSolidPort port, Tag tag, float amount, bool repeat = false) =>
        Traverse.Create(port).Method("Configure", tag, true, amount, repeat).GetValue();
    private static Pickupable Stage(VaultSolidPort port, Pickupable item, float units) =>
        Traverse.Create(port).Method("Stage", item, units).GetValue<Pickupable>();

    private static float Shared(VaultSolidPort port, Tag id) =>
        Traverse.Create(SaveGame.Instance.GetComponent<VaultInventory>())
            .Method("SharedAmount", port.GetMyWorld(), id, false).GetValue<float>();
    private static Traverse Rule(VaultSolidPort port, Tag tag) => Traverse.Create(
        Traverse.Create(port).Method("Rule", tag).GetValue());

    private static string[] VisibleKeys() =>
        Traverse.Create(Terminal().parent.GetComponent<VaultTerminal>()).Field("visible").GetValue<IEnumerable>()
            .Cast<object>().Select(e => Traverse.Create(e).Field("Key").GetValue<string>()).ToArray();

    private static void CheckManualSupply(VaultSolidPort port, FetchChore order = null, Pickupable stock = null)
    {
        var mode = port.GetComponent<Automatable>();
        Require(mode != null && !mode.GetAutomationOnly() && port.GetComponent<VaultStorage>().automatable == mode,
            "Manual supply enabled by default on " + port.PrefabID());
        var dupe = Components.LiveMinionIdentities.Items.First();
        int carrier = dupe.GetComponent<KPrefabID>().InstanceID;
        bool reachable = stock != null && stock.CouldBePickedUpByTransferArm(carrier);
        foreach (bool manual in new[] { true, false, true })
        {
            mode.SetAutomationOnly(!manual);
            if (order != null)
            {
                var rule = order.GetPreconditions().Single(p => p.condition.id == "IsAllowedByAutomation");
                var state = new ChoreConsumerState(dupe.GetComponent<ChoreConsumer>());
                var context = new Chore.Precondition.Context(order, state, false);
                Require(order.automatable == mode && rule.condition.fn(ref context, rule.data) == manual,
                    "Manual delivery " + manual);
                state.hasSolidTransferArm = true;
                Require(rule.condition.fn(ref context, rule.data), "Sweeper delivery stays enabled");
            }
            if (stock != null)
            {
                Require(stock.storage == port.GetComponent<VaultStorage>() &&
                    stock.CouldBePickedUpByMinion(carrier) == manual &&
                    stock.CouldBePickedUpByTransferArm(carrier) == reachable,
                    "Manual pickup " + manual + " preserves staged stock and sweeper access");
                var candidates = new FetchManager.FetchablesByPrefabId(stock.PrefabID());
                candidates.finalPickups.Add(new FetchManager.Pickup { pickupable = stock });
                var assembly = typeof(VaultStorage).Assembly;
                var filter = assembly.GetType("Ovoni.Mods.DimensionalVault.VaultPickupGroups+SeparateCandidates");
                AccessTools.Method(filter, "Postfix").Invoke(null, new object[] { candidates });
                Require(candidates.finalPickups.Count == (manual ? 1 : 0), "Manual root pickup " + manual);

                var grouped = assembly.GetType("Ovoni.Mods.DimensionalVault.VaultGroupedPickup");
                var state = new ChoreConsumerState(dupe.GetComponent<ChoreConsumer>());
                foreach (bool arm in new[] { false, true })
                {
                    state.hasSolidTransferArm = arm;
                    var context = new Chore.Precondition.Context { consumerState = state };
                    var stacks = new List<Pickupable> { stock };
                    AccessTools.Method(grouped, "Prefix").Invoke(null, new object[] { context, stacks });
                    Require(stacks.Count == (manual || arm ? 1 : 0), $"Grouped pickup manual={manual} arm={arm}");
                }
            }
        }
    }

    private static Pickupable RequestContainer(VaultInventory inventory, VaultSolidPort source,
        VaultSolidPort target, Tag tag, float amount)
    {
        var output = source.GetComponent<Storage>();
        var dupe = Components.LiveMinionIdentities.Items.Select(m => m.GetComponent<ChoreConsumer>())
            .First(c => c.GetNavigationCost(output, out _));
        var chore = new FetchChore(Db.Get().ChoreTypes.FetchCritical, target.GetComponent<Storage>(), amount,
            new HashSet<Tag> { tag }, FetchChore.MatchCriteria.MatchID, Tag.Invalid);
        try
        {
            Traverse.Create(inventory).Method("BeginSearch").GetValue();
            var args = new object[] { new Chore.Precondition.Context(chore, dupe.consumerState, false), 0, false };
            int before = output.Count;
            bool found = (bool)AccessTools.Method(typeof(VaultInventory), "FindStock").Invoke(inventory, args);
            Require(found && output.Count == before, "Search leaves shared inventory in place " + tag);
            var request = ((Chore.Precondition.Context)args[0]).data;
            var item = Traverse.Create(request).Method("Dispatch", chore, dupe.consumerState).GetValue<Pickupable>();
            Require(item != null && item.storage == output && output.Count == before + 1, "Dispatch one container " + tag);
            return item;
        }
        finally { chore.Cancel("Vault probe"); }
    }

    private static void CheckFluidSupply(VaultSolidPort withdraw, Tag tag)
    {
        var world = withdraw.GetMyWorld();
        var inventory = world.worldInventory;
        var stock = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("BuildLiquid.FreshStock"))
            .FirstOrDefault(type => type != null);
        var total = stock == null ? null : AccessTools.Method(stock, "Total");
        var available = stock == null ? null : AccessTools.Method(stock, "Available");
        float Local() => (float)total.Invoke(null, new object[] { inventory, tag });
        float Related() => (float)available.Invoke(null, new object[] { world, tag });

        float before = inventory.GetTotalAmount(tag, false);
        float local = stock == null ? 0 : Local();
        float related = stock == null ? 0 : Related();
        Traverse.Create(withdraw).Method("SetFilter", new Tag[] { tag }, true).GetValue();
        Require(Mathf.Approximately(inventory.GetTotalAmount(tag, false), before + 12),
            "Resource screen counts unbottled supply " + tag);
        if (stock == null) return;
        Require(Mathf.Approximately(Local(), local + 12) && Mathf.Approximately(Related(), related + 12),
            "Build Liquid & Gas sees shared supply once " + tag);
        MaterialNeeds.UpdateNeed(tag, 4, world.id);
        try
        {
            Require(Mathf.Approximately(Related(), related + 8) && Mathf.Approximately(Local(), local + 12),
                "Build Liquid & Gas deducts reserved material only from availability " + tag);
        }
        finally { MaterialNeeds.UpdateNeed(tag, -4, world.id); }
    }

    private static void CheckBottles(VaultInventory inventory, VaultSolidPort deposit, VaultSolidPort withdraw, SimHashes id)
    {
        var tag = id.CreateTag();
        var input = deposit.GetComponent<VaultStorage>();
        var output = withdraw.GetComponent<VaultStorage>();
        var stock = Traverse.Create(DefaultNetwork(inventory).Method("GetStock", id).GetValue());
        double Mass() => stock.Property("Mass").GetValue<double>();
        double start = Mass();
        bool liquid = ElementLoader.FindElementByHash(id).IsLiquid;
        Require(!Traverse.Create(deposit).Method("Allows", tag).GetValue<bool>() &&
            deposit.GetComponent<VaultPort>() == null && withdraw.GetComponent<VaultPort>() == null,
            "Manual stations start empty and have no pipe component " + id);
        if (liquid)
        {
            var niobium = SimHashes.MoltenNiobium.CreateTag();
            Require(Assets.IsTagSolidTransferArmConveyable(niobium) &&
                Traverse.Create(deposit).Method("Accepts", niobium).GetValue<bool>() &&
                Traverse.Create(withdraw).Method("Accepts", niobium).GetValue<bool>(),
                "Both liquid stations accept sweeper-conveyable molten niobium");
        }
        else
            Require(deposit.GetComponent<Automatable>() == null && withdraw.GetComponent<Automatable>() == null,
                "Gas stations have no manual supply toggle");
        Traverse.Create(deposit).Method("SetFilter", new Tag[] { tag }, true).GetValue();
        // An old save has a cold container on the station and a hotter incoming batch.
        void Add(Storage store, float temperature)
        {
            if (liquid) store.AddLiquid(id, 6, temperature, 0, 60, false, false);
            else store.AddGasChunk(id, 6, temperature, 0, 60, false, false);
        }
        Add(input, 310);
        deposit.Sim1000ms(1);
        Require(input.Count == 0 && Mass() == start + 6, "Deposit into shared stock " + id);
        Add(output, 290);
        Traverse.Create(inventory).Method("RecoverLegacyStock").GetValue();
        var merged = Traverse.Create(stock.Method("GetBatch", Db.Get().Diseases.FoodGerms.Id).GetValue());
        Require(output.Count == 0 && Mass() == start + 12 && merged.Field("Temperature").GetValue<double>() == 300 &&
            merged.Field("Germs").GetValue<long>() == 120, "Reclaim legacy stock at weighted temperature " + id);
        var fetch = Traverse.Create(deposit).Field("filterFetch").GetValue<FetchList2>();
        Require(fetch.FetchOrders.Single().ForbiddenTags.Length > 0, "Exclude vault offers " + id);
        CheckFluidSupply(withdraw, tag);
        inventory.Sim1000ms(1);
        Require(output.Count == 0 && Mass() == start + 12 && Shared(withdraw, tag) == 12,
            "Idle stations expose stock without preallocating " + id);
        var world = withdraw.GetMyWorld().worldInventory;
        Require(world.GetAmountWithoutTag(tag, false, new[] { GameTags.Garbage }) >= 12 &&
            world.GetAmountWithoutTag(tag, false, new[] { tag }) == 0,
            "Fabricator supply respects forbidden tags " + id);
        var pickup = RequestContainer(inventory, withdraw, deposit, tag, 3);
        var offered = pickup.PrimaryElement;
        Require(offered.Mass == 3 && offered.Temperature == 300 && offered.DiseaseCount == 30 &&
            Mass() == start + 9, "Only requested mass leaves the batch with temperature and germs " + id);
        if (liquid)
        {
            CheckManualSupply(deposit, fetch.FetchOrders.Single().Chores.First());
            CheckManualSupply(withdraw, stock: offered.GetComponent<Pickupable>());
        }
        offered.Temperature = 330;
        var entries = DefaultNetwork(inventory).Method("GetEntries", true).GetValue<IEnumerable>();
        var entry = entries.Cast<object>().Single(e => Traverse.Create(e).Field("Tag").GetValue<Tag>() == tag);
        Require(Traverse.Create(entry).Property("Available").GetValue<double>() == 9 &&
            Traverse.Create(entry).Property("Pending").GetValue<double>() == 3 &&
            Traverse.Create(entry).Property("Stats").GetValue<string>() == GameUtil.GetFormattedTemperature(300f),
            "Terminal temperature excludes hotter pending stock " + id);
        offered.Temperature = 300;
        Require(Traverse.Create(entry).Property("Quantity").GetValue<double>() == start + 12 &&
            Traverse.Create(entry).Field("Kind").GetValue().ToString() == (liquid ? "Liquid" : "Gas"),
            "Count staged stock once under the correct type " + id);
        int ticket = pickup.Reserve("Vault probe", Components.LiveMinionIdentities.Items.First().GetComponent<KPrefabID>().InstanceID, 3);
        var second = RequestContainer(inventory, withdraw, deposit, tag, 2);
        Require(second != pickup && offered.Mass == 3 && Mass() == start + 7, "Concurrent pickups stay separate " + id);
        inventory.Sim1000ms(1);
        Require(output.Count == 1 && pickup.storage == output && Mass() == start + 9, "Keep only reserved pickup " + id);
        pickup.Unreserve("Vault probe", ticket);
        inventory.Sim1000ms(1);
        Require(output.Count == 0 && Mass() == start + 12, "Cancellation returns unclaimed containers " + id);
        Traverse.Create(withdraw).Method("SetFilter", new Tag[] { tag }, false).GetValue();
        Traverse.Create(withdraw).Method("SetMode", false).GetValue();
        Configure(withdraw, tag, 6);
        inventory.Sim1000ms(1);
        Require(output.Count == 0 && Shared(withdraw, tag) == 6, "Exact quota without staging " + id);
        var portion = RequestContainer(inventory, withdraw, deposit, tag, 9).TakeUnit(2);
        input.Store(portion.gameObject, true, do_disease_transfer: false);
        deposit.Sim1000ms(1);
        withdraw.Sim1000ms(1);
        Require(Rule(withdraw, tag).Field("Left").GetValue<float>() == 4 && Mass() == start + 8,
            "Only actual pickup reduces quota " + id);
        var op = withdraw.GetComponent<Operational>();
        op.SetFlag(LogicOperationalController.LogicOperationalFlag, false);
        Require(output.Count == 0 && Mass() == start + 12, "Red returns uncollected containers " + id);
        op.SetFlag(LogicOperationalController.LogicOperationalFlag, true);
        inventory.Sim1000ms(1);
        Require(output.Count == 0 && Shared(withdraw, tag) == 4 && Mass() == start + 12,
            "Green restores remaining quota without preallocating " + id);
    }

    private sealed class LoadDevice : IEnergyConsumer
    {
        public float WattsUsed { get; set; }
        public float WattsNeededWhenActive => WattsUsed;
        public int PowerSortOrder => 1;
        public string Name => "Test load";
        public bool IsConnected => true;
        public bool IsPowered { get; private set; }
        public bool IsVirtual => false;
        public int PowerCell { get; set; }
        public object VirtualCircuitKey => null;
        public void SetConnectionStatus(CircuitManager.ConnectionStatus status)
            => IsPowered = status == CircuitManager.ConnectionStatus.Powered;
    }

    private static GameObject BuildPowerOn(string id, VaultSolidPort station)
    {
        int cell = Grid.PosToCell(station);
        var def = Assets.GetBuildingDef(id);
        var preview = Util.KInstantiate(def.BuildingPreview, Grid.CellToPosCBC(cell, def.SceneLayer));
        preview.SetActive(true);
        Require(def.IsValidPlaceLocation(preview, cell, Orientation.Neutral, out string reason),
            $"Place {id} over station at {cell}: {reason}");
        Util.KDestroyGameObject(preview);
        var port = def.Build(cell, Orientation.Neutral, null, new List<Tag> { SimHashes.Copper.CreateTag() }, 295f, false);
        port.SetActive(true);
        Log($"Built {id} at {cell}");
        return port;
    }

    private static void CheckPowerLayers(GameObject port, VaultSolidPort station)
    {
        int cell = Grid.PosToCell(station);
        var def = port.GetComponent<Building>().Def;
        Require(Grid.Objects[cell, (int)ObjectLayer.Building] == station.gameObject &&
            Grid.Objects[cell, (int)ObjectLayer.WireConnectors] == port &&
            def.IsValidBuildLocation(port, cell, Orientation.Neutral, false, out _) &&
            !port.HasTag(GameTags.HasInvalidPorts) && !station.HasTag(GameTags.HasInvalidPorts),
            $"Independent building and power layers for {def.PrefabID}");
        var other = Assets.GetBuildingDef(def.PrefabID == PowerInConfig.ID ? PowerOutConfig.ID : PowerInConfig.ID);
        Require(!other.IsValidBuildLocation(other.BuildingPreview, cell, Orientation.Neutral, false, out _),
            $"Reject a second power endpoint over {def.PrefabID}");
    }

    private static void WireAt(int cell)
    {
        if (Grid.Objects[cell, (int)ObjectLayer.Wire] != null)
            throw new Exception("Select a test site with no wire");
        var wire = Assets.GetBuildingDef(WireConfig.ID).Build(cell, Orientation.Neutral,
            null, new List<Tag> { SimHashes.Copper.CreateTag() }, 295f, false);
        wire.SetActive(true);
    }

    private static void CheckPower(GameObject powerIn, GameObject powerOut, Traverse energy)
    {
        var generator = powerOut.GetComponent<VaultGenerator>();
        var charger = powerIn.GetComponent<VaultCharger>();
        var circuits = Game.Instance.circuitManager;
        // Isolate the test load from pre-existing outlets that draw from the same global reserve.
        foreach (var building in Components.BuildingCompletes.Items)
            if (building.gameObject != powerOut && building.gameObject != powerIn &&
                (building.GetComponent<VaultGenerator>() != null || building.GetComponent<VaultCharger>() != null))
                building.GetComponent<Operational>().SetFlag(LogicOperationalController.LogicOperationalFlag, false);
        var load = new LoadDevice { PowerCell = generator.PowerCell, WattsUsed = 250 };
        circuits.Connect(load);
        circuits.Sim200msFirst(0.2f);
        generator.EnergySim200ms(0.2f);
        circuits.Sim200msFirst(0.2f);
        Log($"Circuits out {generator.CircuitID} in {circuits.GetCircuitID(charger)}");
        Require(generator.CircuitID != CircuitManager.INVALID_ID && charger.IsConnected &&
            generator.CircuitID != circuits.GetCircuitID(charger), "Separate circuits");
        double initial = energy.GetValue<double>();
        circuits.Sim200msLast(0.2f);
        Log($"Output joules {initial - energy.GetValue<double>()}, port {Traverse.Create(generator).Field("Delivered").GetValue<float>()}");
        Require(load.IsPowered && Math.Abs(initial - energy.GetValue<double>() - 50) < 0.01, "Demand based 250 W");
        load.WattsUsed = 2000;
        circuits.Sim200msLast(0.2f);
        Log($"Ceiling used {initial - energy.GetValue<double>()}, powered {load.IsPowered}, limit {generator.WattageRating}, port {Traverse.Create(generator).Field("Delivered").GetValue<float>()}");
        Require(!load.IsPowered && Math.Abs(initial - energy.GetValue<double>() - 200) < 0.01, "750 W ceiling");
        var second = Build(PowerOutConfig.ID).GetComponent<VaultGenerator>();
        second.gameObject.GetComponent<KPrefabID>().Spawn();
        second.Spawn();
        Traverse.Create(second).Field("<PowerCell>k__BackingField").SetValue(generator.PowerCell);
        second.EnergySim200ms(0.2f);
        circuits.Sim200msFirst(0.2f);
        float safe = circuits.GetMaxSafeWattageForCircuit(generator.CircuitID);
        load.WattsUsed = safe * 2;
        double before = safe + 100;
        energy.SetValue(before);
        circuits.Sim200msLast(0.2f);
        Log($"Network gen {circuits.GetGeneratorsOnCircuit(generator.CircuitID).Count}, second {second.CircuitID} used {before - energy.GetValue<double>()}, " +
            string.Join(", ", second.GetComponent<Operational>().Flags.Select(p => p.Key.Name + "=" + p.Value)));
        // With PiTweak's unlimited wires the combined port limits are lower than the wire rating.
        float available = Mathf.Min(safe, 750 + 1000000);
        Require(Math.Abs(before - energy.GetValue<double>() - available * 0.2) < 0.05,
            $"Two outlets share {safe} W up to their combined limit of 1000750 W");
        var vault = SaveGame.Instance.GetComponent<VaultInventory>();
        var empty = AccessTools.Method(typeof(VaultInventory), "SaveName").Invoke(vault, new object[] { null, "Backup" });
        var backup = Traverse.Create(empty).Field("Joules");
        var link = Traverse.Create(powerOut.GetComponent<VaultLink>());
        link.Method("Connect", empty).GetValue();
        // Saturate even PiTweak's unlimited wire for this test of an empty first port.
        Traverse.Create(generator).Field("Limit").SetValue((int)safe);
        load.WattsUsed = Math.Min(safe, 1000000);
        energy.SetValue(before);
        circuits.Sim200msLast(0.2f);
        Require(load.IsPowered && Math.Abs(before - energy.GetValue<double>() - load.WattsUsed * 0.2) < 0.05,
            "Empty first network releases the entire wire rating to the second outlet");
        link.Method("Connect", DefaultNetwork(vault).GetValue()).GetValue();
        Traverse.Create(generator).Field("Limit").SetValue(750);
        energy.SetValue(initial - 200);
        second.GetComponent<Operational>().SetFlag(LogicOperationalController.LogicOperationalFlag, false);
        powerOut.GetComponent<Operational>().SetFlag(LogicOperationalController.LogicOperationalFlag, false);
        circuits.Sim200msFirst(0.2f);
        circuits.Sim200msLast(0.2f);
        Require(Math.Abs(initial - energy.GetValue<double>() - 200) < 0.01, "Red stops output");
        circuits.Disconnect(load, true);
        var battery = Build(BatteryConfig.ID).GetComponent<Battery>();
        battery.gameObject.GetComponent<KPrefabID>().Spawn();
        Traverse.Create(battery).Field("<PowerCell>k__BackingField").SetValue(charger.PowerCell);
        circuits.Connect(battery);
        circuits.Sim200msFirst(0.2f);
        battery.ConsumeEnergy(battery.JoulesAvailable);
        battery.AddEnergy(80);
        circuits.Sim200msLast(0.2f);
        Log($"Battery {battery.JoulesAvailable} joules {energy.GetValue<double>()} charger {charger.WattsUsed}");
        Require(Math.Abs(initial - energy.GetValue<double>() - 120) < 0.01 && battery.JoulesAvailable == 0,
            "Partial charge from battery");
        var extra = Build(PowerInConfig.ID).GetComponent<VaultCharger>();
        extra.gameObject.GetComponent<KPrefabID>().Spawn();
        extra.Spawn();
        circuits.Disconnect(extra, true);
        Traverse.Create(extra).Field("<PowerCell>k__BackingField").SetValue(charger.PowerCell);
        Traverse.Create(extra.GetComponent<VaultLink>()).Method("Connect", empty).GetValue();
        circuits.Connect(extra);
        circuits.Sim200msFirst(0.2f);
        before = energy.GetValue<double>();
        battery.AddEnergy(80);
        circuits.Sim200msLast(0.2f);
        Require(extra.WattsUsed == charger.WattsUsed && extra.WattsUsed > 0 && backup.GetValue<double>() == 40 &&
            energy.GetValue<double>() == before + 40, "Two networks evenly share an 80 J battery delivery");
        extra.GetComponent<Operational>().SetFlag(LogicOperationalController.LogicOperationalFlag, false);
        powerIn.GetComponent<Operational>().SetFlag(LogicOperationalController.LogicOperationalFlag, false);
        battery.AddEnergy(80);
        circuits.Sim200msLast(0.2f);
        Require(battery.JoulesAvailable == 80, "Red stops charging");
    }

    private static void ResumeSimulation()
    {
        while (SpeedControlScreen.Instance.IsPaused)
            SpeedControlScreen.Instance.Unpause(false);
    }

    private static float Bottom(Transform transform)
    {
        var corners = new Vector3[4];
        ((RectTransform)transform).GetWorldCorners(corners);
        return corners[0].y;
    }

    private static int Signal(GameObject go) => go.GetComponent<LogicPorts>().GetOutputValue(LogicSwitch.PORT_ID);

    private static IEnumerator CheckSensor(VaultInventory inventory, Traverse energy)
    {
        foreach (string id in new[] { SolidInConfig.ID, SolidOutConfig.ID, GasDepositConfig.ID,
            GasWithdrawConfig.ID, LiquidDepositConfig.ID, LiquidWithdrawConfig.ID, VaultSensorConfig.ID, VaultTemperatureSensorConfig.ID })
        {
            var icon = Assets.GetBuildingDef(id).GetUISprite("ui", false);
            var size = icon.rect.size * (25f / icon.pixelsPerUnit);
            Require(Mathf.Abs(size.y - 40) < 0.1f &&
                Mathf.Abs(size.x - (id is VaultSensorConfig.ID or VaultTemperatureSensorConfig.ID ? 40 : 20)) < 0.1f, $"Menu {id} {size}");
        }

        foreach (string id in new[] { VaultSensorConfig.ID, VaultTemperatureSensorConfig.ID })
        {
            var def = Assets.GetBuildingDef(id);
            Require(def.BuildingPreview != null && def.BuildingUnderConstruction != null &&
                def.GetUISprite("place", false) != null && def.GetUISprite("on", false) != null &&
                def.GetUISprite("off", false) != null, "Sensor preview, construction and signal frames " + id);
        }
        var go = Build(VaultSensorConfig.ID);
        var copy = Build(VaultSensorConfig.ID);
        yield return new WaitForSecondsRealtime(0.3f);
        inventory.Sim200ms(0.2f);
        Require(Signal(go) == 1, "Default solid mass > 0");
        SelectTool.Instance.Select(go.GetComponent<KSelectable>());
        yield return new WaitForSecondsRealtime(0.25f);
        var side = DetailsScreen.Instance.GetComponentInChildren<VaultOutputScreen>(true);
        Press(side.transform, "Controls/Open");
        yield return null;
        var field = Terminal().Find("Editor/Amount").GetComponent<TMP_InputField>();
        Press(Terminal(), "Energy");
        Press(Terminal(), "Editor/Less");
        foreach (string invalid in new[] { "", "NaN", "Infinity", "1e500", "bad" })
        {
            field.text = invalid;
            Press(Terminal(), "Editor/Apply");
            Require(Terminal() != null && Signal(go) == 1, "Reject invalid threshold " + invalid);
        }
        field.text = "123456789012345.5";
        Require(field.characterLimit == 0 && field.text == "123456789012345.5", "No threshold length cap");
        Press(Terminal(), "Editor/Apply");
        yield return null;
        Require(Traverse.Create(go.GetComponent<VaultSensor>()).Field("Threshold").GetValue<double>() ==
            123456789012345.5, "Large threshold retains precision");
        foreach (var op in new[] { "Greater", "Less", "AtLeast", "AtMost", "Equal" })
        {
            Open(go);
            Press(Terminal(), "Editor/" + op);
            Terminal().Find("Editor/Amount").GetComponent<TMP_InputField>().text = "1.25e2";
            Press(Terminal(), "Editor/Apply");
            yield return null;
            foreach (int value in new[] { 124, 125, 126 })
            {
                energy.SetValue((double)value);
                inventory.Sim200ms(0.2f);
                bool on = op == "Greater" ? value > 125 : op == "Less" ? value < 125 :
                    op == "AtLeast" ? value >= 125 : op == "AtMost" ? value <= 125 : value == 125;
                Require(Signal(go) == (on ? 1 : 0), $"Output {value} {op} 125");
            }
        }
        if (Sim.IsRadiationEnabled())
        {
            Open(go);
            Terminal().Find("Search").GetComponent<TMP_InputField>().text = RadboltCollectorConfig.ID;
            Require(VisibleKeys().Single().StartsWith("Radbolts/"), "Sensor lists Radbolts");
            Press(Terminal(), "View/Grid/Item0");
            Press(Terminal(), "Editor/Equal");
            Terminal().Find("Editor/Amount").GetComponent<TMP_InputField>().text = 0.625d.ToString("R");
            Press(Terminal(), "Editor/Apply");
            yield return null;
            Require(Signal(go) == 1, "Sensor matches fractional Radbolts");
        }
        foreach (var item in new[] { ("BasicFabric", "20"), ("Ethanol", "12"), ("SourGas", "12") })
        {
            Open(go);
            Terminal().Find("Search").GetComponent<TMP_InputField>().text = item.Item1;
            string suffix = "/" + item.Item1 + (item.Item1 == "BasicFabric" ? "" : "/" + Db.Get().Diseases.FoodGerms.Id);
            int index = Array.FindIndex(VisibleKeys(), k => k.EndsWith(suffix));
            Require(index >= 0, "Found " + item.Item1);
            Press(Terminal(), "View/Grid/Item" + index);
            Terminal().Find("Editor/Amount").GetComponent<TMP_InputField>().text = item.Item2;
            if (item.Item1 == "Ethanol")
            {
                yield return new WaitForSecondsRealtime(0.3f);
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "sensor.png"));
                yield return new WaitForSecondsRealtime(0.25f);
            }
            Press(Terminal(), "Editor/Apply");
            yield return null;
            Require(Signal(go) == 1, "Sensor counts reserve and staged " + item.Item1);
        }
        Open(go);
        Press(Terminal(), "Energy");
        Press(Terminal(), "Close");
        yield return null;
        copy.Trigger((int)GameHashes.CopySettings, go);
        Require(Traverse.Create(copy.GetComponent<VaultSensor>()).Field("Item").GetValue<Tag>() ==
            SimHashes.SourGas.CreateTag() && Signal(copy) == 1, "Cancel preserves target and copy sends signal");
        SelectTool.Instance.Select(null);
    }

    private static IEnumerator CheckNetworks(VaultInventory root, GameObject liquid, GameObject gasOut,
        GameObject railIn, GameObject railOut, VaultSolidPort station)
    {
        Traverse Link(GameObject go) => Traverse.Create(go.GetComponent<VaultLink>());
        object Network(GameObject go) => Link(go).Property("Network").GetValue();
        object original = Network(liquid);
        Require(original == DefaultNetwork(root).GetValue(), "Unconfigured ports use the default network");
        Open(null);
        void Edit(string op, string name)
        {
            Press(Terminal(), "Network");
            Press(Terminal(), "Networks/" + op);
            Terminal().Find("Networks/Name").GetComponent<TMP_InputField>().text = name;
            Press(Terminal(), "Networks/Apply");
        }
        Edit("Add", "Temporary");
        Press(Terminal(), "Network");
        Press(Terminal(), "Networks/Remove");
        Press(Terminal(), "Networks/Apply");
        Require(Traverse.Create(root).Property("Current").GetValue() == original, "Delete empty network returns to default");
        Edit("Add", "Cold");
        var isolated = Traverse.Create(root).Property("Current").GetValue();
        Require(isolated != original && Network(liquid) == original && !VisibleKeys().Any(k => k.StartsWith("Solid/")),
            "Creating a network isolates stock without moving ports");
        Edit("Rename", "Thermal");
        var custom = Traverse.Create(isolated);
        var sensors = UnityEngine.Object.FindObjectsByType<VaultSensor>(FindObjectsSortMode.None)
            .Where(s => Traverse.Create(s).Field("Item").GetValue<Tag>() == SimHashes.SourGas.CreateTag())
            .Select(s => s.gameObject).Take(2).ToArray();
        Link(sensors[0]).Method("Connect", isolated).GetValue();
        sensors[1].Trigger((int)GameHashes.CopySettings, sensors[0]);
        Require(Signal(sensors[0]) == 0 && Signal(sensors[1]) == 0 && Network(sensors[1]) == isolated,
            "Copy settings binds sensors to isolated stock");
        foreach (var sensor in sensors)
            Link(sensor).Method("Connect", original).GetValue();
        Require(custom.Field("Name").GetValue<string>() == "Thermal", "Rename keeps network identity");
        Press(Terminal(), "Network");
        yield return new WaitForSecondsRealtime(0.25f);
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "networks.png"));
        yield return new WaitForSecondsRealtime(0.25f);
        Press(Terminal(), "Networks/View/List/Network0");
        Press(Terminal(), "Close");
        yield return null;
        var thermometer = Build(VaultTemperatureSensorConfig.ID);
        var duplicate = Build(VaultTemperatureSensorConfig.ID);
        yield return new WaitForSecondsRealtime(0.35f);
        Open(thermometer);
        Press(Terminal(), "Network");
        Press(Terminal(), "Networks/View/List/Network" + custom.Field("Id").GetValue<int>());
        Require(Network(thermometer) == isolated && Terminal().Find("View") == null, "Temperature editor selects network");
        Press(Terminal(), "Editor/Greater");
        Terminal().Find("Editor/Amount").GetComponent<TMP_InputField>().text = "-10";
        Press(Terminal(), "Editor/Apply");
        yield return null;
        Require(Signal(thermometer) == 0, "An empty network sends red even above a negative threshold");
        Open(thermometer);
        Press(Terminal(), "Editor/Equal");
        Terminal().Find("Editor/Amount").GetComponent<TMP_InputField>().text = "26.8";
        yield return new WaitForSecondsRealtime(0.25f);
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "temperature-sensor.png"));
        yield return new WaitForSecondsRealtime(0.25f);
        Press(Terminal(), "Editor/Apply");
        yield return null;
        duplicate.Trigger((int)GameHashes.CopySettings, thermometer);
        Require(Network(duplicate) == isolated, "Copy temperature sensor network");
        SelectTool.Instance.Select(liquid.GetComponent<KSelectable>());
        yield return new WaitForSecondsRealtime(0.35f);
        var side = DetailsScreen.Instance.GetComponentInChildren<VaultOutputScreen>(true);
        Press(side.transform, "Controls/Network/Select");
        Press(Terminal(), "Networks/View/List/Network" + custom.Field("Id").GetValue<int>());
        Require(Network(liquid) == isolated && Traverse.Create(root).Property("Current").GetValue() == original,
            "Device picker independent of overview");
        Press(Terminal(), "Close");
        yield return null;
        side.Render1000ms(0);
        Require(side.transform.Find("Controls/Temperature") == null &&
            Traverse.Create(side).Field("averageLabel").GetValue<TextMeshProUGUI>().gameObject.activeInHierarchy,
            "Outlet shows the read-only average without temperature controls");
        var water = Traverse.Create(custom.Method("GetStock", SimHashes.Water).GetValue());
        var batch = Traverse.Create(water.Method("GetBatch", "").GetValue());
        var mass = batch.Field("Mass");
        var temp = batch.Field("Temperature");
        mass.SetValue(100d);
        temp.SetValue(303.15d);
        var port = Traverse.Create(liquid.GetComponent<VaultPort>());
        string previous = port.Field("Disease").GetValue<string>();
        var filter = liquid.GetComponent<Filterable>();
        Tag oldTag = filter.SelectedTag;
        Require(port.Property("OutputCount").GetValue<int>() == 3, "Network switch keeps all selected materials and strains");
        port.Field("Disease").SetValue("");
        filter.SelectedTag = SimHashes.Water.CreateTag();
        Require(port.Property("OutputCount").GetValue<int>() == 1, "Native filter change clears extra selections");
        var pipes = Conduit.GetFlowManager(ConduitType.Liquid);
        int cell = Grid.PosToCell(liquid);
        // The shared test wire has no driver. Creating the temperature sensors
        // can rebuild its circuit and clear the signal set by CheckVariants.
        var wire = Game.Instance.logicCircuitManager.GetNetworkForCell(cell);
        Log($"Network test wire before setup: {wire.IsBitActive(0)}");
        Traverse.Create(wire).Field("outputValue").SetValue(1);
        Require(port.Property("Ready").GetValue<bool>() && pipes.HasConduit(cell),
            "Network test has a green signal and liquid pipe");
        pipes.RemoveElement(cell, float.MaxValue);
        var dispense = Dispense(liquid);
        dispense.GetValue();
        dispense.GetValue();
        var packet = pipes.RemoveElement(cell, float.MaxValue);
        Log($"Network output {packet.mass} @ {packet.temperature}, remaining {mass.GetValue()} @ {temp.GetValue()}");
        Require(packet.mass == 10 && packet.temperature == (float)303.15d &&
            mass.GetValue<double>() == 90 && temp.GetValue<double>() == 303.15d,
            "Blocked pipe takes one packet at stock temperature without changing the rest");
        var gasStock = Traverse.Create(custom.Method("GetStock", SimHashes.Hydrogen).GetValue());
        var hydrogen = Traverse.Create(gasStock.Method("GetBatch", "").GetValue());
        hydrogen.Method("Deposit", 100f, 500f, 0).GetValue();
        mass.SetValue(20d);
        temp.SetValue(300d);
        Require(custom.Method("MeanKelvin").GetValue<double>() > 378.15, "Mixed network above 105 C");
        dispense.GetValue();
        Require(pipes.RemoveElement(cell, float.MaxValue).temperature == 300 &&
            hydrogen.Field("Temperature").GetValue<double>() == 500 && temp.GetValue<double>() == 300,
            "A hot network does not heat outgoing water or exchange heat between materials");
        hydrogen.Field("Mass").SetValue(0d);
        mass.SetValue(0.5d);
        temp.SetValue(299.95d);
        dispense.GetValue();
        packet = pipes.RemoveElement(cell, float.MaxValue);
        Require(packet.mass == 0.5f && packet.temperature == (float)299.95d && mass.GetValue<double>() == 0,
            "The final half kilogram leaves at stock temperature");

        // Removing warmer water changes only the weights.
        mass.SetValue(20d);
        temp.SetValue(300.58d);
        var other = Traverse.Create(water.Method("GetBatch", Db.Get().Diseases.FoodGerms.Id).GetValue());
        other.Field("Mass").SetValue(80d);
        other.Field("Temperature").SetValue(299.7925d);
        other.Field("Germs").SetValue(80L);
        double MeanCelsius() => custom.Method("MeanKelvin").GetValue<double>() - 273.15;
        root.Sim200ms(0.2f);
        Require(Signal(thermometer) == 1 && Signal(duplicate) == 1, "Both sensors match displayed temperature");
        Require(Math.Abs(MeanCelsius() - 26.80) < 0.00001, "Initial mixed-stock mean");
        dispense.GetValue();
        packet = pipes.RemoveElement(cell, float.MaxValue);
        Require(packet.mass == 10 && packet.temperature == (float)300.58d && temp.GetValue<double>() == 300.58d &&
            other.Field("Temperature").GetValue<double>() == 299.7925d && Math.Abs(MeanCelsius() - 26.73) < 0.00001,
            "Native output lowers the mixed mean without cooling either batch");
        root.Sim200ms(0.2f);
        Require(Signal(thermometer) == 0 && Signal(duplicate) == 0, "Temperature sensors follow changing stock weights");
        Log("Temperature sensor checks complete");
        other.Field("Mass").SetValue(0d);
        other.Field("Germs").SetValue(0L);
        mass.SetValue(90d);
        temp.SetValue(300d);
        port.Field("Disease").SetValue(previous);
        filter.SelectedTag = oldTag;
        port.Method("ToggleOutput", oldTag, "").GetValue();
        port.Method("ToggleOutput", SimHashes.SaltWater.CreateTag(), "").GetValue();
        Link(liquid).Method("Connect", original).GetValue();
        SelectTool.Instance.Select(null);
        Link(railIn).Method("Connect", isolated).GetValue();
        var metal = Spawn(SimHashes.Tungsten.CreateTag().Name, 45, 315).GetComponent<Pickupable>();
        yield return null;
        var rails = Game.Instance.solidConduitFlow;
        rails.AddPickupable(Grid.PosToCell(railIn), metal);
        var input = Traverse.Create(railIn.GetComponent<VaultPort>());
        var savedTag = input.Property("Selected").GetValue<Tag>();
        input.Property("Selected").SetValue(GameTags.Void);
        input.Method("UpdateRail", 1f).GetValue();
        input.Property("Selected").SetValue(savedTag);
        var send = Traverse.Create(railOut.GetComponent<VaultPort>()).Method("UpdateRail", 1f);
        send.GetValue();
        Require(rails.IsConduitEmpty(Grid.PosToCell(railOut)) && rails.IsConduitEmpty(Grid.PosToCell(railIn)),
            "Default outlet cannot take private rail stock");
        Link(railOut).Method("Connect", isolated).GetValue();
        send.GetValue();
        var shipped = rails.RemovePickupable(Grid.PosToCell(railOut));
        Require(shipped != null && shipped.PrimaryElement.Temperature == 315 && temp.GetValue<double>() == 300,
            "Rail output retains stock temperature without changing the water");
        Util.KDestroyGameObject(shipped.gameObject);
        Link(railOut).Method("Connect", original).GetValue();
        Link(railIn).Method("Connect", original).GetValue();
        var store = station.GetComponent<Storage>();
        Link(station.gameObject).Method("Connect", isolated).GetValue();
        Require(store.Count == 0, "Switch returns staged items to original network");
        root.Sim1000ms(1);
        Require(store.Count == 0 && root.GetComponent<VaultStorage>().items.Any(go => go.PrefabID() == SimHashes.Tungsten.CreateTag() &&
            go.GetComponent<PrimaryElement>().Temperature == 315) && temp.GetValue<double>() == 300,
            "Changing networks leaves the remaining solid in shared storage at its own temperature");
        Link(station.gameObject).Method("Connect", original).GetValue();
        root.Sim1000ms(1);
        Link(gasOut).Method("Connect", isolated).GetValue();
        hydrogen.Method("Deposit", 4f, 325f, 0).GetValue();
        gasOut.GetComponent<Filterable>().SelectedTag = SimHashes.Hydrogen.CreateTag();
        var air = Conduit.GetFlowManager(ConduitType.Gas);
        air.RemoveElement(Grid.PosToCell(gasOut), float.MaxValue);
        Dispense(gasOut).GetValue();
        Require(air.RemoveElement(Grid.PosToCell(gasOut), float.MaxValue).temperature == 325 &&
            hydrogen.Field("Temperature").GetValue<double>() == 325 && temp.GetValue<double>() == 300,
            "Gas withdrawal leaves the remaining gas and water unchanged");
        Require(!Traverse.Create(root).Method("Remove", isolated).GetValue<bool>(), "Cannot remove active network");
        Log("Network checks complete");
    }

    private static Traverse Dispense(GameObject outlet) =>
        Traverse.Create(Traverse.Create(outlet.GetComponent<VaultPort>()).Field("outlets").GetValue()).Method("Dispense", 0.2f);

    private static void CheckPipeCapacity(VaultInventory inventory, GameObject outlet, ConduitType type, SimHashes id)
    {
        int cell = Grid.PosToCell(outlet);
        var flow = Conduit.GetFlowManager(type);
        var capacity = Traverse.Create(flow).Field("MaxMass");
        float normal = capacity.GetValue<float>();
        var stock = Traverse.Create(DefaultNetwork(inventory).Method("GetStock", id).GetValue());
        var filter = outlet.GetComponent<Filterable>();
        var previous = filter.SelectedTag;
        flow.RemoveElement(cell, float.MaxValue);
        filter.SelectedTag = id.CreateTag();
        var dispense = Dispense(outlet);
        try
        {
            // Change capacity after binding the outlet to catch cached vanilla packet sizes.
            foreach (float size in new[] { normal, normal * 4, normal / 2 })
            {
                capacity.SetValue(size);
                double before = stock.Property("Mass").GetValue<double>();
                dispense.GetValue();
                dispense.GetValue();
                Require(flow.RemoveElement(cell, float.MaxValue).mass == size &&
                    Math.Abs(before - stock.Property("Mass").GetValue<double>() - size) < 0.00001,
                    $"{type} accepts {size} kg once and debits only accepted mass");
            }
        }
        finally
        {
            capacity.SetValue(normal);
            filter.SelectedTag = previous;
        }
    }

    private static IEnumerator CheckRails(VaultInventory inventory, VaultSolidPort station, GameObject inlet, GameObject outlet)
    {
        int source = Grid.PosToCell(inlet), target = Grid.PosToCell(outlet);
        var rails = Game.Instance.solidConduitFlow;
        var reserve = inventory.GetComponent<VaultStorage>();
        var input = Traverse.Create(inlet.GetComponent<VaultPort>());
        var output = Traverse.Create(outlet.GetComponent<VaultPort>());
        var signal = Traverse.Create(Game.Instance.logicCircuitManager.GetNetworkForCell(source)).Field("outputValue");
        Require(rails.HasConduit(source) && rails.HasConduit(target) &&
            OverlayScreen.SolidConveyorIDs.Contains(RailInConfig.ID) && OverlayScreen.SolidConveyorIDs.Contains(RailOutConfig.ID),
            "Rail ports connected and registered in shipping overlay");
        Tag tag = SimHashes.Tungsten.CreateTag();
        var cargo = Spawn(tag.Name, 43, 299).GetComponent<Pickupable>();
        yield return null;
        rails.AddPickupable(source, cargo);
        signal.SetValue(0);
        input.Method("UpdateRail", 1f).GetValue();
        Require(!rails.IsConduitEmpty(source), "Red signal holds cargo on rail");
        signal.SetValue(1);
        input.Property("Selected").SetValue((Tag)"BasicFabric");
        input.Method("UpdateRail", 1f).GetValue();
        Require(!rails.IsConduitEmpty(source), "Rail filter leaves mismatched cargo in place");
        input.Property("Selected").SetValue(GameTags.Void);
        input.Method("UpdateRail", 1f).GetValue();
        output.Method("UpdateRail", 1f).GetValue();
        Require(rails.IsConduitEmpty(source) && rails.IsConduitEmpty(target) && reserve.GetUnitsAvailable(tag) == 43,
            "Rail accepts all solids and outlet starts off");
        Configure(station, tag, 43);
        inventory.Sim1000ms(1);
        Require(Shared(station, tag) == 43 && station.GetComponent<Storage>().GetUnitsAvailable(tag) == 0,
            "Station sees the rail deposit without removing it from shared stock");
        Open(outlet);
        Terminal().Find("Search").GetComponent<TMP_InputField>().text = tag.Name;
        int index = Array.IndexOf(VisibleKeys(), "Solid/" + tag.Name);
        Require(index >= 0 && VisibleKeys().All(k => k.StartsWith("Solid/")), "Rail terminal lists solids");
        Press(Terminal(), "View/Grid/Item" + index);
        Press(Terminal(), "Close");
        var infected = Spawn(tag.Name, 5, 299);
        var other = Spawn(SimHashes.Lead.CreateTag().Name, 7, 317);
        yield return null;
        infected.GetComponent<PrimaryElement>().AddDisease(0, 50, "VaultProbe");
        reserve.Store(infected, true);
        reserve.Store(other, true);
        output.Method("ToggleOutput", tag, Db.Get().Diseases.FoodGerms.Id).GetValue();
        output.Method("ToggleOutput", other.PrefabID(), "").GetValue();
        foreach (float mass in new[] { 20f, 5f, 7f, 20f, 3f })
        {
            output.Method("UpdateRail", 1f).GetValue();
            output.Method("UpdateRail", 1f).GetValue();
            var packet = rails.RemovePickupable(target);
            Require(packet != null && (mass == 7 ? packet.gameObject == other : packet.PrefabID() == tag) &&
                packet.PrimaryElement.Mass == mass &&
                packet.PrimaryElement.DiseaseCount == (mass == 5 ? 50 : 0),
                $"Rail sends {mass} kg and waits on blockage");
            Util.KDestroyGameObject(packet.gameObject);
        }
        station.Sim1000ms(1);
        Require(Rule(station, tag).Field("Left").GetValue<float>() == 43 && reserve.GetUnitsAvailable(tag) == 0,
            "Rail takes shared stock without charging pickup quota");
        input.Property("Selected").SetValue((Tag)"BasicFabric");
    }

    private static IEnumerator CheckVariants(VaultInventory inventory, GameObject liquid, GameObject gas, GameObject gasOut,
        VaultSolidPort deposit, VaultSolidPort withdraw)
    {
        var food = Db.Get().Diseases.FoodGerms.Id;
        var id = SimHashes.DirtyWater;
        var tag = id.CreateTag();
        string key = "Liquid/" + tag.Name;
        string label = tag.ProperNameStripLink();
        string infected = label + "(" + Util.StripTextFormatting(GameUtil.GetFormattedDiseaseName(0)) + ")";
        var stock = Traverse.Create(DefaultNetwork(inventory).Method("GetStock", id).GetValue());
        void Deposit(string strain, float mass, int count) =>
            Traverse.Create(stock.Method("GetBatch", strain).GetValue()).Method("Deposit", mass, 301f, count).GetValue();
        Deposit(food, 24, 240);
        Pins(inventory).Add(key);
        DefaultNetwork(inventory).Field("pinsByStrain").SetValue(false);
        DefaultNetwork(inventory).Method("GetEntries", true).GetValue();
        Require(Pins(inventory).Remove(key) && Pins(inventory).Remove(key + "/" + food),
            "Old material pin expands to both cards");
        Open(null);
        var query = Terminal().Find("Search").GetComponent<TMP_InputField>();
        query.text = label;
        yield return new WaitForSecondsRealtime(0.3f);
        Require(VisibleKeys().Length == 2, "Two polluted water cards");
        foreach (var pair in new[] { (key, label, 350d), (key + "/" + food, infected, 24d) })
        {
            int i = Array.IndexOf(VisibleKeys(), pair.Item1);
            var tile = Terminal().Find("View/Grid/Item" + i);
            Require(tile != null && tile.GetComponentsInChildren<TextMeshProUGUI>().Any(t =>
                t.text.Replace("\n", "") == pair.Item2 && !t.isTextTruncated) &&
                tile.GetComponent<ToolTip>().OnToolTip().Contains(pair.Item3.ToString("N6")),
                "Separate card " + pair.Item2 + " " + pair.Item3);
        }
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "variants.png"));
        yield return new WaitForSecondsRealtime(0.3f);
        query.text = infected;
        Require(VisibleKeys().Single() == key + "/" + food, "Search by strain");
        Press(Terminal(), "Close");
        yield return null;

        SelectTool.Instance.Select(deposit.GetComponent<KSelectable>());
        yield return new WaitForSecondsRealtime(0.3f);
        var side = DetailsScreen.Instance.GetComponentInChildren<VaultOutputScreen>(true);
        var filter = side.transform.Find("Controls/Filter");
        filter.Find("Search").GetComponent<TMP_InputField>().text = label;
        yield return null;
        string variant = tag.Name + "|" + food;
        Press(filter, "View/List/" + variant);
        bool Allows(Tag k) => Traverse.Create(deposit).Method("Allows", k).GetValue<bool>();
        Require(!Allows(tag.Name + "|") && Allows(variant) && filter.Find("View/List/" + tag.Name) != null &&
            filter.Find("View/List/" + variant).GetComponentInChildren<TextMeshProUGUI>().text == infected,
            "Independent filter rows " + label + " and " + infected);
        yield return new WaitForSecondsRealtime(0.3f);
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "variant-filter.png"));
        yield return new WaitForSecondsRealtime(0.3f);
        SelectTool.Instance.Select(null);
        Configure(withdraw, tag.Name + "|", 3);
        Configure(withdraw, variant, 4);
        inventory.Sim1000ms(1);
        Require(Shared(withdraw, tag) == 7 && withdraw.GetComponent<Storage>().Count == 0,
            "Both strain quotas are visible without staging");
        RequestContainer(inventory, withdraw, deposit, tag, 10);
        RequestContainer(inventory, withdraw, deposit, tag, 10);
        var bottles = withdraw.GetComponent<Storage>().items.Where(o => o.PrefabID() == tag)
            .Select(o => o.GetComponent<PrimaryElement>()).ToList();
        Require(bottles.Count == 2 && bottles.Single(e => e.Mass == 3).DiseaseCount == 0 &&
            bottles.Single(e => e.Mass == 4).DiseaseCount == 40, "Separate staged bottles and quotas");
        foreach (Tag k in new Tag[] { variant, tag.Name + "|" })
            Traverse.Create(withdraw).Method("Configure", k, false, 0f, false).GetValue();

        int cell = Grid.PosToCell(liquid);
        Traverse.Create(Game.Instance.logicCircuitManager.GetNetworkForCell(cell)).Field("outputValue").SetValue(1);
        var flow = Conduit.GetFlowManager(ConduitType.Liquid);
        flow.RemoveElement(cell, float.MaxValue);
        liquid.GetComponent<Filterable>().SelectedTag = GameTags.Void;
        Deposit(Db.Get().Diseases.SlimeGerms.Id, 25, 1);
        void Pick(string item)
        {
            int index = Array.IndexOf(VisibleKeys(), item);
            Require(index >= 0, "Select " + item);
            Press(Terminal(), "View/Grid/Item" + index);
        }
        Open(liquid);
        string slime = key + "/" + Db.Get().Diseases.SlimeGerms.Id;
        Pick(slime);
        yield return null;
        var dispense = Dispense(liquid);
        dispense.GetValue();
        var packet = flow.RemoveElement(cell, float.MaxValue);
        Require(packet.mass == 10 && packet.diseaseIdx == 1 && packet.diseaseCount == 1, "Low concentration packet retains its one germ");
        Require(Traverse.Create(stock.Method("GetBatch", "").GetValue()).Field("Mass").GetValue<double>() == 365,
            "Last germ leaving immediately mixes the 15 kg remainder with 350 kg clean stock");
        dispense.GetValue();
        Require(flow.GetContents(cell).mass == 0, "No fallback to other strains or clean stock");
        Deposit(Db.Get().Diseases.SlimeGerms.Id, 2, 10);
        dispense.GetValue();
        packet = flow.RemoveElement(cell, float.MaxValue);
        Require(packet.mass == 2 && packet.diseaseCount == 10, "New deposit leaves former clean remainder separate");
        Pick(key + "/" + food);
        Pick(slime);
        yield return null;
        dispense.GetValue();
        packet = flow.RemoveElement(cell, float.MaxValue);
        Require(packet.mass == 10 && packet.diseaseIdx == 0 && packet.diseaseCount == 100, "Only food poisoning dispensed");
        Pick(key);
        Pick(slime);
        foreach (int germs in new[] { 100, 0, 100, 0 })
        {
            dispense.GetValue();
            dispense.GetValue();
            packet = flow.RemoveElement(cell, float.MaxValue);
            Require(packet.mass == 10 && packet.diseaseCount == germs, "Rotate selected batches past empty and blocked slots " + germs);
            Deposit(germs == 0 ? "" : food, packet.mass, germs);
        }
        Pick(slime);
        Pick(key);
        Pick(key + "/" + food);
        Require(liquid.GetComponent<Filterable>().SelectedTag == GameTags.Void &&
            Traverse.Create(liquid.GetComponent<VaultPort>()).Field("outlets").GetValue() == null,
            "Removing last variant stops output");
        Pick(key + "/" + food);
        Pick(key);
        var salt = SimHashes.SaltWater.CreateTag();
        Pick("Liquid/" + salt.Name);
        foreach (var expected in new[] { id, id, SimHashes.SaltWater })
        {
            dispense.GetValue();
            packet = flow.RemoveElement(cell, float.MaxValue);
            Require(packet.element == expected && packet.mass == 10, "Mixed liquid rotation " + expected);
            var source = Traverse.Create(DefaultNetwork(inventory).Method("GetStock", expected).GetValue());
            Traverse.Create(source.Method("GetBatch", packet.diseaseCount == 0 ? "" : food).GetValue())
                .Method("Deposit", packet.mass, packet.temperature, packet.diseaseCount).GetValue();
        }
        Press(Terminal(), "Close");
        yield return null;
        var copy = Build(LiquidOutConfig.ID, avoidCell: cell);
        yield return null;
        copy.Trigger((int)GameHashes.CopySettings, liquid);
        var copied = Traverse.Create(copy.GetComponent<VaultPort>());
        Require(copied.Method("IsSelected", tag, food).GetValue<bool>() && copied.Method("IsSelected", tag, "").GetValue<bool>() &&
            copied.Method("IsSelected", salt, "").GetValue<bool>(), "Copy mixed outlet filters");
        copied.Method("ToggleOutput", tag, food).GetValue();
        copied.Method("ToggleOutput", tag, "").GetValue();
        Require(copied.Property("Selected").GetValue<Tag>() == salt &&
            Traverse.Create(liquid.GetComponent<VaultPort>()).Property("OutputCount").GetValue<int>() == 3,
            "Removing the first material promotes the next and preserves the original");
        Util.KDestroyGameObject(copy);
        yield return null;
        var air = Conduit.GetFlowManager(ConduitType.Gas);
        air.RemoveElement(cell, float.MaxValue);
        air.AddElement(cell, SimHashes.Oxygen, 1, 295, 0, 42);
        var receive = Traverse.Create(gas.GetComponent<VaultPort>()).Method("Receive");
        Open(gas);
        Pick("Gas/Oxygen");
        yield return null;
        receive.GetValue();
        Require(air.GetContents(cell).diseaseCount == 42, "Clean inlet leaves contaminated gas in place");
        Open(gas);
        Pick("Gas/Oxygen/" + food);
        yield return null;
        receive.GetValue();
        Require(air.GetContents(cell).mass == 0, "Inlet accepts selected incoming strain");
        Open(gasOut);
        Pick("Gas/Oxygen");
        Pick("Gas/Oxygen/" + food);
        Pick("Gas/Hydrogen");
        Press(Terminal(), "Close");
        yield return null;
        var oxygen = Traverse.Create(DefaultNetwork(inventory).Method("GetStock", SimHashes.Oxygen).GetValue());
        var vent = Dispense(gasOut);
        int gasCell = Grid.PosToCell(gasOut);
        air.RemoveElement(gasCell, float.MaxValue);
        foreach (int germs in new[] { 0, 42 })
        {
            vent.GetValue();
            packet = air.RemoveElement(gasCell, float.MaxValue);
            Require(packet.element == SimHashes.Oxygen && packet.mass == 1 && packet.diseaseCount == germs,
                "Oxygen alternates clean and contaminated stock " + germs);
            Traverse.Create(oxygen.Method("GetBatch", germs == 0 ? "" : food).GetValue())
                .Method("Deposit", packet.mass, packet.temperature, germs).GetValue();
        }

        vent.GetValue();
        packet = air.RemoveElement(gasCell, float.MaxValue);
        Require(packet.element == SimHashes.Hydrogen && packet.mass == 1, "Gas rotates to a different material");

        var reserve = inventory.GetComponent<VaultStorage>();
        var metal = SimHashes.Gold.CreateTag();
        foreach (byte strain in new byte[] { byte.MaxValue, 0, 1 })
        {
            var item = Spawn(metal.Name, 10, 300);
            yield return null;
            if (strain != byte.MaxValue)
                item.GetComponent<PrimaryElement>().AddDisease(strain, 50, "VaultProbe");
            reserve.Store(item, true);
        }
        Require(reserve.items.Where(o => o.PrefabID() == metal)
            .Select(o => o.GetComponent<PrimaryElement>().DiseaseIdx).Distinct().Count() == 3,
            "Solid stacks separated by strain");
        Open(null);
        Require(VisibleKeys().Count(k => k.StartsWith("Solid/" + metal.Name)) == 3, "Three solid cards");
        Press(Terminal(), "Close");
        yield return null;
        Log("Variant checks complete");
    }

    // Use a copy of a colony with a vault inlet directly below a water sieve outlet.
    // Loading the save alone clears the stale count, so replay the original packet in memory.
    // Two colonies with suit forges, multiple public outlets and one vault suit.
    // Run paused on a copy so a real duplicant cannot take it between assertions.
    private static void InspectRepairs(VaultInventory inventory)
    {
        Tag tag = AtmoSuitConfig.WORN_ID;
        var network = DefaultNetwork(inventory);
        var ports = Components.BuildingCompletes.Items.Where(b => b.Def.PrefabID == SolidOutConfig.ID)
            .Select(b => b.GetComponent<VaultSolidPort>()).Where(p =>
                Traverse.Create(p.GetComponent<VaultLink>()).Property("Network").GetValue() == network.GetValue()).ToArray();
        var reserve = inventory.GetComponent<VaultStorage>();
        var suit = reserve.items.Single(go => go != null && go.PrefabID() == tag).GetComponent<Pickupable>();
        var worlds = ports.Select(p => p.GetMyWorld()).Distinct().ToArray();
        Require(worlds.Length >= 2 && suit.ReservedAmount == 0, "Shared worn suit across multiple worlds");
        var forge = Components.BuildingCompletes.Items.Where(b => b.Def.PrefabID == SuitFabricatorConfig.ID)
            .Select(b => b.GetComponent<ComplexFabricator>()).First(f =>
                f.GetRecipes().Any(r => r.ingredients.Any(i => i.material == tag) && f.IsRecipeQueued(r)));
        var recipe = forge.GetRecipes().First(r => r.ingredients.Any(i => i.material == tag) && forge.IsRecipeQueued(r));
        var port = ports.First(p => p.GetMyWorld() == forge.GetMyWorld() && p.GetComponent<Operational>().IsOperational &&
            Traverse.Create(p).Method("Allows", (Tag)(tag.Name + "|")).GetValue<bool>());
        float temperature = suit.PrimaryElement.Temperature;
        Require(worlds.All(w => w.worldInventory.GetTotalAmount(tag, false) == 1),
            "Each colony sees one shared repair item");
        int ticket = suit.Reserve("VaultProbe", forge.GetComponent<KPrefabID>().InstanceID, suit.FetchTotalAmount);
        Require(Stage(port, suit, 1) == null && suit.storage == reserve, "Reserved suit remains protected");
        suit.Unreserve("VaultProbe", ticket);
        Require(Stage(port, suit, 1) == suit && suit.PrimaryElement.Temperature == temperature &&
            ports.All(p => Shared(p, tag) == 0), "Same suit, withdrawn once");
        inventory.Sim1000ms(1);
        Require(suit.storage == reserve && Shared(port, tag) == 1, "Unclaimed suit becomes available again");
        var status = forge.GetComponent<FabricatorIngredientStatusManager>();
        status.Sim1000ms(1);
        status.Sim1000ms(1);
        Require(Traverse.Create(status).Field("recipeRequiredResourceBalances")
            .GetValue<Dictionary<ComplexRecipe, Dictionary<Tag, float>>>()[recipe][tag] >= 0,
            "The vanilla repair recipe sees a local worn suit");
    }

    // Use a legacy save with two prefilled liquid stations and a live infected-water pipe.
    private static IEnumerator CheckTransfers(VaultInventory root)
    {
        var original = DefaultNetwork(root);
        string food = Db.Get().Diseases.FoodGerms.Id;
        Traverse Batch(Traverse network, SimHashes id, string strain) => Traverse.Create(Traverse.Create(
            network.Method("GetStock", id).GetValue()).Method("GetBatch", strain).GetValue());
        var water = Batch(original, SimHashes.Water, food);
        double mass = water.Field("Mass").GetValue<double>();
        long germs = water.Field("Germs").GetValue<long>();
        double temperature = water.Field("Temperature").GetValue<double>();
        Log($"Restored food poisoning water {mass:R} kg, {temperature - 273.15:F4} C, {germs} germs");
        var outlets = Components.BuildingCompletes.Items.Where(b => b.Def.PrefabID == LiquidWithdrawConfig.ID).ToList();
        Require(outlets.Count >= 2 && outlets.All(p => p.GetComponent<Storage>().Count == 0) && mass > 10,
            "Restored idle water bottles to shared stock");
        var flow = Conduit.GetFlowManager(ConduitType.Liquid);
        // Let the game connect the existing output fittings, then freeze the live batch.
        ResumeSimulation();
        yield return new WaitForSecondsRealtime(0.8f);
        SpeedControlScreen.Instance.Pause(false);
        mass = water.Field("Mass").GetValue<double>();
        temperature = water.Field("Temperature").GetValue<double>();
        Log($"Before hot input: {mass:R} kg at {temperature - 273.15:F4} C");
        var pipes = Components.BuildingCompletes.Items.Where(b => b.Def.PrefabID == LiquidOutConfig.ID &&
            b.GetComponent<Filterable>().SelectedTag == SimHashes.Water.CreateTag() &&
            Traverse.Create(b.GetComponent<VaultPort>()).Field("Disease").GetValue<string>() == food).ToList();
        foreach (var outlet in pipes)
            Log($"Water outlet {Grid.PosToCell(outlet)}, pipe={flow.HasConduit(Grid.PosToCell(outlet))}, ready={Traverse.Create(outlet.GetComponent<VaultPort>()).Property("Ready").GetValue<bool>()}");
        var pipe = pipes.FirstOrDefault(b => flow.HasConduit(Grid.PosToCell(b)) &&
            Traverse.Create(b.GetComponent<VaultPort>()).Property("Ready").GetValue<bool>()) ??
            pipes.First(b => flow.HasConduit(Grid.PosToCell(b)));
        int cell = Grid.PosToCell(pipe);
        var wire = Game.Instance.logicCircuitManager.GetNetworkForCell(cell);
        if (wire != null) Traverse.Create(wire).Field("outputValue").SetValue(1);
        var operational = pipe.GetComponent<Operational>();
        Log("Outlet flags " + string.Join(", ", operational.Flags.Select(p => p.Key.Name + "=" + p.Value)));
        operational.SetFlag(LogicOperationalController.LogicOperationalFlag, true);
        Require(Traverse.Create(pipe.GetComponent<VaultPort>()).Property("Ready").GetValue<bool>(), "Water outlet enabled");
        water.Method("Deposit", 10f, 317.85f, 387).GetValue();
        flow.RemoveElement(cell, float.MaxValue);
        Dispense(pipe.gameObject).GetValue();
        var packet = flow.GetContents(cell);
        Log($"Pipe {cell}: {packet.mass} kg, {packet.temperature - 273.15:F4} C, {packet.diseaseCount} germs");
        Require(packet.mass > 0 && packet.diseaseCount > 0 &&
            Math.Abs(packet.temperature - (temperature * mass + 3178.5) / (mass + 10)) < 0.0001,
            "Hot input mixes with recovered water before the next real pipe packet");

        Traverse Create(string name) => Traverse.Create(AccessTools.Method(typeof(VaultInventory), "SaveName")
            .Invoke(root, new object[] { null, name }));
        var source = Create("Transfer source");
        var target = Create("Transfer target");
        string Id(Traverse net) => "Network" + net.Field("Id").GetValue<int>();
        source.Field("Joules").SetValue(700d);
        source.Field("Radbolts").SetValue(0.625d);
        var liquid = Batch(source, SimHashes.Water, food);
        liquid.Method("Deposit", 20f, 300f, 200).GetValue();
        var mixed = Batch(target, SimHashes.Water, food);
        mixed.Method("Deposit", 5f, 310f, 50).GetValue();
        Batch(source, SimHashes.Oxygen, "").Method("Deposit", 4f, 293f, 0).GetValue();
        var metal = Spawn(SimHashes.Gold.CreateTag().Name, 30, 299);
        yield return null;
        source.Method("Mark", metal).GetValue();
        root.GetComponent<VaultStorage>().Store(metal, true);
        Traverse.Create(root).Method("Select", source.GetValue()).GetValue();
        Open(null);
        yield return null;
        Transform Window() => GameScreenManager.Instance.ssOverlayCanvas.transform.Find("DimensionalVaultTransfer/Window");
        void StartTransfer()
        {
            Press(Terminal(), "Transfer");
            Press(Window(), "Target");
            Require(Window().Find("Networks/View/List/" + Id(source)) == null, "Target list excludes source");
            Press(Window(), "Networks/View/List/" + Id(target));
        }
        foreach (var close in new[] { "Close", "Editor/Cancel" })
        {
            StartTransfer();
            Press(Window(), "SelectAll");
            Press(Window(), close);
            yield return null;
            Require(Terminal().gameObject.activeInHierarchy && source.Field("Joules").GetValue<double>() == 700 &&
                liquid.Field("Mass").GetValue<double>() == 20, "Cancel leaves balances intact: " + close);
        }
        StartTransfer();
        var window = Window();
        var query = window.Find("Search").GetComponent<TMP_InputField>();
        Press(window, "Source");
        Press(window, "Networks/View/List/" + Id(target));
        Require(Traverse.Create(window.parent.GetComponent<VaultTerminal>()).Field("vault").GetValue() == target.GetValue() &&
            Traverse.Create(window.parent.GetComponent<VaultTerminal>()).Field("destination").GetValue() == source.GetValue(),
            "Source and destination stay distinct on reversal");
        Press(window, "Source");
        Press(window, "Networks/View/List/" + Id(source));
        Press(window, "Categories/Tab3");
        Press(window, "SelectAll");
        Require(Traverse.Create(window.parent.GetComponent<VaultTerminal>()).Field("transfer").GetValue<IDictionary>().Count == 1,
            "Select results chooses only the filtered liquid");
        Press(window, "Clear");
        Press(window, "Categories/Tab0");
        var amount = window.Find("Editor/Amount").GetComponent<TMP_InputField>();
        var confirm = window.Find("Editor/Confirm").GetComponent<Button>();
        query.text = "Water";
        Press(window, "View/Grid/Item0");
        amount.text = "50";
        Require(!confirm.interactable, "Reject overdraft");
        amount.text = "5";
        liquid.Field("Mass").SetValue(4d);
        Press(window, "Editor/Confirm");
        Require(mixed.Field("Mass").GetValue<double>() == 5 && !confirm.interactable, "Confirm rechecks live balances");
        liquid.Field("Mass").SetValue(20d);
        Traverse.Create(window.parent.GetComponent<VaultTerminal>()).Method("ReadInventory").GetValue();
        query.text = "Gold";
        Press(window, "View/Grid/Item0");
        amount.text = "7";
        query.text = "";
        Require(confirm.interactable, "Two filtered amounts ready");
        yield return new WaitForSecondsRealtime(0.3f);
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "transfer.png"));
        yield return new WaitForSecondsRealtime(0.3f);
        Press(window, "Editor/Confirm");
        yield return null;
        Require(mixed.Field("Mass").GetValue<double>() == 10 && mixed.Field("Temperature").GetValue<double>() == 305 &&
            mixed.Field("Germs").GetValue<long>() == 100 && liquid.Field("Mass").GetValue<double>() == 15 &&
            metal.GetComponent<PrimaryElement>().Mass == 23, "Precise solid split and liquid heat and germ conservation");
        StartTransfer();
        Press(Window(), "SelectAll");
        Press(Window(), "Editor/Confirm");
        yield return null;
        Require(source.Property("Empty").GetValue<bool>() && target.Field("Radbolts").GetValue<double>() == 0.625 &&
            target.Field("Joules").GetValue<double>() == 700 && target.Method("Owns", metal).GetValue<bool>() &&
            Batch(target, SimHashes.Oxygen, "").Field("Mass").GetValue<double>() == 4,
            "Select all transfers every available balance including fractional Radbolts");
        Require(Traverse.Create(root).Property("Current").GetValue() == source.GetValue(), "Transfer keeps the source network");
        Press(Terminal(), "Network");
        Press(Terminal(), "Networks/Remove");
        Press(Terminal(), "Networks/Apply");
        Require(Traverse.Create(root).Property("Current").GetValue() == original.GetValue(), "Manual deletion succeeds after transfer");
        Press(Terminal(), "Close");
        var first = outlets[0].GetComponent<VaultSolidPort>();
        var second = outlets[1].GetComponent<VaultSolidPort>();
        Traverse.Create(first).Method("SetMode", false).GetValue();
        var tag = SimHashes.Ethanol.CreateTag();
        Configure(first, tag, 1000);
        Rule(first, tag).Field("Left").SetValue(100f);
        second.Trigger((int)GameHashes.CopySettings, first.gameObject);
        Require(Rule(second, tag).Field("Left").GetValue<float>() == 1000 && Rule(first, tag).Field("Left").GetValue<float>() == 100,
            "Copy the original quota, preserving the source remaining amount");
    }

    private static IEnumerator InspectInlets(VaultInventory inventory)
    {
        var flow = Conduit.GetFlowManager(ConduitType.Liquid);
        var inlet = Components.BuildingCompletes.Items.First(b => b.Def.PrefabID == LiquidInConfig.ID &&
            Grid.Objects[Grid.PosToCell(b), (int)ObjectLayer.Building]?.GetComponent<WaterPurifier>() != null);
        int cell = Grid.PosToCell(inlet);
        var port = Traverse.Create(inlet.GetComponent<VaultPort>());
        var stock = Traverse.Create(DefaultNetwork(inventory).Method("GetStock", SimHashes.Water).GetValue());
        var clean = Traverse.Create(stock.Method("GetBatch", "").GetValue());
        double Mass() => clean.Field("Mass").GetValue<double>();
        var receive = port.Method("Receive");
        var strain = port.Field("Disease");
        var food = Db.Get().Diseases.FoodGerms.Id;
        const float small = 0.08333349227905273f;
        var original = flow.GetContents(cell);
        Log($"Loaded inlet {cell}, {original.mass:R} kg, strain {original.diseaseIdx}, count {original.diseaseCount}");
        Require(flow.HasConduit(cell) && port.Property("Ready").GetValue<bool>(), "Sieve inlet ready");
        port.Property("Selected").SetValue(SimHashes.Water.CreateTag());
        foreach (var mass in new[] { small, 10f })
        {
            flow.SetContents(cell, new ConduitFlow.ConduitContents(SimHashes.Water, mass, 294.358f, byte.MaxValue, 226));
            double before = Mass();
            strain.SetValue(food);
            receive.GetValue();
            Require(flow.GetContents(cell).mass == mass && flow.GetContents(cell).diseaseCount == 226 &&
                Mass() == before, "Food poisoning filter leaves untyped packet alone");
            strain.SetValue("");
            receive.GetValue();
            receive.GetValue();
            Require(flow.IsConduitEmpty(cell) && Mass() == before + mass && clean.Field("Germs").GetValue<long>() == 0,
                $"Clean inlet credits {mass:R} kg once without stale germs");
        }
        var infected = Traverse.Create(stock.Method("GetBatch", food).GetValue());
        long prior = infected.Field("Germs").GetValue<long>();
        flow.SetContents(cell, new ConduitFlow.ConduitContents(SimHashes.Water, 10, 294.358f, 0, 226));
        receive.GetValue();
        Require(flow.GetContents(cell).mass == 10, "Clean filter still blocks real germs");
        strain.SetValue(food);
        receive.GetValue();
        Require(flow.IsConduitEmpty(cell) && infected.Field("Germs").GetValue<long>() == prior + 226,
            "Valid strain and count preserved");

        // Feed a packet before the regular conduit callback and check the same cell afterwards.
        strain.SetValue("*");
        var screen = SpeedControlScreen.Instance;
        Log($"Configured speeds {screen.normalSpeed}/{screen.fastSpeed}/{screen.ultraSpeed}");
        screen.normalSpeed = 1f;
        screen.ultraSpeed = 30f;
        foreach (int speed in new[] { 0, 2 })
        {
            int sent = 0, stuck = 0;
            void Inject(float dt)
            {
                flow.SetContents(cell, new ConduitFlow.ConduitContents(SimHashes.Water, sent++ == 0 ? small : 10f,
                    294.358f, byte.MaxValue, 226));
            }
            void Check(float dt)
            {
                if (!flow.IsConduitEmpty(cell))
                    stuck++;
            }
            flow.AddConduitUpdater(Inject, ConduitFlowPriority.First);
            flow.AddConduitUpdater(Check, ConduitFlowPriority.LastPostUpdate);
            screen.SetSpeed(speed);
            ResumeSimulation();
            float scale = Time.timeScale;
            int target = speed == 0 ? 3 : 30;
            float end = Time.realtimeSinceStartup + 15;
            while (sent < target && Time.realtimeSinceStartup < end)
                yield return null;
            screen.Pause(false);
            flow.RemoveConduitUpdater(Inject);
            flow.RemoveConduitUpdater(Check);
            Require(scale == (speed == 0 ? 1 : 30) && sent >= target && stuck == 0,
                $"Inlet at {scale}x, sent {sent} packets, stuck {stuck}");
        }
    }

    private static IEnumerator CheckRadbolts(VaultInventory inventory)
    {
        var balance = DefaultNetwork(inventory).Field("Radbolts");
        double Stored() => balance.GetValue<double>();
        Require(Stored() == 0, "Older save starts with zero Radbolts");
        var collectorDef = Assets.GetBuildingDef(RadboltCollectorConfig.ID);
        var receiverDef = Assets.GetBuildingDef(RadboltReceiverConfig.ID);
        var emitterDef = Assets.GetBuildingDef(RadboltEmitterConfig.ID);
        bool Free(int c) => Grid.Visible[c] > 0 && Grid.WorldIdx[c] == ClusterManager.Instance.activeWorldId &&
            !Grid.Solid[c] && Grid.Objects[c, (int)ObjectLayer.Building] == null &&
            collectorDef.IsValidPlaceLocation(null, c, Orientation.Neutral, out _);
        int cell = Enumerable.Range(0, Grid.CellCount - 4).First(c => Grid.Radiation[c] > 0 &&
            Grid.Radiation[c] < 5000 && Free(c) && Free(c + 1) && Free(c + 2) && Free(c + 3));
        GameObject Place(BuildingDef def, int pos)
        {
            var go = def.Build(pos, Orientation.Neutral, null, new List<Tag> { SimHashes.Copper.CreateTag() }, 295f, false);
            go.SetActive(true);
            return go;
        }
        var collector = Place(collectorDef, cell).GetComponent<VaultRadboltCollector>();
        var emitter = Place(emitterDef, cell + 1).GetComponent<VaultRadboltEmitter>();
        var receiver = Place(receiverDef, cell + 2).GetComponent<HighEnergyParticlePort>();
        var copy = Place(emitterDef, cell + 3).GetComponent<VaultRadboltEmitter>();
        yield return new WaitForSecondsRealtime(0.4f);
        void Green(Component c, bool enabled) =>
            c.GetComponent<Operational>().SetFlag(LogicOperationalController.LogicOperationalFlag, enabled);
        var op = collector.GetComponent<Operational>();
        foreach (var flag in op.Flags.Keys.ToList()) op.SetFlag(flag, true);
        op.SetFlag(EnergyConsumer.PoweredFlag, false);
        collector.Sim200ms(0.2f);
        op.SetFlag(EnergyConsumer.PoweredFlag, true);
        Green(collector, false);
        collector.Sim200ms(0.2f);
        Require(Stored() == 0, "No production when unpowered or disabled");
        Green(collector, true);
        collector.Sim200ms(0.2f);
        double first = Stored();
        double rads = Grid.Radiation[cell];
        float watts = collector.GetComponent<EnergyConsumer>().WattsUsed;
        Require(first > 0 && first < 1 && Math.Abs(first - rads / 30000) < 0.000001 &&
            Math.Abs(watts - Mathf.Clamp((float)(rads / 600 * 286), 60, 480)) < 0.001,
            $"First partial Radbolt {first:R} from {rads} rads, {watts} W");
        Open(null);
        yield return null;
        Press(Terminal(), "Tab5");
        var card = Terminal().Find("View/Grid/Item0");
        var text = card.GetComponentInChildren<TextMeshProUGUI>();
        Require(VisibleKeys().Single().StartsWith("Radbolts/") && text.text.Contains(first.ToString("#,0.000###")),
            "Particle tab and fractional amount " + text.text);
        collector.Sim200ms(0.2f);
        yield return new WaitForSecondsRealtime(1f);
        Require(Stored() == 2 * first && text.text.Contains(Stored().ToString("#,0.000###")), "Fraction updates before one Radbolt");
        Press(Terminal(), "Close");
        Green(collector, false);
        CameraController.Instance.CameraGoTo(emitter.transform.position, 5f, false);
        SelectTool.Instance.Select(emitter.GetComponent<KSelectable>());
        yield return new WaitForSecondsRealtime(0.4f);
        var selector = DetailsScreen.Instance.GetComponentInChildren<HighEnergyParticleDirectionSideScreen>();
        Require(selector != null && selector.IsValidForTarget(emitter.gameObject), "Vanilla eight-direction screen active");
        selector.Buttons[6].SignalClick(KKeyCode.Mouse0);
        emitter.SetSliderValue(17, 0);
        copy.Trigger((int)GameHashes.CopySettings, emitter.gameObject);
        Require(copy.Direction == EightDirection.Right && copy.GetSliderValue(0) == 17, "Copy emission direction and size");
        copy.SetSliderValue(0, 0);
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "emitter.png"));
        yield return new WaitForSecondsRealtime(0.3f);
        SelectTool.Instance.Select(null);
        balance.SetValue(16.625d);
        emitter.Sim200ms(0.2f);
        Require(Stored() == 16.625, "Insufficient inventory waits for full packet");
        balance.SetValue(17.625d);
        Green(emitter, false);
        emitter.Sim200ms(0.2f);
        Green(receiver, false);
        Require(Stored() == 17.625 && !receiver.InputActive(), "Red disables firing and reception");
        Green(emitter, true);
        emitter.Sim200ms(0.2f);
        Require(Stored() == 0.625, "Only the packet was debited");
        yield return null;
        var bolt = UnityEngine.Object.FindObjectsByType<HighEnergyParticle>(FindObjectsSortMode.None)
            .Single(p => Grid.PosToCell(p) == cell + 1);
        Require(bolt.payload == 17 && Traverse.Create(bolt).Field("direction").GetValue<EightDirection>() == EightDirection.Right,
            "Real Radbolt launched to the right");
        Green(receiver, true);
        bolt.transform.SetPosition(Grid.CellToPosCCC(cell + 2, Grid.SceneLayer.FXFront2));
        bolt.payload -= 0.125f;
        bolt.CheckCollision();
        Require(Stored() == 17.5, "Native collision credited actual fractional payload");
        emitter.Sim200ms(0.2f);
        Require(Stored() == 17.5, "No immediate repeat launch");
        balance.SetValue(0.625d);
        Green(emitter, false);
        // Launch two vanilla packets along the same path. The first receiver must
        // let the second packet reach the downstream receiver on red.
        var sourceDef = Assets.GetBuildingDef(HighEnergyParticleSpawnerConfig.ID);
        int origin = Enumerable.Range(0, Grid.CellCount - Grid.WidthInCells - 5).First(c => Free(c) &&
            sourceDef.IsValidPlaceLocation(null, c, Orientation.Neutral, out _) &&
            Enumerable.Range(Grid.CellAbove(c), 5).All(Free));
        var source = Place(sourceDef, origin).GetComponent<HighEnergyParticleSpawner>();
        int output = Grid.CellAbove(origin);
        var near = Place(receiverDef, output + 2).GetComponent<HighEnergyParticlePort>();
        var far = Place(receiverDef, output + 4).GetComponent<HighEnergyParticlePort>();
        yield return new WaitForSecondsRealtime(0.4f);
        source.Direction = EightDirection.Right;
        CameraController.Instance.CameraGoTo(near.transform.position, 4f, false);
        SelectTool.Instance.Select(near.GetComponent<KSelectable>());
        SpeedControlScreen.Instance.SetSpeed(0);
        float caughtNear = 0, caughtFar = 0;
        near.onParticleCapture += p => caughtNear += p.payload;
        far.onParticleCapture += p => caughtFar += p.payload;
        foreach (bool enabled in new[] { true, false })
        {
            Green(near, enabled);
            double before = Stored();
            source.GetComponent<HighEnergyParticleStorage>().Store(50);
            source.LauncherUpdate(2f);
            ResumeSimulation();
            float deadline = Time.realtimeSinceStartup + 5;
            while (Stored() == before && Time.realtimeSinceStartup < deadline)
                yield return null;
            SpeedControlScreen.Instance.Pause(false);
            float received = enabled ? caughtNear : caughtFar;
            Require(Math.Abs(received - (enabled ? 49.8 : 49.6)) < 0.001 &&
                Stored() == before + received, $"Vanilla generator, near green={enabled}, near={caughtNear}, far={caughtFar}, balance={Stored():R}");
            if (enabled)
            {
                var side = DetailsScreen.Instance.GetComponentInChildren<VaultOutputScreen>();
                side.Render1000ms(0);
                yield return new WaitForSecondsRealtime(0.3f);
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "external.png"));
                yield return new WaitForSecondsRealtime(0.25f);
            }
        }
        SelectTool.Instance.Select(null);
        balance.SetValue(0.625d);
        // Power a fresh collector through the real circuit manager, with no flag overrides.
        var power = DefaultNetwork(inventory).Field("Joules");
        power.SetValue(10000d);
        int live = Enumerable.Range(0, Grid.CellCount).First(c => Grid.Radiation[c] > 1 && Free(c) && Free(c + 1) &&
            Grid.Objects[c, (int)ObjectLayer.Wire] == null && Grid.Objects[c + 1, (int)ObjectLayer.Wire] == null &&
            Grid.Objects[c + 1, (int)ObjectLayer.WireConnectors] == null);
        var powered = Place(collectorDef, live);
        var generator = Place(Assets.GetBuildingDef(PowerOutConfig.ID), live + 1);
        WireAt(live);
        WireAt(live + 1);
        yield return new WaitForSecondsRealtime(0.3f);
        // Building two wire tiles directly skips the wire drag tool's link step.
        var wires = Game.Instance.electricalConduitSystem;
        wires.SetConnections(UtilityConnections.Right, live, true);
        wires.SetConnections(UtilityConnections.Left, live + 1, true);
        SelectTool.Instance.Select(powered.GetComponent<KSelectable>());
        CameraController.Instance.CameraGoTo(powered.transform.position, 5f, false);
        ResumeSimulation();
        yield return new WaitForSecondsRealtime(2.0f);
        SpeedControlScreen.Instance.Pause(false);
        Log($"Rads {Grid.Radiation[live]}, J {power.GetValue<double>()}, circuit {powered.GetComponent<EnergyConsumer>().CircuitID}/{generator.GetComponent<VaultGenerator>().CircuitID}, " +
            string.Join(", ", powered.GetComponent<Operational>().Flags.Select(p => p.Key.Name + "=" + p.Value)));
        double collected = Stored() - 0.625;
        Require(collected > 0 && power.GetValue<double>() < 10000 &&
            powered.GetComponent<EnergyConsumer>().WattsUsed > 0, $"Powered collector stored {collected:R} through live circuit");
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "collector.png"));
        yield return new WaitForSecondsRealtime(0.3f);
        SelectTool.Instance.Select(null);
        Util.KDestroyGameObject(powered);
        Util.KDestroyGameObject(generator);
        Util.KDestroyGameObject(Grid.Objects[live, (int)ObjectLayer.Wire]);
        Util.KDestroyGameObject(Grid.Objects[live + 1, (int)ObjectLayer.Wire]);
        yield return new WaitForSecondsRealtime(0.3f);
        balance.SetValue(0.625d);
        Log("Radbolt checks complete");
    }

    // Inclusive timings on the simulation thread. Install only for a profiling run.
    private sealed class Timer
    {
        internal long Ticks;
        internal int Calls;
    }

    private static readonly Dictionary<System.Reflection.MethodBase, Timer> timers = new();
    private static void BeginTiming(out long __state) => __state = System.Diagnostics.Stopwatch.GetTimestamp();

    private static void EndTiming(System.Reflection.MethodBase __originalMethod, long __state)
    {
        long ticks = System.Diagnostics.Stopwatch.GetTimestamp() - __state;
        var timer = timers[__originalMethod];
        timer.Ticks += ticks;
        timer.Calls++;
    }

    private static bool compareTargets;
    private static int comparisons, hits, differences;
    private static readonly HashSet<SolidTransferArm> sampledArms = new();
    private static readonly HashSet<Pickupable> uniqueStock = new();
    private static int vaultCandidates, maxStations;

    private static void CompareTargets(SolidTransferArm __instance, List<Pickupable> ___pickupables,
        Storage destination, FetchChore chore, Pickupable __result, bool __runOriginal)
    {
        if (!compareTargets || __runOriginal)
            return;
        if (sampledArms.Add(__instance))
        {
            var stations = new HashSet<Storage>();
            foreach (var item in ___pickupables)
                if (item.storage is VaultStorage store)
                {
                    stations.Add(store);
                    uniqueStock.Add(item);
                    vaultCandidates++;
                }
            maxStations = Math.Max(maxStations, stations.Count);
        }
        comparisons++;
        if (__result != null) hits++;
        if (!ReferenceEquals(__result, FetchManager.FindFetchTarget(___pickupables, destination, chore)))
            differences++;
    }

    private static int manualJobs, armJobs, blockedStacks, armStacks, emptyJobs, pickupErrors;

    // Sample the real grouped job before and after the vault's reservation filter.
    private static void BeforeFilter(ref Chore.Precondition.Context ___rootContext, List<Pickupable> ___fetchables,
        out int __state)
    {
        bool arm = ___rootContext.consumerState.hasSolidTransferArm;
        if (arm) armJobs++;
        else manualJobs++;
        int restricted = 0;
        foreach (var item in ___fetchables)
            if (item != null && item.storage is VaultStorage store && store.automatable != null &&
                store.automatable.GetAutomationOnly())
                restricted++;
        if (arm) armStacks += restricted;
        else blockedStacks += restricted;
        __state = ___fetchables.Count - (arm ? 0 : restricted);
        if (__state == 0 && restricted > 0) emptyJobs++;
    }

    private static void AfterFilter(List<Pickupable> ___fetchables, int __state)
    {
        if (___fetchables.Count != __state) pickupErrors++;
    }

    private static void InstallTimers(Harmony harmony)
    {
        var reserve = AccessTools.Method(typeof(FetchAreaChore.StatesInstance), "ReservePickupables");
        harmony.Patch(reserve, prefix: new HarmonyMethod(typeof(VaultProbe), nameof(BeforeFilter)) { priority = Priority.First });
        harmony.Patch(reserve, prefix: new HarmonyMethod(typeof(VaultProbe), nameof(AfterFilter)) { priority = Priority.Last });
        foreach (var name in new[] {
            "VaultInventory.FindFluid", "VaultSolidPort.StageFluid", "VaultNetwork.SupplyRepairs",
            "VaultInventory.FindStock", "VaultInventory.Dispatch", "VaultNetwork.ReturnIdleItems",
            "VaultInventory.FindMeal", "VaultInventory.ServeMeal", "VaultInventory.SharedAmount",
            "VaultNetwork.ReclaimStock", "VaultNetwork.RefreshSensors", "VaultNetwork.GetEntries",
            "VaultPort.UpdateRail", "OutletGroup.Dispense", "InletGroup.Receive", "VaultSolidPort.Sim1000ms",
            "VaultStorage.FindAvailable", "VaultPickupGroups.Prefix", "FetchManager.UpdatePickups",
            "GlobalChoreProvider.UpdateFetches", "GlobalChoreProvider.CollectChores", "SolidTransferArm.BatchUpdate",
            "SolidTransferArm.Sim", "SolidTransferArm.FindFetchTarget",
            "Game.Update", "Game.LateUpdate", "WorldInventory.Update" })
        {
            var parts = name.Split('.');
            var type = typeof(VaultInventory).Assembly.GetType(typeof(VaultInventory).Namespace + "." + parts[0])
                ?? typeof(Game).Assembly.GetType(parts[0]);
            var method = type.GetMethod(parts[1], System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static |
                System.Reflection.BindingFlags.Instance);
            if (method == null) continue; // Compare builds with different supply implementations.
            if (name == "SolidTransferArm.FindFetchTarget")
                harmony.Patch(method, postfix: new HarmonyMethod(typeof(VaultProbe), nameof(CompareTargets)));
            timers.Add(method, new Timer());
            harmony.Patch(method, new HarmonyMethod(typeof(VaultProbe), nameof(BeginTiming)) { priority = Priority.First },
                new HarmonyMethod(typeof(VaultProbe), nameof(EndTiming)));
        }
    }

    private static IEnumerator Profile(VaultInventory root)
    {
        // Only change the running copy. Never write the modified colony back.
        var path = Path.Combine(folder, "arm-limit");
        int limit = File.Exists(path) ? int.Parse(File.ReadAllText(path)) : int.MaxValue;
        var arms = UnityEngine.Object.FindObjectsByType<SolidTransferArm>(FindObjectsSortMode.None);
        foreach (var group in arms.GroupBy(a => a.pickupRange))
            Log($"Range {group.Key}: {group.Count()} arms");
        int changed = 0;
        foreach (var arm in arms)
        {
            if (arm.pickupRange <= limit ||
                !(arm.GetComponent("DirectionalTransferArmControl") is IMultiSliderControl control))
                continue;
            var sliders = control.sliderControls;
            for (int i = 0; i < sliders.Length; i++)
                if (sliders[i].GetSliderValue(i) > limit)
                    sliders[i].SetSliderValue(limit, i);
            changed++;
        }
        if (limit < int.MaxValue)
            Require(changed > 0 && arms.All(a => a.pickupRange <= limit), $"Capped {changed} arms at {limit}");
        Log($"Frame target {Application.targetFrameRate}, vSync {QualitySettings.vSyncCount}, max dt {Time.maximumDeltaTime}");
        var stations = UnityEngine.Object.FindObjectsByType<VaultSolidPort>(FindObjectsSortMode.None);
        foreach (var group in stations.GroupBy(p => p.gameObject.PrefabID()))
            Log($"{group.Key}: {group.Count()} stations, {group.Sum(p => p.GetComponent<VaultStorage>().items.Count)} stacks");
        foreach (var group in UnityEngine.Object.FindObjectsByType<VaultPort>(FindObjectsSortMode.None)
            .GroupBy(p => p.gameObject.PrefabID()))
            Log($"{group.Key}: {group.Count()} ports");
        Log($"Reserve stacks {root.GetComponent<VaultStorage>().items.Count}, sensors {UnityEngine.Object.FindObjectsByType<VaultSensor>(FindObjectsSortMode.None).Length}");
        var screen = SpeedControlScreen.Instance;
        screen.ultraSpeed = 10f;
        var waiting = UnityEngine.Object.FindObjectsByType<SuitLocker>(FindObjectsSortMode.None)
            .Where(d => d.GetMyWorld().IsModuleInterior && d.GetStoredOutfit() == null &&
                d.GetComponent<Automatable>()?.GetAutomationOnly() == true &&
                Traverse.Create(d).Field("fetchChore").GetValue<FetchChore>() != null).ToArray();
        Log($"Rocket docks awaiting automatic delivery: {waiting.Length}");
        screen.SetSpeed(2);
        compareTargets = true;
        ResumeSimulation();
        yield return new WaitForSecondsRealtime(4);
        compareTargets = false;
        int cachedArms = 0;
        foreach (var arm in arms)
        {
            var control = arm.GetComponent("DirectionalTransferArmControl");
            if (control != null && Traverse.Create(control).Field("worldIds").GetValue<byte[]>() != null)
                cachedArms++;
        }
        Log($"Large reach snapshots: {cachedArms}");
        Log($"Compared {comparisons} accelerated searches ({hits} hits), {differences} differences");
        Require(differences == 0, "Same pickup as full search");
        Log($"First indexed search per arm: {sampledArms.Count} arms, up to {maxStations} vault stores per arm, " +
            $"{uniqueStock.Count} distinct stacks in {vaultCandidates} candidate slots");
        uniqueStock.Clear();
        sampledArms.Clear();
        foreach (var timer in timers.Values)
        {
            timer.Calls = 0;
            timer.Ticks = 0;
        }
        var watch = System.Diagnostics.Stopwatch.StartNew();
        float start = GameClock.Instance.GetTime();
        var frameTimes = new List<double>();
        double last = 0;
        while (watch.Elapsed.TotalSeconds < 15)
        {
            yield return null;
            double now = watch.Elapsed.TotalMilliseconds;
            frameTimes.Add(now - last);
            last = now;
        }
        double elapsed = watch.Elapsed.TotalSeconds;
        double sim = GameClock.Instance.GetTime() - start;
        Log($"Grouped pickup: manual jobs {manualJobs}, arms {armJobs}, blocked {blockedStacks}, " +
            $"allowed for arms {armStacks}, empty after filtering {emptyJobs}, mismatches {pickupErrors}");
        Require(pickupErrors == 0 && emptyJobs == 0, "Grouped pickup respects automation-only storage");
        frameTimes.Sort();
        int frames = frameTimes.Count;
        Log($"Median frame {frameTimes[frames / 2]:F1} ms, p95 {frameTimes[frames * 95 / 100]:F1} ms, max {frameTimes[frames - 1]:F1} ms");
        Log($"Scale {Time.timeScale}, {sim:F2} sim seconds in {elapsed:F2}s, {frames / elapsed:F1} fps");
        Require(Time.timeScale == 10 && sim > 0, "Simulation advanced at requested setting");
        var filled = waiting.Where(d => d.GetStoredOutfit() != null).ToArray();
        Log($"Rocket docks filled: {filled.Length}/{waiting.Length}, reserve {root.GetComponent<VaultStorage>().Count}, " +
            $"public solid stacks {stations.Where(p => p.PrefabID() == SolidOutConfig.ID).Sum(p => p.GetComponent<Storage>().Count)}");
        if (File.Exists(Path.Combine(folder, "rocket-docks")))
            Require(waiting.Length >= 3 && filled.Length == waiting.Length &&
                filled.Select(d => d.GetStoredOutfit().InstanceID).Distinct().Count() == filled.Length,
                "All waiting rocket docks received distinct suits");
        foreach (var pair in timers.OrderByDescending(p => p.Value.Ticks))
        {
            double ms = pair.Value.Ticks * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            Log($"{pair.Key.DeclaringType.Name}.{pair.Key.Name}: {pair.Value.Calls} calls, {ms:F2} ms, {ms / sim:F3} ms/sim second");
        }
    }

    // Use a fresh colony with DLC3, a regular duplicant, free building space and no vault ports.
    private static IEnumerator CheckSolidSupply(VaultInventory root)
    {
        void PriorityOf(Component building, int value) => building.GetComponent<Prioritizable>()
            .SetMasterPriority(new PrioritySetting(PriorityScreen.PriorityClass.basic, value));
        void Filter(VaultSolidPort port, Tag tag, bool allow) =>
            Traverse.Create(port).Method("SetFilter", new[] { tag }, allow).GetValue();

        var reserve = root.GetComponent<VaultStorage>();
        Require(reserve.Count == 0 && !Components.BuildingCompletes.Items.Any(b => b.Def.PrefabID == SolidOutConfig.ID),
            "Fresh colony with no existing solid supply");
        var plot = Build(PlanterBoxConfig.ID).GetComponent<PlantablePlot>();
        var first = Build(SolidOutConfig.ID, minRange: 6).GetComponent<VaultSolidPort>();
        var second = Build(SolidOutConfig.ID, avoidCell: Grid.PosToCell(first)).GetComponent<VaultSolidPort>();
        var inlet = Build(SolidInConfig.ID).GetComponent<VaultSolidPort>();
        var locker = Build(StorageLockerConfig.ID).GetComponent<Storage>();
        var worker = Components.LiveMinionIdentities.Items.First();
        var bionic = new MinionStartingStats(BionicMinionConfig.MODEL, false).Deliver(worker.transform.position);
        yield return null;
        SpeedControlScreen.Instance.SetSpeed(2);
        ResumeSimulation();
        yield return new WaitForSecondsRealtime(3);
        SpeedControlScreen.Instance.Pause(false);
        var world = first.GetMyWorld().worldInventory;
        var equipmentChecks = CheckEquipment(root, first, worker);
        while (equipmentChecks.MoveNext()) yield return equipmentChecks.Current;
        Tag metal = SimHashes.Tungsten.CreateTag();
        var ore = Spawn(metal.Name, 10, 293).GetComponent<Pickupable>();
        var loose = Spawn(metal.Name, 1, 293).GetComponent<Pickupable>();
        var balm = Spawn(LubricationStickConfig.ID, 2, 293).GetComponent<Pickupable>();
        var tallow = Spawn(TallowLubricationStickConfig.ID, 1, 293).GetComponent<Pickupable>();
        var meal = Spawn("MushBar", 2, 293).GetComponent<Edible>();
        var bank = Spawn(DisposableElectrobankConfig.ID_METAL_ORE, 1, 293).GetComponent<Electrobank>();
        var isolatedBank = Spawn(DisposableElectrobankConfig.ID_METAL_ORE, 1, 293).GetComponent<Electrobank>();
        var seed = Spawn(BasicSingleHarvestPlantConfig.SEED_ID, 2, 293).GetComponent<Pickupable>();
        yield return null;
        locker.Store(ore.gameObject, true);
        PriorityOf(locker, 5);
        PriorityOf(inlet, 1);
        Filter(inlet, metal, true);
        inlet.Sim1000ms(1);
        var order = Traverse.Create(inlet).Field("filterFetch").GetValue<FetchList2>().FetchOrders.Single().Chores.First();
        bool Accepts(Pickupable item) => FetchManager.IsFetchablePickup(item, order, order.destination);
        Require(!Accepts(ore) && Accepts(loose), "Priority 1 accepts debris but leaves priority 5 storage alone");
        PriorityOf(inlet, 5);
        Require(!Accepts(ore), "Equal priority blocks storage transfers");
        PriorityOf(inlet, 9);
        Require(Accepts(ore), "Existing order sees raised priority");
        Traverse.Create(inlet).Method("SetMode", false).GetValue();
        Configure(inlet, metal, 10, true);
        PriorityOf(inlet, 1);
        inlet.Sim1000ms(1);
        Require(Rule(inlet, metal).Field("Fetch").GetValue() == null, "Exact batch excludes protected bin stock");
        PriorityOf(inlet, 9);

        var dupe = Components.LiveMinionIdentities.Items.Select(m => m.GetComponent<ChoreConsumer>()).First(c =>
        {
            bool a = c.GetNavigationCost(first.GetComponent<Storage>(), out int x);
            bool b = c.GetNavigationCost(second.GetComponent<Storage>(), out int y);
            return a && b && x != y;
        });
        dupe.GetNavigationCost(first.GetComponent<Storage>(), out int firstCost);
        dupe.GetNavigationCost(second.GetComponent<Storage>(), out int secondCost);
        var near = firstCost < secondCost ? first : second;
        var far = near == first ? second : first;
        Log($"Outlet costs {firstCost}, {secondCost}");
        Filter(near, metal, true);
        Filter(far, metal, true);
        PriorityOf(near, 1);
        PriorityOf(far, 1);
        reserve.Store(loose.gameObject, true);
        var refill = new FetchChore(Db.Get().ChoreTypes.StorageFetch, locker, 1, new HashSet<Tag> { metal },
            FetchChore.MatchCriteria.MatchID, Tag.Invalid);
        Pickupable Locate()
        {
            Traverse.Create(root).Method("BeginSearch").GetValue();
            var args = new object[] { new Chore.Precondition.Context(refill, dupe.consumerState, false), 0, false };
            if (!(bool)AccessTools.Method(typeof(VaultInventory), "FindStock").Invoke(root, args)) return null;
            return (Pickupable)((Chore.Precondition.Context)args[0]).data;
        }
        Require(Locate() == null, "No return trip from priority 1 outlet to bin drained by priority 9 inlet");
        Traverse.Create(inlet).Method("SetMode", true).GetValue();
        Require(Locate() == null, "Automatic inlet also blocks the return trip");
        PriorityOf(inlet, 1);
        PriorityOf(near, 5);
        PriorityOf(far, 5);
        Require(Locate() == null, "Equal output and storage priorities block refill");
        PriorityOf(far, 1);
        Require(Locate() == loose, "Higher priority bin can request vault stock");
        var isolated = AccessTools.Method(typeof(VaultInventory), "SaveName").Invoke(root, new object[] { null, "Nearby" });
        Traverse.Create(near.GetComponent<VaultLink>()).Method("Connect", isolated).GetValue();
        Traverse.Create(isolated).Method("TransferFrom", locker, ore.gameObject).GetValue();
        PriorityOf(near, 1);
        Require(Locate() == ore, "Closest eligible network wins over earlier stock");
        near.GetComponent<Automatable>().SetAutomationOnly(true);
        Require(Locate() == loose, "Manual fetch skips nearer automation-only station");
        refill.Cancel("Probe complete");
        Filter(inlet, metal, false);

        isolatedBank.RemovePower(60000, false);
        locker.Store(isolatedBank.gameObject, true);
        Traverse.Create(isolated).Method("TransferFrom", locker, isolatedBank.gameObject).GetValue();
        reserve.Store(seed.gameObject, true);
        reserve.Store(meal.gameObject, true);
        reserve.Store(bank.gameObject, true);
        Tag seedId = seed.PrefabID();
        Tag variant = seed.GetComponent<MutantPlant>().SubSpeciesID;
        SelectTool.Instance.Select(plot.GetComponent<KSelectable>());
        yield return new WaitForSecondsRealtime(0.25f);
        var planter = Traverse.Create(UnityEngine.Object.FindFirstObjectByType<PlanterSideScreen>());
        float ListedSeeds() => planter.Method("GetAvailableAmount", seedId).GetValue<float>();
        float listedBefore = ListedSeeds();
        var rations = WorldResourceAmountTracker<RationTracker>.Get();
        var power = WorldResourceAmountTracker<ElectrobankTracker>.Get();
        float foodBefore = rations.CountAmount(null, world);
        float bankBefore = power.CountAmount(null, world);
        float specificBefore = rations.CountAmountForItemWithID(meal.FoodID, world);
        int seedBefore = world.GetCountWithAdditionalTag(seedId, variant);
        foreach (var id in new[] { seedId, meal.PrefabID(), bank.PrefabID() }) Filter(far, id, true);
        Require(ListedSeeds() == listedBefore + 2 && world.GetTotalAmount(variant, true) >= 2 &&
            world.GetCountWithAdditionalTag(seedId, variant) > seedBefore &&
            world.GetCountWithAdditionalTag(seedId, (Tag)"VaultProbeMissingVariant") == 0,
            "Planter lists two seeds and accepts only matching subspecies");
        var counts = new Dictionary<string, float>();
        float calories = rations.CountAmount(counts, world);
        Log($"Food {foodBefore} -> {calories}, expected +{meal.Calories}, banks {bankBefore} -> {power.CountAmount(null, world)}");
        Require(Mathf.Approximately(calories - foodBefore, meal.Calories) && counts[meal.FoodID] >= 2 &&
            rations.CountAmountForItemWithID(meal.FoodID, world) - specificBefore == meal.Calories, "Ration meter and food detail");
        Require(power.CountAmount(null, world) - bankBefore == bank.Charge, "Native meter skips inaccessible half-charged bank");
        SelectTool.Instance.Select(null);
        var sensor = bionic.GetComponent<Sensors>().GetSensor<ClosestElectrobankSensor>();
        sensor.Update();
        Require(sensor.GetItem() == bank && reserve.items.Contains(bank.gameObject), "Bionic sensor finds unstaged metal power bank");
        far.GetComponent<Automatable>().SetAutomationOnly(true);
        sensor.Update();
        Require(sensor.GetItem() != bank, "Automation-only bank cannot be reloaded manually");
        far.GetComponent<Automatable>().SetAutomationOnly(false);
        reserve.Store(balm.gameObject, true);
        reserve.Store(tallow.gameObject, true);
        var oil = bionic.GetSMI<BionicOilMonitor.Instance>();
        var lubricant = bionic.GetComponent<Sensors>().GetSensor<ClosestLubricantSensor>();
        var forbidden = bionic.GetComponent<ConsumableConsumer>().forbiddenTagSet;
        foreach (var stick in new[] { balm, tallow })
        {
            Filter(far, stick.PrefabID(), true);
            forbidden.Remove(stick.PrefabID());
            lubricant.Update();
            Require(lubricant.GetItem() == stick && stick.storage == reserve, "Sensor locates " + stick.PrefabID());
            forbidden.Add(stick.PrefabID());
            lubricant.Update();
            Require(lubricant.GetItem() == null, "Bionic permissions block " + stick.PrefabID());
        }
        forbidden.Remove(balm.PrefabID());
        far.GetComponent<Automatable>().SetAutomationOnly(true);
        lubricant.Update();
        Require(lubricant.GetItem() == null, "Automation-only station blocks balm");
        far.GetComponent<Automatable>().SetAutomationOnly(false);
        lubricant.Update();
        oil.SetOilMassValue(1);
        var monitor = bionic.GetSMI<BionicBatteryMonitor.Instance>();
        monitor.ConsumePower(monitor.CurrentCharge - 60000);
        var diner = dupe.gameObject;
        var eater = diner.GetComponent<ConsumableConsumer>();
        foreach (var prefab in Assets.GetPrefabsWithTag(GameTags.Edible))
            eater.forbiddenTagSet.Add(prefab.PrefabID());
        eater.forbiddenTagSet.Remove(meal.PrefabID());
        var foodSensor = diner.GetComponent<Sensors>().GetSensor<ClosestEdibleSensor>();
        foodSensor.Update();
        Require(foodSensor.GetEdible() == meal, "Duplicant sensor selects allowed vault food");
        var hunger = Db.Get().Amounts.Calories.Lookup(diner);
        hunger.SetValue(300000);
        PriorityOf(plot, 9);
        plot.CreateOrder(seedId, variant);
        Require(plot.ValidPlant && plot.GetActiveRequest != null, "Planter accepts order");
        ResumeSimulation();
        for (int i = 0; i < 160 && (plot.Occupant == null || !monitor.storage.items.Contains(bank.gameObject) ||
            hunger.value <= 300000 || oil.CurrentOilMass <= 1); i++)
            yield return new WaitForSecondsRealtime(0.25f);
        SpeedControlScreen.Instance.Pause(false);
        Log($"Oil {oil.CurrentOilMass}, balm {balm.TotalAmount}, hunger {hunger.value}");
        Log($"Plant {plot.Occupant}, seed stock {Shared(far, seedId)}, banks {monitor.ChargedElectrobankCount}, charge {monitor.CurrentCharge}");
        Require(monitor.storage.items.Contains(bank.gameObject), "Bionic duplicant collected and installed the metal power bank");
        Require(plot.Occupant != null, "Duplicant delivered vault seed to planter");
        Require(hunger.value > 300000 && Shared(far, "MushBar") < 2, "Duplicant ate a vault meal");

        Require(oil.CurrentOilMass > 1 && balm.TotalAmount == 1 && tallow.storage == reserve,
            "Bionic duplicant used one whole permitted balm from a stack");
        forbidden.Add(balm.PrefabID());
        forbidden.Remove(tallow.PrefabID());
        oil.SetOilMassValue(1);
        lubricant.Update();
        ResumeSimulation();
        for (int i = 0; i < 100 && oil.CurrentOilMass <= 1; i++)
            yield return new WaitForSecondsRealtime(0.25f);
        SpeedControlScreen.Instance.Pause(false);
        Require(oil.CurrentOilMass > 1 && reserve.GetUnitsAvailable(TallowLubricationStickConfig.ID) == 0,
            "Bionic duplicant used tallow gear balm");

        // The farther outlet for a duplicant can be submerged and inaccessible to Flydos.
        var droneOutlet = Grid.Element[Grid.PosToCell(far)].IsGas ? far : near;
        var otherOutlet = droneOutlet == far ? near : far;
        otherOutlet.GetComponent<Automatable>().SetAutomationOnly(true);
        var drone = Util.KInstantiate(Assets.GetPrefab(FetchDroneConfig.ID), droneOutlet.transform.position);
        drone.SetActive(true);
        var droneBank = Spawn(DisposableElectrobankConfig.ID_METAL_ORE, 1, 293);
        yield return null;
        drone.GetComponents<Storage>().Single(s => s.storageID == GameTags.ChargedPortableBattery).Store(droneBank, true);
        ResumeSimulation();
        yield return new WaitForSecondsRealtime(3);
        SpeedControlScreen.Instance.Pause(false);
        var navigator = drone.GetComponent<Navigator>();
        if (navigator.GetNavigationCost(locker) == -1)
        {
            locker = Build(StorageLockerConfig.ID, reachableBy: navigator).GetComponent<Storage>();
            yield return null;
        }
        locker.GetComponent<TreeFilterable>().AcceptedTags.Add(metal);
        var request = new FetchList2(locker, Db.Get().ChoreTypes.StorageFetch);
        request.Add(metal, null, 1);
        bool delivered = false;
        PriorityOf(locker, 9);
        request.Submit(() => delivered = true, false);
        var consumer = drone.GetComponent<ChoreConsumer>();
        var driver = drone.GetComponent<ChoreDriver>();
        driver.StopChore();
        Require(consumer.GetNavigationCost(droneOutlet.GetComponent<Storage>(), out _) && navigator.GetNavigationCost(locker) >= 0,
            "Flydo can reach the outlet and storage bin");
        GlobalChoreProvider.Instance.UpdateFetches(navigator);
        Game.Instance.fetchManager.UpdatePickups(navigator, consumer.consumerState.worker);
        Chore.Precondition.Context job = default;
        var manual = droneOutlet.GetComponent<Automatable>();
        manual.SetAutomationOnly(true);
        Require(!consumer.FindNextChore(ref job) || job.data is not Pickupable blocked || blocked.PrefabID() != metal,
            "Flydo skips automation-only stock");
        manual.SetAutomationOnly(false);
        job = default;
        Require(consumer.FindNextChore(ref job) && job.data is Pickupable pickup &&
            pickup.storage == droneOutlet.GetComponent<Storage>() && pickup.PrefabID() == metal,
            "Flydo selects the permitted outlet");
        driver.SetChore(job);
        ResumeSimulation();
        for (int i = 0; i < 80 && !delivered; i++)
            yield return new WaitForSecondsRealtime(0.25f);
        SpeedControlScreen.Instance.Pause(false);
        Require(delivered && locker.GetUnitsAvailable(metal) == 1, "Flydo delivered vault stock");
    }

    private static IEnumerator CheckEquipment(VaultInventory root, VaultSolidPort outlet, MinionIdentity worker)
    {
        var reserve = root.GetComponent<VaultStorage>();
        var manual = outlet.GetComponent<Automatable>();
        var equipment = worker.GetEquipment();
        SelectTool.Instance.Select(worker.GetComponent<KSelectable>());
        yield return new WaitForSecondsRealtime(0.3f);
        var ownables = DetailsScreen.Instance.GetComponentInChildren<OwnablesSidescreen>(true);
        foreach (string id in new[] { CustomClothingConfig.ID, AtmoSuitConfig.ID })
        {
            var gear = Spawn(id, 1, 293).GetComponent<Equippable>();
            yield return null;
            reserve.Store(gear.gameObject, true);
            var slot = equipment.GetSlot(gear.slot);
            Traverse.Create(ownables).Method("ActivateSecondSidescreen", slot).GetValue();
            yield return null;
            var list = UnityEngine.Object.FindFirstObjectByType<OwnablesSecondSideScreen>();
            var rows = Traverse.Create(list).Field("itemRows").GetValue<List<OwnablesSecondSideScreenRow>>();
            OwnablesSecondSideScreenRow Row() => rows.SingleOrDefault(row => row.item == gear);
            Require(Row() == null, "Filtered equipment hidden " + id);
            Traverse.Create(outlet).Method("SetFilter", new Tag[] { id }, true).GetValue();
            manual.SetAutomationOnly(true);
            list.RefreshItemListOptions();
            Require(Row() == null, "Automation-only equipment hidden " + id);
            manual.SetAutomationOnly(false);
            list.RefreshItemListOptions();
            Require(Row() != null && reserve.items.Contains(gear.gameObject), "Listed without staging " + id);
            void Click() => Traverse.Create(Row()).Method("OnMultitoggleClicked").GetValue();
            manual.SetAutomationOnly(true);
            Click();
            Require(Row() == null && !gear.IsAssigned() && reserve.items.Contains(gear.gameObject),
                "Recheck permissions on a stale equipment row " + id);
            manual.SetAutomationOnly(false);
            list.RefreshItemListOptions();
            Click();
            root.Sim1000ms(1);
            Require(slot.assignable == gear && outlet.GetComponent<Storage>().items.Contains(gear.gameObject),
                "Assignment holds the selected equipment at the outlet " + id);
            Click();
            root.Sim1000ms(1);
            Require(!gear.IsAssigned() && reserve.items.Contains(gear.gameObject), "Cancelled equipment returned " + id);
            list.RefreshItemListOptions();
            Click();
            DetailsScreen.Instance.ClearSecondarySideScreen();
            ResumeSimulation();
            for (int i = 0; i < 100 && !gear.isEquipped; i++)
                yield return new WaitForSecondsRealtime(0.25f);
            SpeedControlScreen.Instance.Pause(false);
            Require(gear.isEquipped && slot.assignable == gear && gear.GetComponent<Pickupable>().storage == null,
                "Duplicant collected and equipped " + id);
            gear.Unassign();
            Util.KDestroyGameObject(gear.gameObject);
        }
        SelectTool.Instance.Select(null);
    }

    // Run on a copy of an existing colony. Keep the test stack in a separate
    // network so native merges cannot change the player's original ice stacks.
    private static IEnumerator CheckInsulation(VaultInventory root)
    {
        var reserve = root.GetComponent<VaultStorage>();
        var ice = SimHashes.Ice.CreateTag();
        var original = reserve.items.Where(go => go != null && go.PrefabID() == ice)
            .Select(go => go.GetComponent<PrimaryElement>())
            .Select(pe => (Item: pe, pe.Mass, pe.Temperature)).ToList();
        Log($"Loaded {reserve.Count} stored items, {original.Count} ice stacks, {original.Sum(s => (double)s.Mass):F3} kg");
        var network = Traverse.Create(AccessTools.Method(typeof(VaultInventory), "SaveName")
            .Invoke(root, new object[] { null, "Insulation probe" }));
        var stack = Spawn(ice.Name, 300, 140);
        var heat = stack.GetComponent<SimTemperatureTransfer>();
        var pe = stack.GetComponent<PrimaryElement>();
        ResumeSimulation();
        float deadline = Time.realtimeSinceStartup + 10;
        while (!Sim.IsValidHandle(heat.SimHandle) && Time.realtimeSinceStartup < deadline) yield return null;
        SpeedControlScreen.Instance.Pause(false);
        Require(Sim.IsValidHandle(heat.SimHandle), "Loose ice exchanges heat before deposit");
        Require(reserve.items.Where(go => go != null).All(go =>
            !go.TryGetComponent<SimTemperatureTransfer>(out var transfer) ||
            (!transfer.enabled && transfer.SimHandle == -1)), "Loaded stock is insulated");

        var incoming = Spawn(ice.Name, 100, 220);
        yield return null;
        float expected = (3 * pe.Temperature + incoming.GetComponent<PrimaryElement>().Temperature) / 4;
        network.Method("Mark", stack).GetValue();
        network.Method("Mark", incoming).GetValue();
        reserve.Store(stack, true, do_disease_transfer: false);
        Require(reserve.Store(incoming, true, do_disease_transfer: false) == stack && pe.Mass == 400 &&
            Mathf.Approximately(pe.Temperature, expected) && !heat.enabled && !Sim.IsValidHandle(heat.SimHandle),
            "Merging preserves heat without reactivating heat exchange");
        var part = stack.GetComponent<Pickupable>().Take(50);
        Require(pe.Mass == 350 && !Sim.IsValidHandle(heat.SimHandle), "Splitting keeps the remainder insulated");
        network.Method("Mark", part.gameObject).GetValue();
        Require(reserve.Store(part.gameObject, true, do_disease_transfer: false) == stack && pe.Mass == 400,
            "Split portion merges back into the original stack");
        reserve.Drop(stack);
        Require(heat.enabled && heat.SimHandle == -2, "Withdrawal starts asynchronous registration");
        reserve.Store(stack, true, do_disease_transfer: false);
        float stored = pe.Temperature;
        float start = GameClock.Instance.GetTime();
        ResumeSimulation();
        deadline = Time.realtimeSinceStartup + 30;
        while (GameClock.Instance.GetTime() < start + 10 && Time.realtimeSinceStartup < deadline) yield return null;
        SpeedControlScreen.Instance.Pause(false);
        Require(GameClock.Instance.GetTime() >= start + 10 && !heat.enabled && heat.SimHandle == -1 &&
            pe.Mass == 400 && pe.Temperature == stored && Mathf.Approximately(stored, expected),
            "Immediate return stays insulated after pending registration and simulation");
        Require(original.All(s => s.Item != null && s.Item.Mass == s.Mass && s.Item.Temperature == s.Temperature),
            "Original ice stacks retain their saved mass and temperature");
        reserve.Drop(stack);
        reserve.Store(stack, true, do_disease_transfer: false);
        reserve.Drop(stack);
        ResumeSimulation();
        deadline = Time.realtimeSinceStartup + 10;
        while (!Sim.IsValidHandle(heat.SimHandle) && Time.realtimeSinceStartup < deadline) yield return null;
        SpeedControlScreen.Instance.Pause(false);
        Require(heat.enabled && Sim.IsValidHandle(heat.SimHandle), "Withdrawal before registration resumes heat exchange");
    }

    private static IEnumerator CheckMapAndLayout()
    {
        foreach (var notice in UnityEngine.Object.FindObjectsByType<ConfirmDialogScreen>(FindObjectsSortMode.None))
        {
            var ui = Traverse.Create(notice);
            string title = ui.Field("titleText").GetValue<LocText>().text;
            if (!ui.Field("cancelButton").GetValue<GameObject>().activeSelf &&
                !ui.Field("configurableButton").GetValue<GameObject>().activeSelf &&
                (title == STRINGS.UI.FRONTEND.MOD_DIALOGS.MOD_EVENTS.TITLE.ToString() ||
                 title == STRINGS.UI.FRONTEND.MOD_DIALOGS.SAVE_GAME_MODS_DIFFER.TITLE.ToString() ||
                 ui.Field("popupMessage").GetValue<LocText>().text.Contains("Ovoni")))
                notice.Deactivate();
        }
        var inventoryRoot = SaveGame.Instance.GetComponent<VaultInventory>();
        if (File.Exists(Path.Combine(folder, "insulation")))
        {
            var insulation = CheckInsulation(inventoryRoot);
            while (insulation.MoveNext()) yield return insulation.Current;
            yield break;
        }
        if (File.Exists(Path.Combine(folder, "transfers")))
        {
            var transferChecks = CheckTransfers(inventoryRoot);
            while (transferChecks.MoveNext()) yield return transferChecks.Current;
            yield break;
        }
        if (File.Exists(Path.Combine(folder, "solid-supply")))
        {
            var supply = CheckSolidSupply(inventoryRoot);
            while (supply.MoveNext()) yield return supply.Current;
            yield break;
        }
        if (File.Exists(Path.Combine(folder, "profile")))
        {
            var profile = Profile(inventoryRoot);
            while (profile.MoveNext())
                yield return profile.Current;
            yield break;
        }
        if (File.Exists(Path.Combine(folder, "repairs")))
        {
            InspectRepairs(inventoryRoot);
            yield break;
        }
        if (File.Exists(Path.Combine(folder, "inlets")))
        {
            var inspection = InspectInlets(inventoryRoot);
            while (inspection.MoveNext())
                yield return inspection.Current;
            yield break;
        }
        var reserve = inventoryRoot.GetComponent<VaultStorage>();
        var energy = DefaultNetwork(inventoryRoot).Field("Joules");
        if (File.Exists(Path.Combine(folder, "reload")))
        {
            Log($"Reload: power {energy.GetValue<double>()}, particles {DefaultNetwork(inventoryRoot).Field("Radbolts").GetValue<double>()}, pins {Pins(inventoryRoot).Count}");
            if (File.Exists(Path.Combine(folder, "networks")))
            {
                var device = UnityEngine.Object.FindObjectsByType<VaultLink>(FindObjectsSortMode.None)
                    .Single(o => o.gameObject.PrefabID() == GasOutConfig.ID &&
                        Traverse.Create(Traverse.Create(o).Property("Network").GetValue()).Field("Name").GetValue<string>() == "Thermal");
                var saved = Traverse.Create(Traverse.Create(device).Property("Network").GetValue());
                var savedGas = Traverse.Create(saved.Method("GetStock", SimHashes.Hydrogen).GetValue());
                Require(savedGas.Property("Mass").GetValue<double>() == 3, "Custom network and gas persisted");
                // Older probe saves requested 290 K here. The stored batch is authoritative.
                var savedBatch = Traverse.Create(savedGas.Method("GetBatch", "").GetValue());
                double native = savedBatch.Field("Temperature").GetValue<double>();
                var gasFlow = Conduit.GetFlowManager(ConduitType.Gas);
                int outletCell = Grid.PosToCell(device);
                gasFlow.RemoveElement(outletCell, float.MaxValue);
                Dispense(device.gameObject).GetValue();
                var output = gasFlow.RemoveElement(outletCell, float.MaxValue);
                Require(output.mass > 0 && output.temperature == (float)native &&
                    savedBatch.Field("Temperature").GetValue<double>() == native &&
                    savedGas.Property("Mass").GetValue<double>() == 3 - output.mass,
                    "Reloaded outlet ignores legacy settings and dispenses stored gas unchanged");
                Require(saved.Method("GetEntries", true).GetValue<IEnumerable>().Cast<object>().Any(e =>
                    Traverse.Create(e).Field("Tag").GetValue<Tag>() == SimHashes.Tungsten.CreateTag() &&
                    Traverse.Create(e).Property("Quantity").GetValue<double>() == 25), "Solid ownership survived reload");
            }
            if (File.Exists(Path.Combine(folder, "temperature-sensors")))
            {
                var probes = Components.BuildingCompletes.Items.Where(b => b.Def.PrefabID == VaultTemperatureSensorConfig.ID)
                    .Where(b => Traverse.Create(Traverse.Create(b.GetComponent<VaultLink>()).Property("Network").GetValue())
                        .Field("Name").GetValue<string>() == "Thermal").ToList();
                Require(probes.Count == 2 && probes.All(b =>
                    Traverse.Create(b.GetComponent<VaultSensor>()).Field("Threshold").GetValue<double>() == 26.8 &&
                    Traverse.Create(b.GetComponent<VaultSensor>()).Field("Comparison").GetValue().ToString() == "Equal"),
                    "Temperature threshold, comparison and network persisted");
            }
            if (File.Exists(Path.Combine(folder, "radbolts")))
            {
                Require(DefaultNetwork(inventoryRoot).Field("Radbolts").GetValue<double>() == 0.625 &&
                    UnityEngine.Object.FindObjectsByType<VaultRadboltEmitter>(FindObjectsSortMode.None)
                        .Any(e => e.Direction == EightDirection.Right && e.GetSliderValue(0) == 17),
                    "Fractional Radbolts, direction and packet size persisted");
            }
            Require(DefaultNetwork(inventoryRoot).Field("Sort").GetValue().ToString() == "Type" &&
                !DefaultNetwork(inventoryRoot).Field("Descending").GetValue<bool>(), "Terminal sort persisted");
            Require(Pins(inventoryRoot).Count == 2 && Pins(inventoryRoot)[0].Contains("BasicFabric"), "Pin order persisted " + string.Join(", ", Pins(inventoryRoot)));
            // The input colony can already contain ports, and load order is not stable.
            var cells = File.ReadAllLines(Path.Combine(folder, "ports.txt"));
            VaultSolidPort SavedPort(string id, int index) => Components.BuildingCompletes.Items
                .Single(x => x.Def.PrefabID == id && Grid.PosToCell(x) == int.Parse(cells[index]))
                .GetComponent<VaultSolidPort>();
            var savedInlet = SavedPort(SolidInConfig.ID, 0);
            var savedOutlet = SavedPort(SolidOutConfig.ID, 1);
            Require(!savedInlet.GetComponent<Automatable>().GetAutomationOnly() &&
                savedOutlet.GetComponent<Automatable>().GetAutomationOnly() == File.Exists(Path.Combine(folder, "supply")),
                "Manual supply persists per station and defaults on for legacy saves");
            foreach (var pair in new[] { (RailInConfig.ID, (Tag)"BasicFabric"), (RailOutConfig.ID, SimHashes.Tungsten.CreateTag()) })
                Require(Components.BuildingCompletes.Items.Any(b => b.Def.PrefabID == pair.Item1 &&
                    Traverse.Create(b.GetComponent<VaultPort>()).Property("Selected").GetValue<Tag>() == pair.Item2),
                    "Saved rail selection " + pair.Item1);
            if (File.Exists(Path.Combine(folder, "variants")))
            {
                string food = Db.Get().Diseases.FoodGerms.Id;
                var polluted = SimHashes.DirtyWater.CreateTag();
                var restoredStock = DefaultNetwork(inventoryRoot).Method("GetEntries", true).GetValue<IEnumerable>()
                    .Cast<object>().Select(e => Traverse.Create(e)).Where(e => e.Field("Tag").GetValue<Tag>() == polluted)
                    .ToDictionary(e => e.Field("Disease").GetValue<string>(), e => e.Property("Quantity").GetValue<double>());
                Require(restoredStock[""] == 365 && restoredStock[food] == 14, "Separate liquid balances persisted");
                bool multi = File.Exists(Path.Combine(folder, "multiselect"));
                bool mixed = File.Exists(Path.Combine(folder, "mixed"));
                var savedPipe = Traverse.Create(Components.BuildingCompletes.Items.Single(b =>
                    b.Def.PrefabID == LiquidOutConfig.ID && b.GetComponent<Filterable>().SelectedTag == polluted)
                    .GetComponent<VaultPort>());
                Require(savedPipe.Field("Disease").GetValue<string>() == food &&
                    savedPipe.Method("IsSelected", polluted, "").GetValue<bool>() == multi &&
                    savedPipe.Method("IsSelected", SimHashes.SaltWater.CreateTag(), "").GetValue<bool>() == mixed &&
                    savedPipe.Property("OutputCount").GetValue<int>() == (mixed ? 3 : multi ? 2 : 1),
                    multi ? "Both pipe strains persisted" : "Old save keeps its single strain");
                Require(Components.BuildingCompletes.Items.Any(b => b.Def.PrefabID == LiquidDepositConfig.ID &&
                    Traverse.Create(b.GetComponent<VaultSolidPort>()).Method("Allows", (Tag)(polluted.Name + "|" + food)).GetValue<bool>() &&
                    !Traverse.Create(b.GetComponent<VaultSolidPort>()).Method("Allows", (Tag)(polluted.Name + "|")).GetValue<bool>()),
                    "Distinct filter choices persisted");
                Require(!Traverse.Create(savedInlet).Method("Allows", (Tag)("BasicFabric|" + food)).GetValue<bool>(),
                    "Clean filter did not become a legacy wildcard");
            }
            else
                Require(Traverse.Create(savedInlet).Method("Allows", (Tag)("BasicFabric|" + Db.Get().Diseases.FoodGerms.Id)).GetValue<bool>(),
                    "Legacy filter covers all strains");
            var savedCharger = Grid.Objects[Grid.PosToCell(savedInlet), (int)ObjectLayer.WireConnectors];
            CheckPowerLayers(savedCharger, savedInlet);
            var savedPower = Grid.Objects[Grid.PosToCell(savedOutlet), (int)ObjectLayer.WireConnectors];
            CheckPowerLayers(savedPower, savedOutlet);
            Require(Traverse.Create(savedPower.GetComponent<VaultGenerator>()).Field("Limit").GetValue<int>() == 750,
                "Overlapping outlet retains power limit");
            Require(Traverse.Create(savedInlet).Field("FilterMode").GetValue<bool>() &&
                Traverse.Create(savedInlet).Field("SweepOnly").GetValue<bool>() &&
                Traverse.Create(savedInlet).Method("Allows", (Tag)"BasicFabric|").GetValue<bool>(), "Filter and sweep saved");
            Require(Math.Abs(energy.GetValue<double>() - 15042) < 0.01, "Energy persisted");
            var restored = Components.BuildingCompletes.Items.Where(b => b.Def.PrefabID == VaultSensorConfig.ID &&
                Traverse.Create(b.GetComponent<VaultSensor>()).Field("Item").GetValue<Tag>() == SimHashes.SourGas.CreateTag()).ToList();
            Require(restored.Count >= 2 && restored.All(b => Signal(b.gameObject) == 1 &&
                Traverse.Create(b.GetComponent<VaultSensor>()).Field("Threshold").GetValue<double>() == 12 &&
                Traverse.Create(b.GetComponent<VaultSensor>()).Field("Comparison").GetValue().ToString() == "Equal"),
                "Sensor item, comparison, threshold and signal persisted");
            var meals = reserve.items.Where(x => x.PrefabID() == "MushBar").ToArray();
            Require(meals.Length == 2 && meals.Min(m => m.GetComponent<PrimaryElement>().Temperature) == 280 &&
                meals.Max(m => m.GetComponent<PrimaryElement>().Temperature) == 310 &&
                meals.Min(m => m.GetSMI<Rottable.Instance>().RotConstitutionPercentage) < 0.61f, "Food instances reloaded");
            Require(Rule(SavedPort(SolidOutConfig.ID, 1), "BasicFabric").Field("Left").GetValue<float>() == 1,
                "Remaining output persisted");
            foreach (var item in new[] { (LiquidWithdrawConfig.ID, SimHashes.Ethanol), (GasWithdrawConfig.ID, SimHashes.SourGas) })
            {
                var station = Components.BuildingCompletes.Items.First(b => b.Def.PrefabID == item.Item1)
                    .GetComponent<VaultSolidPort>();
                Require(Rule(station, item.Item2.CreateTag()).Field("Left").GetValue<float>() == 4 &&
                    station.GetComponent<VaultStorage>().Count == 0 && Shared(station, item.Item2.CreateTag()) == 4 &&
                    Traverse.Create(DefaultNetwork(inventoryRoot).Method("GetStock", item.Item2).GetValue())
                        .Property("Mass").GetValue<double>() == 12,
                    "Restored shared mass and remaining quota without idle containers " + item.Item2);
            }
            foreach (string category in Sim.IsRadiationEnabled() ? new[] { "Base", "Automation", "Conveyance", "HEP" } :
                new[] { "Base", "Automation", "Conveyance" })
            {
                PlanScreen.Instance.OpenCategoryByName(category);
                yield return new WaitForSecondsRealtime(0.6f);
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, category + ".png"));
                yield return new WaitForSecondsRealtime(0.3f);
                var toggles = Traverse.Create(PlanScreen.Instance).Field("activeCategoryBuildingToggles")
                    .GetValue<Dictionary<BuildingDef, PlanBuildingToggle>>();
                foreach (string id in category == "Base"
                    ? new[] { SolidInConfig.ID, SolidOutConfig.ID, GasDepositConfig.ID,
                        GasWithdrawConfig.ID, LiquidDepositConfig.ID, LiquidWithdrawConfig.ID }
                    : category == "HEP" ? new[] { RadboltCollectorConfig.ID, RadboltReceiverConfig.ID, RadboltEmitterConfig.ID }
                    : category == "Conveyance" ? new[] { RailInConfig.ID, RailOutConfig.ID }
                    : new[] { VaultSensorConfig.ID, VaultTemperatureSensorConfig.ID })
                {
                    var toggle = toggles[Assets.GetBuildingDef(id)];
                    var icon = Traverse.Create(toggle).Field("buildingIcon").GetValue<Image>().rectTransform;
                    var rect = (RectTransform)toggle.transform;
                    var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(rect, icon);
                    Require(rect.rect.Contains(bounds.min) && rect.rect.Contains(bounds.max),
                        $"Menu bounds {id} {bounds.size} in {rect.rect.size}, top {rect.rect.yMax - bounds.max.y}");
                }
                PlanScreen.Instance.CloseCategoryPanel(false);
                yield return null;
            }
            CameraController.Instance.CameraGoTo(savedPower.transform.position, 5f, false);
            OverlayScreen.Instance.ToggleOverlay(OverlayModes.Power.ID, false);
            yield return new WaitForSecondsRealtime(1f);
            Require(OverlayScreen.WireIDs.Contains(PowerInConfig.ID) && OverlayScreen.WireIDs.Contains(PowerOutConfig.ID) &&
                OverlayScreen.Instance.mode == OverlayModes.Power.ID, "Both ports registered for power overlay");
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "power.png"));
            yield return new WaitForSecondsRealtime(0.3f);
            OverlayScreen.Instance.ToggleOverlay(OverlayModes.None.ID, false);
            var sender = restored.First().gameObject;
            var rail = Components.BuildingCompletes.Items.First(b => b.Def.PrefabID == RailOutConfig.ID &&
                Traverse.Create(b.GetComponent<VaultPort>()).Property("Selected").GetValue<Tag>() == SimHashes.Tungsten.CreateTag());
            var shipment = Spawn(SimHashes.Tungsten.CreateTag().Name, 7, 300);
            yield return null;
            reserve.Store(shipment, true);
            DefaultNetwork(inventoryRoot).Field("PendingStock").SetValue(true);
            int cell = Grid.PosToCell(sender);
            var wire = Assets.GetBuildingDef(LogicWireConfig.ID).Build(cell, Orientation.Neutral, null,
                new List<Tag> { SimHashes.Copper.CreateTag() }, 295f, false);
            wire.SetActive(true);
            ResumeSimulation();
            yield return new WaitForSecondsRealtime(1f);
            var circuit = Game.Instance.logicCircuitManager.GetNetworkForCell(cell);
            var anim = sender.GetComponent<KBatchedAnimController>();
            Require(circuit != null && circuit.IsBitActive(0) && anim.currentAnim == (HashedString)"on",
                "Reloaded green signal reaches wire and lights sensor");
            Open(sender);
            Press(Terminal(), "Energy");
            Press(Terminal(), "Editor/Greater");
            Terminal().Find("Editor/Amount").GetComponent<TMP_InputField>().text = "1e30";
            Press(Terminal(), "Editor/Apply");
            yield return new WaitForSecondsRealtime(1f);
            Require(!circuit.IsBitActive(0) && anim.currentAnim == (HashedString)"off",
                "Changed threshold turns wire and indicator red");
            energy.SetValue(2e30);
            yield return new WaitForSecondsRealtime(1f);
            Require(circuit.IsBitActive(0), "Simulation detects changed balance without opening editor");
            SpeedControlScreen.Instance.Pause(false);
            var rails = Game.Instance.solidConduitFlow;
            var shipped = rails.GetPickupable(rails.GetContents(Grid.PosToCell(rail)).pickupableHandle);
            Require(shipped != null && shipped.gameObject == shipment && shipped.PrimaryElement.Mass == 7,
                "Reloaded rail sends the original stack during simulation");
            foreach (string kind in new[] { "Liquid", "Gas" })
            {
                var entries = DefaultNetwork(inventoryRoot).Method("GetEntries", true).GetValue<IEnumerable>();
                double total = entries.Cast<object>().Select(e => Traverse.Create(e))
                    .Where(e => e.Field("Kind").GetValue().ToString() == kind)
                    .Sum(e => e.Property("Quantity").GetValue<double>());
                Open(sender);
                Press(Terminal(), kind);
                Press(Terminal(), "Editor/Equal");
                Terminal().Find("Editor/Amount").GetComponent<TMP_InputField>().text = total.ToString("R");
                Press(Terminal(), "Editor/Apply");
                yield return null;
                Require(total > 12 && Signal(sender) == 1, $"{kind} total matches terminal {total:R}");
            }

            // Removing one object must not clear the other object's layer.
            int inputCell = Grid.PosToCell(savedInlet);
            int outputCell = Grid.PosToCell(savedOutlet);
            Util.KDestroyGameObject(savedInlet.gameObject);
            Util.KDestroyGameObject(savedPower);
            yield return new WaitForSecondsRealtime(0.4f);
            Require(Grid.Objects[outputCell, (int)ObjectLayer.Building] == savedOutlet.gameObject &&
                Grid.Objects[outputCell, (int)ObjectLayer.WireConnectors] == null, "Removing outlet leaves station");
            var locker = Assets.GetBuildingDef(StorageLockerConfig.ID);
            var preview = Util.KInstantiate(locker.BuildingPreview, Grid.CellToPosCBC(inputCell, locker.SceneLayer));
            preview.SetActive(true);
            Require(Grid.Objects[inputCell, (int)ObjectLayer.WireConnectors] == savedCharger &&
                Grid.Objects[inputCell, (int)ObjectLayer.Building] == null &&
                locker.IsValidPlaceLocation(preview, inputCell, Orientation.Neutral, out _),
                "Removing station leaves inlet and allows a storage bin over it");
            Util.KDestroyGameObject(preview);
            yield break;
        }
        if (Sim.IsRadiationEnabled())
        {
            var radbolts = CheckRadbolts(inventoryRoot);
            while (radbolts.MoveNext())
                yield return radbolts.Current;
        }
        var panel = PinnedResourcesPanel.Instance;
        var viewport = (RectTransform)panel.transform.parent;
        var vault = viewport.parent.Find("OvoniDimensionalVaultPanel");
        var rows = panel.rowContainer.transform;
        bool favorite = File.Exists(Path.Combine(folder, "favorite"));
        Require((rows.GetComponent<VerticalLayoutGroup>() != null) == favorite &&
            rows.GetComponent<QuickLayout>().enabled != favorite, "Expected layout, Favorite Resources " + favorite);
        var header = vault.Find("Header");
        var shade = rows.parent.GetComponentsInChildren<Image>(true).Single(i => i.name == "OvoniResourceShade");
        void Click(string path) => vault.Find(path).GetComponent<Button>().onClick.Invoke();
        Transform Options()
        {
            Click("Settings");
            return GameScreenManager.Instance.ssOverlayCanvas.transform.Find("OvoniDialog/Panel");
        }
        var vaultShade = vault.Find("Viewport").GetComponent<Image>();
        Require(shade.color == Color.clear && vaultShade.color == Color.clear, "Both backgrounds off by default");
        var options = Options();
        Require(VaultOptions.Instance.TerminalKey == KeyCode.CapsLock, "Default Caps Lock");
        pressedKey = KeyCode.CapsLock;
        yield return null;
        pressedKey = KeyCode.None;
        Require(Terminal() == null, "Settings block terminal shortcut");
        Press(options, "Page0/TerminalKey/Bind");
        KScreenManager.Instance.OnKeyDown(new KButtonEvent(null, InputEventType.KeyDown, Action.Escape));
        Require(options.Find("Page0/TerminalKey/Bind/Label").GetComponent<TextMeshProUGUI>().text == "",
            "Escape clears key capture");
        Press(options, "Save");
        yield return null;
        Require(VaultOptions.Instance.TerminalKey == KeyCode.None, "Empty shortcut saved");
        pressedKey = KeyCode.CapsLock;
        yield return null;
        pressedKey = KeyCode.None;
        Require(Terminal() == null, "Cleared shortcut cannot open terminal");
        options = Options();
        Press(options, "Page0/TerminalKey/Bind");
        pressedKey = KeyCode.F11;
        yield return null;
        pressedKey = KeyCode.None;
        Require(options.Find("Page0/TerminalKey/Bind/Label").GetComponent<TextMeshProUGUI>().text == "F11",
            "In-game key capture");
        Press(options, "Tab3");
        options.Find("Page3/Dimmer/Value").GetComponent<TMP_InputField>().text = "0";
        Press(options, "Page3/VaultShade/Toggle");
        options.Find("Page3/Green/Value").GetComponent<TMP_InputField>().text = "37";
        options.Find("Page3/Opacity/Value").GetComponent<TMP_InputField>().text = "61";
        Press(options, "Tab1");
        foreach (string key in new[] { "ShowName", "ShowTemp", "ShowGerms" })
            Press(options, "Page1/" + key + "/Toggle");
        Press(options, "Tab0");
        options.Find("Page0/WindowWidth/Value").GetComponent<TMP_InputField>().text = "1050";
        yield return new WaitForSecondsRealtime(0.35f);
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "options.png"));
        yield return new WaitForSecondsRealtime(0.3f);
        Press(options, "Save");
        yield return new WaitForSecondsRealtime(0.3f);
        Require(shade.color == Color.clear && vaultShade.color == new Color(0, 0.37f, 0, 0.61f), "Independent shade");
        var savedOptions = JsonConvert.DeserializeObject<VaultOptions>(File.ReadAllText(Path.Combine(
            KMod.Manager.GetDirectory(), "config", "OvoniDimensionalVault", "config.json")));
        Require(savedOptions.TerminalKey == KeyCode.F11 && savedOptions.Dimmer == 0, "Custom hotkey and transparent backdrop saved");
        pressedKey = KeyCode.CapsLock;
        yield return null;
        Require(Terminal() == null, "Previous key inactive");
        englishTabs = true;
        pressedKey = KeyCode.F11;
        yield return null;
        pressedKey = KeyCode.None;
        yield return new WaitForSecondsRealtime(0.3f);
        var custom = (RectTransform)Terminal();
        englishTabs = false;
        Require(custom != null && custom.parent.Find("background").GetComponent<Image>().color.a == 0, "Rebound key opens transparent terminal");
        int tabCount = Sim.IsRadiationEnabled() ? 8 : 7;
        string availableTab = "Tab" + (tabCount - 1);
        Require(Enumerable.Range(0, tabCount).All(i =>
        {
            var label = custom.Find("Tab" + i + "/Label").GetComponent<TextMeshProUGUI>();
            return label.preferredWidth <= label.rectTransform.rect.width && !label.isTextTruncated;
        }) && ((RectTransform)custom.Find(availableTab)).rect.width > ((RectTransform)custom.Find("Tab0")).rect.width,
            "English labels fit variable-width tabs");
        Require(custom.rect.width == 1050 && custom.Find("View/Grid/Item0").GetComponentsInChildren<TextMeshProUGUI>().Length == 4,
            "Custom width and three visible details");
        Press(custom, "Close");
        yield return null;
        Require(SpeedControlScreen.Instance.IsPaused, "Closing a terminal opened while paused keeps the game paused");
        options = Options();
        Press(options, "Reset");
        Press(options, "Save");
        yield return new WaitForSecondsRealtime(0.3f);
        Require(vaultShade.color == Color.clear && VaultOptions.Instance.TerminalKey == KeyCode.CapsLock &&
            VaultOptions.Instance.Dimmer == 63, "Reset backgrounds and shortcut");

        foreach (bool small in new[] { true, false })
        {
            var prefs = VaultOptions.Instance;
            prefs.WindowWidth = small ? 872 : 1480;
            prefs.WindowHeight = small ? 420 : 1000;
            prefs.Dimmer = 100;
            Click("Details");
            yield return null;
            var window = (RectTransform)Terminal();
            var view = (RectTransform)window.Find("View");
            Require(window.rect.size == new Vector2(prefs.WindowWidth, prefs.WindowHeight) &&
                window.parent.Find("background").GetComponent<Image>().color.a == 1 &&
                -view.anchoredPosition.y + view.rect.height < window.rect.height &&
                ((RectTransform)window.Find("Search")).rect.height == 30 &&
                ((RectTransform)window.Find("Close")).rect.width == 36, "Window bounds and opaque backdrop " + window.rect);
            Press(window, "Close");
            yield return null;
        }
        VaultOptions.Instance.WindowWidth = 1020;
        VaultOptions.Instance.WindowHeight = 620;
        VaultOptions.Instance.Dimmer = 63;
        if (!rows.gameObject.activeSelf) panel.headerButton.onClick();
        var stock = DefaultNetwork(inventoryRoot).Method("GetStock", SimHashes.Water).GetValue();
        var batch = Traverse.Create(Traverse.Create(stock).Method("GetBatch", string.Empty).GetValue());
        ResumeSimulation();
        energy.SetValue(15042d);
        Click("Details");
        yield return null;
        var live = Terminal();
        Press(live, "Tab1");
        var card = live.Find("View/Grid/Item0");
        var label = card.GetComponentInChildren<TextMeshProUGUI>();
        string initial = label.text;
        var hover = card.GetComponent<ToolTip>();
        var pointerEvent = new PointerEventData(UnityEngine.EventSystems.EventSystem.current);
        hover.OnPointerEnter(pointerEvent);
        float openedAt = GameClock.Instance.GetTime();
        energy.SetValue(65600000d);
        yield return new WaitForSecondsRealtime(1f);
        Require(!SpeedControlScreen.Instance.IsPaused && GameClock.Instance.GetTime() > openedAt,
            "Simulation advances with terminal open");
        Require(label.text != initial && hover.GetMultiString(0).Contains(65600000d.ToString("N3")),
            "Card and stationary hover update together");
        energy.SetValue(65600000.001d);
        yield return new WaitForSecondsRealtime(1f);
        string unpinned = hover.GetMultiString(0);
        Require(unpinned.Contains(65600000.001d.ToString("N3")) &&
            (unpinned.EndsWith("未固定") || unpinned.EndsWith("Not pinned")), "Millijoule precision and unpinned status");
        Press(live, "View/Grid/Item0");
        yield return new WaitForSecondsRealtime(0.35f);
        string pinned = hover.GetMultiString(0);
        Require(pinned.EndsWith("已固定") || pinned.EndsWith("Pinned"), "Stationary hover shows pinned status");
        var energyLabel = ToolTipScreen.Instance.GetComponentsInChildren<TextMeshProUGUI>().Single(t => t.text == pinned);
        Require(energyLabel.textInfo.lineCount == 2 && !energyLabel.isTextTruncated, "Growing energy and unit fit on one line");
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "energy-hover.png"));
        yield return new WaitForSecondsRealtime(0.25f);
        hover.OnPointerExit(pointerEvent);
        Press(live, "View/Grid/Item0");
        Press(live, availableTab);
        live.Find("Search").GetComponent<TMP_InputField>().text = SimHashes.Water.CreateTag().Name;
        batch.Method("Deposit", 10400f, 310f, 0).GetValue();
        yield return new WaitForSecondsRealtime(0.85f);
        Require(card.gameObject.activeInHierarchy && hover.OnToolTip().Contains(10400d.ToString("N6")),
            "New stock appears in filtered terminal");
        hover.OnPointerEnter(pointerEvent);
        batch.Method("Deposit", 0.000001f, 310f, 0).GetValue();
        yield return new WaitForSecondsRealtime(1f);
        Require(hover.GetMultiString(0).Contains(10400.000001d.ToString("N6")),
            "Stationary hover distinguishes one milligram in 10.4 tonnes");
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "mass-hover.png"));
        yield return new WaitForSecondsRealtime(0.25f);
        hover.OnPointerExit(pointerEvent);
        Press(live, "Close");
        yield return null;
        Require(!SpeedControlScreen.Instance.IsPaused, "Closing terminal keeps simulation running");
        SpeedControlScreen.Instance.Pause(false);
        foreach (var id in new[] { SimHashes.Oxygen, SimHashes.CarbonDioxide, SimHashes.DirtyWater, SimHashes.Methane,
            SimHashes.Steam, SimHashes.Hydrogen, SimHashes.SaltWater, SimHashes.Brine, SimHashes.Petroleum, SimHashes.ChlorineGas })
        {
            var other = DefaultNetwork(inventoryRoot).Method("GetStock", id).GetValue();
            Traverse.Create(Traverse.Create(other).Method("GetBatch", string.Empty).GetValue())
                .Method("Deposit", 350f, ElementLoader.FindElementByHash(id).defaultValues.temperature, 0).GetValue();
        }
        yield return new WaitForSecondsRealtime(1.2f);
        Require(!vault.Find("Viewport").gameObject.activeSelf, "No unpinned HUD rows");
        energy.SetValue(15042d);
        var inlet = Build(SolidInConfig.ID, true).GetComponent<VaultSolidPort>();
        var outlet = Build(SolidOutConfig.ID, true, Grid.PosToCell(inlet)).GetComponent<VaultSolidPort>();
        var powerIn = BuildPowerOn(PowerInConfig.ID, inlet);
        var powerOut = BuildPowerOn(PowerOutConfig.ID, outlet);
        var liquid = Build(LiquidOutConfig.ID);
        var gas = Build(GasInConfig.ID);
        var railIn = Build(RailInConfig.ID);
        int pipeCell = Grid.PosToCell(gas);
        var railOut = Build(RailOutConfig.ID, avoidCell: pipeCell);
        var gasOut = Build(GasOutConfig.ID, avoidCell: pipeCell);
        Require(pipeCell == Grid.PosToCell(liquid) && pipeCell == Grid.PosToCell(railIn), "Shared pipe and rail cell");
        foreach (var (pipeId, cell) in new[] { (GasConduitConfig.ID, pipeCell), (LiquidConduitConfig.ID, pipeCell),
            (GasConduitConfig.ID, Grid.PosToCell(gasOut)), (SolidConduitConfig.ID, pipeCell),
            (SolidConduitConfig.ID, Grid.PosToCell(railOut)) })
        {
            var tube = Assets.GetBuildingDef(pipeId).Build(cell, Orientation.Neutral, null,
                new List<Tag> { (pipeId == SolidConduitConfig.ID ? SimHashes.Cuprite : SimHashes.SandStone).CreateTag() }, 295f, false);
            tube.SetActive(true);
        }
        foreach (string id in new[] { SolidInConfig.ID, SolidOutConfig.ID, PowerInConfig.ID, PowerOutConfig.ID,
            LiquidInConfig.ID, LiquidOutConfig.ID, GasInConfig.ID, GasOutConfig.ID, RailInConfig.ID, RailOutConfig.ID })
        {
            var def = Assets.GetBuildingDef(id);
            Require(def.LogicInputPorts.Count == 1 && def.BuildingComplete.GetComponent<LogicOperationalController>() != null,
                "Logic port " + id);
        }
        yield return new WaitForSecondsRealtime(0.3f);
        ResumeSimulation();
        yield return new WaitForSecondsRealtime(2.0f);
        SpeedControlScreen.Instance.Pause(false);
        CheckPowerLayers(powerIn, inlet);
        CheckPowerLayers(powerOut, outlet);
        foreach (var port in new[] { inlet, outlet })
        {
            var active = port.GetComponent<Operational>();
            Log("Placement " + string.Join(", ", active.Flags.Select(p => p.Key.Name + "=" + p.Value)));

            Require(active.IsOperational, "Unwired port enabled");
        }
        Tag fiber = "BasicFabric";
        var meal = Spawn("MushBar", 1, 280);
        var meal2 = Spawn("MushBar", 1, 310);
        var fabric = Spawn(fiber.Name, 20, 298);
        yield return null;
        meal.GetComponent<PrimaryElement>().Temperature = 280;
        meal2.GetComponent<PrimaryElement>().Temperature = 310;
        var rot = meal.GetSMI<Rottable.Instance>();
        rot.RotValue *= 0.6f;
        reserve.Store(meal, true);
        reserve.Store(meal2, true);
        Log($"Food {reserve.Count}, {meal.HasTag(GameTags.Preserved)}, {meal.GetComponent<PrimaryElement>().Temperature} {meal2.GetComponent<PrimaryElement>().Temperature}");
        Require(reserve.items.Contains(meal) && reserve.items.Contains(meal2) && meal.HasTag(GameTags.Preserved)
            && meal.GetComponent<PrimaryElement>().Temperature == 280 && meal2.GetComponent<PrimaryElement>().Temperature == 310,
            "Separate preserved food batches");
        float start = GameClock.Instance.GetTime();
        float freshness = rot.RotValue;
        ResumeSimulation();
        yield return new WaitForSecondsRealtime(3f);
        SpeedControlScreen.Instance.Pause(false);
        Require(GameClock.Instance.GetTime() > start, "Simulation ran");
        Log($"Food rot {freshness} -> {rot.RotValue}, temps {meal.GetComponent<PrimaryElement>().Temperature}, {meal2.GetComponent<PrimaryElement>().Temperature}");
        Require(Mathf.Abs(freshness - rot.RotValue) < 0.01f && meal.GetComponent<PrimaryElement>().Temperature == 280 &&
            meal2.GetComponent<PrimaryElement>().Temperature == 310, "No spoilage or heat transfer");
        void Mode(VaultSolidPort port, bool filtered) => Traverse.Create(port).Method("SetMode", filtered).GetValue();
        Require(Traverse.Create(inlet).Field("FilterMode").GetValue<bool>() &&
            Traverse.Create(outlet).Field("FilterMode").GetValue<bool>(), "New ports default to filter mode");
        Mode(inlet, false);
        Mode(outlet, false);
        Configure(inlet, fiber, 10000000);
        inlet.Sim1000ms(1);
        Require(Rule(inlet, fiber).Field("Fetch").GetValue() == null, "Insufficient stock creates no chore");
        var stockItem = DiscoveredResources.Instance.GetDiscovered().First(t =>
            Traverse.Create(inlet).Method("Available", t).GetValue<float>() >= 1 &&
            ElementLoader.GetElement(t)?.IsSolid == true);
        Configure(inlet, stockItem, 1, true);
        inlet.Sim1000ms(1);
        Require(Rule(inlet, stockItem).Field("Fetch").GetValue<FetchList2>()?.FetchOrders.Count == 1,
            "Creates a real fetch order for " + stockItem);
        CheckManualSupply(inlet, Rule(inlet, stockItem).Field("Fetch").GetValue<FetchList2>()
            .FetchOrders.Single().Chores.First());
        inlet.GetComponent<Operational>().SetFlag(LogicOperationalController.LogicOperationalFlag, false);
        Require(Rule(inlet, stockItem).Field("Fetch").GetValue() == null, "Red cancels delivery");
        inlet.GetComponent<Operational>().SetFlag(LogicOperationalController.LogicOperationalFlag, true);
        Traverse.Create(inlet).Method("Configure", stockItem, false, 0f, false).GetValue();
        Configure(inlet, fiber, 20);
        fabric.GetComponent<PrimaryElement>().Units = 20;
        inlet.GetComponent<VaultStorage>().Store(fabric, true);
        inlet.Sim1000ms(1);
        Log($"Inlet Ready {inlet.GetComponent<Operational>().IsOperational}, units {fabric.GetComponent<PrimaryElement>().Units}, id {fabric.PrefabID()}, left {Rule(inlet,fiber).Field("Left").GetValue<float>()}, bin {inlet.GetComponent<VaultStorage>().Count} reserve {reserve.Count}");
        Require(reserve.items.Contains(fabric) && !Rule(inlet, fiber).Field("Enabled").GetValue<bool>(), "Single order");
        Configure(outlet, fiber, 5);
        inventoryRoot.Sim1000ms(1);
        var bin = outlet.GetComponent<VaultStorage>();
        var sharedStack = fabric.GetComponent<Pickupable>();
        Require(Shared(outlet, fiber) == 5 && bin.Count == 0 && Stage(outlet, sharedStack, 6) == null,
            "Exact quota caps visible supply and rejects excess demand");
        Require(Stage(outlet, sharedStack, 5) != null && bin.GetUnitsAvailable(fiber) == 5,
            "Output stages five units only when requested");
        CheckManualSupply(outlet, stock: bin.items.First().GetComponent<Pickupable>());
        var taken = bin.items.First().GetComponent<Pickupable>().TakeUnit(4);
        reserve.Store(taken.gameObject, true);
        outlet.Sim1000ms(1);
        Require(Rule(outlet, fiber).Field("Left").GetValue<float>() == 1, "Partial withdrawal");
        var op = outlet.GetComponent<Operational>();
        op.SetFlag(LogicOperationalController.LogicOperationalFlag, false);
        Require(bin.Count == 0 && reserve.GetUnitsAvailable(fiber) == 20, "Red signal reclaims uncollected units");
        op.SetFlag(LogicOperationalController.LogicOperationalFlag, true);
        inventoryRoot.Sim1000ms(1);
        Require(Shared(outlet, fiber) == 1 && bin.Count == 0, "Green respects remaining limit");
        Configure(outlet, "MushBar", -1);
        inventoryRoot.Sim1000ms(1);
        Require(bin.Count == 0 && Shared(outlet, "MushBar") == 2 &&
            reserve.items.Count(x => x.PrefabID() == "MushBar") == 2, "Food stays separate until a meal is selected");
        Traverse.Create(outlet).Method("Configure", (Tag)"MushBar", false, -1f, false).GetValue();
        Require(reserve.items.Count(x => x.PrefabID() == "MushBar") == 2, "Filter returns both food items");
        pressedKey = KeyCode.CapsLock;
        yield return null;
        pressedKey = KeyCode.None;
        yield return new WaitForSecondsRealtime(0.4f);
        var terminal = Terminal();
        Require(terminal != null, "Caps Lock opens terminal");
        var backdrop = terminal.parent.Find("background").GetComponent<Image>();
        Require(backdrop.color == (Color)new Color32(0, 0, 0, 160) && backdrop.raycastTarget &&
            backdrop.rectTransform.rect.size == ((RectTransform)terminal.parent).rect.size, "Native full-screen settings backdrop");
        Require(((RectTransform)terminal.Find("Bar")).rect.height == 42 && terminal.Find("ClearSearch") == null &&
            terminal.Find("Close").GetComponent<Image>().color.a == 0 && terminal.Find("Direction").GetComponent<Image>().color.a == 0 &&
            terminal.Find("Close/Icon").GetComponent<Image>().sprite.name == "Close",
            "Compact toolbar with unframed controls");
        var search = terminal.Find("Search").GetComponent<TMP_InputField>();
        var field = (RectTransform)terminal.Find("Sort");
        Require(field.rect.height == ((RectTransform)search.transform).rect.height && field.position.y == search.transform.position.y &&
            field.GetComponent<Image>().pixelsPerUnitMultiplier == search.GetComponent<Image>().pixelsPerUnitMultiplier,
            "Search and sort share height, position and corner radius");
        Require(((RectTransform)terminal.Find("Tab0")).rect.width < ((RectTransform)terminal.Find(availableTab)).rect.width &&
            ((RectTransform)terminal.Find(availableTab)).rect.width < 100, "Compact tabs follow text width");
        search.text = "nothing";
        var click = new PointerEventData(UnityEngine.EventSystems.EventSystem.current);
        ExecuteEvents.Execute(search.gameObject, click, ExecuteEvents.pointerClickHandler);
        Require(search.text == "nothing", "Left click keeps query");
        click.button = PointerEventData.InputButton.Right;
        ExecuteEvents.Execute(search.gameObject, click, ExecuteEvents.pointerClickHandler);
        Require(search.text == "", "Right click clears search");
        Press(terminal, "Sort");
        Require(terminal.Find("SortMenu").gameObject.activeInHierarchy, "Dropdown opens");
        KScreenManager.Instance.OnKeyDown(new KButtonEvent(null, InputEventType.KeyDown, Action.Escape));
        Require(!terminal.Find("SortMenu").gameObject.activeSelf && terminal.parent.GetComponent<VaultTerminal>().IsActive(),
            "Escape dismisses only the dropdown");
        Press(terminal, "Sort");
        yield return new WaitForSecondsRealtime(0.25f);
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "dropdown.png"));
        yield return new WaitForSecondsRealtime(0.25f);
        Press(terminal, "Direction");
        Press(terminal, "SortMenu/Type");
        Require(!terminal.Find("SortMenu").gameObject.activeSelf &&
            terminal.Find("Direction/Icon").GetComponent<Image>().sprite.name == "Descending", "Sort by type descending");
        var descendingKeys = VisibleKeys();
        Require(descendingKeys.Select(key => key.Split('/')[0]).Distinct().SequenceEqual(
            Sim.IsRadiationEnabled() ? new[] { "Energy", "Radbolts", "Liquid", "Gas", "Solid" } :
            new[] { "Energy", "Liquid", "Gas", "Solid" }), "Type order from highest to lowest");
        Press(terminal, "Direction");
        Require(VisibleKeys().SequenceEqual(descendingKeys.Reverse()), "Ascending puts energy last");
        Press(terminal, "Direction");
        var grid = terminal.Find("View/Grid");
        var tile = (RectTransform)grid.GetChild(0);
        Require(tile.rect.width < 90 && tile.rect.height < 70 &&
            tile.GetComponentsInChildren<TextMeshProUGUI>().Length == 1 &&
            !string.IsNullOrWhiteSpace(tile.GetComponent<ToolTip>().OnToolTip()), "Compact cards with hover details");
        Require(grid.GetChild(1).position.x > grid.GetChild(0).position.x &&
            grid.GetChild(grid.childCount - 1).position.y < grid.GetChild(0).position.y, "Cards wrap to next line");
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "terminal.png"));
        yield return new WaitForSecondsRealtime(0.3f);
        var originalColor = tile.GetComponent<Image>().color;
        Press(terminal, "View/Grid/Item0");
        Require(tile.Find("Marker") == null && tile.GetComponent<Image>().color != originalColor,
            "Pin changes card color without a badge");
        yield return new WaitForSecondsRealtime(0.2f);
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "pinned.png"));
        yield return new WaitForSecondsRealtime(0.2f);
        Press(terminal, "Direction");
        Require(VisibleKeys()[0].StartsWith("Energy/") && VisibleKeys()[1].StartsWith("Solid/"),
            "Pinned energy precedes ascending solids");
        search.text = "luweixianwei";
        if (fiber.ProperNameStripLink().Contains("纤维"))
        {
            Require(grid.GetChild(0).gameObject.activeSelf && !grid.GetChild(1).gameObject.activeSelf, "Full pinyin");
            search.text = "lwxw";
            Require(grid.GetChild(0).gameObject.activeSelf && !grid.GetChild(1).gameObject.activeSelf, "Initials");
        }
        else search.text = fiber.Name;
        Press(terminal, "View/Grid/Item0");
        search.text = "";
        Require(VisibleKeys()[0].Contains("BasicFabric") && VisibleKeys()[1].StartsWith("Energy/"),
            "Ascending type within pinned cards");
        foreach (string fieldName in new[] { "Amount", "Name", "Type" })
        {
            Press(terminal, "Sort");
            Press(terminal, "SortMenu/" + fieldName);
            Require(VisibleKeys().Take(2).All(Pins(inventoryRoot).Contains), "Pins first by " + fieldName);
        }
        Press(terminal, "Direction");
        Press(terminal, "Close");
        yield return null;
        Click("Details");
        yield return new WaitForSecondsRealtime(0.2f);
        Require(Terminal().Find("Direction/Icon").GetComponent<Image>().sprite.name == "Ascending", "Details restores sort");
        Press(Terminal(), "Close");

        var hud = vault.GetComponent<VaultPanel>();
        hud.Render1000ms(1);
        Require(Pins(inventoryRoot).Count == 2, "Pins added");
        yield return null;
        var pinRows = vault.Find("Viewport/Entries");
        var first = (RectTransform)pinRows.GetChild(0);
        var secondRow = (RectTransform)pinRows.GetChild(1);
        float gap = (Bottom(header) - first.position.y) / first.lossyScale.y;
        Require(gap >= 4 && gap <= 8 && first.anchoredPosition.y - secondRow.anchoredPosition.y == 24,
            "Compact header and spaced inventory rows");
        var labels = first.GetComponent<HierarchyReferences>();
        var pinName = labels.GetReference<LocText>("NameLabel");
        var pinValue = labels.GetReference<LocText>("ValueLabel");
        pinName.ForceMeshUpdate();
        pinValue.ForceMeshUpdate();
        Require(pinName.fontSizeMax == 14 && pinValue.fontSizeMax == 14 && pinName.textInfo.characterCount > 0 &&
            pinValue.textInfo.characterCount > 0, "Pinned text size and glyphs");
        Require(pinName.color == Color.white && pinValue.color == Color.white, "White pin name and quantity");
        Log($"HUD gap {gap}, font {pinName.fontSize}/{pinValue.fontSize}, icon {labels.GetReference<Image>("Icon").rectTransform.rect.size}, position {first.position}");
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "hud.png"));
        yield return new WaitForSecondsRealtime(0.4f);
        var drag = first.GetComponent<VaultPinDrag>();
        var pointer = new PointerEventData(UnityEngine.EventSystems.EventSystem.current)
        {
            position = pinRows.GetChild(1).position + new Vector3(10, -5)
        };
        drag.OnBeginDrag(pointer);
        drag.OnDrag(pointer);
        drag.OnEndDrag(pointer);
        Require(Pins(inventoryRoot)[0].Contains("BasicFabric"), "Drag reorders pins");
        foreach (var device in new[] { inlet.gameObject, outlet.gameObject, liquid, gas, powerOut })
        {
            SelectTool.Instance.Select(device.GetComponent<KSelectable>());
            yield return new WaitForSecondsRealtime(0.35f);
            var side = DetailsScreen.Instance.GetComponentInChildren<VaultOutputScreen>(true);
            Require(side != null && side.IsValidForTarget(device), "Settings for " + device.PrefabID());
            Require(side.gameObject.activeInHierarchy, "Active device settings");
            ResumeSimulation();
            Press(side.transform, "Controls/Open");
            yield return new WaitForSecondsRealtime(0.45f);
            Require(!SpeedControlScreen.Instance.IsPaused, "Settings keep simulation running for " + device.PrefabID());
            if (device == inlet.gameObject)
            {
                Press(Terminal(), "View/Grid/Item0");
                var draft = Terminal().Find("Editor/Amount").GetComponent<TMP_InputField>();
                draft.text = "123";
                yield return new WaitForSecondsRealtime(1.2f);
                Require(draft.text == "123", "Live input availability preserves an unsaved amount");
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "inlet.png"));
                yield return new WaitForSecondsRealtime(0.4f);
            }
            if (device == powerOut)
            {
                Terminal().Find("Watts").GetComponent<TMP_InputField>().text = "750";
                Press(Terminal(), "Apply");
                Require(Traverse.Create(powerOut.GetComponent<VaultGenerator>()).Field("Limit").GetValue<int>() == 750,
                    "Manual power limit");
            }
            else Press(Terminal(), "Close");
            yield return null;
            Require(!SpeedControlScreen.Instance.IsPaused, "Closing settings preserves running state");
            SpeedControlScreen.Instance.Pause(false);
            if (device.GetComponent<VaultSolidPort>() is VaultSolidPort port)
            {
                Press(side.transform, "Controls/Modes/Filter");
                yield return new WaitForSecondsRealtime(0.25f);
                var filter = side.transform.Find("Controls/Filter");
                Require(filter.gameObject.activeInHierarchy, "Embedded filter");
                var filterQuery = filter.Find("Search").GetComponent<TMP_InputField>();
                filterQuery.text = "nothing";
                ExecuteEvents.Execute(filterQuery.gameObject, click, ExecuteEvents.pointerClickHandler);
                Require(filterQuery.text == "" && filter.Find("Clear") == null &&
                    filter.Find("Order/Icon").GetComponent<Image>().sprite.name == "Ascending", "Embedded search and sort");
                filterQuery.text = fiber.ProperNameStripLink();
                yield return null;
                Press(filter, "View/List/BasicFabric");
                Require(Traverse.Create(port).Method("Allows", (Tag)"BasicFabric|").GetValue<bool>(), "Checked fiber filter");
                if (port == inlet)
                {
                    Press(filter, "Delivery/Sweep");
                    inlet.Sim1000ms(1);
                    var fetch = Traverse.Create(inlet).Field("filterFetch").GetValue<FetchList2>().FetchOrders.Single();
                    Require(fetch.Chores.First().requiredTag == GameTags.Garbage &&
                        fetch.ForbiddenTags.Length > 0, "Sweep-only storage fetch excludes offered stock");
                    inlet.GetComponent<Operational>().SetFlag(LogicOperationalController.LogicOperationalFlag, false);
                    Require(Traverse.Create(inlet).Field("filterFetch").GetValue() == null, "Red cancels automatic collection");
                    inlet.GetComponent<Operational>().SetFlag(LogicOperationalController.LogicOperationalFlag, true);
                }
                else
                {
                    inventoryRoot.Sim1000ms(1);
                    Require(Shared(outlet, fiber) == 20 && bin.Count == 0, "Filter offers unlimited shared stock");
                    var otherOutlet = Build(SolidOutConfig.ID);
                    yield return new WaitForSecondsRealtime(0.35f);
                    outlet.GetComponent<Automatable>().SetAutomationOnly(true);
                    otherOutlet.Trigger((int)GameHashes.CopySettings, outlet.gameObject);
                    outlet.GetComponent<Automatable>().SetAutomationOnly(false);
                    Require(otherOutlet.GetComponent<Automatable>().GetAutomationOnly(),
                        "Copy settings transfers manual supply independently");
                    inventoryRoot.Sim1000ms(1);
                    var otherBin = otherOutlet.GetComponent<VaultStorage>();
                    var second = otherOutlet.GetComponent<VaultSolidPort>();
                    Require(bin.Count == 0 && otherBin.Count == 0 && Shared(outlet, fiber) == 20 &&
                        reserve.GetUnitsAvailable(fiber) == 20, "Two outlets expose one shared balance");
                    var sharedBatch = reserve.items.First(go => go.PrefabID() == fiber).GetComponent<Pickupable>();
                    int ticket = sharedBatch.Reserve("VaultProbe", outlet.GetComponent<KPrefabID>().InstanceID, sharedBatch.FetchTotalAmount);
                    Require(Stage(second, sharedBatch, 1) == null, "A competing outlet cannot move a reserved sharedBatch");
                    sharedBatch.Unreserve("VaultProbe", ticket);
                    Require(Stage(second, sharedBatch, 12) != null && otherBin.GetUnitsAvailable(fiber) == 12 &&
                        Shared(outlet, fiber) == 8, "One outlet can draw more than half without duplicating stock");
                    inventoryRoot.Sim1000ms(1);
                    Require(otherBin.Count == 0 && Shared(outlet, fiber) == 20, "Cancelled demand releases its stock");
                    otherOutlet.GetComponent<Operational>().SetFlag(LogicOperationalController.LogicOperationalFlag, false);
                    Traverse.Create(otherOutlet.GetComponent<VaultSolidPort>()).Method("SetFilter",
                        new Tag[] { "BasicFabric|" }, false).GetValue();
                    inventoryRoot.Sim1000ms(1);
                    Require(Shared(outlet, fiber) == 20 && otherBin.Count == 0 && Stage(second, sharedBatch, 1) == null,
                        "Blocked outlet cannot withdraw");
                    Press(filter, "None");
                    Require(Shared(outlet, fiber) == 0, "Clearing filter hides shared stock");
                }
                yield return new WaitForSecondsRealtime(0.25f);
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, port == inlet ? "filter.png" : "outlet.png"));
                yield return new WaitForSecondsRealtime(0.25f);
                Press(side.transform, "Controls/Modes/Exact");
                inventoryRoot.Sim1000ms(1);
                Require(Shared(outlet, fiber) == 1, "Exact balance survives mode change");
            }
        }
        SelectTool.Instance.Select(null);
        var gasPort = gas.GetComponent<VaultPort>();
        int signalCell = Grid.PosToCell(gas);
        var logicWire = Assets.GetBuildingDef(LogicWireConfig.ID).Build(signalCell, Orientation.Neutral, null,
            new List<Tag> { SimHashes.Copper.CreateTag() }, 295f, false);
        logicWire.SetActive(true);
        yield return new WaitForSecondsRealtime(0.5f);
        var network = Game.Instance.logicCircuitManager.GetNetworkForCell(signalCell);
        Require(network != null && !Traverse.Create(gasPort).Property("Ready").GetValue<bool>(), "Unpowered logic wire blocks inlet");
        Traverse.Create(network).Field("outputValue").SetValue(1);
        Require(Traverse.Create(gasPort).Property("Ready").GetValue<bool>(), "Green wire opens inlet");
        var air = Conduit.GetFlowManager(ConduitType.Gas);
        var water = Conduit.GetFlowManager(ConduitType.Liquid);
        Require(air.HasConduit(signalCell) && water.HasConduit(signalCell), "Real pipe endpoints");
        liquid.GetComponent<Filterable>().SelectedTag = SimHashes.Water.CreateTag();
        air.AddElement(signalCell, SimHashes.Oxygen, 1, 295, byte.MaxValue, 0);
        Traverse.Create(network).Field("outputValue").SetValue(0);
        Traverse.Create(gasPort).Method("Receive").GetValue();
        var dispense = Dispense(liquid);
        dispense.GetValue();
        Require(air.GetContents(signalCell).mass == 1 && water.GetContents(signalCell).mass == 0, "Red stops both pipes");
        Traverse.Create(network).Field("outputValue").SetValue(1);
        Traverse.Create(gasPort).Property("Selected").SetValue(SimHashes.Hydrogen.CreateTag());
        Traverse.Create(gasPort).Method("Receive").GetValue();
        Require(air.GetContents(signalCell).mass == 1, "Gas filter blocks oxygen");
        Traverse.Create(gasPort).Property("Selected").SetValue(SimHashes.Oxygen.CreateTag());
        Traverse.Create(gasPort).Method("Receive").GetValue();
        dispense.GetValue();
        Log($"Pipes {air.GetContents(signalCell).mass}, {water.GetContents(signalCell).mass}");
        Require(air.GetContents(signalCell).mass == 0 && water.GetContents(signalCell).mass > 0,
            "Green receives gas and dispenses water");
        // A stale count with no disease ID used to wedge even an unrestricted inlet.
        var oxygen = Traverse.Create(DefaultNetwork(inventoryRoot).Method("GetStock", SimHashes.Oxygen).GetValue());
        var cleanOxygen = Traverse.Create(oxygen.Method("GetBatch", "").GetValue());
        double gasBefore = cleanOxygen.Field("Mass").GetValue<double>();
        air.SetContents(signalCell, new ConduitFlow.ConduitContents(SimHashes.Oxygen, 1, 295, byte.MaxValue, 226));
        Traverse.Create(gasPort).Method("Receive").GetValue();
        Require(air.IsConduitEmpty(signalCell) && cleanOxygen.Field("Mass").GetValue<double>() == gasBefore + 1 &&
            cleanOxygen.Field("Germs").GetValue<long>() == 0, "Gas inlet ignores untyped residual count");
        CheckPipeCapacity(inventoryRoot, liquid, ConduitType.Liquid, SimHashes.Water);
        CheckPipeCapacity(inventoryRoot, gasOut, ConduitType.Gas, SimHashes.Hydrogen);
        var railChecks = CheckRails(inventoryRoot, outlet, railIn, railOut);
        while (railChecks.MoveNext())
            yield return railChecks.Current;
        var liquidDeposit = Build(LiquidDepositConfig.ID).GetComponent<VaultSolidPort>();
        var liquidWithdraw = Build(LiquidWithdrawConfig.ID).GetComponent<VaultSolidPort>();
        var gasDeposit = Build(GasDepositConfig.ID).GetComponent<VaultSolidPort>();
        var gasWithdraw = Build(GasWithdrawConfig.ID).GetComponent<VaultSolidPort>();
        yield return new WaitForSecondsRealtime(0.4f);
        CheckBottles(inventoryRoot, liquidDeposit, liquidWithdraw, SimHashes.Ethanol);
        CheckBottles(inventoryRoot, gasDeposit, gasWithdraw, SimHashes.SourGas);
        foreach (var station in new[] { liquidDeposit, gasDeposit })
        {
            SelectTool.Instance.Select(station.GetComponent<KSelectable>());
            yield return new WaitForSecondsRealtime(0.25f);
            var side = DetailsScreen.Instance.GetComponentInChildren<VaultOutputScreen>(true);
            var manual = DetailsScreen.Instance.GetComponentInChildren<AutomatableSideScreen>(true);
            Require(manual != null && manual.gameObject.activeInHierarchy == (station == liquidDeposit),
                "Only liquid stations show the native toggle among bottle stations");
            if (station == liquidDeposit)
            {
                manual.allowManualToggle.isOn = false;
                Require(station.GetComponent<Automatable>().GetAutomationOnly(), "Unchecking blocks manual supply");
                manual.allowManualToggle.isOn = true;
            }
            var filter = side.transform.Find("Controls/Filter");
            var id = station == liquidDeposit ? SimHashes.Ethanol : SimHashes.SourGas;
            filter.Find("Search").GetComponent<TMP_InputField>().text = id.CreateTag().Name;
            yield return null;
            Require(filter.gameObject.activeInHierarchy && filter.Find("View/List/" + id.CreateTag().Name) != null,
                "Search embedded filter " + id);
            Press(side.transform, "Controls/Modes/Exact");
            Press(side.transform, "Controls/Open");
            yield return null;
            string prefix = station == liquidDeposit ? "Liquid/" : "Gas/";
            Require(VisibleKeys().Length > 0 && VisibleKeys().All(key => key.StartsWith(prefix)),
                "Exact editor lists only the station type " + id);
            Press(Terminal(), "Close");
            Press(side.transform, "Controls/Modes/Filter");
            yield return null;
        }
        SelectTool.Instance.Select(null);
        Mode(inlet, true);
        var sensorChecks = CheckSensor(inventoryRoot, energy);
        while (sensorChecks.MoveNext())
            yield return sensorChecks.Current;
        var variants = CheckVariants(inventoryRoot, liquid, gas, gasOut, liquidDeposit, liquidWithdraw);
        while (variants.MoveNext())
            yield return variants.Current;
        var checks = CheckNetworks(inventoryRoot, liquid, gasOut, railIn, railOut, outlet);
        while (checks.MoveNext())
            yield return checks.Current;
        // Existing charging ports may have changed the balance since setup.
        energy.SetValue(15042d);
        outlet.GetComponent<Automatable>().SetAutomationOnly(true);
        Log("Manual supply checks complete");
        SaveLoader.Instance.Save(Path.Combine(folder, "vault.sav"), false, false);
        outlet.GetComponent<Automatable>().SetAutomationOnly(false);
        Mode(inlet, false);
        Configure(inlet, stockItem, 1, true);
        inlet.GetComponent<Prioritizable>().SetMasterPriority(new PrioritySetting(PriorityScreen.PriorityClass.basic, 9));
        SpeedControlScreen.Instance.SetSpeed(2);
        ResumeSimulation();
        for (int i = 0; i < 100 && reserve.GetUnitsAvailable(stockItem) < 2; i++)
        {
            yield return new WaitForSecondsRealtime(0.25f);
            if (i % 12 == 0)
            {
                var fetch = Rule(inlet, stockItem).Field("Fetch").GetValue<FetchList2>();
                Log($"Delivery t={GameClock.Instance.GetTime()} reachable={MinionGroupProber.Get().IsReachable(inlet.GetComponent<Storage>())}, fetch={fetch?.InProgress}, left={Rule(inlet,stockItem).Field("Left").GetValue<float>()}");
            }
        }
        SpeedControlScreen.Instance.Pause(false);
        Log($"Real hauling: {reserve.GetUnitsAvailable(stockItem)} stored; input {inlet.GetComponent<Storage>().GetUnitsAvailable(stockItem)}");
        Require(reserve.GetUnitsAvailable(stockItem) >= 2, "Duplicant completed two repeat deliveries");
        Traverse.Create(inlet).Method("Configure", stockItem, false, 0f, false).GetValue();

        Open(outlet.gameObject);
        yield return new WaitForSecondsRealtime(0.25f);
        Terminal().Find("Search").GetComponent<TMP_InputField>().text = fiber.Name;
        Press(Terminal(), "View/Grid/Item0");
        Terminal().Find("Editor/Amount").GetComponent<TMP_InputField>().text = "2";
        Press(Terminal(), "Editor/Add");
        Press(Terminal(), "Close");
        Require(Rule(outlet, "BasicFabric|").Field("Left").GetValue<float>() == 3, "Append two to one remaining");
        inventoryRoot.Sim1000ms(1);
        Require(Shared(outlet, fiber) == 3 && bin.Count == 0, "Three available with no preallocation");
        var delivery = new FetchList2(inlet.GetComponent<Storage>(), Db.Get().ChoreTypes.FetchCritical);
        delivery.Add(fiber, null, FetchChore.GetMassPerUnit(fiber) * 3);
        bool delivered = false;
        delivery.Submit(() => delivered = true, false);
        ResumeSimulation();
        for (int i = 0; i < 80 && !delivered; i++)
            yield return new WaitForSecondsRealtime(0.25f);
        SpeedControlScreen.Instance.Pause(false);
        outlet.Sim1000ms(1);
        Log($"Output delivery {delivered}, left {Rule(outlet, "BasicFabric|").Field("Left").GetValue<float>()}, bin {bin.GetUnitsAvailable(fiber)}");
        Require(delivered && Rule(outlet, "BasicFabric|").Field("Left").GetValue<float>() == 0 && bin.GetUnitsAvailable(fiber) == 0,
            "Duplicant collected all remaining output");
        Mode(inlet, true);
        Traverse.Create(inlet).Method("ToggleSweep").GetValue();
        var beforeAuto = reserve.GetUnitsAvailable(stockItem);
        Traverse.Create(inlet).Method("SetFilter", new Tag[] { stockItem }, true).GetValue();
        ResumeSimulation();
        for (int i = 0; i < 100 && reserve.GetUnitsAvailable(stockItem) <= beforeAuto; i++)
            yield return new WaitForSecondsRealtime(0.25f);
        SpeedControlScreen.Instance.Pause(false);
        Require(reserve.GetUnitsAvailable(stockItem) > beforeAuto, "Automatic unlimited duplicant delivery");
        Log($"Auto delivery {beforeAuto} -> {reserve.GetUnitsAvailable(stockItem)}");
        var dirt = SimHashes.ToxicSand.CreateTag();
        var marked = Spawn(dirt.Name, 5, 293);
        var unmarked = Spawn(dirt.Name, 7, 293);
        yield return new WaitForSecondsRealtime(0.25f);
        Traverse.Create(inlet).Method("ToggleSweep").GetValue();
        Traverse.Create(inlet).Method("SetFilter", new Tag[] { dirt }, true).GetValue();
        var previousDirt = reserve.GetUnitsAvailable(dirt);
        marked.GetComponent<Clearable>().MarkForClear();
        marked.GetComponent<Prioritizable>().SetMasterPriority(new PrioritySetting(PriorityScreen.PriorityClass.basic, 9));
        inlet.Sim1000ms(1);
        ResumeSimulation();
        for (int i = 0; i < 100 && reserve.GetUnitsAvailable(dirt) <= previousDirt; i++)
            yield return new WaitForSecondsRealtime(0.25f);
        SpeedControlScreen.Instance.Pause(false);
        Log($"Sweep dirt {previousDirt} -> {reserve.GetUnitsAvailable(dirt)}");
        Require(reserve.GetUnitsAvailable(dirt) > previousDirt && unmarked != null && !reserve.items.Contains(unmarked),
            "Sweep delivers marked polluted dirt and leaves unmarked dirt");
        Mode(inlet, false);
        foreach (var source in new[] { liquidWithdraw, gasWithdraw })
        {
            var target = source == liquidWithdraw ? liquidDeposit : gasDeposit;
            var id = source == liquidWithdraw ? SimHashes.Ethanol : SimHashes.SourGas;
            var tag = id.CreateTag();
            target.GetComponent<Prioritizable>().SetMasterPriority(new PrioritySetting(PriorityScreen.PriorityClass.basic, 9));
            Mode(target, false);
            var position = Components.LiveMinionIdentities.Items.First().transform.position;
            if (source == liquidWithdraw)
                LiquidSourceManager.Instance.CreateChunk(id, 2, 300, byte.MaxValue, 0, position);
            else
                GasSourceManager.Instance.CreateChunk(id, 2, 300, byte.MaxValue, 0, position);
            Configure(target, tag, 2);
            ResumeSimulation();
            for (int i = 0; i < 100 && Rule(target, tag).Field("Enabled").GetValue<bool>(); i++)
                yield return new WaitForSecondsRealtime(0.25f);
            SpeedControlScreen.Instance.Pause(false);
            Require(!Rule(target, tag).Field("Enabled").GetValue<bool>() &&
                source.GetComponent<Storage>().Count == 0 && Shared(source, tag) == 4,
                "Duplicant deposits a loose container without triggering withdrawal " + id);
            // A separate consumer chore has no vault exclusion, unlike the station's own orders.
            var consumer = new FetchList2(target.GetComponent<Storage>(), Db.Get().ChoreTypes.FetchCritical);
            consumer.Add(tag, null, 2);
            bool received = false;
            consumer.Submit(() => received = true, false);
            ResumeSimulation();
            for (int i = 0; i < 100 && !received; i++)
                yield return new WaitForSecondsRealtime(0.25f);
            SpeedControlScreen.Instance.Pause(false);
            source.Sim1000ms(1);
            Require(received && Rule(source, tag).Field("Left").GetValue<float>() == 2,
                "Duplicant collects a container from the station " + id);
        }
        var metal = SimHashes.Gold.CreateTag();
        var clean = Spawn(metal.Name, 4, 300);
        var contaminated = Spawn(metal.Name, 4, 300);
        yield return null;
        contaminated.GetComponent<PrimaryElement>().AddDisease(0, 100000, "VaultProbe");
        Tag specific = metal.Name + "|" + Db.Get().Diseases.FoodGerms.Id;
        Configure(inlet, specific, 4);
        ResumeSimulation();
        for (int i = 0; i < 100 && Rule(inlet, specific).Field("Enabled").GetValue<bool>(); i++)
            yield return new WaitForSecondsRealtime(0.25f);
        SpeedControlScreen.Instance.Pause(false);
        Require(!Rule(inlet, specific).Field("Enabled").GetValue<bool>() && clean != null &&
            !reserve.items.Contains(clean) && clean.GetComponent<PrimaryElement>().Mass == 4,
            "Duplicant collects contaminated gold and leaves clean gold");
        WireAt(powerIn.GetComponent<VaultCharger>().PowerCell);
        WireAt(powerOut.GetComponent<VaultGenerator>().PowerCell);
        yield return new WaitForSecondsRealtime(0.6f);
        CheckPowerLayers(powerIn, inlet);
        CheckPowerLayers(powerOut, outlet);
        energy.SetValue(15042d);
        CheckPower(powerIn, powerOut, energy);
        float before = header.position.y;
        if (!favorite)
        {
            var inventory = ClusterManager.Instance.activeWorld.worldInventory;
            inventory.pinnedResources.Clear();
            inventory.notifyResources.Clear();
            var discoveries = DiscoveredResources.Instance.newDiscoveries;
            discoveries.Clear();
            panel.Refresh();
            yield return new WaitForSecondsRealtime(0.3f);
            before = header.position.y;
            var tag = AllResourcesScreen.Instance.units.Keys.First(t => inventory.GetAmount(t, false) > 0 &&
                Traverse.Create(panel).Method("IsDisplayedTag", t).GetValue<bool>());
            discoveries[tag] = Time.time;
            panel.Refresh();
            yield return new WaitForSecondsRealtime(0.3f);
            float bottom = Bottom(panel.seeAllButton.transform);
            Log($"Discovery {tag}, vault {before} -> {header.position.y}, footer {bottom}, shade {Bottom(shade.transform)}");
            Require(panel.clearNewButton.gameObject.activeInHierarchy && before > header.position.y &&
                bottom > header.position.y && Mathf.Abs(Bottom(shade.transform) - bottom) < 1f,
                "Discovery and clear button fit above vault");
            discoveries.Clear();
            panel.Refresh();
            yield return new WaitForSecondsRealtime(0.3f);
            Require(Mathf.Abs(before - header.position.y) < 1f, "Removing discovery releases both rows");
            foreach (var element in ElementLoader.elements.Where(e => !e.disabled && e.IsSolid &&
                !inventory.pinnedResources.Contains(e.tag)).Take(3))
                inventory.pinnedResources.Add(element.tag);
            panel.Populate();
            panel.Refresh();
            yield return new WaitForSecondsRealtime(0.3f);
            Require(header.position.y < before || panel.ConsumeMouseScroll, "New pins move vault down or scroll");
            Require(Bottom(panel.seeAllButton.transform) >= header.position.y || panel.ConsumeMouseScroll,
                "Footer clears vault");
        }

        // Add real row prefabs without editing the player's list of favorites.
        for (int i = 0; i < 80; i++)
            Util.KInstantiateUI(panel.linePrefab, panel.rowContainer, true);
        yield return new WaitForSecondsRealtime(0.5f);
        Require(shade.rectTransform.rect.width > 250 && shade.rectTransform.rect.height > 1500, "Shade spans rows");
        Require(Bottom(viewport) >= header.position.y && Bottom(vault) > 0 && panel.ConsumeMouseScroll &&
            vault.Find("Viewport").gameObject.activeInHierarchy &&
            viewport.GetComponent<RectMask2D>().enabled, "Long list clipped above visible vault");
        var scroll = viewport.GetComponent<ScrollRect>();
        scroll.OnScroll(new PointerEventData(UnityEngine.EventSystems.EventSystem.current) { scrollDelta = Vector2.down });
        Require(scroll.content.anchoredPosition.y > 0, "Resource wheel");
        options = Options();
        Press(options, "Tab2");
        Press(options, "Page2/MeasureRows/Toggle");
        Press(options, "Save");
        yield return new WaitForSecondsRealtime(0.3f);
        Require(VaultOptions.Instance.MeasureRows && Bottom(viewport) >= header.position.y,
            "Manual measurement");
        float open = header.position.y;
        panel.headerButton.onClick();
        yield return new WaitForSecondsRealtime(0.3f);
        Require(header.position.y > open && shade.rectTransform.rect.height == 0 && !panel.ConsumeMouseScroll,
            "Collapse releases height");
        panel.headerButton.onClick();
        yield return new WaitForSecondsRealtime(0.3f);
        Require(header.position.y < open + 1 && Bottom(viewport) >= header.position.y, "Reopen restores layout");
    }
}
