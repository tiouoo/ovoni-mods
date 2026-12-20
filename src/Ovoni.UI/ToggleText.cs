using static Ovoni.Common.OvoniLanguage;

namespace Ovoni.UI
{
    internal static class ToggleText
    {
        internal static string State(bool enabled) =>
            enabled ? Current.Text("On", ("zh", "开启")) : Current.Text("Off", ("zh", "关闭"));

        // Native screens may cache a tooltip between clicks. Describe both states.
        internal static string Hint(string on, string off) =>
            $"<b>{State(true)}</b>  {on}\n<b>{State(false)}</b>  {off}";
    }
}
