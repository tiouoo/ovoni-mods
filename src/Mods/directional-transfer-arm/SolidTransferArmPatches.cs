using HarmonyLib;
using UnityEngine;

namespace Ovoni.Mods.DirectionalTransferArm
{
    [HarmonyPatch(typeof(SolidTransferArmConfig), nameof(SolidTransferArmConfig.DoPostConfigureComplete))]
    internal static class SolidTransferArmConfigPatch
    {
        private static void Postfix(GameObject go)
        {
            if (go.GetComponent<DirectionalTransferArmControl>() == null)
            {
                go.AddComponent<DirectionalTransferArmControl>();
            }
        }
    }

    [HarmonyPatch(typeof(SolidTransferArm), nameof(SolidTransferArm.IsCellReachable))]
    internal static class SolidTransferArmReachabilityPatch
    {
        private static bool Prefix(SolidTransferArm __instance, int cell, ref bool __result)
        {
            DirectionalTransferArmControl settings =
                __instance.GetComponent<DirectionalTransferArmControl>();
            if (settings == null)
            {
                return true;
            }

            int originCell = Traverse.Create(__instance).Field("gameCell").GetValue<int>();
            if (!Grid.IsValidCell(originCell) || !Grid.IsValidCell(cell))
            {
                __result = false;
                return false;
            }

            Grid.CellToXY(originCell, out int originX, out int originY);
            Grid.CellToXY(cell, out int targetX, out int targetY);

            int deltaX = targetX - originX;
            int deltaY = targetY - originY;
            if (deltaX < -settings.Left || deltaX > settings.Right ||
                deltaY < -settings.Down || deltaY > settings.Up)
            {
                __result = false;
                return false;
            }

            __result = settings.CrossWalls || HasClearPath(originX, originY, targetX, targetY);
            return false;
        }

        private static bool HasClearPath(int startX, int startY, int endX, int endY)
        {
            int deltaX = Mathf.Abs(endX - startX);
            int deltaY = Mathf.Abs(endY - startY);
            int stepX = startX < endX ? 1 : -1;
            int stepY = startY < endY ? 1 : -1;
            int error = deltaX - deltaY;
            int x = startX;
            int y = startY;

            while (x != endX || y != endY)
            {
                int doubledError = error * 2;
                if (doubledError > -deltaY)
                {
                    error -= deltaY;
                    x += stepX;
                }
                if (doubledError < deltaX)
                {
                    error += deltaX;
                    y += stepY;
                }

                if (x == endX && y == endY)
                {
                    break;
                }

                int cell = Grid.XYToCell(x, y);
                if (!Grid.IsValidCell(cell) || Grid.IsSolidCell(cell))
                {
                    return false;
                }
            }

            return true;
        }
    }
}

