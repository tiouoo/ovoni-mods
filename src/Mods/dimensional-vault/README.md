# 异空间仓库

**在主星储存物资, 在另一颗星球直接取用**. 同一存档内的所有星球共享固体, 气体, 液体和电量, 无需中枢, 没有总容量上限

固体、气体和液体按菌种分开存放. 终端和过滤器中的 **污染水** 和 **污染水(食物中毒)** 可分别选择. 旧存档按现有病菌数据自动归类, 旧设置仍涵盖原物资的所有批次, 可重新点选指定菌种

## 跨星球调货

在两地建造对应接口, **向下箭头存, 向上箭头取**. 接口无需接线即可使用, 接入自动化线后仅在绿信号下工作

- 在 "基地 > 存储" 建造**存入台和取出台**, 勾选固体、瓶装液体或罐装气体 (默认全不选). 存入可选自动搬运或仅限清扫, 取出供复制人按需领取. 存取台无需接管, 与管道和轨道口共享库存. 食物保鲜, 不收活体
- **精确模式**按重量下单, 部分固体可按件数. 存入可单次或连续, 本地备齐整批后开始搬运. 取出可逐项限额、追加或不限量, 仅实际领取才扣减额度. 切回过滤模式保留额度
- 在 "运输" 建造**异空间固体输入口和输出口**, 接轨道自动存取. 输入默认全收, 可在 "设置" 中指定一种, 其余留在轨道上. 输出默认关闭, 选中库存物品后装载, 堵塞时暂停, 不取复制人已预约的物品
- 在 "通风" 和 "水管" 建造**气液管道口**. 输入默认全收, 可限定一种. 输出默认关闭, 按所选卡片供货, 同种元素的出口轮流工作. 每包容量取决于出口格的管道, 高压管须铺到该格. 换元素前请清空管道. 库内不换热、不相变, 病菌随货带出
- 请将**电力输入口和输出口**接入不同电路. 输入口会持续吸收电量, 可能耗尽电池储备, 建议用智能电池控制. 仓库不会向已有可用输入口的电路供电. 输出按需供电, 自动匹配线路安全功率, 也可限为 0-1,000,000 W, 0 为停供

## 按库存控制自动化

在 "信号" 菜单建造**异空间库存传感器**, 接上自动化线. 例如让水量低于 500 千克时开启水泵, 在传感器的 "设置" 中搜索并点选水, 选择 `<`, 输入 `500`, 点击 "应用"

- 可检测固体、液体、气体的总重量 (千克) 或电量 (焦耳), 也可点选单种已发现或已入库的物资. 可计件的单种固体按个数检测. 取出台上尚未领走的物资仍算库存
- 默认检测固体总量 `> 0`. 支持 `>`、`<`、`>=`、`<=`、`=`. 阈值可直接输入小数或科学计数法 (如 `1e12`), 无额外上限, 使用双精度数值
- 应用后立即生效, 此后每 0.2 秒游戏时间检测一次. 满足条件时输出绿色信号, 否则输出红色信号. 支持复制设置, 配置随存档保留

## 查库存和固定常用物品

按 **Caps Lock** 或点击 "异空间库存 > 详情". 按名称, 拼音或首字母搜索, 筛选有货或已固定项, 按存量, 名称或类型排序. 悬停查看精确数量, 均温, 病菌和新鲜度

点击卡片固定或取消固定. 终端按固定和未固定分组排序, 固定项在前. 类型默认按电量、液体、气体、固体排列, 点箭头反转. 侧栏可拖动排序. 固定项和排序随存档保留

点击齿轮或从主菜单、暂停菜单打开 "Ovoni 选项", 调整快捷键、窗口、卡片、字号、背景和行数. 录入时按 Esc 清空快捷键, 仍可从 "详情" 打开终端

---

# Dimensional Vault

**Store supplies on one asteroid and use them on another**. All worlds in a save share solids, gases, liquids and power with no central building or total capacity limit

Solids, gases and liquids are stored separately by germ type. Select **Polluted Water** and **Polluted Water(Food Poisoning)** independently in the terminal and filters. Existing saves use the germs recorded on each stack. Old rules cover all variants until you select a specific one

## Move resources between worlds

Build matching ports at each end. **Down arrows mark inlets, up arrows mark outlets**. Ports work unwired and require green when connected to automation

- Under Base > Storage, build **Deposit and Withdrawal Stations** for solids, bottled liquids or gas canisters. Filters start empty. Choose Auto-store or Sweep only for deposits. Duplicants collect items as needed. Stations share stock with pipes and rails but need neither. Food stays fresh. No live creatures
- **Exact mode** accepts orders by mass or unit count. Deposit one full batch or repeat. Set, extend or remove withdrawal limits per item. Only pickups use quota. Filter mode preserves limits
- Under Shipping, connect **Vault Rail Inlets and Outlets** to conveyor rails. Inlets accept all solids by default. Choose one item to leave other cargo on the rail. Outlets start off. Select a stored item to load automatically. Blocked rails pause loading. Reserved items stay available to duplicants
- **Gas and liquid ports** are under Ventilation and Plumbing. Inlets accept all or one element. Outlets start off. Select a stock card to begin. Matching outlets take turns. The pipe at the outlet sets packet size, so extend high-pressure pipes to that cell. Clear pipes before switching. Stored fluids retain germs, temperature and phase
- Connect **power** inlets and outlets to separate circuits. Inlets can drain batteries, so consider a Smart Battery for control. An active inlet blocks vault output on that circuit. Outlets follow demand and safe wire ratings. Set a limit of 0-1,000,000 W or use 0 to stop

## Automate by stock level

Build a **Vault Sensor** under Automation > Sensors and connect automation wire. To run a pump when less than 500 kg of water remains, open Configure, find and select Water, choose `<`, enter `500` and click Apply

- Monitor total solid, liquid or gas mass (kg), stored energy (J), or a single discovered or stored resource. Countable solids use units when selected individually. Items waiting at withdrawal stations still count
- The default is total solids `> 0`. Choose `>`, `<`, `>=`, `<=` or `=`. Enter a decimal or scientific notation such as `1e12`. Thresholds use double precision with no additional cap
- Applying updates the signal immediately, then every 0.2 seconds of game time. A matching condition sends green, otherwise red. Settings can be copied and persist in the save

## Find and pin stock

Press **Caps Lock** or open Dimensional Vault > Details. Search by name, pinyin or initials, filter by availability or pins, and sort by amount, name or type. Hover for precise quantities, average temperature, germs and freshness

Click cards to pin or unpin. Pinned cards sort first. Type sorts power, liquids, gases, then solids. Click the arrow to reverse. Drag to reorder the sidebar separately. Pins and sorting persist in your save

Use the gear or Ovoni Options on the main or pause menu to adjust the hotkey, window, cards, fonts, backgrounds and row count. Press Esc while binding to clear the hotkey. Details still opens the terminal
