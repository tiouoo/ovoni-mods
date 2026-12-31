using System;
using Ovoni.Mods.EndlessGalaxy;
using static Ovoni.Common.OvoniLanguage;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("GalaxyProbe")]

namespace Ovoni.Common
{
    public sealed partial class OvoniMod
    {
        private const string ModId = "OvoniEndlessGalaxy";
        private static Type LocalizationType => typeof(EndlessGalaxyStrings);
    }
}

namespace Ovoni.Mods.EndlessGalaxy
{
    internal static class EndlessGalaxyStrings
    {
        public static class UI
        {
            public static class OVONIENDLESSGALAXY
            {
                public static LocString ARCHIVED = Current.Text("Archived", ("zh", "已封存"));
                public static LocString RESTORE_FIRST = Current.Text("Restore this asteroid on the starmap first",
                    ("zh", "请先在星图中恢复这颗星球"));
                public static LocString ARCHIVE = Current.Text("Archive", ("zh", "封存星球"));
                public static LocString RESTORE = Current.Text("Restore", ("zh", "恢复星球"));
                public static LocString CHECKING = Current.Text("Checking", ("zh", "校验中"));
                public static LocString CHECKING_TIP = Current.Text("Checking the asteroid and its snapshot",
                    ("zh", "正在核对星球和快照"));
                public static LocString ARCHIVE_TIP = Current.Text("Pause surface simulation and keep the asteroid on the starmap",
                    ("zh", "暂停地表模拟, 在星图中保留这颗星球"));
                public static LocString RESTORE_TIP = Current.Text("Resume surface simulation and allow visits and deliveries",
                    ("zh", "继续地表模拟, 允许查看地表和运送物资"));
                public static LocString TARGET = Current.Text("{0}  (r={1}, q={2})", ("zh", "{0}  (r={1}, q={2})"));
                public static LocString ARCHIVE_PROMPT = Current.Text("Pause surface simulation, visits and deliveries?\nChoose Restore on the starmap to resume",
                    ("zh", "地表模拟将暂停, 暂时无法登陆或投递\n在星图中选择恢复星球即可再次查看"));
                public static LocString RESTORE_PROMPT = Current.Text("Resume surface simulation, visits and deliveries?",
                    ("zh", "从封存时的状态继续地表模拟?\n恢复后可查看地表, 登陆和投递物资"));
                public static LocString ARCHIVE_BLOCKED = Current.Text("Cannot archive", ("zh", "无法封存星球"));
                public static LocString RESTORE_BLOCKED = Current.Text("Cannot restore", ("zh", "无法恢复星球"));
                public static LocString MORE = Current.Text("Next page", ("zh", "下一页"));
                public static LocString CURRENT_VIEW = Current.Text("Switch to a different world first",
                    ("zh", "请先切换到其他世界"));
                public static LocString CREW = Current.Text("Duplicant on the surface", ("zh", "地表仍有复制人"));
                public static LocString STORED_CREW = Current.Text("Occupant in storage or stasis", ("zh", "存储或休眠中的人员"));
                public static LocString CHILD_WORLD = Current.Text("Attached rocket interior", ("zh", "仍有关联的火箭舱"));
                public static LocString DOCKED = Current.Text("Docked rocket", ("zh", "仍有火箭停靠"));
                public static LocString ORBIT = Current.Text("Rocket in orbit", ("zh", "有火箭在轨道上"));
                public static LocString DESTINATION = Current.Text("Change the rocket destination", ("zh", "请更改火箭目的地"));
                public static LocString RETURN_ROUTE = Current.Text("Rocket return route", ("zh", "火箭返程目标"));
                public static LocString INBOUND = Current.Text("Incoming rocket", ("zh", "有火箭正在前往"));
                public static LocString LINKED_PAD = Current.Text("Assigned landing pad", ("zh", "仍有关联的火箭平台"));
                public static LocString UNKNOWN_ROCKET = Current.Text("Cannot verify rocket route", ("zh", "无法核对火箭航线"));
                public static LocString PAYLOAD = Current.Text("Cargo or escape pod in transit", ("zh", "货物或逃生舱正在途中"));
                public static LocString DELIVERY = Current.Text("Change the delivery destination", ("zh", "请更改投递目的地"));
                public static LocString TELEPORT = Current.Text("Travel link to another world", ("zh", "存在跨世界通道"));
                public static LocString WARP = Current.Text("Teleporter or receiver", ("zh", "传送设备或接收器"));
                public static LocString MOVE = Current.Text("Move order", ("zh", "仍有移动指令"));
                public static LocString TASK = Current.Text("Pending task", ("zh", "仍有待办任务"));
                public static LocString FETCH = Current.Text("Delivery task", ("zh", "仍有搬运任务"));
                public static LocString UNKNOWN_COMPONENT = Current.Text("Unrecognized component", ("zh", "组件尚未适配"));
                public static LocString UNKNOWN_MACHINE = Current.Text("Unrecognized state machine", ("zh", "状态机尚未适配"));
                public static LocString SEASON = Current.Text("Active season or scheduled event", ("zh", "有季节活动或预定事件"));
                public static LocString ALERT = Current.Text("Active alert", ("zh", "警报尚未解除"));
                public static LocString OBJECT = Current.Text("Unsupported surface object", ("zh", "地表对象尚未适配"));
                public static LocString BUSY = Current.Text("Wait for the current operation to finish and try again",
                    ("zh", "请等待当前操作结束后重试"));
                public static LocString CHANGED = Current.Text("The target changed. Select it again",
                    ("zh", "目标已变化, 请重新选择"));
                public static LocString CANCELLED = Current.Text("Operation interrupted. Try again", ("zh", "操作中断, 请重试"));
                public static LocString BAD_ROOT = Current.Text("Invalid asteroid registration", ("zh", "星球登记异常"));
                public static LocString BAD_SNAPSHOT = Current.Text("Cannot verify the snapshot. Load an intact save",
                    ("zh", "封存快照校验失败, 请读取完整的存档"));
                public static LocString BAD_DATA = Current.Text("Cannot verify the asteroid data. Load an intact save",
                    ("zh", "无法验证星球数据, 请读取完整的存档"));
                public static LocString INVALID_TARGET = Current.Text("Only expedition asteroids can be archived",
                    ("zh", "仅可封存远征星球"));
            }
        }
    }
}
