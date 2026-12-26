# 异空间仓库

跨星球共享物资、电量和高能辐射粒子, 无需中枢, 无容量上限. **向下箭头存, 向上箭头取**. 接口无需信号线, 接线后绿启红停

## 终端与网络

按 **Caps Lock** 或点 "异空间库存 > 详情". 支持名称、拼音和首字母搜索, 可按存量、名称或类型排序. 悬停查看数量、均温、病菌和新鲜度. 点卡片固定, 拖动侧栏排序. 点齿轮调整快捷键和布局

- **默认网络**接收旧档库存、原有接口和新建筑. 终端右上角点网络名, 用 **+** 新建 (名称唯一, 1–24 字), 或重命名当前网络. **−** 只能删除已清空且无建筑连接的自建网络
- 总览切网只切换库存视图和固定项. 要切换建筑所属网络, 在**建筑侧栏点网络名**或在设置窗口切换. 同网存取台、管道和轨道共享库存. 各网物资、热量、电量、粒子和传感器读数独立
- 切网时待领物资归还原网络. 复制同类建筑设置也会复制网络和输出温度
- 库存和过滤器按菌种区分, 如污染水和污染水(食物中毒). 旧规则涵盖所有菌种, 可重新选择

## 输出温度

在气液输出口、轨道输出口或取出台的侧栏输入摄氏温度, 点**应用**. 范围 1–9999 K, 受材料相变点限制. **留空并应用**恢复原温, 旧档默认原温

- 冷却出货会加热同网余货, 加热出货则带走热量. 按实际出货质量和材料比热结算. 100 千克 30°C 的水取出 10 千克 10°C 的水后, 余水约 32.22°C
- 侧栏均温按可换热库存的热容量加权. 即使按原温取走较热的水, 均温也会下降. 网络高于水的沸点时不能再冷却出水, 可设为高于原水温且低于沸点来降温
- 原温或指定温度与本批货物同温时可取完. 仅调温时需留至少 1 千克可换热库存. 热量无法平衡或会相变时暂停. 取出台备货时结算, 已调温待领的货物不再换热

## 接口与自动化

- **基地 > 存储**的存取台可选固体、瓶装液体或罐装气体, 默认全不选. 存入可自动搬运或仅限清扫. 食物保鲜, 不收活体
- 固体和液体存取台的**是否允许人力供应**默认勾选. 取消后仅机械臂可搬运原版支持的物资, 如瓶装熔融铌
- **精确模式**按重量或件数下单. 存入备齐整批后单次或连续搬运. 取出可限额、追加或不限量, 领取才扣额度. 过滤模式保留额度
- **运输、通风、水管**中建造轨道和气液接口. 输入默认全收, 可限定一种. 输出默认关闭, 选卡片供货, 堵塞时暂停. 轨道跳过预约物品. 同元素管道口轮流输出, 高压管须铺到出口格. 换元素前清空管道
- **电力**输入和输出分接不同电路. 输入口可能耗尽电池, 建议用智能电池控制. 仓库不会向已有可用输入口的电路供电. 输出按需匹配线路安全功率, 可限 0–1,000,000 W, 0 停供
- 在**辐射 (眼冒金星)**菜单建造粒子设备. 收集器耗电 60–480 W, 每 0.2 秒存入粒子, 可存小数. 接收器红信号时让粒子穿过. 射出器选方向和每束数量 (0–500, 默认 0 停发), 库存足够时每 2 秒发射一束
- **信号**中的两种传感器每 0.2 秒检测所选网络, 支持 >、<、>=、<=、=. 满足条件发绿信号
- **库存传感器**检测分类总量、电量、粒子或单项库存, 含待领物资. 默认固体 > 0. 选水并设 < 500 可检测缺水
- **温度传感器**检测网络均温 (默认 > 0°C, 精度 0.01°C). 点网络名切换, 在设置中输入阈值并应用. 无可换热库存时发红信号

---

# Dimensional Vault

Share supplies, power and Radbolts across asteroids without a hub or capacity limit. **Down arrows store, up arrows withdraw**. Ports work unwired or on green

## Terminal and networks

Press **Caps Lock** or open Dimensional Vault > Details. Search by name, pinyin or initials. Sort by amount, name or type. Hover for details, click to pin, drag pins to reorder. Use the gear for shortcuts and layout

- Old saves and new buildings use the **Default network**. Open the top-right network menu to rename or create (**+**, unique name, 1–24 characters). Use **−** to delete an empty custom network after disconnecting all devices
- The overview switches views and pins. Assign buildings in the **sidebar** or settings. Stations, pipes and rails share stock within a network. Each network has separate stock, heat, power, Radbolts and sensors
- Switching returns staged orders to the old network. Copying settings includes the network and outlet temperature
- Stock and filters distinguish germ types. Old rules cover all strains until changed

## Output temperature

Enter °C at a pipe outlet, rail outlet or withdrawal station and click **Apply**. Targets must stay within 1–9999 K and the material's phase limits. **Clear and apply** to restore original temperatures, the default for old saves

- Cooling a shipment heats stock and vice versa, based on mass and specific heat. Taking 10 kg at 10°C from 100 kg of water at 30°C leaves 90 kg at 32.22°C
- Removing warm stock lowers the heat-capacity-weighted average even at original temperature. Above boiling, the network cannot cool outgoing water. To remove heat, set output above stored water temperature but below boiling
- Original or matching temperatures can drain stock. Heating or cooling needs 1 kg left. Output pauses if heat cannot balance or a phase would change. Stations settle heat when staging orders and keep them at the target

## Ports and automation

- **Base > Storage** stations handle solids, bottled liquids and gas canisters. Filters start empty. Choose Auto-store or Sweep only. Food stays fresh. No live creatures
- Uncheck **Allow manual supply** on solid or liquid stations for Auto-Sweepers only. Only supported items move, e.g. bottled molten niobium
- **Exact mode** orders by mass or count. Deposit full batches once or repeatedly. Set, extend or remove withdrawal limits. Only pickups use quota. Filter mode preserves limits
- **Shipping, Ventilation and Plumbing** inlets accept all or one material. Outlets start off. Select a card to load. Blockages pause output. Rails skip reserved items. Matching pipe outlets take turns. Extend high-pressure pipes to the outlet cell and clear pipes before switching elements
- **Power** needs separate circuits. Inlets can drain batteries and block vault output on their circuit. Consider a Smart Battery. Outlets follow demand and safe wire ratings. Limit to 0–1,000,000 W, with 0 for off
- **Radiation (Spaced Out!)** collectors use 60–480 W and store fractional Radbolts every 0.2 s. Shots pass through receivers on red. Aim emitters and set 0–500 per shot (0 off by default). Stocked emitters fire every 2 s
- **Automation** sensors check the selected network every 0.2 s. Use >, <, >=, <= or = for green
- **Vault Sensor** checks totals, power, Radbolts or one item, including staged stock. Default is solids > 0
- **Vault Temperature Sensor** checks the network average (default > 0°C, precision 0.01°C). Choose a network and apply a threshold. No eligible stock sends red
