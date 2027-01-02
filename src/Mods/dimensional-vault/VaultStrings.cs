using static Ovoni.Common.OvoniLanguage;

namespace Ovoni.Mods.DimensionalVault
{
    internal static class VaultStrings
    {
        public static class BUILDINGS
        {
            public static LocString MANUAL_SUPPLY = Current.Text("Allow manual supply", ("zh", "是否允许人力供应"));
            public static LocString DEFAULT_NETWORK = Current.Text("Default network", ("zh", "默认网络"));
            public static LocString NETWORK = Current.Text("Network", ("zh", "网络"));
            public static LocString ADD_NETWORK = Current.Text("Create network", ("zh", "创建网络"));
            public static LocString RENAME_NETWORK = Current.Text("Rename current network", ("zh", "重命名当前网络"));
            public static LocString DELETE_NETWORK = Current.Text("Delete empty network?", ("zh", "确认删除当前空网络?"));
            public static LocString NETWORK_IN_USE = Current.Text("Empty stock and disconnect devices first", ("zh", "请先清空库存并移走所有接口"));
            public static LocString NETWORK_NAME = Current.Text("Unique name (1–24 characters)", ("zh", "输入不重复的名称 (1–24 字)"));
            public static LocString CANCEL_NETWORK = Current.Text("Cancel", ("zh", "取消"));
            public static LocString TRANSFER = Current.Text("Transfer", ("zh", "转移物资"));
            public static LocString FROM_NETWORK = Current.Text("From", ("zh", "转移源"));
            public static LocString TO_NETWORK = Current.Text("To", ("zh", "转移目标"));
            public static LocString CHOOSE_NETWORK = Current.Text("Select network", ("zh", "选择网络"));
            public static LocString SECOND_NETWORK = Current.Text("Create another network in the terminal first", ("zh", "请先在终端新建另一个网络"));
            public static LocString CONFIRM_TRANSFER = Current.Text("Confirm transfer", ("zh", "确定转移"));
            public static LocString SELECT_ALL = Current.Text("Select all", ("zh", "全选"));
            public static LocString SELECT_RESULTS = Current.Text("Select results", ("zh", "全选筛选结果"));
            public static LocString CLEAR_SELECTION = Current.Text("Clear selection", ("zh", "清空选择"));
            public static LocString TRANSFER_HINT = Current.Text("Select items, then enter amounts or leave blank for all", ("zh", "点选物品，数量留空转移全部可用量"));
            public static LocString TRANSFER_AVAILABLE = Current.Text("Available  {0}", ("zh", "可用  {0}"));
            public static LocString TRANSFER_COUNT = Current.Text("{0} selected", ("zh", "已选 {0} 项"));
            public static LocString TRANSFER_INVALID = Current.Text("Check amount or stock for {0}", ("zh", "请检查 {0} 的数量和可用库存"));
            public static LocString TRANSFER_FAILED = Current.Text("Check the selected amounts and stack sizes.", ("zh", "无法按此数量转移，请检查物品和数量"));
            public static LocString STOCK_SPLIT = Current.Text("Available  {0}\nAwaiting pickup  {1}", ("zh", "可用  {0}\n待领取  {1}"));
            public static LocString BUFFER_TEMP = Current.Text("Network average {0} °C", ("zh", "网络均温 {0} °C"));
            public static LocString VAULT_TITLE = Current.Text("Dimensional Vault", ("zh", "异空间库存"));
            public static LocString VAULT_ALL = Current.Text("All", ("zh", "全部"));
            public static LocString VAULT_GAS = Current.Text("Gas", ("zh", "气体"));
            public static LocString VAULT_LIQUID = Current.Text("Liquid", ("zh", "液体"));
            public static LocString VAULT_HINT = Current.Text("Click to collapse or expand the vault\nScroll inside the list to see more", ("zh", "点击折叠或展开异空间库存\n可在列表内滚动查看"));
            public static LocString DETAILS = Current.Text("Details", ("zh", "详情"));
            public static LocString SOLID = Current.Text("Solid", ("zh", "固体"));
            public static LocString POWER = Current.Text("Power", ("zh", "电量"));
            public static LocString RADBOLTS = Current.Text("Radbolts", ("zh", "高能辐射粒子"));
            public static LocString PARTICLES = Current.Text("Radbolts", ("zh", "粒子"));
            public static LocString YIELD = Current.Text("+{0} / cycle", ("zh", "+{0} / 周期"));
            public static LocString SEARCH = Current.Text("Search", ("zh", "搜索"));
            public static LocString ORDER = Current.Text("Order", ("zh", "下单"));
            public static LocString ONCE = Current.Text("Once", ("zh", "单次"));
            public static LocString REPEAT = Current.Text("Repeat", ("zh", "连续"));
            public static LocString LIMIT = Current.Text("Set limit", ("zh", "限额"));
            public static LocString PLUS = Current.Text("Add", ("zh", "追加"));
            public static LocString FREE = Current.Text("Unlimited", ("zh", "不限"));
            public static LocString STOP = Current.Text("Stop", ("zh", "停用"));
            public static LocString ALL_ON = Current.Text("Allow all", ("zh", "全部允许"));
            public static LocString ALL_OFF = Current.Text("Clear all", ("zh", "全部关闭"));
            public static LocString LEFT = Current.Text("Left  {0}", ("zh", "剩余  {0}"));
            public static LocString LOCAL = Current.Text("Local  {0}", ("zh", "本地  {0}"));
            public static LocString WAIT = Current.Text("Waiting", ("zh", "待补足"));
            public static LocString PINNED = Current.Text("Pinned", ("zh", "固定"));
            public static LocString IS_PINNED = Current.Text("Pinned", ("zh", "已固定"));
            public static LocString NOT_PINNED = Current.Text("Not pinned", ("zh", "未固定"));
            public static LocString SORT_NAME = Current.Text("Name", ("zh", "名称"));
            public static LocString SORT_TYPE = Current.Text("Type", ("zh", "类型"));
            public static LocString SORT_QTY = Current.Text("Amount", ("zh", "存量"));
            public static LocString ASC = Current.Text("Asc", ("zh", "升序"));
            public static LocString DESC = Current.Text("Desc", ("zh", "降序"));
            public static LocString KG = Current.Text("kg", ("zh", "千克"));
            public static LocString JOULES = Current.Text("J", ("zh", "焦耳"));
            public static LocString UNIT = Current.Text("units", ("zh", "个"));
            public static LocString APPLY = Current.Text("Apply", ("zh", "应用"));
            public static LocString MAX_POWER = Current.Text("Power limit (W)", ("zh", "功率上限 (W)"));
            public static LocString FRESH = Current.Text("Freshness  {0:P0} – {1:P0}", ("zh", "新鲜度  {0:P0} – {1:P0}"));
            public static LocString AVAILABLE = Current.Text("In stock", ("zh", "有库存"));
            public static LocString CONFIGURED = Current.Text("Selected", ("zh", "已选"));
            public static LocString EDIT = Current.Text("Configure", ("zh", "设置"));
            public static LocString WATTS = Current.Text("{0} / {1}", ("zh", "{0} / {1}"));
            public static LocString DRAG = Current.Text("Drag to reorder", ("zh", "拖动调整顺序"));
            public static LocString QTY = Current.Text("Amount", ("zh", "数量"));
            public static LocString AUTO_POWER = Current.Text("Auto", ("zh", "自动"));
            public static LocString INVALID = Current.Text("Invalid amount", ("zh", "数量无效"));

