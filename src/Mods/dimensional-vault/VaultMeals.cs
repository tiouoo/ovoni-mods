using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Ovoni.Mods.DimensionalVault
{
    // Eating bypasses FetchChore. Let the native sensor rank a reachable meal without
    // putting thousands of portions in every sweeper's search area.
    [HarmonyPatch(typeof(FetchManager), nameof(FetchManager.FindEdibleFetchTarget),
        typeof(Storage), typeof(HashSet<Tag>), typeof(Tag[]))]
    internal static class VaultMealSearch
    {
        private static void Postfix(Storage destination, HashSet<Tag> exclude_tags, Tag[] required_tags,
            ref Pickupable __result)
        {
            if (VaultInventory.Live == null || !ReferenceEquals(required_tags, ClosestEdibleSensor.requiredSearchTags) ||
                !destination.TryGetComponent<ChoreConsumer>(out var consumer) || consumer.consumerState == null) return;
            __result = VaultInventory.Live.FindMeal(consumer.consumerState, exclude_tags, __result);
        }
    }

    public sealed partial class VaultInventory
    {
        private static readonly AccessTools.FieldRef<ClosestEdibleSensor, Edible> SelectedMeal =
            AccessTools.FieldRefAccess<ClosestEdibleSensor, Edible>("edible");

        private readonly Dictionary<(VaultNetwork Network, Tag Key), List<Pickupable>> meals = new();
        private readonly Dictionary<GameObject, List<Pickupable>> mealGroups = new();

        private void IndexMeal(GameObject go)
        {
            var item = go.GetComponent<Pickupable>();
            foreach (var network in Networks)
            {
                if (!network.Owns(go)) continue;
                var key = (network, VaultGerms.Key(item));
                if (!meals.TryGetValue(key, out var list)) meals.Add(key, list = new List<Pickupable>());
                list.Add(item);
                mealGroups[go] = list;
                break;
            }
        }

        private void RemoveMeal(GameObject go)
        {
            if (!mealGroups.TryGetValue(go, out var group)) return;
            group.Remove(go.GetComponent<Pickupable>());
            mealGroups.Remove(go);
        }

        private VaultSolidPort MealPort(VaultNetwork network, Tag key, Pickupable item, out int cost)
        {
            foreach (var entry in reachable)
            {
                if (entry.Port.Network != network) continue;
                float room = entry.Port.Room(key);
                if (room <= 0 || (room < item.TotalAmount && item.OnTake == null)) continue;
                cost = entry.Cost;
                return entry.Port;
            }
            cost = 0;
            return null;
        }

        internal Pickupable FindMeal(ChoreConsumerState state, HashSet<Tag> excluded, Pickupable best)
        {
            if (mealGroups.Count == 0) return best;
            int score = int.MaxValue;
            if (best != null)
            {
                if (best.HasTag(GameTags.Dehydrated) || !state.consumer.GetNavigationCost(best, out int cost)) return best;
                score = cost + (5 - best.GetComponent<Edible>().GetQuality()) * 50;
            }
            BeginSearch();
            FindPorts(state);
            if (reachable.Count == 0) return best;
            foreach (var pair in meals)
            {
                if (pair.Value.Count == 0 || excluded.Contains(VaultGerms.Split(pair.Key.Key).Tag)) continue;
                foreach (var item in pair.Value)
                {
                    if (item == null || item.storage != Stock || item.ReservedAmount > 0 ||
                        item.HasTag(GameTags.MarkedForMove) || item.HasTag(GameTags.Dehydrated) ||
                        !FetchManager.IsFetchablePickup_Exclude(item.KPrefabID, Stock, item.UnreservedFetchAmount,
                            excluded, ClosestEdibleSensor.requiredSearchTags, state.storage)) continue;
                    if (MealPort(pair.Key.Network, pair.Key.Key, item, out int cost) == null) break;
                    int rank = cost + (5 - item.GetComponent<Edible>().GetQuality()) * 50;
                    if (rank < score)
                    {
                        best = item;
                        score = rank;
                    }
                    break;
                }
            }
            return best;
        }

        internal bool ServeMeal(ChoreConsumerState state)
        {
            var sensor = state.consumer.GetComponent<Sensors>().GetSensor<ClosestEdibleSensor>();
            var food = sensor.GetEdible();
            if (food == null) return false;
            var item = food.GetComponent<Pickupable>();
            if (item.storage != Stock) return true;
            if (item.ReservedAmount > 0 || state.consumableConsumer.forbiddenTagSet.Contains(item.PrefabID())) return false;
            BeginSearch();
            FindPorts(state);
            var key = VaultGerms.Key(item);
            foreach (var network in Networks)
            {
                if (!network.Owns(item.gameObject)) continue;
                var port = MealPort(network, key, item, out _);
                if (port == null) return false;
                var calories = Db.Get().Amounts.Calories.Lookup(state.consumer);
                float need = (calories.GetMax() - calories.value) / food.FoodInfo.CaloriesPerUnit;
                float units = item.OnTake == null ? item.TotalAmount : Mathf.Min(need, item.TotalAmount);
                var portion = port.Stage(item, Mathf.Min(port.Room(key), units));
                if (portion == null) return false;
                SelectedMeal(sensor) = portion.GetComponent<Edible>();
                return true;
            }
            return false;
        }
    }
}
