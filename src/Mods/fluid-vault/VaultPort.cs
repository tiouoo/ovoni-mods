using System.Collections.Generic;

namespace Ovoni.Mods.FluidVault
{
    [SkipSaveFileSerialization]
    public sealed class VaultPort : KMonoBehaviour
    {
        private VaultInventory inventory;
        private ConduitFlow flow;
        private Filterable filter;
        private ConduitType type;
        private InletGroup inlets;
        private OutletGroup outlets;
        private Operational operational;
        internal int Cell { get; private set; }
        internal bool Ready => operational.IsOperational;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            inventory = SaveGame.Instance.GetComponent<VaultInventory>();
            Building building = GetComponent<Building>();
            operational = GetComponent<Operational>();
            filter = GetComponent<Filterable>();
            bool output = filter != null;
            type = output ? building.Def.OutputConduitType : building.Def.InputConduitType;
            flow = Conduit.GetFlowManager(type);
            Cell = output ? building.GetUtilityOutputCell() : building.GetUtilityInputCell();
            GetComponent<KBatchedAnimController>().TintColour = output
                ? new UnityEngine.Color32(133, 255, 171, 255) : new UnityEngine.Color32(174, 182, 255, 255);
            if (output)
            {
                filter.onFilterChanged += SelectElement;
                SelectElement(filter.SelectedTag);
            }
            else
            {
                inlets = inventory.Inputs(type);
                inlets.Add(this, flow);
            }
        }

        protected override void OnCleanUp()
        {
            if (filter != null)
                filter.onFilterChanged -= SelectElement;
            outlets?.Remove(this);
            inlets?.Remove(this);
            base.OnCleanUp();
        }

        private void SelectElement(Tag tag)
        {
            outlets?.Remove(this);
            outlets = null;
            Element element = ElementLoader.GetElement(tag);
            if (!Matches(element) || element.disabled)
                return;
            outlets = inventory.GetStock(element.id).Outlets;
            outlets.Add(this, element.id, type, flow);
        }

        private bool Matches(Element element)
        {
            return element != null && (type == ConduitType.Gas ? element.IsGas : element.IsLiquid);
        }

        internal void Receive()
        {
            if (!Ready || !flow.HasConduit(Cell))
                return;
            ConduitFlow.ConduitContents packet = flow.GetContents(Cell);
            if (packet.mass <= 0f)
                return;
            Element element = ElementLoader.FindElementByHash(packet.element);
            if (!Matches(element))
                return;
            string disease = string.Empty;
            if (packet.diseaseCount > 0)
            {
                if (packet.diseaseIdx >= Db.Get().Diseases.resources.Count)
                    return;
                disease = Db.Get().Diseases.resources[packet.diseaseIdx].Id;
            }
            FluidBatch batch = inventory.GetStock(packet.element).GetBatch(disease);
            packet = flow.RemoveElement(Cell, packet.mass);
            if (packet.mass > 0f)
                batch.Deposit(packet.mass, packet.temperature, packet.diseaseCount);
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
        private float packetSize;
        private ConduitFlow flow;

        internal OutletGroup(FluidStock stock)
        {
            this.stock = stock;
        }

        internal void Add(VaultPort port, SimHashes id, ConduitType type, ConduitFlow manager)
        {
            if (ports.Count == 0)
            {
                element = id;
                packetSize = type == ConduitType.Gas ? ConduitFlow.MAX_GAS_MASS : ConduitFlow.MAX_LIQUID_MASS;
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
            if (stock.Mass <= 0)
                return;
            int index = nextPort % ports.Count;
            for (int i = 0; i < ports.Count; i++)
            {
                VaultPort port = ports[index];
                index = (index + 1) % ports.Count;
                if (!port.Ready || !flow.HasConduit(port.Cell) || flow.GetContents(port.Cell).mass > 0f)
                    continue;
                FluidBatch batch = stock.NextBatch(out byte disease);
                if (batch == null)
                    return;
                float requested = batch.PacketMass(packetSize);
                int germs = batch.PacketGerms(requested);
                float accepted = flow.AddElement(port.Cell, element, requested, (float)batch.Temperature, disease, germs);
                if (accepted > 0f)
                {
                    batch.Withdraw(requested, accepted, germs);
                    nextPort = index;
                }
            }
        }
    }
}
