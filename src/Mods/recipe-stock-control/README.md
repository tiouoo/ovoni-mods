# 配方库存控制

给每个配方分别设置 **开始制作** 和 **停止制作** 的条件. 例如, 成品低于 100 kg 且原料超过 50 kg 时开始, 成品达到 300 kg 或原料只剩 20 kg 时停止

1. 选中配方, 打开 "库存控制", 开启 "自动制作". 堆肥堆等连续生产建筑按整台设置
2. 在 "开始制作" 和 "停止制作" 下点 "+ 条件". 点物品名选择产物或原料, 点比较符号切换低于、不低于、高于或不高于, 再输入阈值或拖动滑块
3. 点 "+ 条件组" 可以继续嵌套. 每组独立切换 "全部满足" 或 "任一满足". 例如, 外层选 "全部满足", 加一条成品库存条件, 再加一个 "任一满足" 子组放两条原料条件, 就能要求成品不足且至少一种原料充足
4. 对照每条条件和每组旁边的 "已满足" 或 "未满足" 检查结果. 删除不用的条件或组, 确保每组至少有一项, 再点 "应用". 关闭或取消会放弃修改

- 开始和停止同时满足时优先停止, 都不满足时保持原状态. 断电和红信号仍会停机
- 点单位切换 kg 或吨. 同种物品有停止阈值时, 开始条件也能切换到百分比, 默认 80%, 新建时取第一个同种物品的停止阈值. 删除对应停止条件时按当前值换算回绝对量
- **原料保底**可单独开启. 所有选中原料都高于下限才允许生产. 保底不会锁住库存, 整批生产可能越过下限
- 默认每 2 个游戏秒扫描一次 (全局可调 1-60 秒). 只统计本星球库存, 含气液储库, 排除管道和环境中的气液
- 规则随存档保存, 可复制给同类建筑. 旧版的产物阈值、百分比和且或关系会自动转成两组启停条件

直接修改排产数量会恢复手动控制. **卸载前关闭 "自动制作" 和 "原料保底" 并保存**, 以恢复原排产量

---

# Recipe Stock Control

Set separate **Start crafting** and **Stop crafting** conditions for each recipe. For example, start below 100 kg of product with over 50 kg of ingredients, then stop at 300 kg of product or when ingredients drop to 20 kg or less

1. Select a recipe, open **Stock control** and turn on **Auto crafting**. Continuous producers such as compost heaps use one rule per building
2. Click **+ Condition** under either heading. Click the material to choose a product or ingredient, cycle the comparison, then type the threshold or use the slider
3. Use **+ Group** to nest conditions. Each group can **Match all** or **Match any**. For example, put a low product threshold and a **Match any** group of two ingredient checks inside **Match all** to require a shortage and at least one plentiful ingredient
4. Check the **Met** or **Not met** result next to each condition and group. Remove unused conditions or groups, leave at least one entry per group and click **Apply**. Closing or cancelling discards changes

- Stopping takes priority if both rules match. Otherwise the current order continues until a rule changes it. Power loss and red signals still stop production
- Click the unit to switch between kg and tonnes. A start threshold can also use a percentage (default 80%) of the first matching stop threshold. Removing the linked stop converts the percentage to its current absolute value
- **Reserves** work independently. Every selected ingredient must exceed its minimum. Stock remains available to other jobs, and a batch can dip below the threshold
- Scans run every 2 game seconds (1-60 across the save). Counts include local reservoirs and exclude pipes, ambient fluids and other worlds
- Rules persist in your save and copy between matching buildings. Existing product thresholds, percentages and AND/OR settings migrate automatically

Changing the order quantity returns the recipe to manual control. **Turn off Auto crafting and Reserves and save before uninstalling** to restore previous orders
