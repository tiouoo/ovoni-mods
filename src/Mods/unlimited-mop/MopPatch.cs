using System;
using HarmonyLib;

namespace Ovoni.Mods.UnlimitedMop
{
    [HarmonyPatch(typeof(Moppable), nameof(Moppable.MopCell))]
    internal static class MopPatch
    {
        private static bool Prefix(int cell, ref float amount, Action<Sim.MassConsumedCallback, object> cb)
        {
            // Sweepy and the instant build tool also call MopCell, with different callbacks.
            if (!(cb?.Target is Moppable))
                return true;

            // MopTick visits both neighbours even when only the target passed the tool's check.
            float mass = Grid.Mass[cell];
            if (mass > MopTool.maxMopAmt)
                return false;

            int kg = MopOptions.Instance.AmountKg;
            // OnCellMopped creates a single bottle. PrimaryElement clamps oversized bottles.
            amount = Math.Min(kg == 0 ? PrimaryElement.MAX_MASS : kg, mass);
            return true;
        }
    }
}