            public static LocString TOTAL_SOLID = Current.Text("All solids", ("zh", "固体总量"));
            public static LocString TOTAL_LIQUID = Current.Text("All liquids", ("zh", "液体总量"));
            public static LocString TOTAL_GAS = Current.Text("All gases", ("zh", "气体总量"));
            public static LocString TEMP_SIGNAL = Current.Text("Network temperature", ("zh", "网络温度信号"));
            public static LocString NO_TEMPERATURE = Current.Text("No temperature data", ("zh", "无可测温库存"));
            public static LocString INVALID_TEMPERATURE = Current.Text("Enter −272.15 to 9725.85 °C", ("zh", "请输入 −272.15 至 9725.85 °C"));
            public static LocString TEMP_CONDITION = Current.Text("Send green when the network average is", ("zh", "网络均温满足以下条件时输出绿信号"));
            public static LocString SIGNAL = Current.Text("Vault sensor", ("zh", "异空间库存信号"));
            public static LocString SIGNAL_GREEN = Current.Text("Green when the condition is met", ("zh", "满足条件时输出绿色信号"));
            public static LocString SIGNAL_RED = Current.Text("Red otherwise", ("zh", "不满足时输出红色信号"));
            public static LocString READING = Current.Text("Stored  {0} {1}", ("zh", "库存  {0} {1}"));
            public static LocString THRESHOLD = Current.Text("Threshold", ("zh", "阈值"));

