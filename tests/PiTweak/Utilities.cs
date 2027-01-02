using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

public sealed partial class PiProbe
{
    private const string LargeLiquid = "OvoniLargeLiquidPipe", LargeGas = "OvoniLargeGasPipe", Port = "OvoniRocketFuelPort";
    private const string InsulatedLiquid = "OvoniLargeInsulatedLiquidPipe", RadiantLiquid = "OvoniLargeRadiantLiquidPipe";
    private const string InsulatedGas = "OvoniLargeInsulatedGasPipe", RadiantGas = "OvoniLargeRadiantGasPipe";

    private static void CheckUtilityPlans()
    {
        var options = HarmonyLib.AccessTools.TypeByName("Ovoni.Mods.PiTweak.PiOptions");
        var draft = Activator.CreateInstance(options);
        foreach (var (name, min) in new[] { ("LiquidPacket", 11), ("GasPacket", 2) })
        {
            var value = options.GetProperty(name);
            value.SetValue(draft, -1);
            Require((int)value.GetValue(draft) == min, "Minimum " + name);
            value.SetValue(draft, 10001);
            Require((int)value.GetValue(draft) == 10000, "Maximum " + name);
        }
        foreach (var (id, original) in new[] { (LargeLiquid, LiquidConduitConfig.ID), (LargeGas, GasConduitConfig.ID),
            (InsulatedLiquid, InsulatedLiquidConduitConfig.ID), (RadiantLiquid, LiquidConduitRadiantConfig.ID),
            (InsulatedGas, InsulatedGasConduitConfig.ID), (RadiantGas, GasConduitRadiantConfig.ID),
            (Port, ModularLaunchpadPortLiquidConfig.ID) })
        {
            var techs = Db.Get().Techs;
            var def = Assets.GetBuildingDef(id);
            Require(def != null && TUNING.BUILDINGS.PLANORDER.Any(p =>
                p.buildingAndSubcategoryData?.Any(b => b.Key == id) == true) == Enabled &&
                (!Enabled || techs.TryGetTechForTechItem(id) != null &&
                    techs.TryGetTechForTechItem(id) == techs.TryGetTechForTechItem(original)), "Plan and research " + id);
            if (id == Port) continue;
            var native = Assets.GetBuildingDef(original);
            var overlay = native.ObjectLayer == ObjectLayer.GasConduit ? OverlayScreen.GasVentIDs : OverlayScreen.LiquidVentIDs;
            Require(def.ThermalConductivity == native.ThermalConductivity && def.Mass.SequenceEqual(native.Mass) &&
                def.MaterialCategory.SequenceEqual(native.MaterialCategory) && def.AnimFiles.SequenceEqual(native.AnimFiles) &&
                def.ObjectLayer == native.ObjectLayer && def.DragBuild && overlay.Contains(id),
                $"{id} matches {original}, conductivity multiplier {def.ThermalConductivity}");
        }
    }

    private static void CheckSavedPipes()
    {
        var pipes = Object.FindObjectsByType<Conduit>(FindObjectsSortMode.None);
        foreach (var (id, mass) in new[] { (LargeLiquid, 137f), (InsulatedLiquid, 137f), (RadiantLiquid, 137f),
            (LargeGas, 23f), (InsulatedGas, 23f), (RadiantGas, 23f) })
            Require(pipes.Any(p => p.PrefabID() == id && p.GetFlowManager().GetContents(Grid.PosToCell(p)).mass == mass),
                "Retained packet on reload " + id);
        var gas = Game.Instance.gasConduitFlow;
        int legacy = pipes.First(p => p.PrefabID() == GasConduitConfig.ID && gas.GetContents(Grid.PosToCell(p)).mass == 42).Cell;
        Require(gas.AddElement(legacy, SimHashes.Oxygen, 1, 295, byte.MaxValue, 0) == 0 &&
            gas.RemoveElement(legacy, 42).mass == 42 && gas.AddElement(legacy, SimHashes.Oxygen, 5, 295, byte.MaxValue, 0) == 1,
            "Overfilled legacy gas pipe drains and returns to 1 kg");
    }

