# 植物自动收获

**植物成熟后直接掉落作物, 无需复制人跑一趟**. 野生和种植的作物都可以用. 例如让整片农田自动收获, 只留几株给小动物吃

## 设置收获范围

1. 在主菜单或暂停菜单打开 "Ovoni 选项", 选择 "植物自动收获". 展开 "各类植物的默认设置", 勾选想自动收获的种类. 可再生作物默认勾选, 淤泥根等收获后消失的植物默认不勾选
2. 勾选 "全选" 可全部开启, 取消勾选可全部清空. 如果只想收几株, 先清空种类, 再逐株启用. 设置保存后生效, 已种下且跟随默认值的植物也会更新
3. 选中植物, 点击 "启用自动收获 (免人工)" 或 "禁用自动收获 (免人工)". 单株选择优先于种类设置, 随存档保存. 点击 "恢复默认收获设置" 可取消单株选择. 树枝和藤蔓分枝优先跟随主干, 也能单独设置
4. 在植物菜单点 "复制设置", 框选其他植物. 可跨种类复制, 目标会记住来源当前的开关状态, 不会随来源之后的修改而变化
5. 要暂停所有自动掉落, 在 "自动收获与掉落" 中取消勾选 "启用自动收获" 并保存. 总开关默认开启, 关闭后单独启用的植物也暂停, 所有选择保留

## 作物和种子

- 作物倍率和额外种子倍率可以分别勾选. 默认都不勾选, 实际为 1 倍. 勾选后初始为 2 倍, 可拖动或输入 1 到 100 的整数
- 冰霜小麦等收获物本身就是种子的作物使用作物倍率. 额外种子按原概率判定, 掉落时才乘倍数. 例如种子倍率设为 3, 原本掉 1 粒时会掉 3 粒, 原本没掉时仍为 0
- 只调整免人工收获时的可堆叠产物. 不改变复制人的收获、拔除返种或自然掉落, 也不提供复制人的技能加成

## 原版收获和旧存档

游戏每秒检查一次可收获状态. 复制人已在操作的植物会交给复制人完成. 原版不带 "(免人工)" 的同名按钮仍控制复制人任务. 若想一直留着果实, 请同时关闭这两个开关, 注意部分植物过熟后仍会自然掉落

已有存档中的植物按种类默认值生效. 选项只列出当前加载的可收获植物. 装饰植物和没有收获动作的植物不受影响. 糖心树控制的是枝条木材, 不会自动抽取糖浆

---

# Plant Auto Harvest

**Ripe crops drop without a Duplicant**. Use it for wild or cultivated plants. Let a farm harvest itself while keeping a few plants for critters

## Choose plants

1. Open Ovoni Options from the main or pause menu and select Plant Auto Harvest. In Defaults by plant, check the species to harvest. Renewable crops start checked. One-time forage such as muckroot starts unchecked
2. Check Select all to enable every species, then uncheck it to clear the list. To harvest only a few plants, clear the list and enable those plants individually. Saving updates existing plants that follow defaults
3. Choose Enable Auto Drop or Disable Auto Drop on a plant. Individual choices override species defaults and stay in the colony save. Use Harvest Default restores inheritance. Branches follow their parent unless set individually
4. Use Copy Settings on a plant and drag across others, even of different species. Each target keeps a separate copy of the source's current choice
5. Uncheck Enable auto harvest under Auto harvest and drops to pause every automatic drop. This master switch starts on and preserves all individual choices while off

## Drops and compatibility

- Crop and bonus seed multipliers are independent. Both start unchecked at an effective 1×. Each starts at 2× when enabled and accepts integers from 1 to 100
- Harvested grains use the crop multiplier. Bonus seeds keep their normal chance. A 3× seed multiplier turns one bonus seed into three and leaves a failed roll at zero
- Only stackable automatic drops are multiplied. Normal harvesting, uprooting and natural drops are unchanged. No Duplicant skill bonuses apply
- Ripe plants are checked every simulation second. Duplicants already working finish normally. The original Autoharvest button still controls Duplicant errands. Turn both off to leave fruit on a plant. Overripe crops may still fall naturally
- Existing saves use species defaults. Only harvestable plants from loaded content appear. For Bonbon Trees the setting controls wood from branches, leaving syrup extraction unchanged
