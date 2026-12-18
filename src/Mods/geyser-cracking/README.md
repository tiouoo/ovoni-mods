# Ovoni 喷泉压裂增强版 (Geyser Cracking)

界面跟随游戏语言, 中文环境显示简体中文, 其他语言显示英文 / The interface follows the game language and defaults to English outside Chinese locales

## 开始压裂

研究完喷泉后选中它, 在操作菜单里选择 **单次压裂** 或 **一键加满至 400%**. 两者使用同一种工作任务, 一键加满只负责自动安排下一轮, 不会立即增产

- 每轮默认运送 **100 kg 硫磺**, 由具备研究世界物体技能的复制人完成研究工作, 产量随机增加 **15 到 30 个百分点**. 缺料或没有合适的研究员时等待
- 单次压裂完成一轮后停止. 一键加满持续到当前上限, 最后一轮仍需全额材料和工作量, 超过上限的增幅不计. 进行中的单次任务也能直接转为连续压裂
- 选择 **取消连续压裂** 会停止运料和当前工作, 将未消耗的硫磺放回地面, 保留已完成的增幅. 连续压裂状态随存档保存

## 设置

首次启用后需要**完整重启游戏**. 勾选只会更改下次启动的加载列表, 当前界面不会立即出现增强版的 **选项** 按钮

在主菜单的 **模组 → Ovoni 喷泉压裂增强版 → 选项** 中设置 **压裂上限 (%)**, 保存后进入存档生效. 输入百分数而不是倍数, 默认 `400`, 范围 `100` 到 `1000`. 也可以调整每轮硫磺用量和增幅范围. 两个增幅都为 0 时不安排任务

拖动滑块或直接输入整数. 在滑块上滚动鼠标滚轮, 或选中滑块后按方向键, 每次调整约当前值的 1%, 最小步长为 1. 例如压裂上限为 400% 时, 每次调整 4 个百分点. 恢复默认值后也需点击保存. 配置保存在 `mods/config/OvoniGeyserCracking/config.json`

## 产量上限

100% 指该类喷泉天然最高的每周期产量, 不是这座喷泉的初始产量. 压裂不改变喷发时长、活跃期、休眠期或超压条件. 提高上限不会自动启动已停止的任务, 重新点击一键加满即可. 降低上限后, 读档时超过新上限的压裂产量会被调低

## 安装与兼容性

支持本体和眼冒金星. 先备份存档, 停用两个创意工坊版本, 再启用本模组并重启游戏. 若检测到任一工坊版也已启用, 增强版不会添加压裂功能, 以免重复派工

本模组使用独立的模组选项, 不覆盖创意工坊文件或读取旧配置. 沿用原作的存档组件名和产量、任务字段, 旧任务默认只做一次. 建议先在存档副本上核对产量和运料状态

## 来源与授权

- 原作 [Geyser Cracking](https://steamcommunity.com/sharedfiles/filedetails/?id=1730968929) 由 Hex (Hexicube) 创作. [原始源码](https://github.com/Hexicube/ONI-GeyserCracking/tree/master/ONI-GeyserCracking) 采用 [MIT 许可证](https://github.com/Hexicube/ONI-GeyserCracking/blob/master/LICENSE)
- Diego Dela Vega 维护的 [Geyser Cracking (Song of the Moo Update)](https://steamcommunity.com/sharedfiles/filedetails/?id=2874440740) 是本次适配的行为和存档兼容基准. 本版基于原作开放源码重新实现适配和连续压裂, 不包含工坊 DLL

```text
MIT License

Copyright (c) 2020 Hexicube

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
