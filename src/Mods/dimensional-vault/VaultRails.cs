using System;
using UnityEngine;

namespace Ovoni.Mods.DimensionalVault
{
    public sealed partial class VaultPort
    {
        private SolidConduitFlow rails;

        private void UpdateRail(float dt)
        {
            if (!Ready || !rails.HasConduit(Cell))
                return;
            bool selected = Selected.IsValid && Selected != GameTags.Void;
            if (Output)
            {
                if (!selected || !rails.IsConduitEmpty(Cell))
                    return;
                Pickupable item = null;
                for (int i = 0; i < OutputCount && item == null; i++)
                {
                    var (material, strain) = NextOutput();
                    item = Inventory.Reserve.FindAvailable(material, strain, Inventory);
                    if (item == null && Inventory.ReclaimStock(Kind, material, strain))
                        item = Inventory.Reserve.FindAvailable(material, strain, Inventory);
                }
                if (item == null)
                    return;
                // Match the native loader: never split a single heavy unit.
                float capacity = Mathf.Max(RailCapacity.At(Cell), item.PrimaryElement.MassPerUnit);
                item = Inventory.PrepareSolid(item, capacity);
                // AddPickupable removes whole stacks from their source storage.
                if (item != null)
                    rails.AddPickupable(Cell, item);
                return;
            }

            var incoming = rails.GetPickupable(rails.GetContents(Cell).pickupableHandle);
            if (incoming == null || !VaultGerms.Matches(Disease, VaultGerms.Of(incoming.PrimaryElement)))
                return;
            Tag tag = incoming.PrefabID();
            if ((selected && tag != Selected) || !VaultSolidPort.AcceptsKind(VaultKind.Solid, tag))
                return;
            var packet = rails.RemovePickupable(Cell);
            if (packet == null)
                return;
            Inventory.NoticeSolid(tag, VaultGerms.Of(packet.PrimaryElement));
            Inventory.Mark(packet.gameObject);
            Inventory.Reserve.Store(packet.gameObject, hide_popups: true);
        }
    }

    // Unlike AddElement, AddPickupable doesn't check packet mass. Resolve Ronivan's
    // optional per-cell rail capacity once, then query the current rail on each transfer.
    internal static class RailCapacity
    {
        private static readonly Func<int, ConduitType, bool, float> Lookup = FindLookup();

        private static Func<int, ConduitType, bool, float> FindLookup()
        {
            const string registration = "RonivansLegacy_ChemicalProcessing.Content.Scripts.HighPressureConduitRegistration";
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                var method = assembly.GetType(registration)?.GetMethod("GetMaxConduitCapacityAt",
                    new[] { typeof(int), typeof(ConduitType), typeof(bool) });
                if (method != null && method.IsStatic && method.ReturnType == typeof(float))
                    return (Func<int, ConduitType, bool, float>)method.CreateDelegate(typeof(Func<int, ConduitType, bool, float>));
            }
            return null;
        }

        internal static float At(int cell)
        {
            float mass = Lookup?.Invoke(cell, ConduitType.Solid, false) ?? 0f;
            return mass > 0f && !float.IsInfinity(mass) ? mass : SolidConduitFlow.MAX_SOLID_MASS;
        }
    }
}
