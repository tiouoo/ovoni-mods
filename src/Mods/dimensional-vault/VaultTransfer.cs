using System;
using System.Collections.Generic;

namespace Ovoni.Mods.DimensionalVault
{
    internal sealed partial class VaultNetwork
    {
        internal static bool CanTransfer(Pickupable item) => item != null && item.ReservedAmount <= 0 &&
            !item.HasTag(GameTags.Assigned) && !item.HasTag(GameTags.MarkedForMove) &&
            !item.HasTag(GameTags.Creatures.ReservedByCreature);
    }

    public sealed partial class VaultInventory
    {
        // A transfer runs on the simulation thread. Validate the complete order before
        // splitting any stack, and finish all native splits before changing ownership.
        internal bool Transfer(VaultNetwork source, VaultNetwork target, Dictionary<VaultEntry, double> requests)
        {
            if (source == null || target == null || source == target || requests.Count == 0 ||
                Resolve(source.Id) != source || Resolve(target.Id) != target) return false;
            var current = new HashSet<VaultEntry>(source.GetEntries(true));
            var whole = new List<Pickupable>();
            var splits = new List<(Pickupable Item, float Mass)>();
            var fluids = new List<(SimHashes Element, FluidStock Stock, FluidBatch Batch, double Mass, long Germs)>();
            double energy = 0, particles = 0;
            foreach (var pair in requests)
            {
                var entry = pair.Key;
                double units = pair.Value;
                if (!current.Contains(entry) || !(units > 0 && units <= entry.Available)) return false;
                switch (entry.Kind)
                {
                    case VaultKind.Energy:
                        energy = units;
                        break;
                    case VaultKind.Radbolts:
                        particles = units;
                        break;
                    case VaultKind.Solid:
                        if (!PlanSolid(source, entry, units, whole, splits)) return false;
                        break;
                    default:
                        var id = ElementLoader.GetElement(entry.Tag).id;
                        var stock = source.GetStock(id);
                        var batch = stock.GetBatch(entry.Disease);
                        if (batch.Mass < units || batch.Mass - units == batch.Mass) return false;
                        long germs = batch.Germs;
                        if (units < batch.Mass && germs > 0)
                            germs = Math.Min(germs, Math.Max(1L, (long)Math.Round(germs * (units / batch.Mass))));
                        var other = target.GetStock(id).GetBatch(entry.Disease);
                        if (other.Germs > long.MaxValue - germs || other.Mass + units == other.Mass) return false;
                        fluids.Add((id, stock, batch, units, germs));
                        break;
                }
            }
            if (energy > 0 && (source.Joules - energy == source.Joules || target.Joules + energy == target.Joules)) return false;
            if (particles > 0 && (source.Radbolts - particles == source.Radbolts || target.Radbolts + particles == target.Radbolts)) return false;
            if (!MoveSolids(source, target, whole, splits)) return false;
            foreach (var item in fluids)
            {
                var batch = item.Batch;
                var other = target.GetStock(item.Element).GetBatch(batch.Disease);
                other.AddMass(item.Mass, batch.Temperature);
                other.Germs += item.Germs;
                batch.Mass -= item.Mass;
                batch.Germs -= item.Germs;
            }
            // Moving the last germ can make the remainder clean. Mix it only after
            // transferring the original clean selection at its original temperature.
            foreach (var item in fluids) item.Stock.MergeCleanRemainder(item.Batch);
            source.Joules -= energy;
            target.Joules += energy;
            source.Radbolts -= particles;
            target.Radbolts += particles;
            source.GetEntries(true);
            target.GetEntries(true);
            source.Sim200ms(0);
            target.Sim200ms(0);
            return true;
        }

        private bool PlanSolid(VaultNetwork source, VaultEntry entry, double units, List<Pickupable> whole,
            List<(Pickupable Item, float Mass)> splits)
        {
            bool all = units == entry.Available;
            foreach (var go in Stacks(entry.Tag))
            {
                if (go == null || !source.Owns(go)) continue;
                var item = go.GetComponent<Pickupable>();
                if (!VaultNetwork.CanTransfer(item) || item.storage != Stock || VaultGerms.Key(item) != entry.Variant) continue;
                if (all || item.TotalAmount <= units)
                {
                    whole.Add(item);
                    units -= item.TotalAmount;
                    if (!all && units == 0) return true;
                    continue;
                }
                if (item.OnTake == null) continue;
                float perUnit = item.PrimaryElement.MassPerUnit;
                if ((entry.Countable || perUnit != 1) && units != Math.Floor(units)) return false;
                float amount = (float)units;
                if (amount <= 0 || item.TotalAmount - amount == item.TotalAmount) return false;
                if (amount >= item.TotalAmount) whole.Add(item);
                else splits.Add((item, amount * perUnit));
                return true;
            }
            return all && Math.Abs(units) <= entry.Available * 1e-12;
        }

        private bool MoveSolids(VaultNetwork source, VaultNetwork target, List<Pickupable> whole,
            List<(Pickupable Item, float Mass)> splits)
        {
            var pieces = new List<Pickupable>();
            foreach (var split in splits)
            {
                var piece = VaultGerms.Take(split.Item, split.Mass);
                Changed(split.Item.PrefabID());
                if (split.Item.HasTag(GameTags.Edible))
                {
                    RemoveMeal(split.Item.gameObject);
                    IndexMeal(split.Item.gameObject);
                }
                if (piece == null)
                {
                    foreach (var prior in pieces)
                    {
                        source.Mark(prior.gameObject);
                        Stock.Store(prior.gameObject, hide_popups: true, do_disease_transfer: false);
                    }
                    return false;
                }
                pieces.Add(piece);
            }
            // Whole objects stay in the private storage, preserving equipment state,
            // seed mutations, freshness and any components added by other mods.
            foreach (var item in whole)
            {
                source.Release(item);
                target.Mark(item.gameObject);
                if (item.HasTag(GameTags.Edible))
                {
                    RemoveMeal(item.gameObject);
                    IndexMeal(item.gameObject);
                }
                Changed(item.PrefabID());
            }
            foreach (var piece in pieces)
            {
                source.Release(piece);
                target.Mark(piece.gameObject);
                Stock.Store(piece.gameObject, hide_popups: true, do_disease_transfer: false);
            }
            return true;
        }
    }
}
