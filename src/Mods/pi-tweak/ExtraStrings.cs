using System;
using Ovoni.Options;

namespace Ovoni.Mods.PiTweak
{
    internal static partial class PiStrings
    {
        private static void RegisterExtras(OvoniOptionsBuilder<PiOptions> builder)
        {
            void Add(string name, string en, string zh, string tip = null, Func<PiOptions, bool> enabled = null)
            {
                bool external = PiOptions.Managed(name);
                string title = L(en, zh);
                builder.Add(name, title, external
                    ? L("Disable the corresponding Workshop mod and restart to use this option",
                        "对应工坊模组已启用, 停用它并重启后可使用本项") : tip ?? title,
                    enabledWhen: external ? _ => false : enabled);
            }

            builder.Section(L("Screen edges", "屏幕边缘"));
            Add(nameof(PiOptions.NoVignette), "Remove dark vignette", "去除屏幕四周的黑色暗角",
                L("Preserves alert colors", "仍然显示红色和黄色警报"));

            builder.Section(L("Game speed", "游戏速度"));
            Add(nameof(PiOptions.CustomSpeed), "Customize the three speeds", "自定义三档游戏速度",
                L("Very high speeds may disrupt simulation", "过高的速度可能导致模拟异常, 建议不超过 15 倍"));
            bool Speed(PiOptions o) => o.CustomSpeed && !PiOptions.Managed(nameof(PiOptions.CustomSpeed));
            Add(nameof(PiOptions.Speed1), "Slow speed (×)", "第一档倍速", enabled: Speed);
            Add(nameof(PiOptions.Speed2), "Medium speed (×)", "第二档倍速", enabled: Speed);
            Add(nameof(PiOptions.Speed3), "Fast speed (×)", "第三档倍速", enabled: Speed);
        }
    }
}