    private static KIconButtonMenu.ButtonInfo EruptionButton(Geyser source, bool resume)
    {
        var buttons = Traverse.Create(Game.Instance.userMenu).Field("buttons")
            .GetValue<List<KeyValuePair<KIconButtonMenu.ButtonInfo, float>>>();
        buttons.Clear();
        source.Trigger((int)GameHashes.RefreshUserMenu);
        return buttons.Select(pair => pair.Key).SingleOrDefault(b => resume
            ? b.text == "恢复喷发" || b.text == "Resume Eruptions"
            : b.text == "暂停喷发" || b.text == "Pause Eruptions");
    }

    private static void CheckEruption(bool reload)
    {
        var sources = Object.FindObjectsByType<Geyser>(FindObjectsSortMode.None);
        var source = reload ? sources.Single(g => EruptionButton(g, true) != null) : sources.First();
        var emitter = source.GetComponent<ElementEmitter>();
        float lifetime = source.configuration.GetIterationLength() + 1f;
        if (!reload)
        {
            source.AlterTime(lifetime - GameClock.Instance.GetTime(), true);
            Require(emitter.IsSimActive, $"Eruption active before pause {source.PrefabID()} at {source.GetCurrentLifeTimeAsDouble()} / {lifetime}, {source.smi.GetCurrentState()?.name}");
            EruptionButton(source, false).onClick();
            source.AlterTime(0);
            Require(EruptionButton(sources[1], false) != null && sources[1].smi.IsRunning(), "Independent eruption controls");
        }
        bool Frozen() => Math.Abs(source.GetCurrentLifeTimeAsDouble() - lifetime) < 0.1;
        Require(!emitter.IsSimActive && Frozen() && EruptionButton(source, true) != null, "Eruption paused at 1s, reload=" + reload);
        EruptionButton(source, true).onClick();
        Require(emitter.IsSimActive && Frozen() && EruptionButton(source, false) != null, "Resume eruption at same progress");
        if (reload) return;
        if (Enabled)
        {
            EruptionButton(source, false).onClick();
            return;
        }

        source.AlterTime(lifetime + source.configuration.GetYearOnDuration() - GameClock.Instance.GetTime(), true);
        float remaining = source.RemainingDormantTime();
        Require(remaining > 0 && source.smi.IsInsideState(source.smi.sm.dormant), "Dormant before pause");
        EruptionButton(source, false).onClick();
        EruptionButton(source, true).onClick();
        Require(source.smi.IsInsideState(source.smi.sm.dormant) && !emitter.IsSimActive &&
            Mathf.Approximately(remaining, source.RemainingDormantTime()), "Resume dormancy with remaining time intact");
    }

    private static GameObject Place(string id, int cell)
    {
        var def = Assets.GetBuildingDef(id);
        return def.Build(cell, Orientation.Neutral, null, def.DefaultElements(), 295f, false);
    }

    private static IEnumerator Simulate(float seconds)
    {
        var speed = SpeedControlScreen.Instance;
        float until = GameClock.Instance.GetTime() + seconds;
        // A newly loaded test save can have more than one pending pause.
        int pauses = 0;
        while (speed.IsPaused)
        {
            speed.Unpause(false);
            pauses++;
        }
        for (float end = Time.unscaledTime + 25f; GameClock.Instance.GetTime() < until && Time.unscaledTime < end;)
            yield return null;
        for (int i = 0; i < pauses; i++) speed.Pause(false);
        Require(GameClock.Instance.GetTime() >= until, $"Simulated {seconds} seconds");
    }

