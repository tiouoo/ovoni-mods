# 配方库存控制

**按库存自动补货, 为其他生产线预留原料**. 例如, 可设为低于 100 kg 时开工, 补至 300 kg 后停产

- 选定配方后, 打开 "库存控制 > 产物控制", 设置启停阈值并点击 "应用". 每个配方单独设置, 堆肥堆等连续生产建筑按整台控制. 规则随存档保存, 可复制给同类建筑
- **多种产物**可分别设置启动和停止条件, 用 "且 / 或" 组合. 支持 kg, 吨, 件数, 也可按目标百分比重启. 条件冲突时优先停止
- **原料保底**可单独开启. 所有选中原料都高于下限才开工. 保底不会锁住库存, 整批生产可能越过下限
- 默认每 2 个游戏秒扫描一次 (全局可调 1-60 秒). 只统计本星球库存, 含气液储库, 排除管道和环境中的气液. 断电和红信号仍会停机

直接修改排产数量会恢复手动控制. **卸载前关闭 "产物控制" 和 "原料保底" 并保存**, 以恢复原排产量

---

# Recipe Stock Control

**Restock automatically while reserving ingredients for other jobs**. For example, start production below 100 kg and stop at 300 kg

- Select a recipe, open **Stock control > Products**, enter both thresholds and click Apply. Set rules per recipe or per continuous producer, such as a compost heap. Rules persist in your save and copy between matching buildings
- Combine multiple outputs with independent AND/OR rules for starting and stopping. Use kg, tonnes or item counts, or restart at a percentage of the target. Stopping takes priority if both conditions match
- **Reserves** work independently. Every selected ingredient must exceed its minimum. Stock remains available to other jobs, and a batch can dip below the threshold
- Scans run every 2 game seconds (1-60 across the save). Counts include local reservoirs and exclude pipes, ambient fluids and other worlds. Power loss and red signals still stop production

Changing the order quantity returns the recipe to manual control. **Turn off Products and Reserves and save before uninstalling** to restore previous orders
