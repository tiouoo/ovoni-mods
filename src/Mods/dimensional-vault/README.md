# 异空间仓库

**在主星储存物资, 在另一颗星球直接取用**. 同一网络共享物资、电量和高能辐射粒子, 无需中枢, 无总量上限

库存按菌种分开. 终端和过滤器可分别选择**污染水**和**污染水(食物中毒)**. 旧档自动归类, 旧规则涵盖所有菌种, 可重新点选

## 分网存取

- 旧档的全部库存和接口自动沿用**默认网络**. 按 Caps Lock, 在终端右上角的排序框左侧打开网络菜单. 点 **+** 创建并切换, 输入 1–24 字的不重复名称. 可重命名当前网络. **−** 只能删除没有库存、余额或已连接建筑的自建网络
- 从终端总览切换只改变查看的库存和侧栏固定项. 要改变建筑的接入网络, 在建筑侧栏点网络名, 或在它的设置窗口切换. 同网存取台、管道和轨道共享物资. 不同网络的物资、热量、电量、粒子、传感器读数和固定项彼此独立
- 切网时待领取的物资归还原网络. 新建建筑默认接入默认网络. 复制同类建筑设置会一并复制网络和输出温度

## 指定输出温度

液体、气体、固体输出口和取出台的侧栏可输入摄氏温度, 点**应用**生效. **留空并应用**恢复原温, 旧档也默认按原温输出. 每个出口单独设置, 允许范围为 1–9999 K (约 −272.15 至 9725.85 °C), 还须符合物态限制

- 冷却出货会加热同网余货, 加热出货则会冷却余货. 按实际出货质量和各材料比热计算. 例如 100 千克 30°C 的水, 取出 10 千克 10°C 的水后, 剩余 90 千克约为 32.22°C
- 侧栏均温按热容量加权. 若网络已高于水的沸点, 不能再冷却出水. 可将出水温度调到高于原水温、低于沸点, 带走热量. 相变温度取自游戏中的实际材料
- 指定温度时, 余货须至少有 1 千克可参与换热. 无法承担温差、出货或余货会跨越相变点时暂停, 不会自动改用原温. 取出台在备货时结算, 已调温待领的货物不再参与换热. 要取完最后一批, 可恢复原温

## 跨星球调货

在两地建造对应接口, **向下箭头存, 向上箭头取**. 接口无需接线即可使用, 接入自动化线后仅在绿信号下工作

- 在 "基地 > 存储" 建造**存入台和取出台**, 勾选固体、瓶装液体或罐装气体 (默认全不选). 存入可选自动搬运或仅限清扫, 取出供复制人按需领取. 存取台无需接管, 与管道和轨道口共享库存. 食物保鲜, 不收活体
- **精确模式**按重量下单, 部分固体可按件数. 存入可单次或连续, 本地备齐整批后开始搬运. 取出可逐项限额、追加或不限量, 仅实际领取才扣减额度. 切回过滤模式保留额度
- 在 "运输" 建造**固体输入口和输出口**接轨道. 输入默认全收, 可指定一种, 其余留在轨道. 输出默认关闭, 选中物品后装载, 堵塞时暂停, 跳过已预约物品
- 在 "通风" 和 "水管" 建造**气液管道口**. 输入默认全收, 可限定一种. 输出默认关闭, 按所选卡片供货, 同种元素的出口轮流工作. 每包容量取决于出口格的管道, 高压管须铺到该格. 换元素前请清空管道. 库内无被动换热或相变, 病菌随货带出
- 请将**电力输入口和输出口**接入不同电路. 输入口会持续吸收电量, 可能耗尽电池储备, 建议用智能电池控制. 仓库不会向已有可用输入口的电路供电. 输出按需供电, 自动匹配线路安全功率, 也可限为 0-1,000,000 W, 0 为停供

## 高能辐射粒子 (眼冒金星)

在 "辐射" 菜单建造. 接信号线后绿启红停

- **异空间辐射收集器**接电后按所在格辐射强度采集, 耗电 60–480 W. 每 0.2 秒直接存入小数, 无需攒满 50 个. 点击终端的粒子卡片可固定查看
- **异空间粒子接收器**可接收原版发生器等外部设备射来的粒子. 瞄准接收器所在格, 红信号时粒子穿过
- **异空间粒子射出器**先选方向, 再设每束数量 (默认 0 停发, 上限 500). 库存足够时每 2 秒发射一束. 注意避开复制人

## 按库存控制自动化

在 "信号" 建造**异空间库存传感器**并接线. 例如要在水不足 500 千克时开启水泵, 点选水, 设为 `< 500` 并应用

- 检测固体、液体、气体总量 (千克)、电量 (焦耳)、粒子或单种物资. 可计件固体按个数检测. 待领取的物资仍算库存
- 默认固体总量 `> 0`. 支持 `>`、`<`、`>=`、`<=`、`=`, 双精度阈值可输入小数或科学计数法
- 应用时及此后每 0.2 秒检测, 满足条件发绿信号, 否则发红信号. 设置可复制, 随存档保留

## 查库存和固定常用物品

按 **Caps Lock** 或点击 "异空间库存 > 详情". 按名称, 拼音或首字母搜索, 筛选有货或已固定项, 按存量, 名称或类型排序. 悬停查看精确数量, 均温, 病菌和新鲜度

