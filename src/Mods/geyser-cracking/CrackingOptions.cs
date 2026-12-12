using System;
using System.Collections.Generic;
using PeterHan.PLib.Options;

namespace Ovoni.Mods.GeyserCracking
{
    [ConfigFile("config.json", true, true)]
    public sealed class CrackingOptions : SingletonOptions<CrackingOptions>, IOptions
    {
        private int maxPercent = 400;
        private int minBoost = 15;
        private int maxBoost = 30;
        private int sulfurKg = 100;

        [Option("压裂上限 (%)", "一键加满和单次压裂共用此上限。400 表示同类喷泉天然最高产量的 4 倍。")]
        [Limit(100, 1000)]
        public int MaxPercent
        {
            get => maxPercent;
            set => maxPercent = Math.Max(100, Math.Min(1000, value));
        }

        [Option("单次最小增幅 (%)", "单次压裂增加的最少百分点。")]
        [Limit(0, 100)]
        public int MinBoost
        {
            get => minBoost;
            set => minBoost = Math.Max(0, Math.Min(100, value));
        }

        [Option("单次最大增幅 (%)", "每轮增加的最多百分点。两项增幅都为 0 时暂停压裂。")]
        [Limit(0, 100)]
        public int MaxBoost
        {
            get => maxBoost;
            set => maxBoost = Math.Max(0, Math.Min(100, value));
        }

        [Option("单次硫磺用量 (kg)", "单次和连续压裂每一轮都消耗此数量的硫磺。")]
        [Limit(1, 10000)]
        public int SulfurKg
        {
            get => sulfurKg;
            set => sulfurKg = Math.Max(1, Math.Min(10000, value));
        }

        internal bool CanImprove => MinBoost > 0 || MaxBoost > 0;
        internal float LimitRatio => MaxPercent / 100f;

        public IEnumerable<IOptionsEntry> CreateOptions() => Array.Empty<IOptionsEntry>();
        public void OnOptionsChanged() => Instance = this;
    }
}
