using static Ovoni.Common.OvoniLanguage;

namespace Ovoni.Mods.NotificationControl
{
    internal static class NotificationStrings
    {
        public static class UI
        {
            public static class OVONINOTIFICATIONCONTROL
            {
                public static LocString MANAGE = Current.Text("Manage alerts", ("zh", "禁用管理"));
                public static LocString CURRENT = Current.Text("Mute current", ("zh", "禁用当前通知"));
                public static LocString ALL = Current.Text("Mute all", ("zh", "一键禁用"));
                public static LocString MANAGE_TIP = Current.Text("Review or remove this object’s mute rules", ("zh", "查看或移除此对象的禁用记录"));
                public static LocString CURRENT_TIP = Current.Text("Mute the alerts visible now, including repeats of the same kind", ("zh", "只禁用当前显示的通知、图标和受损条, 同类提醒再次出现时也会隐藏"));
                public static LocString ALL_TIP = Current.Text("Mute all current and future alerts on this object, including untyped alerts", ("zh", "禁用此对象当前及后续的所有通知、图标和受损条, 包括无类型通知"));
                public static LocString RESEARCH_TIP = Current.Text("Hide new building badges and research completion messages without affecting unlocks", ("zh", "隐藏新建筑红点和研究完成消息, 研究与解锁照常进行"));
                public static LocString FAST_TIP = Current.Text("Clear only the category you leave when research badges are visible", ("zh", "保留研究红点时, 只清除刚离开的分类中的红点"));
                public static LocString COMPLETION_TIP = Current.Text("Hide completion messages even if building badges are enabled", ("zh", "即使保留新建筑红点, 也可单独关闭研究完成消息"));
                public static LocString TUTORIAL_TIP = Current.Text("Includes tutorials triggered by research. Colony warnings have separate settings", ("zh", "包括研究解锁时的教程卡片, 氧气等预警可单独设置"));
                public static LocString VISIBLE = Current.Text("Shown", ("zh", "正常显示"));
                public static LocString DISABLED = Current.Text("Disabled", ("zh", "已禁用"));
                public static LocString DISABLE_TIP = Current.Text("Click to disable “{0}” in all colonies after saving", ("zh", "点击禁用「{0}」通知, 保存后对所有存档生效"));
                public static LocString ENABLE_TIP = Current.Text("Click to show “{0}” again in all colonies after saving", ("zh", "点击恢复显示「{0}」通知, 保存后对所有存档生效"));
                public static LocString YES = Current.Text("Yes", ("zh", "是"));
                public static LocString NO = Current.Text("No", ("zh", "否"));
                public static LocString DAMAGE = Current.Text("Damage bar", ("zh", "受损条"));
                public static LocString EVERYTHING = Current.Text("All current and future alerts", ("zh", "全部当前和后续通知"));
                public static LocString EMPTY = Current.Text("No muted alerts for this object", ("zh", "此对象没有禁用记录"));
                public static LocString RESTORE = Current.Text("Remove", ("zh", "移除"));
                public static LocString RESET = Current.Text("Remove all", ("zh", "全部移除"));
                public static LocString CLOSE = Current.Text("Close", ("zh", "关闭"));
                public static LocString PREVIOUS = Current.Text("Previous", ("zh", "上一页"));
                public static LocString NEXT = Current.Text("Next", ("zh", "下一页"));
                public static LocString UNTYPED = Current.Text("Untitled notification", ("zh", "无标题通知"));
                public static LocString ICON = Current.Text("Icon · {0}", ("zh", "图标 · {0}"));
                public static LocString NOTICE = Current.Text("Alert · {0}", ("zh", "通知 · {0}"));
                public static LocString DISPLAY = Current.Text("Buttons & research", ("zh", "按钮与研究"));
                public static LocString COLONY = Current.Text("Colony alerts", ("zh", "殖民地通知"));
                public static LocString BUILDINGS = Current.Text("Building alerts", ("zh", "建筑通知"));
                public static LocString LIFE = Current.Text("Life & messages", ("zh", "生活与消息"));
                public static LocString SHOW_MANAGER = Current.Text("Show \"Manage alerts\"", ("zh", "显示「禁用管理」"));
                public static LocString SHOW_CURRENT = Current.Text("Show \"Mute current\"", ("zh", "显示「禁用当前通知」"));
                public static LocString SHOW_ALL = Current.Text("Show \"Mute all\"", ("zh", "显示「一键禁用」"));
                public static LocString HIDE_RESEARCH = Current.Text("Disable both research badges and completion messages", ("zh", "同时禁用研究红点和研究完成消息"));
                public static LocString FAST_CLEAR = Current.Text("Clear badges when leaving a build category", ("zh", "关闭或切换建造分类时清除红点"));
                public static LocString HIDE_COMPLETION = Current.Text("Disable completion messages separately", ("zh", "单独禁用研究完成消息"));
                public static LocString HIDE_TUTORIALS = Current.Text("Tutorial messages", ("zh", "教程消息"));
                public static LocString LOW_OXYGEN = Current.Text("Insufficient oxygen production", ("zh", "氧气生成不足"));
                public static LocString NO_DOCKS = Current.Text("No docks available", ("zh", "太空服没有可用的存放柜"));
                public static LocString COMMUTE = Current.Text("Long commutes", ("zh", "通勤时间过长"));
                public static LocString NO_GENERATOR = Current.Text("No oxygen generator", ("zh", "缺少氧气发生器"));
                public static LocString NEED_FOOD = Current.Text("Food needed", ("zh", "需要食物"));
                public static LocString FOOD_STORAGE = Current.Text("Unrefrigerated food", ("zh", "食物未冷藏"));
                public static LocString ROT = Current.Text("Food has decayed", ("zh", "食物腐烂"));
                public static LocString CROPS = Current.Text("Plant death", ("zh", "植物死亡"));
                public static LocString BROKEN = Current.Text("Building broken", ("zh", "建筑损坏"));
                public static LocString OVERHEATED = Current.Text("Building overheated", ("zh", "建筑过热"));
                public static LocString INVALID_LOCATION = Current.Text("Invalid construction location", ("zh", "建造位置无效"));
                public static LocString OVERLOAD = Current.Text("Circuit overloaded", ("zh", "电路过载"));
                public static LocString LOGIC_OVERLOAD = Current.Text("Automation circuit overloaded", ("zh", "自动化电路过载"));
                public static LocString MISSING_STATION = Current.Text("Missing research station", ("zh", "缺少研究站"));
                public static LocString TOILETS = Current.Text("Toilets needed", ("zh", "需要厕所"));
                public static LocString MEDICAL_BEDS = Current.Text("No medical cots", ("zh", "缺少医疗床"));
                public static LocString BED_UNREACHABLE = Current.Text("Bed unreachable", ("zh", "无法到达床铺"));
                public static LocString SKILLS = Current.Text("Attribute increase", ("zh", "属性提升"));
                public static LocString MISSING_SKILL = Current.Text("Missing research skill", ("zh", "缺少研究技能"));
                public static LocString HYGIENE = Current.Text("Wash basins needed", ("zh", "需要洗手池"));
                public static LocString TEMPERATURE = Current.Text("Thermal comfort", ("zh", "温度舒适度"));
                public static LocString ACHIEVEMENTS = Current.Text("Achievements", ("zh", "成就达成"));
                public static LocString CODEX = Current.Text("New database entries", ("zh", "数据库解锁"));
                public static LocString REPORTS = Current.Text("Daily reports", ("zh", "每日报告"));
            }
        }
    }
}
