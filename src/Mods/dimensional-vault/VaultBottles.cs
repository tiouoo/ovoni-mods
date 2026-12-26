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
            string disease = VaultGerms.Of(element);
            if (element.DiseaseCount > 0 && element.DiseaseIdx >= Db.Get().Diseases.Count)
                return false;
            inventory.GetStock(element.ElementID).GetBatch(disease)
                .Deposit(element.Mass, element.Temperature, element.DiseaseCount);
            Store.ConsumeIgnoringDisease(item);
            return true;
        }

        internal void OfferFluid(Element element, FluidBatch batch, float share)
        {
            string strain = batch.Strain;
            byte disease = strain.Length == 0 ? byte.MaxValue : Db.Get().Diseases.GetIndex(new HashedString(strain));
            if (strain.Length != 0 && disease == byte.MaxValue)
                return;
            // Storage.AddLiquid/AddGasChunk always top up the first matching element,
            // even when that bottle is clean or carries another strain.
            PrimaryElement current = null;
            foreach (var item in Store.items)
            {
                if (item == null || item.PrefabID() != element.tag)
                    continue;
                var candidate = item.GetComponent<PrimaryElement>();
                if (VaultGerms.Of(candidate) == strain)
                {
                    current = candidate;
                    break;
                }
            }

            // Cap a single pickup stack, not the order. Refill it as duplicants take supplies.
            float present = current == null ? 0 : current.Mass;
            float mass = Math.Min(batch.FlowMass(), Math.Min(share, 20000f - present));
            if (Link.TargetKelvin != 0)
                mass = Math.Min(mass, Kind == VaultKind.Liquid ? 10f : 1f);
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
            if (!inventory.PlanHeat(Link, element, batch.Temperature, added, batch))
                return;
            float temperature = Link.TargetKelvin == 0 ? (float)batch.Temperature : Link.TargetKelvin;
            if (current == null || current.DiseaseCount > int.MaxValue - germs)
            {
                var position = transform.GetPosition();
                var chunk = Kind == VaultKind.Liquid
                    ? LiquidSourceManager.Instance.CreateChunk(element.id, added, temperature, disease, germs, position)
                    : GasSourceManager.Instance.CreateChunk(element.id, added, temperature, disease, germs, position);
                if (chunk == null)
                    return;
                Store.Store(chunk.gameObject, hide_popups: true, do_disease_transfer: false);
                chunk.GetComponent<KPrefabID>().AddTag(VaultStorage.Offered);
            }
            else
            {
                float final = Link.TargetKelvin != 0 ? temperature : GameUtil.GetFinalTemperature(current.Temperature, present, temperature, added);
                current.SetMassTemperature(total, final);
                current.AddDisease(disease, germs, nameof(VaultSolidPort));
                Store.Trigger((int)GameHashes.OnStorageChange, current.gameObject);
                Store.OnStorageChange?.Invoke(current.gameObject);
            }
            inventory.ApplyHeat();
            batch.Withdraw(added, germs);
            RecordOffer(VaultGerms.Key(element.tag, strain), added);
        }
    }

    internal sealed partial class VaultNetwork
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
                foreach (var batch in stock.Batches)
                {
                    if (batch.Mass < PICKUPABLETUNING.MINIMUM_PICKABLE_AMOUNT)
                        continue;
                    Tag key = VaultGerms.Key(element.tag, batch.Strain);
                    candidates.Clear();
                    foreach (var port in Ports)
                        if (port.Kind != VaultKind.Solid && port.Room(key) > 0)
                            candidates.Add(port);
                    if (candidates.Count > 1)
                        candidates.Sort((a, b) => a.Room(key).CompareTo(b.Room(key)));
                    int remaining = candidates.Count;
                    foreach (var port in candidates)
                    {
                        if (batch.Mass <= 0 || VaultGerms.Key(element.tag, batch.Strain) != key)
                            break;
                        float share = Math.Max(PICKUPABLETUNING.MINIMUM_PICKABLE_AMOUNT, (float)(batch.Mass / remaining--));
                        port.OfferFluid(element, batch, Math.Min(port.Room(key), share));
                    }
                }
            }
        }
    }
}
