namespace Ovoni.Mods.GeyserCracking
{
    internal static class CrackingStrings
    {
        public static class UI
        {
            public static class OVONIGEYSERCRACKING
            {
                public static LocString START = "单次压裂";
                public static LocString START_TOOLTIP = "消耗 {0} kg 硫磺，指派研究员进行一次压裂。";
                public static LocString CANCEL = "取消压裂";
                public static LocString CANCEL_REPEAT = "取消连续压裂";
                public static LocString CANCEL_TOOLTIP = "取消当前压裂任务并退回已送达的硫磺。";
                public static LocString FILL = "一键加满至 {0}%";
                public static LocString FILL_TOOLTIP = "连续安排压裂，达到上限自动停止。每轮都需要 {0} kg 硫磺和研究员工作。";
                public static LocString COMPLETE = "已达上限 {0}%";
                public static LocString PROGRESS = "压裂产量：{0} / {1}%";
                public static LocString PROGRESS_TOOLTIP = "以同类喷泉的天然最高产量为 100%。不改变喷发和休眠周期。";
            }
        }
    }
}
