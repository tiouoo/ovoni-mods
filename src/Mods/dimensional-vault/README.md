# 异空间仓库

**在主星储存物资, 在另一颗星球直接取用**. 同一存档内的所有星球共享固体, 气体, 液体和电量, 无需中枢, 没有总容量上限

**旧版库存和接口无法继承**. 升级或卸载前请备份, 用当前版本取出全部资源, 拆除接口并另存. 只拆接口不会清空库存

## 跨星球调货

在两地建造对应接口, **向下箭头存, 向上箭头取**. 接口无需接线即可使用, 接入自动化线后仅在绿信号下工作

- 在 "基地 > 存储" 中建造**固体存入台、液体存入台、气体存入台**和对应的**取出台**. 默认不勾选任何物品. 存入台可选自动搬运或仅限清扫, 取出台勾选后供复制人按需取用. 食物入库保鲜, 不接收活体
- **液体用瓶装, 气体用罐装**. 复制人可从手压泵取水送到液体存入台, 也可从液体取出台取水供其他建筑使用. 存取台无需接管, 与同类管道口共享库存
- 六座台都支持**精确模式**. 气液按重量下单, 固体按重量或件数下单. 存入可单次或连续, 本地备齐整批物品后开始搬运. 取出可逐项限额、追加或不限量供应, 只有实际取走才扣减额度. 切回过滤模式会保留额度
- 在 "通风" 和 "水管" 中建造**气液管道口**. 输入口默认全部接收, 也可限定一种. 输出默认关闭, 选中库存元素才供货, 多个出口轮流供应同一元素. 更换元素前请清空管道. 库内不换热, 不相变, 病菌随货带出
- 请将**电力输入口和输出口**接入不同电路. 输入口会持续吸收电量, 可能耗尽电池储备, 建议用智能电池控制. 仓库不会向已有可用输入口的电路供电. 输出按需供电, 自动匹配线路安全功率, 也可限为 0-1,000,000 W, 0 为停供

## 查库存和固定常用物品

按 **Caps Lock** 或点击 "异空间库存 > 详情". 按名称, 拼音或首字母搜索, 筛选有货或已固定项, 按存量, 名称或类型排序. 悬停查看精确数量, 均温, 病菌和新鲜度

点击卡片固定到侧栏, 再次点击取消固定. 终端先显示固定项, 固定和未固定两组各自按所选方式排序. 切到类型排序时默认降序, 依次为电量、液体、气体、固体, 点击方向箭头可反转. 侧栏可单独拖动排序. 固定项和排序随存档保留. 录入快捷键时按 Esc 可清空, 保存后仍可从 "详情" 打开终端. 点击齿轮可调整快捷键, 窗口, 卡片信息, 字号, 背景和列表行数

---

# Dimensional Vault

**Store supplies on one asteroid and use them on another**. All worlds in a save share solids, gases, liquids and power with no central building or total capacity limit

**Legacy ports and stock cannot be migrated**. Before upgrading or uninstalling, back up, withdraw everything with the current version, dismantle the ports and save separately. Removing ports alone leaves stock in the vault

## Move resources between worlds

Build matching ports at each end. **Down arrows mark inlets, up arrows mark outlets**. Ports work unwired and require green when connected to automation

- Build **Deposit Stations** and **Withdrawal Stations** for solids, liquids and gases under Base > Storage. Filters start empty. Choose Auto-store or Sweep only for deposits. Duplicants collect selected supplies as needed. Food stays fresh. Live creatures are excluded
- Duplicants carry **liquids in bottles and gases in canisters**. They can bring water from a Pitcher Pump to a Liquid Deposit Station or collect it from a Liquid Withdrawal Station for other buildings. Stations share stock with pipe ports and need no pipes
- All six stations support **Exact mode**. Order by mass or, for countable solids, by count. Send one batch or repeat as full batches become available. Set, extend or remove withdrawal limits per item. Only actual pickups count toward a limit. Switching to Filter keeps your quotas
- **Gas and liquid** ports are under Ventilation and Plumbing. Inlets accept everything or one element. Outlets start off. Select a stored element to begin. Matching outlets take turns. Clear pipes before switching. Stored fluids retain germs without exchanging heat or changing phase
- Connect **power** inlets and outlets to separate circuits. Inlets can drain batteries, so consider a Smart Battery for control. An active inlet blocks vault output on that circuit. Outlets follow demand and safe wire ratings. Set a limit of 0-1,000,000 W or use 0 to stop

## Find and pin stock

Press **Caps Lock** or open Dimensional Vault > Details. Search by name, pinyin or initials, filter by availability or pins, and sort by amount, name or type. Hover for precise quantities, average temperature, germs and freshness

Click a card to pin or unpin it. Pinned cards appear first in the terminal. Both groups follow the selected sort. Selecting Type defaults to descending order, from power to liquids, gases and solids. Click the arrow to reverse it. Drag to reorder the sidebar independently. Pins and order persist in your save. Press Esc while binding to clear the shortcut. After saving, Details still opens the terminal. Use the gear to customize the hotkey, window, card details, fonts, backgrounds and row count
