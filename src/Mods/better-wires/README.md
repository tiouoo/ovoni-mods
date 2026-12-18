# 电线增容 (Better Wires)

可以支持所有导线, 包括绝缘导线和高负荷导线. 每类导线, 线桥和接合板的额定功率都可以单独设置, 默认均为 **100 kW (100000 W)**

## 使用与设置

1. 停用创意工坊版, 启用 **电线增容** 并完整重启游戏
2. 在主菜单的 **模组 → 电线增容 → 选项** 中按类型设置额定功率, 每项可输入 500 到 1000000 之间的整数, 单位为 W
3. 保存后重启游戏, 已建和新建线路都使用新值. 设置适用于所有存档, 界面跟随游戏语言, 中文以外使用英文

| 导线类 | 线桥和接合板 |
| --- | --- |
| 电线 | 电线桥 |
| 导线 | 导线桥 |
| 绝缘导线 | 绝缘导线桥 |
| 高负荷电线 | 高负荷电线接合板 |
| 高负荷导线 | 高负荷导线接合板 |

混接电路的安全负载取实际接入的各类部件中最低的额定功率. 例如导线设为 100 kW, 导线桥设为 20 kW, 只铺导线时可承载 100 kW, 接入导线桥后超过 20 kW 就会过载

配置保存在 `mods/config/OvoniBetterWires/config.json`. 旧版统一设置 `MaxWatts` 会作为所有类型的初始值, 再次保存时写入各自的设置

## 兼容性

- 支持本体和 DLC. 瓦特传感器的量程上限为高负荷导线额定功率的 1.5 倍. 发电机和变压器的输出功率不变
- 不添加存档字段. 降低上限或停用前请检查电路负载, 恢复原版额定功率后现有线路可能过载
- 检测到工坊原版已启用时, 本版让原版控制上限. 避免同时启用其他修改电线额定功率的模组

## 来源与许可

- 参考 HMIMH 的 [Better Wires](https://steamcommunity.com/sharedfiles/filedetails/?id=3505882053) 独立实现, 新增分类型配置
- 模组选项使用 [PLib](https://github.com/peterhaneve/ONIMods) (MIT), 随模组合并分发

```text
MIT License

Copyright (c) 2024 Peter Han (PLib)
Copyright 2025 Peter Han (PLib)

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```
