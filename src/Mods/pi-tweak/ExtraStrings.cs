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

            builder.Section(L("Colony facilities", "殖民地设施"));
            Add(nameof(PiOptions.AutoGene), "Automatically finish neural vacillation", "神经振荡器完成后自动放人");
            Add(nameof(PiOptions.AutoWarp), "Start occupied teleporters automatically (Spaced Out!)", "传送器就绪后自动传送 (眼冒金星)");
            Add(nameof(PiOptions.MiniPod), "Allow deconstructing mini-pods", "允许拆除迷你打印舱",
                L("Spaced Out! Reactivate after moving", "眼冒金星中重建后需重新激活"));
            Add(nameof(PiOptions.LargeDrainer), "Bottle drainer capacity 1600 kg", "液桶抽出器容量提升至 1600 kg");
            Add(nameof(PiOptions.DreckoScales), "Miserable Dreckos grow scales", "痛苦的壁虎仍能生长鳞片",
                L("Keeps metabolism and fertility penalties", "不改变代谢和繁殖惩罚"));
            builder.Section(L("Sandbox", "沙盒模式"));
            Add(nameof(PiOptions.SandboxToggle), "Allow turning off sandbox in game options", "允许在游戏选项中关闭沙盒模式");
            Add(nameof(PiOptions.CleanSave), "Clear sandbox and debug flags when saving", "存档时清除沙盒和调试标记",
                L("Also affects autosaves. Reload to take effect. Does not grant achievements", "也影响自动存档, 重新读档生效, 不直接授予成就"));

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
