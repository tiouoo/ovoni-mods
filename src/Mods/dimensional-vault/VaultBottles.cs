using System;
using UnityEngine;

namespace Ovoni.Mods.DimensionalVault
{
    public sealed partial class VaultSolidPort
    {
        // Bottles and canisters are native pickupables while staged, and share the
        // conduit batches while in the vault. Never keep both representations.
        private bool DepositFluid(GameObject item)
        {
            var element = item.GetComponent<PrimaryElement>();
            if (element.Mass <= 0 || !Accepts(item.PrefabID()) || element.Element.tag != item.PrefabID())
                return false;
            string disease = element.DiseaseCount > 0 ? VaultInventory.DiseaseName(element) : "";
            if (element.DiseaseCount > 0 && disease.Length == 0)
                return false;
            inventory.GetStock(element.ElementID).GetBatch(disease)
                .Deposit(element.Mass, element.Temperature, element.DiseaseCount);
            Store.ConsumeIgnoringDisease(item);
            return true;
        }

        internal void OfferFluid(Element element, FluidStock stock, float share)
        {
            var batch = stock.NextBatch(out byte disease);
            if (batch == null)
                return;
            var current = Store.FindPrimaryElement(element.id);
            if (current != null && current.DiseaseCount > 0 && current.DiseaseIdx != disease)
                return;

            // Cap a single pickup stack, not the order. Refill it as duplicants take supplies.
            float present = current == null ? 0 : current.Mass;
            float mass = batch.PacketMass(Math.Min(share, 20000f - present));
            if (mass < PICKUPABLETUNING.MINIMUM_PICKABLE_AMOUNT)
                return;
            // Only debit an increment representable by the existing float stack.
            float total = present + mass;
            if ((double)total - present > mass)
                total = (float)(total * (1.0 - 1.0 / 16777216));
            float added = total - present;
            if (added <= 0 || added > mass)
                return;
            int germs = batch.PacketGerms(added);
            float temperature = (float)batch.Temperature;
            var bottle = Kind == VaultKind.Liquid
                ? Store.AddLiquid(element.id, added, temperature, disease, germs, keep_zero_mass: false, do_disease_transfer: false)
                : Store.AddGasChunk(element.id, added, temperature, disease, germs, keep_zero_mass: false, do_disease_transfer: false);
            if (bottle == null)
                return;
            bottle.GetComponent<KPrefabID>().AddTag(VaultStorage.Offered);
            batch.Withdraw(added, added, germs);
            RecordOffer(element.tag, added);
        }
    }

    public sealed partial class VaultInventory
    {
        internal bool RedistributeFluids;

        private void DistributeFluids()
        {
            bool active = false;
            foreach (var port in Ports)
            {
                if (!port.Output || port.Kind == VaultKind.Solid)
                    continue;
                if (RedistributeFluids)
                    port.ReturnItems(!port.Ready);
                else
                    port.Account();
                active |= port.Ready;
            }
            RedistributeFluids = false;
            if (!active)
                return;

            foreach (var pair in stocks)
            {
                var stock = pair.Value;
                if (stock.Mass < PICKUPABLETUNING.MINIMUM_PICKABLE_AMOUNT)
                    continue;
                var element = ElementLoader.FindElementByHash((SimHashes)pair.Key);
                if (element == null || element.disabled)
                    continue;
                candidates.Clear();
                foreach (var port in Ports)
                    if (port.Kind != VaultKind.Solid && port.Room(element.tag) > 0)
                        candidates.Add(port);
                if (candidates.Count > 1)
                    candidates.Sort((a, b) => a.Room(element.tag).CompareTo(b.Room(element.tag)));
                int remaining = candidates.Count;
                foreach (var port in candidates)
                {
                    float share = Math.Max(PICKUPABLETUNING.MINIMUM_PICKABLE_AMOUNT, (float)(stock.Mass / remaining--));
                    port.OfferFluid(element, stock, Math.Min(port.Room(element.tag), share));
                }
            }
        }

        // A waiting pipe can still use the last bottle, unless a duplicant reserved it.
        internal void ReclaimFluid(SimHashes id)
        {
            foreach (var port in Ports)
            {
                if (!port.Output || port.Kind == VaultKind.Solid)
                    continue;
                var bottle = port.Store.FindPrimaryElement(id);
                if (bottle == null || bottle.GetComponent<Pickupable>().ReservedAmount > 0)
                    continue;
                port.ReturnItems(false, bottle.Element.tag);
                return;
            }
        }
    }
}
