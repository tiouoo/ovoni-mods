# 太空服自动补给

**复制人穿上装备后, 空柜自动请求补给**. 支持气压服, 喷气服, 铅服和氧气面罩

- 首件装备照常请求, 手动取出不会触发补给. 已发出的请求可在侧栏取消
- 等待补给的空柜仍可接收返程装备, 归还后自动撤销补给任务
- 如需仅由自动清扫器送货, 在 "自动化存储" 中取消勾选 "允许人力操作". 该选项默认开启, 可逐柜设置并复制, 不影响穿脱和归还

没有空柜时, 装备仍会落地, 相关提醒会隐藏. 检查站设为 "空位" 时仍需预留空柜

---

# Suit Restock

**An empty dock requests a replacement as soon as a Duplicant suits up**. Supports Atmo Suits, Jet Suits, Lead Suits and Oxygen Masks

- Request the first delivery as usual. Manual removal does not trigger a refill. Pending requests can be canceled in the side panel
- Duplicants can return gear while a delivery is pending. The return automatically cancels the request
- Disable manual delivery to reserve restocking for Auto-Sweepers. The setting defaults to on, saves per dock and works with Copy Settings. Duplicants can still equip and return gear

If all docks are full, gear still drops on the floor and the warning is hidden. Checkpoints set to Vacancy Only still require an empty dock
