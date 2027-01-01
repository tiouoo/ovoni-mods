using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using Klei.AI;
using Newtonsoft.Json;
using Ovoni.Mods.EndlessGalaxy;
using UnityEngine;
using static GalaxyProbe;
using static LayoutProbe;
using static SaveSnapshot;

[HarmonyPatch]
internal static class NatureProbe
{
    private const string Plant = BasicSingleHarvestPlantConfig.ID;
    private const string Vent = GeyserGenericConfig.ID + "_" + GeyserGenericConfig.HotWater;
    private const int PlantX = 13;
    private const int VentX = 38;
    private const int BaseY = 105;
    private static double Time => GameClock.Instance.GetTimeAsDouble();

    internal static bool Handles(string mode) => mode == "Nature" || mode == "NatureLoad" || mode == "NatureCopy";

    private static int Cell(WorldContainer world, int x, int y = BaseY) =>
        Grid.XYToCell(world.WorldOffset.x + x, world.WorldOffset.y + y);

    private static void Chamber(WorldContainer world, int x, int radius, bool oxygen)
    {
        for (int dx = -radius; dx <= radius; dx++)
        for (int dy = -1; dy <= 5; dy++)
        {
            int cell = Cell(world, x + dx, BaseY + dy);
            Require(Grid.WorldIdx[cell] == world.id && Grid.Element[cell].id == SimHashes.Vacuum &&
                Grid.ObjectLayers.All(layer => !layer.ContainsKey(cell)), "Site already occupied");
            Grid.Reveal(cell);
            if (Math.Abs(dx) == radius || dy == -1 || dy == 5)
                SimMessages.ReplaceElement(cell, SimHashes.Granite, CellEventLogger.Instance.SandBoxTool, 1840f, 295f);
            else if (oxygen)
                SimMessages.ReplaceElement(cell, SimHashes.Oxygen, CellEventLogger.Instance.SandBoxTool, 2f, 295f);
        }
    }

    private static GameObject Spawn(WorldContainer world, string prefab, int x)
    {
        int cell = Cell(world, x);
        Require(Grid.Solid[Grid.CellBelow(cell)] && Grid.Element[cell].id == (prefab == Plant ? SimHashes.Oxygen : SimHashes.Vacuum),
            "Chamber not ready");
        var obj = GameUtil.KInstantiate(Assets.GetPrefab(prefab), Grid.CellToPosCBC(cell, Grid.SceneLayer.BuildingBack),
            Grid.SceneLayer.BuildingBack);
        if (prefab == Plant) obj.GetComponent<PrimaryElement>().Temperature = 295f;
        obj.SetActive(true);
        return obj;
    }

    private static void Inspect(GameObject obj)
    {
        var id = obj.GetComponent<KPrefabID>();
        var parts = obj.GetComponentsInChildren<Component>(true).Select(c => c.GetType().FullName +
            (c is Behaviour b && !b.enabled ? "(off)" : ""));
        Log($"Nature {Identity(id)} children={obj.transform.childCount} components={string.Join(",", parts)}");
        foreach (var machine in obj.GetComponent<StateMachineController>())
            Log($"Nature state {id.PrefabTag} {machine.GetType().FullName} {machine.GetCurrentState()?.name}");
        foreach (var work in obj.GetComponents<Workable>())
            Log($"Nature work {work.GetType().FullName} uses={StackSupport.Uses(work)} time={work.WorkTimeRemaining}/{work.GetWorkTime()}");
        Log($"Nature tags {id.PrefabTag} {string.Join(",", id.Tags)} saved={string.Join(",", StackSupport.SavedTags(id))}");
    }

    private static object CheckEntity(WorldContainer world, KMonoBehaviour entity, string prefab, int x, int size)
    {
        var id = entity.GetComponent<KPrefabID>();
        var area = entity.GetComponent<OccupyArea>();
        var material = entity.GetComponent<PrimaryElement>();
        var heat = entity.GetComponent<SimTemperatureTransfer>();
        var registry = Traverse.Create(typeof(SimTemperatureTransfer)).Field<Dictionary<int, SimTemperatureTransfer>>("handleInstanceMap").Value;
        var cells = area.OccupiedCellsOffsets.Select(offset => Grid.OffsetCell(Cell(world, x), offset)).OrderBy(c => c).ToArray();
        var layers = area.objectLayers;
        int handle = Traverse.Create(heat).Field<int>("simHandle").Value;
        Log($"Nature live {Identity(id)} heat={handle} material={material.ElementID}/{material.Mass:R}/{material.Temperature:R} " +
            $"layers={string.Join(",", layers)} cells={string.Join(",", cells)}");
        Require(id.PrefabTag == prefab && id.InstanceID > 0 && id.GetSaveLoadTag() == id.PrefabTag &&
            KPrefabIDTracker.Get().GetInstance(id.InstanceID) == id && SaveLoader.Instance.saveManager.GetLists()[id.PrefabTag]
                .Count(root => root.gameObject == entity.gameObject) == 1 && Grid.PosToCell(entity) == Cell(world, x) &&
            handle >= 0 && registry[handle] == heat && material.Mass > 0 && material.Temperature > 0,
            "Lost nature identity, save or heat registration");
        Require(cells.Distinct().Count() == size && layers.Length > 0 && cells.All(cell => Grid.WorldIdx[cell] == world.id &&
            layers.All(layer => Grid.Objects[cell, (int)layer] == entity.gameObject)), "Invalid occupied area");
        return new { id.InstanceID, Cells = cells, Layers = layers, material.ElementID, material.Mass, material.Temperature,
            material.DiseaseIdx, material.DiseaseCount, Priority = entity.GetComponent<Prioritizable>().GetMasterPriority().priority_value };
    }

