# 异空间仓库

跨星球共享物资、电量和高能辐射粒子, 无需中枢, 无容量上限. **向下箭头存, 向上箭头取**. 接口无需信号线, 接线后绿启红停

## 终端与网络

按 **Caps Lock** 或点 "异空间库存 > 详情". 支持名称、拼音和首字母搜索, 可按存量、名称或类型排序. 悬停查看数量、均温、病菌和新鲜度. 点卡片固定, 拖动侧栏排序. 点齿轮调整快捷键和布局

- **默认网络**接收旧档库存、原有接口和新建筑. 终端右上角点网络名, 用 **+** 新建 (名称唯一, 1–24 字), 或重命名当前网络. **−** 只能删除已清空且无建筑连接的自建网络
- 总览切网只切换库存视图和固定项. 要切换建筑所属网络, 在**建筑侧栏点网络名**或在设置窗口切换. 同网存取台、管道和轨道共享库存. 各网物资、热量、电量、粒子和传感器读数独立
- **转移物资** 点终端右上角双箭头, 选择源和目标网络. 全选或筛选后点选物品, 可逐项输入数量, 留空转移全部可用量. 点**确定转移**生效. 电量和小数粒子也能转移, 待领取物资除外
- 切网时待领物资归还原网. 复制设置包括网络和原始额度
- 库存和过滤器按菌种区分, 如污染水和污染水(食物中毒). 旧规则涵盖所有菌种, 可重新选择
- 物品卡显示可用库存温度, 悬停可看待领量. 网络均温按热容量加权, 含待领物资

## 接口与自动化

- **基地 > 存储**的存取台可选固体、瓶装液体或罐装气体, 默认全不选. 存入可自动搬运或仅限清扫. 食物保鲜, 不收活体
- 固体和液体台默认**允许人力供应**. 取消后仅机械臂可搬运原版支持的物资, 如瓶装熔融铌
- **固体优先级** 存入台只从更低优先级的储物箱收货. 取出台只补给更高优先级的箱子, 跳过同网存入台会收回的物品
- **固液气按需取货** 有任务才装瓶或装罐. 复制人、飞寻机和机械臂就近取货, 取消后归还. 支持种植、进食、移动电源和两种齿轮膏. 放行服饰或气压服后可直接指派穿戴
- 火箭内补给气压服时, 让同一台机械臂覆盖取出台和存放柜. 在同网取出台勾选气压服, 并向空柜发出运送请求. 读档时自动收回闲置物资
- **精确模式**按重量或件数下单. 存入备齐整批后单次或连续搬运. 取出可限额、追加或不限量, 领取才扣额度. 过滤模式保留额度
- **运输、通风、水管**中建造轨道和气液接口. 输入默认全收, 可限定一种. 输出默认关闭. 可多选不同物资和菌种, 再点取消. 按勾选顺序轮流出货, 缺货跳过, 堵塞暂停. 轨道跳过预约物品. 多种气体或液体会共用管道. 高压管须铺到出口格
- **电力**输入和输出分接不同电路. 输入口可能耗尽电池, 建议用智能电池控制. 仓库不会向已有可用输入口的电路供电. 同线输入口平分实收电量. 输出共享线路安全功率, 可限 0–1,000,000 W, 0 停供
- 在**辐射 (眼冒金星)**菜单建造粒子设备. 收集器耗电 60–480 W, 每 0.2 秒存入粒子, 可存小数. 接收器红信号时让粒子穿过. 射出器选方向和每束数量 (0–500, 默认 0 停发), 库存足够时每 2 秒发射一束
- **信号**中的两种传感器每 0.2 秒检测所选网络, 支持 >、<、>=、<=、=. 满足条件发绿信号
- **库存传感器**检测分类总量、电量、粒子或单项库存, 含待领物资. 默认固体 > 0. 选水并设 < 500 可检测缺水
- **温度传感器**检测网络均温 (默认 > 0°C, 精度 0.01°C). 点网络名切换, 在设置中输入阈值并应用. 无可测温库存时发红信号

---

# Dimensional Vault

Share supplies, power and Radbolts across asteroids without a hub or capacity limit. **Down arrows store, up arrows withdraw**. Ports work unwired or on green

## Terminal and networks

Press **Caps Lock** or open Dimensional Vault > Details. Search by name, pinyin or initials. Sort by amount, name or type. Hover for details, click to pin, drag pins to reorder. Use the gear for shortcuts and layout

- Old saves and new builds use the **Default network**. Top right, rename or create (**+**, unique, 1–24 characters). **−** removes empty, disconnected custom networks
- The overview switches views and pins. Assign ports in the **sidebar** or settings. Networks isolate stock, heat, power, Radbolts and sensors
- **Transfer** Use the double arrow to choose two networks. Select all or filter and pick items. Enter amounts or leave blank for all available stock, then confirm. Includes power and fractional Radbolts. Pending pickups stay behind
- Switching returns pending items. Copying includes network and original limits
- Stock and filters distinguish germ types. Old rules cover all strains until changed
- Cards show available stock temperature. Hover for pending amounts. Network temperature includes pending items, weighted by heat capacity

## Ports and automation

- **Base > Storage** stations handle solids, bottled liquids and gas canisters. Filters start empty. Choose Auto-store or Sweep only. Food stays fresh. No live creatures
- Disable **Allow manual supply** for sweeper-only solid or liquid handling (e.g. bottled molten niobium)
- **Solid priorities** Deposits pull from lower-priority bins. Withdrawals supply higher-priority bins and avoid return loops
- **On demand** Duplicants, Flydos and sweepers use the nearest eligible station. Bottles and canisters are filled on request. Cancellations return stock. Supports planting, meals, Power Banks, Gear Balm and equipment assignment
- For rocket suits, cover station and docks with one sweeper. Allow suits and request delivery at empty docks. Loading returns idle stock
- **Exact mode** orders by mass or count. Deposit full batches once or repeatedly. Set, extend or remove withdrawal limits. Only pickups use quota. Filter mode preserves limits
- **Shipping, Ventilation and Plumbing** inlets accept all or one material. Click to toggle multiple materials and germ variants. Outlets cycle in selection order, skip empty stock and pause when blocked. Rails skip reservations. Selected gases or liquids share a pipe. Extend high-pressure pipes to the outlet
- **Power** needs separate circuits. Inlets share incoming energy equally, can drain batteries and block vault output on their circuit. Outlets share the safe wire rating. Limit to 0–1,000,000 W, with 0 for off
- **Radiation (Spaced Out!)** collectors use 60–480 W and store fractional Radbolts every 0.2 s. Shots pass through receivers on red. Aim emitters and set 0–500 per shot (0 off by default). Stocked emitters fire every 2 s
- **Automation** sensors check the network every 0.2 s. Use >, <, >=, <= or = for green
- **Vault Sensor** checks totals, power, Radbolts or one item, including staged stock. Default is solids > 0
- **Vault Temperature Sensor** checks the network average (default > 0°C, precision 0.01°C). Red if no eligible stock
