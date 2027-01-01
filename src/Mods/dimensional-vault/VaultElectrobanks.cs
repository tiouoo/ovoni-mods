using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace Ovoni.Mods.DimensionalVault
{
    // Personal supplies use two specializations of the same native sensor.
    [HarmonyPatch]
    internal static class VaultBionicSearch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            const string method = nameof(ClosestElectrobankSensor.FindClosestPickupable);
            yield return AccessTools.Method(typeof(ClosestPickupableSensor<Electrobank>), method);
            yield return AccessTools.Method(typeof(ClosestPickupableSensor<Pickupable>), method);
        }

        private static void Postfix(Storage destination, HashSet<Tag> exclude_tags, ref int cost,
            Tag categoryTag, Tag[] otherRequiredTags, ref Pickupable __result)
        {
            if ((categoryTag != GameTags.ChargedPortableBattery && categoryTag != GameTags.SolidLubricant) ||
                VaultInventory.Live == null ||
                !destination.TryGetComponent<ChoreConsumer>(out var consumer) || consumer.consumerState == null) return;
            __result = VaultInventory.Live.FindBionicItem(consumer.consumerState, categoryTag, exclude_tags,
                otherRequiredTags, ref cost, __result);
        }
    }

    public sealed partial class VaultInventory
    {
        private static readonly AccessTools.FieldRef<ClosestPickupableSensor<Electrobank>, Electrobank> SelectedBank =
            AccessTools.FieldRefAccess<ClosestPickupableSensor<Electrobank>, Electrobank>("item");

        private static readonly AccessTools.FieldRef<ClosestPickupableSensor<Pickupable>, Pickupable> SelectedBalm =
            AccessTools.FieldRefAccess<ClosestPickupableSensor<Pickupable>, Pickupable>("item");

        private bool CanUse(Pickupable item, Tag category, HashSet<Tag> excluded, Tag[] required) =>
            item != null && item.storage == Stock && item.ReservedAmount <= 0 && item.TotalAmount >= 1 &&
            (item.TotalAmount == 1 || item.OnTake != null) && !item.HasTag(GameTags.MarkedForMove) &&
            !item.HasTag(GameTags.Creatures.ReservedByCreature) && item.HasTag(category) &&
            !excluded.Contains(item.PrefabID()) && (required == null || item.KPrefabID.HasAllTags(required)) &&
            (category == GameTags.SolidLubricant ? UseSolidLubricantChore.HasWholeUnreservedStick(item) :
                !GameTags.BionicIncompatibleBatteries.Contains(item.PrefabID()) &&
                item.TryGetComponent<Electrobank>(out var bank) && bank.Charge > 0);

        private VaultSolidPort BionicPort(Pickupable item, out int cost)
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

        internal Pickupable FindBionicItem(ChoreConsumerState state, Tag category, HashSet<Tag> excluded, Tag[] required,
            ref int cost, Pickupable best)
        {
            BeginSearch();
            foreach (var id in Category(category))
            {
                foreach (var go in Stacks(id))
                {
                    if (go == null) continue;
                    var item = go.GetComponent<Pickupable>();
                    if (!CanUse(item, category, excluded, required)) continue;
                    FindPorts(state);
                    if (reachable.Count == 0 || reachable[0].Cost >= cost) return best;
                    if (BionicPort(item, out int distance) == null || distance >= cost) continue;
                    best = item;
                    cost = distance;
                }
            }
            return best;
        }

        internal bool SupplyBionic(ChoreConsumerState state, bool lubricant)
        {
            var sensors = state.consumer.GetComponent<Sensors>();
            if (lubricant)
                return SupplyUnit(state, sensors.GetSensor<ClosestLubricantSensor>(), GameTags.SolidLubricant, SelectedBalm);
            return SupplyUnit(state, sensors.GetSensor<ClosestElectrobankSensor>(), GameTags.ChargedPortableBattery, SelectedBank);
        }

        private bool SupplyUnit<T>(ChoreConsumerState state, ClosestPickupableSensor<T> sensor, Tag category,
            AccessTools.FieldRef<ClosestPickupableSensor<T>, T> selected) where T : UnityEngine.Component
        {
            var source = sensor.GetItem();
            if (source == null) return false;
            var item = source.GetComponent<Pickupable>();
            if (item.storage != Stock) return true;
            if (!CanUse(item, category, sensor.GetForbbidenTags(), null)) return false;
            BeginSearch();
            FindPorts(state);
            var port = BionicPort(item, out _);
            if (port == null) return false;
            var portion = port.Stage(item, 1);
            if (portion == null) return false;
            selected(sensor) = portion.GetComponent<T>();
            return true;
        }
    }
}