            public static LocString VAULT_DISPLAY = Current.Text("Vault Display Settings", ("zh", "库存显示设置"));
            public static LocString WINDOW = Current.Text("Terminal", ("zh", "终端"));
            public static LocString OPT_KEY = Current.Text("Toggle terminal", ("zh", "终端开关快捷键"));
            public static LocString KEY_HINT = Current.Text("Click and press an unused key. Esc clears it", ("zh", "点击后按一个未占用的键, Esc 清空"));
            public static LocString SORT_BY = Current.Text("Sort by", ("zh", "排序方式"));
            public static LocString OPT_WINDOWWIDTH = Current.Text("Window width", ("zh", "窗口宽度"));
            public static LocString OPT_WINDOWHEIGHT = Current.Text("Window height", ("zh", "窗口高度"));
            public static LocString OPT_TILEWIDTH = Current.Text("Card width", ("zh", "卡片宽度"));
            public static LocString OPT_ICONSIZE = Current.Text("Icon size", ("zh", "图标大小"));
            public static LocString OPT_GAP = Current.Text("Card spacing", ("zh", "卡片间隔"));
            public static LocString OPT_AMOUNTSIZE = Current.Text("Amount font size", ("zh", "存量字号"));
            public static LocString FIELDS = Current.Text("Card details", ("zh", "卡片信息"));
            public static LocString OPT_SHOWNAME = Current.Text("Name", ("zh", "名称"));
            public static LocString OPT_SHOWTEMP = Current.Text("Temperature", ("zh", "温度"));
            public static LocString OPT_SHOWGERMS = Current.Text("Germ count", ("zh", "病菌数"));
            public static LocString HUD = Current.Text("Pinned list", ("zh", "固定列表"));
            public static LocString OPT_ROWS = Current.Text("Visible rows (0 = auto)", ("zh", "显示行数 (0 自动)"));
            public static LocString OPT_ROWHEIGHT = Current.Text("Row height", ("zh", "行高"));
            public static LocString OPT_HEADERGAP = Current.Text("Space below header", ("zh", "标题下方间隔"));
            public static LocString OPT_FONTSIZE = Current.Text("Font size", ("zh", "字号"));
            public static LocString OPT_MEASUREROWS = Current.Text("Measure resource rows", ("zh", "按行测量资源列表"));
            public static LocString MASK = Current.Text("Backgrounds", ("zh", "遮罩"));
            public static LocString OPT_RESOURCESHADE = Current.Text("Resource background", ("zh", "资源背景"));
            public static LocString OPT_VAULTSHADE = Current.Text("Vault background", ("zh", "库存背景"));
            public static LocString OPT_RED = Current.Text("Red (%)", ("zh", "红色 (%)"));
            public static LocString OPT_GREEN = Current.Text("Green (%)", ("zh", "绿色 (%)"));
            public static LocString OPT_BLUE = Current.Text("Blue (%)", ("zh", "蓝色 (%)"));
            public static LocString OPT_OPACITY = Current.Text("List opacity (%)", ("zh", "列表不透明度 (%)"));
            public static LocString OPT_DIMMER = Current.Text("Dim behind terminal (%)", ("zh", "终端背后暗度 (%)"));
            public static LocString ON_HOVER = Current.Text("On hover", ("zh", "悬停显示"));
            public static LocString ON_CARD = Current.Text("Always", ("zh", "直接显示"));
            public static LocString HOVER_HINT = Current.Text("Point at a card to see details", ("zh", "鼠标悬停在卡片上查看"));
            public static LocString CARD_HINT = Current.Text("Show below the icon", ("zh", "在图标下方显示"));
            public static LocString FIT_WINDOW = Current.Text("Scales down to fit the screen", ("zh", "小屏幕自动缩放"));
            public static LocString GERMS = Current.Text("{0:N0} germs", ("zh", "病菌 {0:N0}"));
            public static LocString FILTER = Current.Text("Filter", ("zh", "过滤"));
            public static LocString EXACT = Current.Text("Exact", ("zh", "精确"));
            public static LocString SWEEP = Current.Text("Sweep only", ("zh", "仅限清扫"));
            public static LocString COLLECT = Current.Text("Auto-store", ("zh", "自动搬运"));
            public static LocString OTHERS = Current.Text("Other", ("zh", "其他"));
            public static LocString VAULT_LAYOUT_HINT = Current.Text(
                "Auto detects the resource layout. Try measuring rows if another mod changes the list height",
                ("zh", "自动识别资源列表布局. 其他模组改变列表高度时, 可切换到按行测量"));
            public static LocString VAULT_FIT = Current.Text("Fit rows to the available screen space", ("zh", "根据屏幕剩余空间自动调整行数"));

