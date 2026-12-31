# Endless Galaxy · T01 只读布局探针

按[游戏内自动化测试](../../docs/agents/game-testing.md)准备 PowerShell 7、Steam 和启用《眼冒金星》的专用测试档。当前用已启用的本地 `camera-zoom` 加载独立 DLL。沿用现有模组组合，火箭相关模组可能改变舱尺寸。先查[上次结果](../../docs/endless-galaxy/progress.md#当前交接点)。

在仓库根目录执行，输入专用副本的绝对路径。

```powershell
./tests/EndlessGalaxy/run.ps1 -Save (Read-Host '测试存档副本的绝对路径')
```

脚本在 `%TEMP%/ovoni-endless-galaxy-<GUID>/` 备份配置并复制输入。探针消费一次性标记，在读档完成后等待 45 帧，记录存档 DLC、种子、世界分类、偏移与尺寸。逐格对照容器矩形及无主区域，拒绝重复编号、重叠与越界。用待拆舱列表的私有副本模拟放置 64 × 128 星球，按当前舱尺寸重复执行原生只读搜索，分别报告几何舱位、空闲编号及两者较小值。空间不足时记录原因也符合 T01。

同帧比较世界列表和每格的归属、元素、质量、温度、病菌类型、病菌数、属性。按[验收条件](../../docs/endless-galaxy/verification.md#世界生命周期)复核 `result.log` 末行 PASS、`Player.log` 的实际加载与异常、脚本退出及哈希。超时按[恢复步骤](../../docs/agents/game-testing.md#超时与恢复)处理，本项目临时文件为 `Local/camera-zoom/GalaxyProbe.dll` 和 `GalaxyProbe.run`。
