using static Ovoni.Common.OvoniLanguage;

namespace Ovoni.Mods.CameraZoom
{
    internal static class ZoomStrings
    {
        public static class UI
        {
            public static class OVONICAMERAZOOM
            {
                public static LocString MAX_ZOOM = Current.Text("Maximum zoom (%, close-up)",
                    ("zh", "最大缩放 (%, 拉近)"));
                public static LocString MAX_ZOOM_TOOLTIP = Current.Text(
                    "Higher values let you zoom in closer\n100% is the normal zoom-out limit. At 2000% the view is two cells tall",
                    ("zh", "数值越大, 能拉得越近\n100% 为原版最远视角, 2000% 时画面纵向显示 2 格"));
                public static LocString MIN_ZOOM = Current.Text("Minimum zoom (%, 0 = fit world)",
                    ("zh", "最小缩放 (%, 0 = 全图)"));
                public static LocString MIN_ZOOM_TOOLTIP = Current.Text(
                    "Set to 0 to fit and center the current world when fully zoomed out\n100% is the normal zoom-out limit. Lower percentages show more terrain",
                    ("zh", "设为 0 时, 拉到最远会自动居中显示当前星球全貌\n100% 为原版最远视角, 百分比越小, 能看到的范围越大"));
            }
        }
    }
}