            public static LocString VAULT_EMPTY = Current.Text("No matching items", ("zh", "暂无匹配项"));
            public static LocString OUTPUT_VARIANTS = Current.Text("Click to toggle materials and germ variants. Selected items take turns, skipping empty stock",
                ("zh", "点击勾选或取消多种物资和菌种, 按选择顺序轮流输出, 缺货跳过"));
            public static LocString VAULT_CLEAR = Current.Text("Stop Output", ("zh", "停止输出"));
            public static LocString VAULT_IDLE = Current.Text("None selected", ("zh", "未选择"));
            public static LocString VAULT_WAIT = Current.Text("Empty, waiting for more", ("zh", "库存已空, 等待补充"));
            public static LocString VAULT_DETAILS = Current.Text("{0}\nStored: {1}\nAvailable stock temperature: {2}\nTotal germs: {3:N0}", ("zh", "{0}\n库存  {1}\n可用库存温度  {2}\n病菌总数  {3:N0}"));

            public static class PREFABS
            {
                private static readonly string Shared = Current.Text(
                    "Devices on the same network share stock across asteroids", ("zh", "同一网络的接口跨星球共享库存"));
                private static readonly string Input = Current.Text(
                    "Store all or one type of {0} from the pipe\nRemoving the port leaves the contents in the vault",
                    ("zh", "可接收全部或一种{0}, 容量不限\n拆除接口不会清空库存"));
                private static readonly string Output = Current.Text(
                    "Choose a {0} to send into the pipe\nWaits when stock runs out or the pipe is blocked",
                    ("zh", "选择一种{0}输出到管道\n库存不足或管道堵塞时自动等待"));

                public static class OVONIDIMENSIONALVAULTTEMPERATURESENSOR
                {
                    public static LocString NAME = Current.Text("Vault Temperature Sensor", ("zh", "异空间温度传感器"));
                    public static LocString DESC = Shared;
                    public static LocString EFFECT = Current.Text(
                        "Reads the selected network's average temperature, weighted by heat capacity. Sends green when the condition is met. No eligible stock sends red",
                        ("zh", "检测所选网络的热容量加权均温. 满足条件时发绿信号, 无可测温库存时发红信号"));
                }

