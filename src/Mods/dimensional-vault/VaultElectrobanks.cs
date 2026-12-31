using System.Collections.Generic;
using HarmonyLib;

namespace Ovoni.Mods.DimensionalVault
{
    // Bionic duplicants use a personal sensor, not a FetchChore, to find a charged bank.
    [HarmonyPatch(typeof(ClosestPickupableSensor<Electrobank>), nameof(ClosestElectrobankSensor.FindClosestPickupable))]
    internal static class VaultElectrobankSearch
    {
        private static void Postfix(Storage destination, HashSet<Tag> exclude_tags, ref int cost,
            Tag categoryTag, Tag[] otherRequiredTags, ref Pickupable __result)
        {
            if (categoryTag != GameTags.ChargedPortableBattery || VaultInventory.Live == null ||
                !destination.TryGetComponent<ChoreConsumer>(out var consumer) || consumer.consumerState == null) return;
            __result = VaultInventory.Live.FindElectrobank(consumer.consumerState, exclude_tags, otherRequiredTags,
                ref cost, __result);
        }
    }

    public sealed partial class VaultInventory
    {
        private static readonly AccessTools.FieldRef<ClosestPickupableSensor<Electrobank>, Electrobank> SelectedBank =
            AccessTools.FieldRefAccess<ClosestPickupableSensor<Electrobank>, Electrobank>("item");

        private bool CanReload(Pickupable item, HashSet<Tag> excluded, Tag[] required) =>
            item != null && item.storage == Stock && item.ReservedAmount <= 0 && item.TotalAmount >= 1 &&
            (item.TotalAmount == 1 || item.OnTake != null) && !item.HasTag(GameTags.MarkedForMove) &&
            !item.HasTag(GameTags.Creatures.ReservedByCreature) && item.HasTag(GameTags.ChargedPortableBattery) &&
            !GameTags.BionicIncompatibleBatteries.Contains(item.PrefabID()) && !excluded.Contains(item.PrefabID()) &&
            (required == null || item.KPrefabID.HasAllTags(required)) &&
            item.TryGetComponent<Electrobank>(out var bank) && bank.Charge > 0;

        private VaultSolidPort BankPort(Pickupable item, out int cost)
        {
            var key = VaultGerms.Key(item);
            foreach (var entry in reachable)
                if (entry.Port.Network.Owns(item.gameObject) && entry.Port.Room(key) >= 1)
                {
                    cost = entry.Cost;
                    return entry.Port;
                }
            cost = int.MaxValue;
            return null;
        }

        internal Pickupable FindElectrobank(ChoreConsumerState state, HashSet<Tag> excluded, Tag[] required,
            ref int cost, Pickupable best)
        {
            BeginSearch();
            foreach (var id in Category(GameTags.ChargedPortableBattery))
            {
                foreach (var go in Stacks(id))
                {
                    if (go == null) continue;
                    var item = go.GetComponent<Pickupable>();
                    if (!CanReload(item, excluded, required)) continue;
                    FindPorts(state);
                    if (reachable.Count == 0 || reachable[0].Cost >= cost) return best;
                    if (BankPort(item, out int distance) == null || distance >= cost) continue;
                    best = item;
                    cost = distance;
                }
            }
            return best;
        }

        internal bool SupplyElectrobank(ChoreConsumerState state)
        {
            var sensor = state.consumer.GetComponent<Sensors>().GetSensor<ClosestElectrobankSensor>();
            var bank = sensor.GetItem();
            if (bank == null) return false;
            var item = bank.GetComponent<Pickupable>();
            if (item.storage != Stock) return true;
            if (!CanReload(item, sensor.GetForbbidenTags(), null)) return false;
            BeginSearch();
            FindPorts(state);
            var port = BankPort(item, out _);
            if (port == null) return false;
            var portion = port.Stage(item, 1);
            if (portion == null) return false;
            SelectedBank(sensor) = portion.GetComponent<Electrobank>();
            return true;
        }
    }
}
