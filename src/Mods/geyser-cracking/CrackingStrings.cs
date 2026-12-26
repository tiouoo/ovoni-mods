using static Ovoni.Common.OvoniLanguage;

namespace Ovoni.Mods.GeyserCracking
{
    internal static class CrackingStrings
    {
        public static class UI
        {
            public static class OVONIGEYSERCRACKING
            {
                    public static LocString START = Current.Text("Crack Once", ("zh", "单次压裂"));
                    public static LocString START_TOOLTIP = Current.Text("Assign a researcher to crack once using {0} kg of sulfur", ("zh", "消耗 {0} kg 硫磺, 指派研究员进行一次压裂"));
                    public static LocString CANCEL = Current.Text("Cancel Cracking", ("zh", "取消压裂"));
                    public static LocString CANCEL_REPEAT = Current.Text("Stop Repeated Cracking", ("zh", "取消连续压裂"));
                    public static LocString CANCEL_TOOLTIP = Current.Text("Cancel the current task and return the delivered sulfur", ("zh", "取消当前压裂任务并退回已送达的硫磺"));
                    public static LocString FILL = Current.Text("Crack to {0}%", ("zh", "一键加满至 {0}%"));
                    public static LocString FILL_TOOLTIP = Current.Text("Repeat until the limit is reached\nEach round requires {0} kg of sulfur and a researcher", ("zh", "连续安排压裂, 达到上限自动停止\n每轮都需要 {0} kg 硫磺和研究员工作"));
                    public static LocString COMPLETE = Current.Text("Limit reached ({0}%)", ("zh", "已达上限 {0}%"));
                    public static LocString PROGRESS = Current.Text("Cracked output: {0} / {1}%", ("zh", "压裂产量: {0} / {1}%"));
                    public static LocString PROGRESS_TOOLTIP = Current.Text("100% is the natural maximum output for this geyser type\nEruption and dormancy cycles stay the same", ("zh", "以同类喷泉的天然最高产量为 100%\n不改变喷发和休眠周期"));

                    public static LocString OIL_TOOLTIP = Current.Text("100% is the base Oil Well output\nCrude Oil production and Water consumption scale together", ("zh", "以油井的基础产量为 100%\n原油产量和耗水量按相同倍率增加"));

                    public static LocString LIMIT = Current.Text("Output limit (%)", ("zh", "压裂上限 (%)"));
                    public static LocString LIMIT_TOOLTIP = Current.Text("Applies to both modes\n400 means four times the natural maximum for geysers or four times the base oil and water rates for Oil Wells", ("zh", "单次和连续压裂共用此上限\n400 表示同类喷泉天然最高产量的 4 倍, 或油井基础产量和耗水量的 4 倍"));
                    public static LocString MIN_BOOST = Current.Text("Minimum increase (%)", ("zh", "单次最小增幅 (%)"));
                    public static LocString MIN_TOOLTIP = Current.Text("Minimum percentage points gained per round", ("zh", "单次压裂增加的最少百分点"));
                    public static LocString MAX_BOOST = Current.Text("Maximum increase (%)", ("zh", "单次最大增幅 (%)"));
                    public static LocString MAX_TOOLTIP = Current.Text("Maximum percentage points gained per round\nSet both increases to 0 to pause cracking", ("zh", "每轮增加的最多百分点\n两项增幅都为 0 时暂停压裂"));
                    public static LocString SULFUR = Current.Text("Sulfur per round (kg)", ("zh", "单次硫磺用量 (kg)"));
                    public static LocString SULFUR_TOOLTIP = Current.Text("Sulfur consumed per round in either mode", ("zh", "单次和连续压裂每一轮都消耗此数量的硫磺"));
            }
        }
    }
}