    private static IEnumerator CheckPressure()
    {
        const string root = "RonivansLegacy_ChemicalProcessing.";
        var handler = AccessTools.TypeByName(root + "Content.ModDb.HPA.HighPressureConduitEventHandler");
        Require(!Traverse.Create(handler).Field("_skipPressureDamage").GetValue<bool>() &&
            Harmony.GetPatchInfo(AccessTools.Method(typeof(ConduitFlow), "UpdateConduit")).Transpilers.Any(p =>
                p.PatchMethod.DeclaringType.Assembly == handler.Assembly), "HPA pressure damage enabled");

        var dock = Build(SuitLockerConfig.ID);
        int end = dock.GetComponent<Building>().GetUtilityInputCell();
        int start = end - 3;
        var air = Place("OvoniDimensionalVaultGasOut", start);
        var water = Place("OvoniDimensionalVaultLiquidOut", start);
        Place("OvoniDimensionalVaultLiquidIn", end);
        var health = new List<BuildingHP> { dock.GetComponent<BuildingHP>() };
        void Connect(string id, int cell, UtilityConnections connections)
        {
            var pipe = Place(id, cell);
            pipe.GetComponent<KAnimGraphTileVisualizer>().UpdateConnections(connections);
            health.Add(pipe.GetComponent<BuildingHP>());
        }
        foreach (var (large, insulated, radiant, normal) in new[] { (LargeGas, InsulatedGas, RadiantGas, GasConduitConfig.ID),
            (LargeLiquid, InsulatedLiquid, RadiantLiquid, LiquidConduitConfig.ID) })
        {
            Connect(large, start, UtilityConnections.Right);
            Connect(insulated, start + 1, UtilityConnections.Left | UtilityConnections.Right);
            Connect(radiant, start + 2, UtilityConnections.Left | UtilityConnections.Right);
            Connect(normal, end, UtilityConnections.Left);
        }
        var speed = SpeedControlScreen.Instance;
        speed.Unpause(false);
        yield return new WaitForSecondsRealtime(1.5f);
        speed.Pause(false);
        var consumer = dock.GetComponent<ConduitConsumer>();
        foreach (var flag in consumer.operational.Flags.Keys.ToArray()) consumer.operational.SetFlag(flag, true);
        Require(consumer.operational.IsOperational, "Dock ready to take oxygen");
        var gas = Game.Instance.gasConduitFlow;
        var liquid = Game.Instance.liquidConduitFlow;
        var registration = AccessTools.TypeByName(root + "Content.Scripts.HighPressureConduitRegistration");
        float Limit(ConduitType type, int cell) => Traverse.Create(registration)
            .Method("GetMaxConduitCapacityAt", cell, type, false).GetValue<float>();
        for (int cell = start; cell < end; cell++)
            Require(Limit(ConduitType.Gas, cell) == 50 && Limit(ConduitType.Liquid, cell) == 100,
                $"HPA sees large pipe limits at {cell}");
        Require(Limit(ConduitType.Gas, end) == 1 && Limit(ConduitType.Liquid, end) == 10, "HPA sees standard limits");

        var inventory = Traverse.Create(air.GetComponent("VaultPort")).Property("Inventory");
        Traverse Stock(SimHashes element) => Traverse.Create(inventory.Method("GetStock", element).GetValue());
        double WaterStock() => Stock(SimHashes.Water).Property("Mass").GetValue<double>();
        double initialWater = WaterStock();
        void Supply(GameObject outlet, SimHashes element, float mass, ConduitFlow flow)
        {
            var batch = Stock(element).Method("GetBatch", "").GetValue();
            Traverse.Create(batch).Method("Deposit", mass, 295f, 0).GetValue();
            var filter = outlet.GetComponent<Filterable>();
            filter.SelectedTag = element.CreateTag();
            flow.Sim200ms(1f);
            filter.SelectedTag = GameTags.Void;
            Require(flow.GetContents(start).mass == mass, $"Vault supplied {mass} kg of {element}");
            flow.Sim200ms(1f);
            Require(flow.GetContents(start + 1).mass == mass, $"Full {element} packet in insulated pipe");
            flow.Sim200ms(1f);
            Require(flow.GetContents(start + 2).mass == mass, $"Full {element} packet in radiant pipe");
            flow.Sim200ms(1f);
        }
        Supply(air, SimHashes.Oxygen, 50, gas);
        Supply(water, SimHashes.Water, 100, liquid);
        Require(gas.GetContents(end - 1).mass == 49 && liquid.GetContents(end - 1).mass == 90,
            "Standard receivers leave 49 kg oxygen and 90 kg water upstream");
        for (int i = 0; i < 49; i++)
        {
            gas.Sim200ms(1f);
            liquid.Sim200ms(1f);
        }
        // HPA dispatches queued damage on the next game tick.
        var ticks = Simulate(1.2f);
        while (ticks.MoveNext()) yield return ticks.Current;
        Require(consumer.stored_mass == 50, $"Dock received {consumer.stored_mass} kg oxygen");
        Require(WaterStock() == initialWater + 100, "Vault recovered all 100 kg of water");
        Require(health.All(hp => hp.HitPoints == hp.MaxHitPoints), "Dock and eight pipe segments retained full HP");
        Require(Assets.GetBuildingDef(MetalRefineryConfig.ID).BuildingComplete.GetComponent<ComplexFabricator>().duplicantOperated,
            "Vanilla metal refinery still requires an operator");
        foreach (string id in new[] { "Chemical_AdvancedMetalRefinery", "Chemical_SelectiveArcFurnace", "Metallurgy_PlasmaFurnace",
            "Chemical_MixingUnit", "Chemical_AdvancedKiln", "CementMixer" })
        {
            var machine = Build(id).GetComponent<ComplexFabricator>();
            yield return null;
            CheckAutomaticOrder(machine);
        }
    }

