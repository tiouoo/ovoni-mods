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

        internal Pickupable StageFluid(FetchChore chore, Element element, FluidBatch batch, float carry)
        {
            Tag key = VaultGerms.Key(element.tag, batch.Strain);
            float amount = Math.Min(chore.originalAmount, Math.Max(1f, carry));
            float mass = Math.Min(batch.FlowMass(), Math.Min(Room(key), amount));
            if (mass < PICKUPABLETUNING.MINIMUM_PICKABLE_AMOUNT || !batch.TryDisease(out byte disease))
                return null;

            // One native container per winning job. Never top up another carrier's reservation.
            int germs = batch.PacketGerms(mass);
            float temperature = (float)batch.Temperature;
            var position = transform.GetPosition();
            var chunk = Kind == VaultKind.Liquid
                ? LiquidSourceManager.Instance.CreateChunk(element.id, mass, temperature, disease, germs, position)
                : GasSourceManager.Instance.CreateChunk(element.id, mass, temperature, disease, germs, position);
            if (chunk == null) return null;
            var item = chunk.GetComponent<Pickupable>();
            item.KPrefabID.AddTag(VaultStorage.Offered);
            Store.Store(chunk.gameObject, hide_popups: true, do_disease_transfer: false);
            if (!FetchManager.IsFetchablePickup(item, chore, chore.destination))
            {
                Store.ConsumeIgnoringDisease(chunk.gameObject);
                return null;
            }
            inventory.GetStock(element.id).Withdraw(batch, mass, germs);
            RecordOffer(key, mass);
            return item;
        }
    }

    // Losing jobs must never create bottles or debit stock.
    internal sealed class FluidRequest
    {
        private readonly VaultSolidPort port;
        private readonly Element element;
        private readonly FluidBatch batch;

        internal FluidRequest(VaultSolidPort port, Element element, FluidBatch batch)
        {
            this.port = port;
            this.element = element;
            this.batch = batch;
        }

        internal Pickupable Dispatch(FetchChore chore, ChoreConsumerState state)
        {
            float carry = Db.Get().Attributes.CarryAmount.Lookup(state.consumer).GetTotalValue();
            return port.StageFluid(chore, element, batch, carry);
        }
    }

    public sealed partial class VaultInventory
    {
        private bool FindFluid(Element element, FetchChore chore, ChoreConsumerState state,
            ref object best, ref int bestCost)
        {
            if (chore.originalAmount < PICKUPABLETUNING.MINIMUM_PICKABLE_AMOUNT) return false;
            var prefab = Assets.TryGetPrefab(element.tag);
            if (prefab == null || !prefab.TryGetComponent<KPrefabID>(out var id) ||
                (chore.criteria == FetchChore.MatchCriteria.MatchTags && !id.HasTag(chore.tagsFirst)) ||
                (chore.requiredTag.IsValid && !id.HasTag(chore.requiredTag)) || id.HasAnyTags(chore.forbiddenTags) ||
                !prefab.TryGetComponent<Pickupable>(out var pickup) || !pickup.isChoreAllowedToPickup(chore.choreType))
                return false;

            FindPorts(state);
            var kind = element.IsLiquid ? VaultKind.Liquid : VaultKind.Gas;
            foreach (var (port, distance) in reachable)
            {
                if (distance >= bestCost) break;
                if (port.Kind != kind || port.Store == chore.destination ||
                    (chore.destination.storageNetworkID != -1 && chore.destination.storageNetworkID == port.Store.storageNetworkID) ||
                    !port.Network.stocks.TryGetValue((int)element.id, out var stock)) continue;
                foreach (var batch in stock.Batches)
                {
                    if (batch.FlowMass() < PICKUPABLETUNING.MINIMUM_PICKABLE_AMOUNT || !batch.TryDisease(out _) ||
                        port.Room(VaultGerms.Key(element.tag, batch.Strain)) < PICKUPABLETUNING.MINIMUM_PICKABLE_AMOUNT)
                        continue;
                    best = new FluidRequest(port, element, batch);
                    bestCost = distance;
                    return bestCost == reachable[0].Cost;
                }
            }
            return false;
        }
    }
}
