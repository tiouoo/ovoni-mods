using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace Ovoni.Mods.DimensionalVault
{
    public sealed partial class VaultInventory
    {
        // SaveGame owns the real items. Index references only, never copies or serialized balances.
        internal static VaultInventory Live { get; private set; }
        // Inventory queries also run on workers. Only the thread that spawned the
        // save may inspect live stations, regardless of which thread initialized Game.
        private static System.Threading.Thread inventoryThread;
        internal static VaultInventory ForAmounts => System.Threading.Thread.CurrentThread == inventoryThread ? Live : null;
        internal VaultStorage Stock { get; private set; }
        private readonly Dictionary<Tag, List<GameObject>> byId = new();
        private readonly Dictionary<Tag, List<Tag>> categories = new();
        private readonly Dictionary<Tag, Tag> seedTypes = new();
        private static readonly List<GameObject> EmptyStack = new();

        protected override void OnSpawn()
        {
            base.OnSpawn();
            Live = this;
            inventoryThread = System.Threading.Thread.CurrentThread;
            Stock = GetComponent<VaultStorage>();
            // The reserve has no building priority. Compare the actual outlet in Locate.
            Stock.ignoreSourcePriority = true;
            foreach (var go in Stock.items)
                if (go != null) AddStock(go);
            Stock.OnStorageChange += StockChanged;
            Game.Instance.OnSpawnComplete += RecoverLegacyStock;
        }

        private void RecoverLegacyStock()
        {
            // Old saves can have thousands of staged objects. Fold them back into the
            // shared store during loading instead of doing it on the first simulation tick.
            foreach (var network in Networks) network.ReturnIdleItems();
        }

        protected override void OnCleanUp()
        {
            if (Stock != null) Stock.OnStorageChange -= StockChanged;
            if (Game.Instance != null) Game.Instance.OnSpawnComplete -= RecoverLegacyStock;
            if (Live == this)
            {
                Live = null;
                inventoryThread = null;
            }
            base.OnCleanUp();
        }

        internal List<GameObject> Stacks(Tag id) => byId.TryGetValue(id, out var group) ? group : EmptyStack;

        internal List<Tag> Category(Tag tag)
        {
            if (categories.TryGetValue(tag, out var ids)) return ids;
            categories[tag] = ids = new List<Tag>();
            foreach (var prefab in Assets.GetPrefabsWithTag(tag))
                ids.Add(prefab.PrefabID());
            return ids;
        }

        private void AddStock(GameObject go)
        {
            var id = go.PrefabID();
            if (!byId.TryGetValue(id, out var group))
                byId.Add(id, group = new List<GameObject>());
            group.Add(go);
            if (go.HasTag(GameTags.Edible)) IndexMeal(go);
            if (go.TryGetComponent<PlantableSeed>(out _) && go.TryGetComponent<MutantPlant>(out var seed))
                seedTypes[seed.SubSpeciesID] = id;
        }

        private void StockChanged(GameObject go)
        {
            if (go == null) return;
            var group = Stacks(go.PrefabID());
            // Store appends before notifying. When merging, its notification names the consumed object.
            if (Stock.items.Count > 0 && Stock.items[Stock.items.Count - 1] == go)
            {
                if (!group.Contains(go)) AddStock(go);
            }
            else if (group.Contains(go) && !Stock.items.Contains(go))
            {
                group.Remove(go);
                if (go.HasTag(GameTags.Edible)) RemoveMeal(go);
            }
            Changed(go.PrefabID());
        }

        // Only the private store needs this optimization. The original Store still handles the
        // merge, ownership, events and serialization. In particular its items.Add stays untouched.
        internal static List<GameObject> MergeCandidates(List<GameObject> items, GameObject incoming) =>
            Live == null || !ReferenceEquals(items, Live.Stock.items) ? items :
                incoming.HasTag(GameTags.Edible) || incoming.HasTag(GameTags.CookingIngredient)
                    ? EmptyStack : Live.Stacks(incoming.PrefabID());
    }

    [HarmonyPatch(typeof(Storage), nameof(Storage.Store))]
    internal static class VaultMergeIndex
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> code)
        {
            var items = AccessTools.Field(typeof(Storage), nameof(Storage.items));
            var iterate = AccessTools.Method(typeof(List<GameObject>), nameof(List<GameObject>.GetEnumerator));
            return new CodeMatcher(code)
                .MatchEndForward(new CodeMatch(i => i.LoadsField(items)), new CodeMatch(i => i.Calls(iterate)))
                .ThrowIfInvalid("Storage merge loop not found")
                .Insert(new CodeInstruction(OpCodes.Ldarg_1),
                    CodeInstruction.Call(typeof(VaultInventory), nameof(VaultInventory.MergeCandidates)))
                .InstructionEnumeration();
        }
    }
}
