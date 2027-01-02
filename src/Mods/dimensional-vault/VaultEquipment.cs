using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;

namespace Ovoni.Mods.DimensionalVault
{
    [HarmonyPatch(typeof(OwnablesSecondSideScreen))]
    internal static class VaultEquipment
    {
        // The native list checks the world of the actual object. Shared stock lives on
        // SaveGame, so use the owner's reachable stations until they select a specific item.
        [HarmonyPatch(nameof(OwnablesSecondSideScreen.RefreshItemListOptions))]
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> WrapFilter(IEnumerable<CodeInstruction> code)
        {
            var find = AccessTools.Method(typeof(List<Assignable>), nameof(List<Assignable>.FindAll));
            return new CodeMatcher(code)
                .MatchStartForward(new CodeMatch(i => i.Calls(find)))
                .ThrowIfInvalid("Equipment list filter not found")
                .Insert(new CodeInstruction(OpCodes.Ldarg_0), CodeInstruction.Call(typeof(VaultEquipment), nameof(Filter)))
                .InstructionEnumeration();
        }

        private static Predicate<Assignable> Filter(Predicate<Assignable> original, OwnablesSecondSideScreen screen)
        {
            var inventory = VaultInventory.Live;
            if (inventory == null || screen.Slot is not EquipmentSlotInstance) return original;
            inventory.BeginSearch();
            return item =>
            {
                if (item is not Equippable gear || gear.slotID != screen.SlotType.Id ||
                    !gear.TryGetComponent<Pickupable>(out var pickup) || pickup.storage is not VaultStorage)
                    return original(item);
                if (pickup.storage != inventory.Stock) return gear == screen.CurrentSlotItem;
                return inventory.EquipmentPort(screen.OwnerIdentity, gear, pickup) != null;
            };
        }

        [HarmonyPatch("OnItemRowClicked")]
        [HarmonyPrefix]
        private static bool Select(OwnablesSecondSideScreen __instance, OwnablesSecondSideScreenRow rowClicked)
        {
            var inventory = VaultInventory.Live;
            if (inventory == null || rowClicked.item is not Equippable gear || gear == __instance.CurrentSlotItem ||
                !gear.TryGetComponent<Pickupable>(out var pickup) || pickup.storage is not VaultStorage)
                return true;

            // Recheck after the player has had the list open. Stage the original object
            // before vanilla Assign validates its world and creates the EquipChore.
            inventory.BeginSearch();
            var port = inventory.EquipmentPort(__instance.OwnerIdentity, gear, pickup);
            if (port != null && port.Stage(pickup, 1) == pickup) return true;
            __instance.RefreshItemListOptions(true);
            return false;
        }
    }

    public sealed partial class VaultInventory
    {
        internal VaultSolidPort EquipmentPort(IAssignableIdentity owner, Equippable gear, Pickupable pickup)
        {
            if (pickup.storage != Stock || gear.isEquipped || gear.IsAssigned() || !gear.CanBeAssigned || pickup.TotalAmount != 1 ||
                pickup.ReservedAmount > 0 || pickup.HasTag(GameTags.MarkedForMove) ||
                owner is not MinionAssignablesProxy proxy) return null;
            var target = proxy.GetTargetGameObject();
            if (target == null || !target.TryGetComponent<ChoreConsumer>(out var consumer) ||
                consumer.consumerState == null) return null;
            FindPorts(consumer.consumerState);
            return FindUnitPort(pickup, out _);
        }
    }
}
