using System;
using Ovoni.Mods.ResearchQueue;
using static Ovoni.Common.OvoniLanguage;

namespace Ovoni.Common
{
    public sealed partial class OvoniMod
    {
        private const string ModId = "OvoniResearchQueue";
        private static Type LocalizationType => typeof(QueueStrings.UI);
    }
}

namespace Ovoni.Mods.ResearchQueue
{
    internal static class QueueStrings
    {
        public static class UI
        {
            public static class OVONIRESEARCHQUEUE
            {
                public static LocString CATEGORIES = Current.Text("Categories", ("zh", "分类"));
                public static LocString QUEUE = Current.Text("Queue ({0})", ("zh", "队列 ({0})"));
                public static LocString ADD = Current.Text("Shift-click to add to the queue", ("zh", "按住 Shift 点击以追加到队列"));
                public static LocString REMOVE = Current.Text("Remove this tech and its dependents", ("zh", "移除此科技及依赖它的后续研究"));
                public static LocString HINT = Current.Text("Drag to reorder. Click to locate in the tree", ("zh", "拖动排序, 点击定位到科技树"));
                public static LocString EMPTY = Current.Text("Queue is empty", ("zh", "暂无研究项目"));
                public static LocString START = Current.Text("Click a tech to start research", ("zh", "点击科技开始研究"));
            }
        }
    }
}
