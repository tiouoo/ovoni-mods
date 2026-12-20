using HarmonyLib;
using UnityEngine;

namespace Ovoni.Mods.CameraZoom
{
    [HarmonyPatch(typeof(CameraController))]
    internal static class ZoomPatch
    {
        private const float BaseSize = CameraController.DEFAULT_MAX_ORTHO_SIZE;

        // Orthographic size is half the visible height, inversely proportional to zoom.
        private static float FarSize(CameraController camera)
        {
            int percent = ZoomOptions.Instance.MinZoomPercent;
            if (percent != 0)
                return BaseSize * 100f / percent;

            camera.GetWorldCamera(out _, out Vector2I size);
            float height = Mathf.Max(size.y, size.x / camera.baseCamera.aspect);
            // Leave a margin for the HUD, and keep the normal range in small interiors.
            return Mathf.Max(BaseSize, height * Grid.CellSizeInMeters * 0.6f);
        }

        [HarmonyPrefix, HarmonyPatch("Restore")]
        private static void BeforeRestore(CameraController __instance) => ApplyLimits(__instance, false);

        internal static void ApplyLimits(CameraController camera, bool clampTarget = true)
        {
            float near = BaseSize * 100f / ZoomOptions.Instance.MaxZoomPercent;
            float far = FarSize(camera);
            camera.minOrthographicSize = near;
            camera.SetMaxOrthographicSize(far);
            if (!clampTarget || camera.FreeCameraEnabled)
                return;

            // SetTargetPos would clear follow mode and can unpause the simulation.
            float target = Mathf.Clamp(camera.targetOrthographicSize, near, far);
            if (target != camera.targetOrthographicSize)
                Traverse.Create(camera).Property(nameof(camera.targetOrthographicSize)).SetValue(target);
        }

        // Intro sequences reset the far limit. Refresh it on zoom-out to account for
        // those resets, planet changes and window resizing without polling each frame.
        [HarmonyPrefix, HarmonyPatch(nameof(CameraController.OnKeyDown))]
        private static void BeforeInput(CameraController __instance, KButtonEvent e, out float __state)
        {
            __state = 0f;
            if (e.Consumed || __instance.DisableUserCameraControl || __instance.FreeCameraEnabled ||
                !e.IsAction(Action.ZoomOut))
                return;

            float far = FarSize(__instance);
            __instance.SetMaxOrthographicSize(far);
            if (ZoomOptions.Instance.MinZoomPercent == 0)
                __state = far;
        }

        [HarmonyPostfix, HarmonyPatch(nameof(CameraController.OnKeyDown))]
        private static void AfterInput(CameraController __instance, KButtonEvent e, float __state)
        {
            if (__state == 0f || !e.Consumed || __instance.targetOrthographicSize != __state ||
                !CameraController.IsMouseOverGameWindow)
                return;

            __instance.GetWorldCamera(out Vector2I offset, out Vector2I size);
            var center = new Vector3(offset.x + size.x * 0.5f, offset.y + size.y * 0.5f);
            __instance.SetTargetPos(center * Grid.CellSizeInMeters, __state, playSound: false);
        }

        [HarmonyPrefix, HarmonyPatch(nameof(CameraController.SetTargetPosForWorldChange))]
        private static void BeforeWorldChange(CameraController __instance, ref float orthographic_size)
        {
            if (!__instance.FreeCameraEnabled)
                orthographic_size = Mathf.Clamp(orthographic_size, __instance.minOrthographicSize, FarSize(__instance));
        }
    }
}
