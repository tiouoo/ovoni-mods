# 异空间仓库

**在主星储存物资, 在另一颗星球直接取用**. 同一存档内的所有星球共享固体, 气体, 液体和电量, 无需中枢, 没有总容量上限

## 跨星球调货

在两地建造对应接口, **向下箭头存, 向上箭头取**. 接口无需接线即可使用, 接入自动化线后仅在绿信号下工作

- 在 "基地 > 存储" 中建造**固体存入台、液体存入台、气体存入台**和对应的**取出台**. 默认不勾选任何物品. 存入台可选自动搬运或仅限清扫, 取出台勾选后供复制人按需取用. 食物入库保鲜, 不接收活体
- **液体用瓶装, 气体用罐装**. 复制人可从手压泵取水送到液体存入台, 也可从液体取出台取水供其他建筑使用. 存取台无需接管, 与同类管道口共享库存
- 六座台都支持**精确模式**. 气液按重量下单, 固体按重量或件数下单. 存入可单次或连续, 本地备齐整批物品后开始搬运. 取出可逐项限额、追加或不限量供应, 只有实际取走才扣减额度. 切回过滤模式会保留额度
- 在 "运输" 中建造**异空间固体输入口和输出口**, 直接连接运输轨道, 无需复制人搬运. 输入口默认接收全部固体, 也可在 "设置" 中指定一种, 不符合条件的货物留在轨道上. 输出口默认关闭, 选中一种库存物品后开始装载, 堵塞时暂停. 与固体存取台共享库存, 优先保留复制人已预约的物品
- 在 "通风" 和 "水管" 中建造**气液管道口**. 输入口默认全部接收, 也可限定一种. 输出默认关闭, 选中库存元素才供货, 多个出口轮流供应同一元素. 每包按出口所在格的管道容量输出, 使用高压管道时请将高压管直接铺到出口格. 更换元素前请清空管道. 库内不换热, 不相变, 病菌随货带出
- 请将**电力输入口和输出口**接入不同电路. 输入口会持续吸收电量, 可能耗尽电池储备, 建议用智能电池控制. 仓库不会向已有可用输入口的电路供电. 输出按需供电, 自动匹配线路安全功率, 也可限为 0-1,000,000 W, 0 为停供

## 按库存控制自动化

在 "信号" 菜单建造**异空间库存传感器**, 接上自动化线. 例如让水量低于 500 千克时开启水泵, 在传感器的 "设置" 中搜索并点选水, 选择 `<`, 输入 `500`, 点击 "应用"

- 可检测固体、液体、气体的总重量 (千克) 或电量 (焦耳), 也可点选单种已发现或已入库的物资. 可计件的单种固体按个数检测. 取出台上尚未领走的物资仍算库存
- 默认检测固体总量 `> 0`. 支持 `>`、`<`、`>=`、`<=`、`=`. 阈值可直接输入小数或科学计数法 (如 `1e12`), 无额外上限, 使用双精度数值
- 应用后立即生效, 此后每 0.2 秒游戏时间检测一次. 满足条件时输出绿色信号, 否则输出红色信号. 支持复制设置, 配置随存档保留

## 查库存和固定常用物品

按 **Caps Lock** 或点击 "异空间库存 > 详情". 按名称, 拼音或首字母搜索, 筛选有货或已固定项, 按存量, 名称或类型排序. 悬停查看精确数量, 均温, 病菌和新鲜度

点击卡片固定到侧栏, 再次点击取消固定. 终端先显示固定项, 固定和未固定两组各自按所选方式排序. 切到类型排序时默认降序, 依次为电量、液体、气体、固体, 点击方向箭头可反转. 侧栏可单独拖动排序. 固定项和排序随存档保留. 录入快捷键时按 Esc 可清空, 保存后仍可从 "详情" 打开终端. 点击齿轮或打开主菜单、暂停菜单中的 "Ovoni 选项", 可调整快捷键, 窗口, 卡片信息, 字号, 背景和列表行数

---

# Dimensional Vault

**Store supplies on one asteroid and use them on another**. All worlds in a save share solids, gases, liquids and power with no central building or total capacity limit

**Legacy ports and stock cannot be migrated**. Before upgrading or uninstalling, back up, withdraw everything with the current version, dismantle the ports and save separately. Removing ports alone leaves stock in the vault

## Move resources between worlds

Build matching ports at each end. **Down arrows mark inlets, up arrows mark outlets**. Ports work unwired and require green when connected to automation

- Build **Deposit Stations** and **Withdrawal Stations** for solids, liquids and gases under Base > Storage. Filters start empty. Choose Auto-store or Sweep only for deposits. Duplicants collect selected supplies as needed. Food stays fresh. Live creatures are excluded
- Duplicants carry **liquids in bottles and gases in canisters**. They can bring water from a Pitcher Pump to a Liquid Deposit Station or collect it from a Liquid Withdrawal Station for other buildings. Stations share stock with pipe ports and need no pipes
- All six stations support **Exact mode**. Order by mass or, for countable solids, by count. Send one batch or repeat as full batches become available. Set, extend or remove withdrawal limits per item. Only actual pickups count toward a limit. Switching to Filter keeps your quotas
- Under Shipping, connect a **Vault Rail Inlet and Outlet** to conveyor rails to move solids without duplicants. Inlets accept all solids by default. Select one item in Configure to leave other cargo on the rail. Outlets start off. Select a stored item to begin loading. A blocked rail pauses output. Rails share stock with solid stations and leave reserved items for duplicants
- **Gas and liquid** ports are under Ventilation and Plumbing. Inlets accept everything or one element. Outlets start off. Select a stored element to begin. Matching outlets take turns. Packet size follows the pipe at the outlet cell, so run high-pressure pipe all the way to the outlet. Clear pipes before switching. Stored fluids retain germs without exchanging heat or changing phase
- Connect **power** inlets and outlets to separate circuits. Inlets can drain batteries, so consider a Smart Battery for control. An active inlet blocks vault output on that circuit. Outlets follow demand and safe wire ratings. Set a limit of 0-1,000,000 W or use 0 to stop

## Automate by stock level

Build a **Vault Sensor** under Automation > Sensors and connect automation wire. To run a pump when less than 500 kg of water remains, open Configure, find and select Water, choose `<`, enter `500` and click Apply

- Monitor total solid, liquid or gas mass (kg), stored energy (J), or a single discovered or stored resource. Countable solids use units when selected individually. Items waiting at withdrawal stations still count
- The default is total solids `> 0`. Choose `>`, `<`, `>=`, `<=` or `=`. Enter a decimal or scientific notation such as `1e12`. Thresholds use double precision with no additional cap
- Applying updates the signal immediately, then every 0.2 seconds of game time. A matching condition sends green, otherwise red. Settings can be copied and persist in the save

## Find and pin stock

Press **Caps Lock** or open Dimensional Vault > Details. Search by name, pinyin or initials, filter by availability or pins, and sort by amount, name or type. Hover for precise quantities, average temperature, germs and freshness

Click a card to pin or unpin it. Pinned cards appear first in the terminal. Both groups follow the selected sort. Selecting Type defaults to descending order, from power to liquids, gases and solids. Click the arrow to reverse it. Drag to reorder the sidebar independently. Pins and order persist in your save. Press Esc while binding to clear the shortcut. After saving, Details still opens the terminal. Use the gear or open Ovoni Options on the main or pause menu to customize the hotkey, window, card details, fonts, backgrounds and row count