    private static void CheckAutomaticOrder(ComplexFabricator machine)
    {
        Require(!machine.duplicantOperated && !machine.GetComponent<BuildingComplete>().isManuallyOperated,
            "Automatic " + machine.PrefabID());
        Element Material(Tag tag) => ElementLoader.elements.FirstOrDefault(element => element.HasTag(tag));
        var recipe = machine.GetRecipes().Where(r => r.ingredients.All(i => Material(i.material) != null))
            .OrderBy(r => r.ingredients.Length).First();
        Log("Queue " + recipe.id);
        machine.SetRecipeQueueCount(recipe, 1);
        if (machine is LiquidCooledRefinery refinery)
            machine.inStorage.AddLiquid(SimHashes.Water, refinery.minCoolantMass, 295f, byte.MaxValue, 0);
        if (machine.PrefabID() == "Metallurgy_PlasmaFurnace")
            machine.inStorage.AddGasChunk(Material("AIO_CarrierGas").id, 10f, 295f, byte.MaxValue, 0, false);
        var op = machine.GetComponent<Operational>();
        foreach (var flag in op.Flags.Keys.ToArray()) op.SetFlag(flag, true);
        machine.Sim1000ms(1f);
        Require(machine.CurrentWorkingOrder == null, "Wait for ingredients");
        foreach (var input in recipe.ingredients)
            machine.inStorage.AddElement(Material(input.material).id, input.amount, 295f, byte.MaxValue, 0);
        machine.Sim1000ms(1f);
        Require(machine.CurrentWorkingOrder == recipe && !machine.WaitingForWorker, "Started without operator");
        op.SetFlag(EnergyConsumer.PoweredFlag, false);
        machine.Sim200ms(0.2f);
        Require(machine.OrderProgress == 0, "No progress without power");
        op.SetFlag(EnergyConsumer.PoweredFlag, true);
        bool completed = false;
        machine.Subscribe((int)GameHashes.FabricatorOrderCompleted, data => completed = data == recipe);
        machine.Sim200ms(0.2f);
        float duration = recipe.time * machine.GetTotalSpeedModifier() * (machine is LiquidCooledRefinery ? 2 : 1);
        Require(Mathf.Approximately(machine.OrderProgress, 0.2f / duration), $"Automatic progress {machine.OrderProgress}, duration {duration}");
        for (int i = 0; !completed && i < duration * 5 + 1; i++) machine.Sim200ms(0.2f);
        Require(completed && machine.GetRecipeQueueCount(recipe) == 0, "Completed order " + recipe.id);
    }