    internal static Growing Crop(WorldContainer world) => SaveLoader.Instance.saveManager.GetLists()[Plant]
        .Single(root => world.ContainsPoint(root.transform.position)).GetComponent<Growing>();

    internal static Geyser Spring(WorldContainer world) => Components.Geysers.GetItems(world.id).Single();

    private static float Water(WorldContainer world)
    {
        float water = 0;
        for (int x = VentX - 5; x <= VentX + 5; x++)
        for (int y = BaseY; y < BaseY + 5; y++)
        {
            int cell = Cell(world, x, y);
            if (Grid.Element[cell].id == SimHashes.Water) water += Grid.Mass[cell];
            else Require(Grid.Element[cell].id == SimHashes.Vacuum, "Unexpected vent output");
        }
        return water;
    }

    internal static string DescribeNature(WorldContainer world, bool harvestWhenReady = true, bool studied = false)
    {
        var manager = ClusterManager.Instance;
        var people = PersonIdentities();
        var buildings = BuildingIdentities();
        WriteProbe.CheckMarker(world);
        Require(world.id == 9 && !PlanetCatalog.Current.IsFrozen(world) && manager.activeWorldId == 0 && manager.worldCount == 10 &&
            people.Length == 2 && buildings.Length == 4046 && PlanetCatalog.Current.SaveError() == null, "Changed nature colony");
        var plant = Crop(world);
        var vent = Spring(world);
        var config = vent.configuration;
        var study = vent.GetComponent<Studyable>();
        var mutant = plant.GetComponent<MutantPlant>();
        var harvest = plant.GetComponent<Harvestable>();
        var settings = plant.GetComponent<HarvestDesignatable>();
        var maturity = plant.gameObject.GetAmounts().Get(Db.Get().Amounts.Maturity);
        string name = vent.GetComponent<UserNameable>().savedName;
        double lifetime = vent.GetCurrentLifeTimeAsDouble();
        float rate = config.GetEmitRate();
        float remaining = vent.RemainingNonEruptTime();
        Log($"Nature sample time={Time:R} wild={plant.IsWildPlanted()} growth={maturity.value:R}/{maturity.GetMax():R} " +
            $"delta={maturity.GetDelta():R} age={lifetime:R} off={remaining:R} on={vent.RemainingEruptTime():R} " +
            $"emitting={vent.GetComponent<ElementEmitter>().IsSimActive} rate={rate:R} water={Water(world):R} studied={study.Studied}");
        Require(plant.IsWildPlanted() && plant.IsGrowing() && mutant.IsOriginal && !harvest.CanBeHarvested && !harvest.HasChore() &&
            !plant.GetComponent<WiltCondition>().IsWilting() && maturity.value > 0 && maturity.value < maturity.GetMax(), "Unexpected plant");
        Require(settings.HarvestWhenReady == harvestWhenReady && !settings.InPlanterBox && !settings.MarkedForHarvest &&
            vent.GetComponent<Uncoverable>().IsUncovered, "Lost plant settings or geyser exposure");
        Require(name == "远征泉 A" && config.geyserType.id == GeyserGenericConfig.HotWater && rate > 0 && study.Studied == studied &&
            !study.Studying && vent.GetAmountOfGeotunersPointingThisGeyser() == 0 && vent.modifications.Count == 0 &&
            vent.timeShift == Traverse.Create(vent).Field<float>("serializedTimeShift").Value, "Unexpected geyser");
        return JsonConvert.SerializeObject(new
        {
            Time, Worlds = manager.WorldContainers.Select(Describe), Buildings = buildings, People = people,
            Star = Identity(world.GetComponent<KPrefabID>()), Plant = CheckEntity(world, plant, Plant, PlantX, 2),
            GrowthState = plant.smi.GetCurrentState().name, VentState = vent.smi.GetCurrentState().name,
            settings.HarvestWhenReady, maturity.value, GrowthRate = maturity.GetDelta(), Mutation = mutant.SubSpeciesID.ToString(),
            Vent = CheckEntity(world, vent, Vent, VentX, 8), name, study.Studied, study.WorkTimeRemaining, vent.timeShift, lifetime,
            config.rateRoll, config.iterationLengthRoll, config.iterationPercentRoll, config.yearLengthRoll, config.yearPercentRoll,
            config.scaledRate, config.scaledIterationLength, config.scaledIterationPercent, config.scaledYearLength, config.scaledYearPercent,
            rate, remaining, Active = vent.RemainingActiveTime(), Emitting = vent.GetComponent<ElementEmitter>().IsSimActive,
            Water = Water(world)
        });
    }

