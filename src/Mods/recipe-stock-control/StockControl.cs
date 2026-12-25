using System;
using System.Collections.Generic;
using HarmonyLib;
using KSerialization;
using UnityEngine;

namespace Ovoni.Mods.RecipeStockControl
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class StockControl : KMonoBehaviour
    {
        private static readonly Operational.Flag Permit = new Operational.Flag("OvoniRecipeStock", Operational.Flag.Type.Functional);
        [Serialize] private List<StockRule> rules = new List<StockRule>();
        private StockMonitor monitor;
        private Operational operational;
        internal ComplexFabricator Fabricator { get; private set; }
        internal bool SettingQueue { get; private set; }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            monitor = StockMonitor.Instance;
            Fabricator = GetComponent<ComplexFabricator>();
            operational = GetComponent<Operational>();
            foreach (var rule in rules) rule.Upgrade();
            Subscribe((int)GameHashes.CopySettings, CopyFrom);
            Track();
        }

        protected override void OnCleanUp()
        {
            if (monitor != null) monitor.Active.Remove(this);
            base.OnCleanUp();
        }

        private void Track()
        {
            if (rules.Exists(rule => rule.Enabled)) monitor.Active.Add(this);
            else monitor.Active.Remove(this);
        }

        private void CopyFrom(object data)
        {
            StockControl source = (data as GameObject)?.GetComponent<StockControl>();
            if (source == null || source == this || source.PrefabID() != this.PrefabID()) return;
            rules = source.rules.ConvertAll(rule => rule.Copy());
            foreach (StockRule rule in rules) rule.Demand = false;
            if (Fabricator == null && !rules.Exists(rule => rule.Enabled)) operational.SetFlag(Permit, true);
            Track();
            Scan();
        }

        internal StockRule Find(ComplexRecipe recipe) => rules.Find(rule => rule.RecipeId == (recipe?.id ?? ""));

        internal StockRule Draft(ComplexRecipe recipe) => Find(recipe)?.Copy() ?? Defaults(recipe);

        internal StockRule Defaults(ComplexRecipe recipe) => Defaults(recipe, out _);

        internal StockRule Defaults(ComplexRecipe recipe, out List<Tag> materials)
        {
            var draft = new StockRule
            {
                RecipeId = recipe?.id ?? "",
                Start = StockCondition.Group(true), Stop = StockCondition.Group(false)
            };
            var products = new List<Tag>();
            var inputs = new List<Tag>();
            void Output(Tag tag)
            {
                Element liquid = ElementLoader.GetElement(tag);
                if (liquid != null && liquid.IsLiquid && (tag.Name.StartsWith("Molten", StringComparison.OrdinalIgnoreCase)
                    || liquid.lowTemp >= 373.15f))
                {
                    Element solid = liquid.lowTempTransition;
                    if (solid != null && solid.IsSolid) tag = solid.tag;
                }
                if (tag.IsValid && !products.Contains(tag)) products.Add(tag);
            }

            // A fabricator may have a secondary converter for fuel (e.g. the gas range).
            // Its exhaust is not a second production line.
            if (recipe != null)
            {
                foreach (var output in recipe.results) Output(output.material);
                foreach (var input in recipe.ingredients) inputs.Add(input.material);
            }
            else
            {
                foreach (var converter in GetComponents<ElementConverter>())
                {
                    if (converter.outputElements != null)
                        foreach (var output in converter.outputElements) Output(output.elementHash.CreateTag());
                    if (converter.consumedElements != null)
                        foreach (var input in converter.consumedElements) inputs.Add(input.Tag);
                }
                var generator = GetComponent<EnergyGenerator>();
                if (generator != null)
                {
                    if (generator.formula.outputs != null)
                        foreach (var output in generator.formula.outputs) Output(output.element.CreateTag());
                    if (generator.formula.inputs != null)
                        foreach (var input in generator.formula.inputs) inputs.Add(input.tag);
                }
            }
            if (products.Count > 0)
            {
                draft.Start.Children.Add(new StockCondition { Material = products[0], Comparison = Comparison.Below });
                draft.Stop.Children.Add(new StockCondition { Material = products[0], Comparison = Comparison.AtLeast, TargetId = 1 });
            }
            materials = products;
            foreach (Tag tag in inputs)
            {
                if (!tag.IsValid || draft.Inputs.Exists(row => row.Material == tag)) continue;
                draft.Inputs.Add(new StockLimit { Material = tag, Below = 0 });
                if (!materials.Contains(tag)) materials.Add(tag);
            }
            return draft;
        }

        internal void Apply(ComplexRecipe recipe, StockRule draft)
        {
            StockRule previous = Find(recipe);
            draft.Demand = previous != null && previous.ControlProducts && previous.Demand && draft.ControlProducts;
            if (recipe != null)
                draft.ManualCount = previous?.Enabled == true ? previous.ManualCount : Fabricator.GetRecipeQueueCount(recipe);
            rules.Remove(previous);
            rules.Add(draft);
            Track();
            if (draft.Enabled) Scan();
            else
            {
                draft.State = StockState.Manual;
                if (previous?.Enabled == true) SetProduction(recipe, draft.ManualCount);
            }
            RefreshLabels();
        }

        internal void Manual(ComplexRecipe recipe)
        {
            StockRule rule = Find(recipe);
            if (rule?.Enabled != true || SettingQueue) return;
            rule.ControlProducts = rule.Reserve = rule.Demand = false;
            rule.State = StockState.Manual;
            Track();
            RefreshLabels();
        }

        internal void Scan()
        {
            WorldContainer world = this.GetMyWorld();
            if (world == null || world.worldInventory == null || !world.worldInventory.HasValidCount) return;
            bool changed = false;
            foreach (StockRule rule in rules)
            {
                if (!rule.Enabled) continue;
                ComplexRecipe recipe = Fabricator?.GetRecipe(rule.RecipeId);
                if (Fabricator != null && recipe == null) continue;
                StockState old = rule.State;
                rule.State = recipe != null && !recipe.IsRequiredTechOrPOIUnlocked() ? StockState.Locked :
                    rule.Evaluate(tag => monitor.Amount(world, tag));
                changed |= old != rule.State;
                SetProduction(recipe, rule.State == StockState.Running ? ComplexFabricator.QUEUE_INFINITE : 0);
            }
            if (changed) RefreshLabels();
        }

        private void SetProduction(ComplexRecipe recipe, int count)
        {
            if (recipe == null)
            {
                bool permitted = count != 0;
                if (!operational.Flags.TryGetValue(Permit, out bool previous) || previous != permitted)
                    operational.SetFlag(Permit, permitted);
                return;
            }
            // RefreshQueue drops everything outside queued ingredients and keepAdditionalTag.
            // Fuel is not a recipe ingredient. Restore its native exemption if it was cleared.
            if (Fabricator is GourmetCookingStation range && range.keepAdditionalTag == Tag.Invalid)
                range.keepAdditionalTag = range.fuelTag;
            if (Fabricator.GetRecipeQueueCount(recipe) == count) return;
            // Never empty shared storage or disable the whole fabricator for one order.
            SettingQueue = true;
            try { Fabricator.SetRecipeQueueCount(recipe, count); }
            finally { SettingQueue = false; }
        }

        private void RefreshLabels()
        {
            if (Fabricator != null && DetailsScreen.Instance != null && DetailsScreen.Instance.target == gameObject)
                Trigger((int)GameHashes.FabricatorOrdersUpdated, Fabricator);
        }
    }

    [HarmonyPatch]
    internal static class ManualOrderPatch
    {
        private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(ComplexFabricator), nameof(ComplexFabricator.SetRecipeQueueCount));
            yield return AccessTools.Method(typeof(ComplexFabricator), nameof(ComplexFabricator.IncrementRecipeQueueCount));
            yield return AccessTools.Method(typeof(ComplexFabricator), nameof(ComplexFabricator.DecrementRecipeQueueCount));
        }

        private static void Postfix(ComplexFabricator __instance, ComplexRecipe recipe) =>
            __instance.GetComponent<StockControl>()?.Manual(recipe);
    }
}
