using HarmonyLib;
using HexiGeyserCracking;
using UnityEngine;

namespace Ovoni.Mods.GeyserCracking
{
    [HarmonyPatch(typeof(GeyserGenericConfig), nameof(GeyserGenericConfig.CreateGeyser),
        typeof(string), typeof(string), typeof(int), typeof(int), typeof(string), typeof(string),
        typeof(HashedString), typeof(float), typeof(string[]), typeof(string[]))]
    internal static class GeyserPatch
    {
        internal static bool Disabled;

        private static void Postfix(GameObject __result)
        {
            if (Disabled || __result.GetComponent<Crackable>() != null)
            {
                return;
            }

            // Attach before deserialization so the save loader can restore the original component.
            Storage storage = __result.AddOrGet<Storage>();
            storage.allowItemRemoval = false;
            ManualDeliveryKG delivery = __result.AddOrGet<ManualDeliveryKG>();
            delivery.SetStorage(storage);
            delivery.RequestedItemTag = SimHashes.Sulfur.CreateTag();
            delivery.choreTypeIDHash = Db.Get().ChoreTypes.ResearchFetch.IdHash;
            delivery.MinimumMass = 1f;
            delivery.Pause(true, "No cracking requested");
            __result.AddOrGet<Crackable>();
        }
    }
}
