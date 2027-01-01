using System.Collections.Generic;
using KSerialization;
using HarmonyLib;

namespace Ovoni.Mods.DimensionalVault
{
    // Pipe and rail fittings can share a cell with each other or another building.
    // The game accepts only one physical logic endpoint there. Display the normal
    // input glyph, then sample the shared wire directly on each conduit update.
    [HarmonyPatch(typeof(LogicPorts), nameof(LogicPorts.CreatePhysicalPorts))]
    internal static class VaultPipeLogic
    {
        private static bool Prefix(LogicPorts __instance)
        {
            if (__instance.GetComponent<VaultPort>() == null)
                return true;
            __instance.HackRefreshVisualizers();
            return false;
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed partial class VaultPort : KMonoBehaviour
    {
        // Keep the original inlet save field. Rail outlets also use it for non-element tags.
        [Serialize] private Tag receiveOnly = Tag.Invalid;
        [Serialize] internal string Disease = VaultGerms.Legacy;
        // Keep the first choice in Disease so existing saves retain their exact or wildcard filter.
        [Serialize] private List<string> extraStrains = new();
        private int nextStrain;
        internal int StrainCount => 1 + extraStrains.Count;
        internal bool Output { get; private set; }
        internal VaultKind Kind => type == ConduitType.Solid ? VaultKind.Solid :
            type == ConduitType.Gas ? VaultKind.Gas : VaultKind.Liquid;
        internal Tag Selected
        {
            get => filter != null ? filter.SelectedTag : receiveOnly;
            set
            {
                if (filter != null)
                    filter.SelectedTag = value;
                else
                    receiveOnly = value;
            }
        }

        internal bool IsSelected(Tag tag, string strain) => Selected == tag &&
            (VaultGerms.Matches(Disease, strain) || extraStrains.Contains(strain));

        internal string StrainAt(int index) => index == 0 ? Disease : extraStrains[index - 1];

        internal void SetMaterial(Tag tag, string strain)
        {
            extraStrains.Clear();
            nextStrain = 0;
            Disease = strain;
            Selected = tag;
        }

        internal void ToggleOutput(Tag tag, string strain)
        {
            if (tag != Selected || Disease == VaultGerms.Legacy)
                SetMaterial(tag, strain);
            else if (strain != Disease)
            {
                if (!extraStrains.Remove(strain)) extraStrains.Add(strain);
            }
            else if (extraStrains.Count > 0)
            {
                Disease = extraStrains[0];
                extraStrains.RemoveAt(0);
            }
            else SetMaterial(GameTags.Void, VaultGerms.Legacy);
            nextStrain = 0;
        }

        // Advance independently per outlet, even when several share a stock or some strains run out.
        private string NextStrain()
        {
            string strain = StrainAt(nextStrain);
            nextStrain = (nextStrain + 1) % StrainCount;
            return strain;
        }

        internal FluidBatch FindBatch(FluidStock stock, SimHashes element, out byte disease)
        {
            for (int i = 0; i < StrainCount; i++)
            {
                string strain = NextStrain();
                var batch = stock.NextBatch(strain, out disease);
                if (batch == null && Inventory.ReclaimStock(Kind, element.CreateTag(), strain))
                    batch = stock.NextBatch(strain, out disease);
                if (batch != null) return batch;
            }
            disease = byte.MaxValue;
            return null;
        }

        internal VaultNetwork Inventory { get; private set; }
        private ConduitFlow flow;
        private Filterable filter;
        private Tag boundElement;
        private ConduitType type;
        private InletGroup inlets;
        private OutletGroup outlets;
        private Operational operational;
        internal int Cell { get; private set; }
        internal bool Ready
        {
            get
            {
                var network = Game.Instance.logicCircuitManager.GetNetworkForCell(Cell);
                bool enabled = network == null || network.IsBitActive(0);
                if (operational.GetFlag(LogicOperationalController.LogicOperationalFlag) != enabled)
                    operational.SetFlag(LogicOperationalController.LogicOperationalFlag, enabled);
                return operational.IsOperational;
            }
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            Inventory = GetComponent<VaultLink>().Network;
            Building building = GetComponent<Building>();
            operational = GetComponent<Operational>();
            filter = GetComponent<Filterable>();
            Output = building.Def.OutputConduitType != ConduitType.None;
            type = Output ? building.Def.OutputConduitType : building.Def.InputConduitType;
            Subscribe((int)GameHashes.CopySettings, data =>
            {
                var other = ((UnityEngine.GameObject)data).GetComponent<VaultPort>();
                if (other == null || Output != other.Output || Kind != other.Kind)
                    return;
                if (filter != null) boundElement = other.Selected;
                Disease = other.Disease;
                extraStrains = new List<string>(other.extraStrains);
                nextStrain = 0;
                if (filter == null)
                    receiveOnly = other.receiveOnly;
            });
            Cell = Output ? building.GetUtilityOutputCell() : building.GetUtilityInputCell();
            if (type == ConduitType.Solid)
            {
                rails = Game.Instance.solidConduitFlow;
                rails.AddConduitUpdater(UpdateRail, Output ? ConduitFlowPriority.Dispense : ConduitFlowPriority.Default);
                return;
            }
            flow = Conduit.GetFlowManager(type);
            if (Output)
            {
                boundElement = filter.SelectedTag;
                filter.onFilterChanged += SelectElement;
                SelectElement(filter.SelectedTag);
            }
            else
            {
                inlets = Inventory.Inputs(type);
                inlets.Add(this, flow);
            }
        }

        protected override void OnCleanUp()
        {
            rails?.RemoveConduitUpdater(UpdateRail);
            if (filter != null)
                filter.onFilterChanged -= SelectElement;
            outlets?.Remove(this);
            inlets?.Remove(this);
            base.OnCleanUp();
        }

        internal void Reconnect(VaultNetwork network)
        {
            Inventory = network;
            if (type == ConduitType.Solid)
                return;
            if (Output)
                SelectElement(filter.SelectedTag);
            else
            {
                inlets.Remove(this);
                inlets = network.Inputs(type);
                inlets.Add(this, flow);
            }
        }

        private void SelectElement(Tag tag)
        {
            // The native Filterable can also change outside the vault terminal.
            if (tag != boundElement)
            {
                boundElement = tag;
                extraStrains.Clear();
                nextStrain = 0;
            }
            outlets?.Remove(this);
            outlets = null;
            Element element = ElementLoader.GetElement(tag);
            if (!Matches(element) || element.disabled)
                return;
            outlets = Inventory.GetStock(element.id).Outlets;
            outlets.Add(this, element.id, flow);
        }

        private bool Matches(Element element)
        {
            return element != null && (type == ConduitType.Gas ? element.IsGas : element.IsLiquid);
        }

        internal Tag? IncomingVariant()
        {
            if (type == ConduitType.Solid)
            {
                if (!rails.HasConduit(Cell))
                    return null;
                var item = rails.GetPickupable(rails.GetContents(Cell).pickupableHandle);
                return item == null ? (Tag?)null : VaultGerms.Key(item);
            }
            var packet = flow.GetContents(Cell);
            if (packet.mass <= 0 || !TryGetStrain(packet, out string disease) || disease.Length == 0)
                return null;
            return VaultGerms.Key(packet.element.CreateTag(), disease);
        }

        private static bool TryGetStrain(ConduitFlow.ConduitContents packet, out string disease)
        {
            // A sieve can leave a positive count with the game's no-disease sentinel.
            // Like ConduitFlow.OnDeserialized, discard that stale count, never the water.
            disease = string.Empty;
            if (packet.diseaseCount <= 0 || packet.diseaseIdx == byte.MaxValue)
                return true;
            if (packet.diseaseIdx >= Db.Get().Diseases.resources.Count)
                return false;
            disease = Db.Get().Diseases.resources[packet.diseaseIdx].Id;
            return true;
        }

        internal void Receive()
        {
            if (!Ready || !flow.HasConduit(Cell))
                return;
            ConduitFlow.ConduitContents packet = flow.GetContents(Cell);
            if (packet.mass <= 0f)
                return;
            Element element = ElementLoader.FindElementByHash(packet.element);
            if (!Matches(element) || (receiveOnly.IsValid && receiveOnly != GameTags.Void && element.tag != receiveOnly))
                return;
            if (!TryGetStrain(packet, out string disease) || !VaultGerms.Matches(Disease, disease))
                return;
            packet = flow.RemoveElement(Cell, packet.mass);
            if (packet.mass > 0f)
                Inventory.GetStock(packet.element).GetBatch(disease)
                    .Deposit(packet.mass, packet.temperature, disease.Length == 0 ? 0 : packet.diseaseCount);
        }
    }

    internal sealed class InletGroup
    {
        private readonly List<VaultPort> ports = new List<VaultPort>();
        private ConduitFlow flow;

        internal void Add(VaultPort port, ConduitFlow manager)
        {
            if (ports.Count == 0)
            {
                flow = manager;
                flow.AddConduitUpdater(Receive);
            }
            ports.Add(port);
        }

        internal void Remove(VaultPort port)
        {
            ports.Remove(port);
            if (ports.Count == 0)
            {
                flow.RemoveConduitUpdater(Receive);
                flow = null;
            }
        }

        private void Receive(float dt)
        {
            foreach (VaultPort port in ports)
                port.Receive();
        }
    }

    // A single callback per selected element, regardless of how many outlets compete for it.
    internal sealed class OutletGroup
    {
        private readonly List<VaultPort> ports = new List<VaultPort>();
        private int nextPort;
        private readonly FluidStock stock;
        private SimHashes element;
        private ConduitFlow flow;

        internal OutletGroup(FluidStock stock)
        {
            this.stock = stock;
        }

        internal void Add(VaultPort port, SimHashes id, ConduitFlow manager)
        {
            if (ports.Count == 0)
            {
                element = id;
                flow = manager;
                flow.AddConduitUpdater(Dispense, ConduitFlowPriority.Dispense);
            }
            ports.Add(port);
        }

        internal void Remove(VaultPort port)
        {
            ports.Remove(port);
            if (ports.Count == 0)
            {
                flow.RemoveConduitUpdater(Dispense);
                flow = null;
            }
        }

        private void Dispense(float dt)
        {
            int index = nextPort % ports.Count;
            for (int i = 0; i < ports.Count; i++)
            {
                VaultPort port = ports[index];
                index = (index + 1) % ports.Count;
                if (!port.Ready || !flow.HasConduit(port.Cell) || flow.GetContents(port.Cell).mass > 0f)
                    continue;
                FluidBatch batch = port.FindBatch(stock, element, out byte disease);
                if (batch == null)
                    continue;
                // AddElement applies the capacity of this cell, including high-pressure pipe patches.
                float requested = batch.FlowMass();
                if (requested <= 0f)
                    continue;
                // AddElement truncates fractional germs. Allocate from the actual accepted mass
                // after it has applied this cell's capacity. The destination was empty.
                float accepted = flow.AddElement(port.Cell, element, requested, (float)batch.Temperature, byte.MaxValue, 0);
                if (accepted > 0f)
                {
                    int germs = batch.PacketGerms(accepted);
                    if (germs > 0)
                    {
                        var packet = flow.GetContents(port.Cell);
                        packet.diseaseIdx = disease;
                        packet.diseaseCount = germs;
                        flow.SetContents(port.Cell, packet);
                    }
                    batch.Withdraw(accepted, germs);
                    nextPort = index;
                }
            }
        }
    }
}
