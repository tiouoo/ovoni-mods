using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace Ovoni.Mods.DimensionalVault
{
    // Both HUD meters enumerate local objects instead of asking WorldInventory for amounts.
    [HarmonyPatch]
    internal static class VaultConsumables
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            var parameters = new[] { typeof(Dictionary<string, float>), typeof(float).MakeByRefType(),
                typeof(WorldInventory), typeof(bool) };
            yield return AccessTools.Method(typeof(WorldResourceAmountTracker<RationTracker>), "CountAmount", parameters);
            yield return AccessTools.Method(typeof(WorldResourceAmountTracker<ElectrobankTracker>), "CountAmount", parameters);
        }

        private static void Postfix(object __instance, Dictionary<string, float> unitCountByID, ref float totalUnitsFound,
            WorldInventory inventory, ref float __result)
        {
            if (VaultInventory.Live == null || !Game.IsOnMainThread()) return;
            if (__instance is RationTracker)
                __result += VaultInventory.Live.CountFood(inventory.WorldContainer, null, unitCountByID, ref totalUnitsFound);
            else if (__instance is ElectrobankTracker)
                __result += VaultInventory.Live.CountBanks(inventory.WorldContainer, unitCountByID, ref totalUnitsFound);
        }

        [HarmonyPatch(typeof(RationTracker), nameof(RationTracker.CountAmountForItemWithID))]
        internal static class FoodById
        {
            private static void Postfix(string ID, WorldInventory inventory, ref float __result)
            {
                if (VaultInventory.Live == null || !Game.IsOnMainThread()) return;
                float units = 0;
                __result += VaultInventory.Live.CountFood(inventory.WorldContainer, ID, null, ref units);
            }
        }
    }

    public sealed partial class VaultInventory
    {
        private static void AddUnits(Dictionary<string, float> counts, string id, float units, ref float total)
        {
            total += units;
            if (counts == null) return;
            counts.TryGetValue(id, out float previous);
            counts[id] = previous + units;
        }

        internal float CountFood(WorldContainer world, string foodID, Dictionary<string, float> counts, ref float total)
        {
            float calories = 0;
            if (mealGroups.Count == 0) return 0;
            foreach (var id in Category(GameTags.Edible))
            {
                var group = Stacks(id);
                if (group.Count == 0 || group[0] == null || !group[0].TryGetComponent<Edible>(out var food) ||
                    (foodID != null && food.FoodID != foodID)) continue;
                float units = SharedAmount(world, id, false);
                if (units <= 0) continue;
                calories += units * food.FoodInfo.CaloriesPerUnit;
                AddUnits(counts, food.FoodID, units, ref total);
            }
            return calories;
        }

        internal float CountBanks(WorldContainer world, Dictionary<string, float> counts, ref float total)
        {
            float joules = 0;
            foreach (var id in Category(GameTags.ChargedPortableBattery))
            {
                if (GameTags.BionicIncompatibleBatteries.Contains(id) || Stacks(id).Count == 0) continue;
                // Charge can differ even for banks of the same type in different networks.
                countedQuotas.Clear();
                foreach (var go in Stacks(id))
                {
                    if (go == null || !go.TryGetComponent<Electrobank>(out var bank) || bank.Charge <= 0) continue;
                    var item = go.GetComponent<Pickupable>();
                    if (item.ReservedAmount > 0 || item.HasTag(GameTags.MarkedForMove)) continue;
                    float units = VisibleUnits(OwnerOf(go), VaultGerms.Key(item), id, item.TotalAmount, world.id, false);
                    if (units < 1) continue;
                    joules += units * bank.Charge;
                    AddUnits(counts, bank.ID, units, ref total);
                }
            }
            return joules;
        }
    }
}