点击卡片固定或取消固定. 终端按固定和未固定分组排序, 固定项在前. 类型默认按电量、粒子、液体、气体、固体排列, 点箭头反转. 侧栏可拖动排序. 固定项和排序随存档保留

点击齿轮或从主菜单、暂停菜单打开 "Ovoni 选项", 调整快捷键、窗口、卡片、字号、背景和行数. 录入时按 Esc 清空快捷键, 仍可从 "详情" 打开终端

---

# Dimensional Vault

**Share supplies, power and Radbolts across asteroids** with no hub or capacity limit

Stock and filters distinguish germ types, e.g. **Polluted Water** and **Polluted Water(Food Poisoning)**. Old saves group by existing germs. Old rules cover all variants until changed

## Separate networks

- Old stock, existing ports and new buildings use the **Default network**. Press Caps Lock and open the network menu next to Sort. Use **+** to create and select a network with a unique name of 1–24 characters. Rename the current network or use **−** to delete an empty custom network after disconnecting all devices
- Switching the overview changes the displayed stock and sidebar pins. To connect a device, click its network name in the sidebar or switch networks in its settings. Stations, pipes and rails share stock on the same network. Each network has its own inventory, heat, power, Radbolts, sensors and pins
- Switching a station returns staged withdrawals to the previous network. Copying settings between matching buildings also copies the network and output temperature

## Set an output temperature

Enter a temperature in °C in the sidebar of a pipe outlet, rail outlet or withdrawal station and click **Apply**. Clear the field and apply to restore original temperatures, the default for old saves. The input range is 1–9999 K (about −272.15 to 9725.85 °C), subject to material phase limits

- Cooling a shipment heats the remaining stock. Heating it draws heat from that stock. The exchange uses actual shipment mass and material specific heat. Taking 10 kg of water at 10°C from 100 kg at 30°C leaves 90 kg at about 32.22°C
- The sidebar average is weighted by heat capacity. Above the boiling point of water, a network cannot cool outgoing water. Set the outlet above the stored water temperature but below boiling to draw heat out. Phase limits come from the game
- Controlled output pauses if less than 1 kg of eligible stock would remain, heat cannot be balanced or a phase boundary would be crossed. Withdrawal stations exchange heat when staging supplies. Conditioned orders keep their temperature until collected. Clear the setpoint to withdraw the last batch

## Move resources between worlds

Build matching ports at each end. **Down arrows mark inlets, up arrows mark outlets**. Ports work unwired and require green when connected to automation

- Under Base > Storage, build **Deposit and Withdrawal Stations** for solids, bottled liquids or gas canisters. Filters start empty. Choose Auto-store or Sweep only for deposits. Duplicants collect items as needed. Stations share stock with pipes and rails but need neither. Food stays fresh. No live creatures
- **Exact mode** accepts orders by mass or unit count. Deposit one full batch or repeat. Set, extend or remove withdrawal limits per item. Only pickups use quota. Filter mode preserves limits
- Under Shipping, **Rail Inlets** accept all or one solid. Other items stay on the rail. **Rail Outlets** start off. Pick an item to load it. Blocked rails pause loading. Reserved items stay put
- **Gas and liquid ports** are under Ventilation and Plumbing. Inlets accept all or one element. Outlets start off. Select a stock card to begin. Matching outlets take turns. The pipe at the outlet sets packet size, so extend high-pressure pipes to that cell. Clear pipes before switching. Stored fluids retain germs and phase, with no passive heat exchange
- Connect **power** inlets and outlets to separate circuits. Inlets can drain batteries, so consider a Smart Battery for control. An active inlet blocks vault output on that circuit. Outlets follow demand and safe wire ratings. Set a limit of 0-1,000,000 W or use 0 to stop

## Radbolts (Spaced Out!)

Build under Radiation. All three devices accept automation signals

- **Vault Radbolt Collector** uses 60–480 W depending on local radiation. Fractions go straight into storage every 0.2 s. Pin the Radbolts card to watch it grow
- **Vault Radbolt Receiver** stores shots from vanilla generators or other sources. Aim at its cell. Red lets them pass
- **Vault Radbolt Emitter** fires every 2 s when stocked. Aim away from Duplicants, then set the packet size up to 500. Zero stops firing (default)

## Automate by stock level

Wire a **Vault Sensor** under Automation. For a pump that runs below 500 kg of water, select Water, set `< 500` and apply

- Monitor solids, liquids or gases (kg), energy (J), Radbolts or one resource. Countable solids use units. Staged items still count
- Defaults to solids `> 0`. Use `>`, `<`, `>=`, `<=` or `=` with decimal or scientific notation (double precision)
- Checks on Apply and every 0.2 s. Green if true, red otherwise. Settings can be copied and saved

## Find and pin stock

Press **Caps Lock** or open Dimensional Vault > Details. Search by name, pinyin or initials, filter by availability or pins, and sort by amount, name or type. Hover for precise quantities, average temperature, germs and freshness

Click to pin or unpin. Pins sort first. Type order is power, Radbolts, liquids, gases, solids. Reverse with the arrow. Drag sidebar rows to reorder. Pins and sorting persist

Adjust the shortcut, layout and backgrounds via the gear or Ovoni Options. Esc clears the shortcut. Details always works