    private static IEnumerator CheckUtilities()
    {
        var liquid = Game.Instance.liquidConduitFlow;
        var gas = Game.Instance.gasConduitFlow;
        int reserve = Grid.PosToCell(Build(LargeLiquid));
        int g = Grid.PosToCell(Build(LargeGas)), h = Grid.PosToCell(Build(GasConduitConfig.ID));
        var thermal = new[]
        {
            (flow: liquid, element: SimHashes.Water, capacity: 137f,
                insulated: Grid.PosToCell(Build(InsulatedLiquid)), radiant: Grid.PosToCell(Build(RadiantLiquid))),
            (flow: gas, element: SimHashes.Oxygen, capacity: 23f,
                insulated: Grid.PosToCell(Build(InsulatedGas)), radiant: Grid.PosToCell(Build(RadiantGas)))
        };
        int FindPad(int previous = -1) => Enumerable.Range(10 * Grid.WidthInCells, Grid.CellCount - 24 * Grid.WidthInCells).First(start =>
            Math.Abs(start - previous) > 10 &&
            Grid.Visible[start] != 0 && Grid.WorldIdx[start] == ClusterManager.Instance.activeWorldId &&
            Grid.CellToXY(start).x > 4 && Grid.CellToXY(start).x < Grid.WidthInCells - 7 &&
            Enumerable.Range(-3, 9).All(x => Enumerable.Range(0, 12).All(y =>
            {
                int n = Grid.OffsetCell(start, x, y);
                return Grid.WorldIdx[n] == Grid.WorldIdx[start] && !Grid.Solid[n] &&
                    Grid.Objects[n, (int)ObjectLayer.Building] == null && Grid.Objects[n, (int)ObjectLayer.LiquidConduit] == null;
            })));
        int cell = FindPad();
        var pad = Place(LaunchPadConfig.ID, cell).GetComponent<LaunchPad>();
        var port = Place(Port, cell + 4);
        int input = port.GetComponent<Building>().GetUtilityInputCell();
        int a = input - 2, b = input - 1;
        var source = Place(LargeLiquid, a).GetComponent<KAnimGraphTileVisualizer>();
        var middle = Place(LargeLiquid, b).GetComponent<KAnimGraphTileVisualizer>();
        var sink = Place(LiquidConduitConfig.ID, input).GetComponent<KAnimGraphTileVisualizer>();
        source.UpdateConnections(UtilityConnections.Right);
        middle.UpdateConnections(UtilityConnections.Right | UtilityConnections.Left);
        sink.UpdateConnections(UtilityConnections.Left);
        bool sandbox = Game.Instance.SandboxModeActive;
        Game.Instance.SandboxModeActive = true;
        var engine = Assets.GetBuildingDef(KeroseneEngineClusterSmallConfig.ID);
        var rocket = pad.AddBaseModule(engine, engine.DefaultElements());
        Game.Instance.SandboxModeActive = sandbox;
        var speed = SpeedControlScreen.Instance;
        speed.Unpause(false);
        yield return new WaitForSecondsRealtime(1.2f);
        speed.Pause(false);

        foreach (var (flow, element, capacity, insulated, radiant) in thermal)
            foreach (int target in new[] { insulated, radiant })
                Require(flow.AddElement(target, element, 500f, 350f, byte.MaxValue, 0) == capacity && flow.IsConduitFull(target),
                    $"{element} thermal pipe holds {capacity} kg at {target}");

        float Add(ConduitFlow flow, int target, SimHashes element) => flow.AddElement(target, element, 500f, 295f, byte.MaxValue, 0);
        Require(Add(liquid, a, SimHashes.Water) == 137 && Add(liquid, input, SimHashes.Water) == 10 &&
            Add(gas, g, SimHashes.Oxygen) == 23 && Add(gas, h, SimHashes.Oxygen) == 1 &&
            liquid.IsConduitFull(a) && gas.IsConduitFull(g) && liquid.IsConduitFull(input) && gas.IsConduitFull(h),
            "Large and vanilla liquid and gas capacities");
        liquid.RemoveElement(input, 10);
        liquid.Sim200ms(1f);
        Require(liquid.IsConduitEmpty(a) && liquid.GetContents(b).mass == 137, "Full packet between large pipes");
        liquid.Sim200ms(1f);
        Require(liquid.GetContents(b).mass == 127 && liquid.GetContents(input).mass == 10, "Mass retained at vanilla boundary");
        liquid.RemoveElement(b, 127);
        Add(liquid, reserve, SimHashes.Water);

        var tank = rocket.GetComponent<FuelTank>();
        tank.UserMaxCapacity = 6;
        var op = port.GetComponent<Operational>();
        foreach (var flag in op.Flags.Keys.ToArray()) op.SetFlag(flag, true);
        var distributor = pad.GetSMI<LaunchPadMaterialDistributor.Instance>();
        Require(pad.LandedRocket != null && op.IsOperational, "Landed engine and connected port");
        distributor.FillRocket(1);
        Require(tank.AmountStored == 0 && liquid.GetContents(input).mass == 10, "Reject water without draining it");
        liquid.RemoveElement(input, 10);
        Add(liquid, input, SimHashes.Petroleum);
        op.SetFlag(EnergyConsumer.PoweredFlag, false);
        distributor.FillRocket(1);
        Require(tank.AmountStored == 0 && liquid.GetContents(input).mass == 10, "Unpowered port retains fuel");
        op.SetFlag(EnergyConsumer.PoweredFlag, true);
        op.SetFlag(LogicOperationalController.LogicOperationalFlag, false);
        distributor.FillRocket(1);
        Require(tank.AmountStored == 0 && liquid.GetContents(input).mass == 10, "Disabled port retains fuel");
        op.SetFlag(LogicOperationalController.LogicOperationalFlag, true);
        distributor.FillRocket(1);
        Require(tank.AmountStored == 6 && liquid.GetContents(input).mass == 4 &&
            port.GetSMI<ModularConduitPortController.Instance>().IsLoading(), "Fill integral tank to target");
        distributor.FillRocket(1);
        Require(tank.AmountStored == 6 && liquid.GetContents(input).mass == 4 &&
            !port.GetSMI<ModularConduitPortController.Instance>().IsLoading(), "Stop at target");
        int other = FindPad(cell);
        var platform = Place(LaunchPadConfig.ID, other).GetComponent<LaunchPad>();
        var loader = Place(Port, other + 4);
        int inlet = loader.GetComponent<Building>().GetUtilityInputCell();
        Place(LiquidConduitConfig.ID, inlet);
        Game.Instance.SandboxModeActive = true;
        var large = Assets.GetBuildingDef(KeroseneEngineClusterConfig.ID);
        var main = platform.AddBaseModule(large, large.DefaultElements());
        Game.Instance.SandboxModeActive = sandbox;
        CheckEruption(false);
        var ticks = Simulate(6f);
        while (ticks.MoveNext()) yield return ticks.Current;
        // Reproduce an old save with an oversized packet before its first flow update.
        gas.SetContents(h, new ConduitFlow.ConduitContents(SimHashes.Oxygen, 42, 295, byte.MaxValue, 0));
        foreach (var (flow, element, capacity, insulated, radiant) in thermal)
        {
            var warm = flow.GetContents(insulated);
            var cool = flow.GetContents(radiant);
            Require(warm.mass == capacity && cool.mass == capacity && warm.temperature > cool.temperature,
                $"{element} insulated {warm.temperature} K vs radiant {cool.temperature} K");
        }
        var power = loader.GetComponent<Operational>();
        foreach (var flag in power.Flags.Keys.ToArray()) power.SetFlag(flag, true);
        var otherDistributor = platform.GetSMI<LaunchPadMaterialDistributor.Instance>();
        Add(liquid, inlet, SimHashes.Petroleum);
        otherDistributor.FillRocket(1);
        Require(liquid.GetContents(inlet).mass == 10, "Standard engine waits for a fuel tank");
        var extra = Place(LiquidFuelTankClusterConfig.ID, Grid.OffsetCell(platform.RocketBottomPosition, 0, 5));
        main.GetComponent<RocketModuleCluster>().CraftInterface.AddModule(extra.GetComponent<RocketModuleCluster>());
        yield return null;
        otherDistributor.FillRocket(1);
        Require(extra.GetComponent<FuelTank>().AmountStored == 10 && liquid.IsConduitEmpty(inlet), "Fill standard engine's attached fuel tank");
    }
}
