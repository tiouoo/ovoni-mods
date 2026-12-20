using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using Klei;
using Ingredient = ComplexRecipe.RecipeElement;
using static Ovoni.Mods.PiTweak.PiOptions;

namespace Ovoni.Mods.PiTweak
{
    [HarmonyPatch]
    internal static class Production
    {
        [HarmonyPostfix, HarmonyPatch(typeof(ComplexFabricator), nameof(ComplexFabricator.GetTotalSpeedModifier))]
        private static void Duration(ref float __result)
        {
            if (Active.Instant) __result = 0.000001f;
            else __result *= (100 - Active.Shorter) / 100f;
        }

        private static bool Fuel(Tag tag) => tag == SimHashes.Carbon.CreateTag() ||
            tag == SimHashes.WoodLog.CreateTag() || tag == SimHashes.Methane.CreateTag() ||
            tag == SimHashes.Petroleum.CreateTag();

        private static Ingredient[] Required(Ingredient[] inputs)
        {
            if (!Active.Fuel || !inputs.Any(i => Fuel(i.material))) return inputs;
            return inputs.Where(i => i.doNotConsume || i.inheritElement || !Fuel(i.material)).ToArray();
        }

        [HarmonyTranspiler, HarmonyPatch(typeof(ComplexFabricator), "UpdateOpenOrders")]
        private static IEnumerable<CodeInstruction> Fetch(IEnumerable<CodeInstruction> instructions) =>
            Ingredients(instructions);

        [HarmonyTranspiler, HarmonyPatch(typeof(ComplexFabricator), "HasIngredients")]
        private static IEnumerable<CodeInstruction> Check(IEnumerable<CodeInstruction> instructions) =>
            Ingredients(instructions);

        [HarmonyTranspiler, HarmonyPatch(typeof(ComplexFabricator), "TransferCurrentRecipeIngredientsForBuild")]
        private static IEnumerable<CodeInstruction> Ingredients(IEnumerable<CodeInstruction> instructions)
        {
            var inputs = AccessTools.Field(typeof(ComplexRecipe), nameof(ComplexRecipe.ingredients));
            foreach (var instruction in instructions)
            {
                yield return instruction;
                if (Active.Fuel && instruction.LoadsField(inputs))
                    yield return CodeInstruction.Call(typeof(Production), nameof(Required));
            }
        }

        // Only intercept this order's consumption. Do not modify global recipes or unrelated storage.
        [HarmonyTranspiler, HarmonyPatch(typeof(ComplexFabricator), "SpawnOrderProduct")]
        private static IEnumerable<CodeInstruction> Products(IEnumerable<CodeInstruction> instructions)
        {
            var results = AccessTools.Field(typeof(ComplexRecipe), nameof(ComplexRecipe.results));
            var consume = AccessTools.Method(typeof(Storage), nameof(Storage.ConsumeAndGetDisease),
                new[] { typeof(Tag), typeof(float), typeof(float).MakeByRefType(),
                    typeof(SimUtil.DiseaseInfo).MakeByRefType(), typeof(float).MakeByRefType() });
            foreach (var instruction in instructions)
            {
                if ((Active.Materials || Active.Fuel) && instruction.Calls(consume))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = AccessTools.Method(typeof(Production), nameof(Consume));
                }
                yield return instruction;
                if (Active.Output > 0 && instruction.LoadsField(results))
                    yield return CodeInstruction.Call(typeof(Production), nameof(Scale));
            }
        }

        private static void Consume(Storage storage, Tag tag, float mass, out float used,
            out SimUtil.DiseaseInfo disease, out float temperature)
        {
            if (Fuel(tag) ? !Active.Fuel : !Active.Materials)
            {
                storage.ConsumeAndGetDisease(tag, mass, out used, out disease, out temperature);
                return;
            }
            used = 0;
            disease = SimUtil.DiseaseInfo.Invalid;
            temperature = storage.FindFirst(tag)?.GetComponent<PrimaryElement>()?.Temperature ??
                          storage.GetComponent<PrimaryElement>().Temperature;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(ComplexFabricator), "SpawnOrderProduct")]
        private static void ReturnInputs(ComplexFabricator __instance)
        {
            if ((Active.Materials || Active.Fuel) && __instance.buildStorage.MassStored() > 0)
                __instance.buildStorage.Transfer(__instance.inStorage, block_events: true, hide_popups: true);
        }

        private static Ingredient[] Scale(Ingredient[] results)
        {
            var scaled = (Ingredient[])results.Clone();
            for (int i = 0; i < results.Length; i++)
            {
                var item = results[i];
                if (item.temperatureOperation == Ingredient.TemperatureOperation.Dehydrated) continue;
                scaled[i] = new Ingredient(item.material, item.amount * (1 + Active.Output / 100f),
                    item.temperatureOperation, item.facadeID, item.storeElement);
            }
            return scaled;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(GourmetCookingStation), nameof(GourmetCookingStation.GetAvailableFuel))]
        private static void Gas(ref float __result)
        {
            if (Active.Fuel) __result = GourmetCookingStation.START_FUEL_MASS;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(GourmetCookingStation), "OnSpawn")]
        private static void Range(GourmetCookingStation __instance)
        {
            if (Active.Fuel) __instance.Trigger((int)GameHashes.OnStorageChange, __instance.gameObject);
        }

        [HarmonyPrefix, HarmonyPatch(typeof(ElementConverter), "ConvertMass")]
        private static bool Convert(ElementConverter __instance, float ___workSpeedMultiplier)
        {
            if (Active.Fuel && __instance.GetComponent<GourmetCookingStation>() != null) return false;
            if (!Active.ResearchFree || __instance.GetComponent<ResearchCenter>() == null) return true;
            foreach (var item in __instance.consumedElements)
                if (item.IsActive) __instance.onConvertMass?.Invoke(item.MassConsumptionRate * ___workSpeedMultiplier);
            return false;
        }
    }

    [HarmonyPatch]
    internal static class ResearchRules
    {
        [HarmonyPrefix, HarmonyPatch(typeof(ResearchCenter), nameof(ResearchCenter.Sim200ms))]
        private static bool Operate(Operational ___operational, Storage ___storage, ElementConverter ___elementConverter)
        {
            if (!Active.ResearchAuto) return true;
            bool ready = ___operational.IsOperational && (Active.ResearchFree || ___storage.MassStored() > 0f);
            if (ready) ___elementConverter.SetWorkSpeedMultiplier(2f);
            if (ready != ___operational.IsActive) ___operational.SetActive(ready);
            return false;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(ResearchCenter), "HasMaterial")]
        private static void Supply(ref bool __result)
        {
            if (Active.ResearchFree) __result = true;
        }

        // Completing a tech can synchronously select the next one. Drain without recursion.
        private static bool buying;

        [HarmonyPostfix, HarmonyPatch(typeof(Research), nameof(Research.SetActiveResearch))]
        private static void Finish(Research __instance)
        {
            if (!Active.ResearchNow || buying) return;
            buying = true;
            try
            {
                while (__instance.GetActiveResearch() is TechInstance tech)
                {
                    var inventory = __instance.UseGlobalPointInventory ? __instance.globalPointInventory : tech.progressInventory;
                    foreach (var cost in tech.tech.costsByResearchTypeID)
                    {
                        inventory.PointsByTypeID.TryGetValue(cost.Key, out float available);
                        if (cost.Value > available) __instance.AddResearchPoints(cost.Key, cost.Value - available);
                        if (__instance.GetActiveResearch() != tech) break;
                    }
                    if (__instance.GetActiveResearch() == tech) break;
                }
            }
            finally { buying = false; }
        }
    }
}