    private static void Reject(WorldContainer world)
    {
        var before = DescribeNature(world);
        ObjectProbe.Check(world, "plant and spring", ArchiveBlock.UnsupportedObject, Plant + "#", Vent + "#");
        var study = Spring(world).GetComponent<Studyable>();
        study.OnSidescreenButtonPressed();
        var chore = Traverse.Create(study).Field<Chore>("chore");
        var reasons = ArchiveProbe.Reject(world);
        Log("Nature research " + string.Join(", ", reasons));
        Require(chore.Value != null && reasons.Any(r => r.reason == ArchiveBlock.PendingChore &&
            r.source == $"{chore.Value.choreType.Id}#{chore.Value.id}"), "Study order not blocked");
        study.OnSidescreenButtonPressed();
        Require(chore.Value == null && DescribeNature(world) == before, "Study cancellation changed objects");
        WriteProbe.CheckSaving(0);
    }

    // The managed amount scheduler can start partway through the first 200 ms physics frame.
    private static IEnumerator Grow(WorldContainer world, int frames)
    {
        var maturity = Crop(world).gameObject.GetAmounts().Get(Db.Get().Amounts.Maturity);
        float before = maturity.value;
        float step = maturity.GetDelta() * 0.2f;
        double start = Time;
        var increments = new List<float>();
        maturity.OnDelta += increments.Add;
        try
        {
            var run = RegionProbe.Observe(world, false, frames);
            while (run.MoveNext()) yield return null;
        }
        finally
        {
            maturity.OnDelta -= increments.Add;
        }
        float expected = before;
        foreach (float delta in increments)
        {
            Require(delta == step && delta > 0, $"Unexpected maturity delta {delta:R} vs {step:R}");
            expected += delta;
        }
        Log($"Nature growth frames={frames} ticks={increments.Count} elapsed={Time - start:R} " +
            $"step={step:R} before={before:R} after={maturity.value:R}");
        Require(Math.Abs(increments.Count - frames) <= 1 && Math.Abs(increments.Count * 0.2 - (Time - start)) < 0.201 &&
            maturity.value == expected, "Unexpected maturity updates");
    }

    private static IEnumerator CreateSite(WorldContainer world)
    {
        var open = FreezeProbe.Change(world, false);
        while (open.MoveNext()) yield return null;
        int guard = ClusterManager.Instance.AddSaveBlocker("T07 native plants and geysers");
        try
        {
            Chamber(world, PlantX, 3, true);
            Chamber(world, VentX, 6, false);
            var wait = ReclaimProbe.WaitForReadback();
            while (wait.MoveNext()) yield return null;
            var plant = Spawn(world, Plant, PlantX).GetComponent<Growing>();
            var vent = Spawn(world, Vent, VentX).GetComponent<Geyser>();
            wait = ReclaimProbe.WaitForReadback();
            while (wait.MoveNext()) yield return null;
            vent.GetComponent<UserNameable>().SetName("远征泉 A");
            plant.GetComponent<Prioritizable>().SetMasterPriority(new PrioritySetting(PriorityScreen.PriorityClass.basic, 6));
            vent.GetComponent<Prioritizable>().SetMasterPriority(new PrioritySetting(PriorityScreen.PriorityClass.basic, 8));
            plant.GetComponent<HarvestDesignatable>().SetHarvestWhenReady(true);
            plant.OverrideMaturityLevel(0.25f);
            var config = vent.configuration;
            Log($"Nature preset on={config.GetOnDuration():R} off={config.GetOffDuration():R}");
            Require(config.GetOffDuration() > 20 && config.GetOnDuration() > 30, "Insufficient geyser window");
            vent.AlterTime((float)(config.GetIterationLength() - 20 - Time), true);
            var advance = Grow(world, 50);
            while (advance.MoveNext()) yield return null;
            Inspect(plant.gameObject);
            Inspect(vent.gameObject);
            Require(vent.smi.IsInsideState(vent.smi.sm.pre_erupt) && plant.PercentGrown() > 0.25f && Math.Abs(vent.RemainingNonEruptTime() - 10f) < 0.5f &&
                !vent.GetComponent<ElementEmitter>().IsSimActive && Water(world) == 0f, "Growth or pre-eruption clock stalled");
        }
        finally
        {
            ClusterManager.Instance.RemoveSaveBlocker(guard);
        }
        Reject(world);
    }