                public static class OVONIDIMENSIONALVAULTSENSOR
                {
                    public static LocString NAME = Current.Text("Vault Sensor", ("zh", "异空间库存传感器"));
                    public static LocString DESC = Shared;
                    public static LocString EFFECT = Current.Text(
                        "Send a green signal when stored solids, liquids, gases or energy meet the set condition. Monitor a total or a single resource",
                        ("zh", "检测仓库中的固体、液体、气体或电量, 可选分类总量或单种物资. 满足条件时输出绿色信号, 否则输出红色信号"));
                }

                public static class OVONIDIMENSIONALVAULTSOLIDIN
                {
                    public static LocString NAME = Current.Text("Solid Deposit Station", ("zh", "固体存入台"));
                    public static LocString DESC = Shared;
                    public static LocString EFFECT = Current.Text("Collect selected items or exact amounts. Can be limited to Auto-Sweepers", ("zh", "按过滤条件或指定数量存入物品, 可设为仅机械臂供应"));
                }

                public static class OVONIDIMENSIONALVAULTSOLIDOUT
                {
                    public static LocString NAME = Current.Text("Solid Withdrawal Station", ("zh", "固体取出台"));
                    public static LocString DESC = Shared;
                    public static LocString EFFECT = Current.Text("Duplicants and Auto-Sweepers collect selected solids on demand from shared stock.", ("zh", "复制人和机械臂按需领取选定的固体，同网取出台共享库存。"));
                }

                public static class OVONIDIMENSIONALVAULTLIQUIDDEPOSIT
                {
                    public static LocString NAME = Current.Text("Liquid Deposit Station", ("zh", "液体存入台"));
                    public static LocString DESC = Shared;
                    public static LocString EFFECT = Current.Text("Collect selected bottled liquids or exact amounts. Auto-Sweepers can only handle some liquids, such as molten niobium", ("zh", "按过滤条件或指定重量存入瓶装液体. 机械臂仅能搬运部分液体, 如熔融铌"));
                }

                public static class OVONIDIMENSIONALVAULTLIQUIDWITHDRAW
                {
                    public static LocString NAME = Current.Text("Liquid Withdrawal Station", ("zh", "液体取出台"));
                    public static LocString DESC = Shared;
                    public static LocString EFFECT = Current.Text("Bottle selected liquids on demand. Auto-Sweepers can only handle some liquids, such as molten niobium", ("zh", "按需装瓶取出选定的液体. 机械臂仅能搬运部分液体, 如熔融铌"));
                }

                public static class OVONIDIMENSIONALVAULTGASDEPOSIT
                {
                    public static LocString NAME = Current.Text("Gas Deposit Station", ("zh", "气体存入台"));
                    public static LocString DESC = Shared;
                    public static LocString EFFECT = Current.Text("Collect selected gas canisters or request exact amounts", ("zh", "由复制人按过滤条件或指定重量送入罐装气体"));
                }

                public static class OVONIDIMENSIONALVAULTGASWITHDRAW
                {
                    public static LocString NAME = Current.Text("Gas Withdrawal Station", ("zh", "气体取出台"));
                    public static LocString DESC = Shared;
                    public static LocString EFFECT = Current.Text("Fill canisters with selected gases on demand", ("zh", "按需装罐取出选定的气体"));
                }

                public static class OVONIDIMENSIONALVAULTRADBOLTCOLLECTOR
                {
                    public static LocString NAME = Current.Text("Vault Radbolt Collector", ("zh", "异空间辐射收集器"));
                    public static LocString DESC = Current.Text("Even a fraction of a Radbolt goes straight into the vault.", ("zh", "不到一个粒子也能直接存进异空间仓库。"));
                    public static LocString EFFECT = Current.Text("Uses 60–480 W to collect radiation in its cell. A red signal pauses collection.", ("zh", "按所在格的辐射强度持续采集，耗电 60–480 W。红信号暂停采集。"));
                }

                public static class OVONIDIMENSIONALVAULTRADBOLTRECEIVER
                {
                    public static LocString NAME = Current.Text("Vault Radbolt Receiver", ("zh", "异空间粒子接收器"));
                    public static LocString DESC = Current.Text("Stores incoming Radbolts from generators and other devices in the shared vault.", ("zh", "接收原版发生器等外部设备射来的高能辐射粒子，直接存入共享仓库。"));
                    public static LocString EFFECT = Current.Text("Aim Radbolts at this cell. A red signal lets them pass through.", ("zh", "瞄准此格射入粒子。红信号时粒子直接穿过。"));
                }