    private static int outputCell = Grid.InvalidCell;
    private static readonly List<(int handle, SimHashes element, float interval, float mass, float temperature)> Messages = new();

    [HarmonyPrefix, HarmonyPatch(typeof(SimMessages), nameof(SimMessages.ModifyElementEmitter))]
    private static void ObserveOutput(int sim_handle, int game_cell, SimHashes element, float emit_interval,
        float emit_mass, float emit_temperature)
    {
        if (game_cell == outputCell && emit_mass > 0f)
            Messages.Add((sim_handle, element, emit_interval, emit_mass, emit_temperature));
    }

    private static IEnumerator Advance(WorldContainer world)
    {
        var plant = Crop(world);
        var maturity = plant.gameObject.GetAmounts().Get(Db.Get().Amounts.Maturity);
        var vent = Spring(world);
        float before = maturity.value;
        double age = vent.GetCurrentLifeTimeAsDouble();
        double start = Time;
        double due = start + vent.RemainingNonEruptTime();
        double eruption = 0;
        int eruptions = 0;
        int subscription = vent.Subscribe((int)GameHashes.GeyserEruption, value =>
        {
            if (!(bool)value) return;
            eruptions++;
            eruption = Time;
        });
        Messages.Clear();
        outputCell = Grid.CellAbove(Grid.PosToCell(vent));
        try
        {
            var run = Grow(world, 150);
            while (run.MoveNext()) yield return null;
        }
        finally
        {
            outputCell = Grid.InvalidCell;
            vent.Unsubscribe(subscription);
        }
        DescribeNature(world);
        float mass = Water(world);
        float packets = mass / vent.configuration.GetEmitRate();
        Log($"Nature advance growth={before:R}->{maturity.value:R} due={due:R} at={eruption:R} eruptions={eruptions} " +
            $"messages={Messages.Count} packets={packets:R} water={mass:R}");
        Require(vent.GetCurrentLifeTimeAsDouble() - age == Time - start &&
            vent.GetComponent<ElementEmitter>().IsSimActive && eruptions == 1 && Math.Abs(eruption - due) < 0.5 && Messages.Count == 1,
            "Growth or eruption did not resume exactly once");
        var message = Messages.Single();
        Require(Sim.IsValidHandle(message.handle) && message.element == SimHashes.Water && message.interval == 1f &&
            message.mass == vent.configuration.GetEmitRate() && message.temperature == vent.configuration.GetTemperature() &&
            Math.Abs(mass - 19 * message.mass) < 0.001f, "Unexpected emission command or output");
    }

    internal static IEnumerator Run(string folder, string mode)
    {
        WorldContainer world;
        if (mode == "Nature")
        {
            world = FreezeProbe.LoadFrozen(folder, "source-expected.json");
            var prepare = CreateSite(world);
            while (prepare.MoveNext()) yield return null;
            string expected = DescribeNature(world);
            File.WriteAllText(Path.Combine(folder, "expected.json"), expected);
            TestPaths.SaveManual();
            for (int frame = 0; frame < 15; frame++) yield return null;
            string path = Path.Combine(folder, "manual.sav");
            Require(SaveLoader.GetActiveSaveFilePath() == path && expected == DescribeNature(world), "Nature changed during save");
            SaveTrial.CheckHeader(path, false);
        }
        else
        {
            string input = Path.Combine(folder, "input.sav");
            Require(SpeedControlScreen.Instance.IsPaused && SaveLoader.GetActiveSaveFilePath() == input, "Wrong nature input");
            SaveTrial.CheckHeader(input, false);
            WriteProbe.CheckMigration(folder);
            world = ClusterManager.Instance.GetWorld(9);
            Inspect(Crop(world).gameObject);
            Inspect(Spring(world).gameObject);
            string actual = DescribeNature(world);
            File.WriteAllText(Path.Combine(folder, "actual.json"), actual);
            Require(SaveTrial.ReadCheckpoint(Path.Combine(folder, "expected.json")) == actual, "Nature changed on reload");
            Reject(world);
        }
        if (mode == "NatureCopy")
        {
            var transfer = NatureCopyProbe.Run(world);
            while (transfer.MoveNext()) yield return null;
        }
        var advance = Advance(world);
        while (advance.MoveNext()) yield return null;
        if (mode == "NatureCopy") NatureCopyProbe.RejectEruption(world);
        WriteProbe.CheckSaving(0);
        Log($"T07 {mode} verified");
    }
}