                public static class OVONIDIMENSIONALVAULTRADBOLTEMITTER
                {
                    public static LocString NAME = Current.Text("Vault Radbolt Emitter", ("zh", "异空间粒子射出器"));
                    public static LocString DESC = Current.Text("Fires Radbolts from the vault in the chosen direction.", ("zh", "从共享仓库取出高能辐射粒子，向选定方向射出。"));
                    public static LocString EFFECT = Current.Text("Choose a direction and packet size. Fires every 2 s if stocked. Zero or a red signal stops firing.", ("zh", "选择方向和每次发射量。库存足够时每 2 秒射出一束，设为 0 或红信号停发。"));
                }

                public static class OVONIDIMENSIONALVAULTPOWERIN
                {
                    public static LocString NAME = Current.Text("Power Inlet", ("zh", "电力输入口"));
                    public static LocString DESC = Shared;
                    public static LocString EFFECT = Current.Text("Draw power from generators and batteries", ("zh", "持续吸收发电机和电池的电量"));
                }

                public static class OVONIDIMENSIONALVAULTPOWEROUT
                {
                    public static LocString NAME = Current.Text("Power Outlet", ("zh", "电力输出口"));
                    public static LocString DESC = Shared;
                    public static LocString EFFECT = Current.Text("Supply a circuit up to its safe wattage", ("zh", "按电路负载供电, 可限制功率"));
                }

                public static class OVONIDIMENSIONALVAULTRAILIN
                {
                    public static LocString NAME = Current.Text("Vault Rail Inlet", ("zh", "异空间固体输入口"));
                    public static LocString DESC = Shared;
                    public static LocString EFFECT = Current.Text("Store all solids or one selected item from a conveyor rail. Other cargo stays on the rail",
                        ("zh", "从运输轨道接收全部固体或一种指定物品. 不符合条件的货物留在轨道上"));
                }

                public static class OVONIDIMENSIONALVAULTRAILOUT
                {
                    public static LocString NAME = Current.Text("Vault Rail Outlet", ("zh", "异空间固体输出口"));
                    public static LocString DESC = Shared;
                    public static LocString EFFECT = Current.Text("Choose a stored solid to send onto a conveyor rail. Waits when the rail is blocked",
                        ("zh", "选择一种库存固体输出到运输轨道. 轨道堵塞时自动等待"));
                }

                public static class OVONIDIMENSIONALVAULTGASIN
                {
                    public static LocString NAME = Current.Text("Vault Gas Inlet", ("zh", "异空间气体输入口"));
                    public static LocString DESC = Shared;
                    public static LocString EFFECT = string.Format(Input, Current.Text("gas", ("zh", "气体")));
                }

                public static class OVONIDIMENSIONALVAULTGASOUT
                {
                    public static LocString NAME = Current.Text("Vault Gas Outlet", ("zh", "异空间气体输出口"));
                    public static LocString DESC = Shared;
                    public static LocString EFFECT = string.Format(Output, Current.Text("gas", ("zh", "气体")));
                }

                public static class OVONIDIMENSIONALVAULTLIQUIDIN
                {
                    public static LocString NAME = Current.Text("Vault Liquid Inlet", ("zh", "异空间液体输入口"));
                    public static LocString DESC = Shared;
                    public static LocString EFFECT = string.Format(Input, Current.Text("liquid", ("zh", "液体")));
                }

                public static class OVONIDIMENSIONALVAULTLIQUIDOUT
                {
                    public static LocString NAME = Current.Text("Vault Liquid Outlet", ("zh", "异空间液体输出口"));
                    public static LocString DESC = Shared;
                    public static LocString EFFECT = string.Format(Output, Current.Text("liquid", ("zh", "液体")));
                }
            }
        }
    }
}
