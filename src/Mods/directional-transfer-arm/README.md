# Ovoni 方向可调自动清扫器 (Directional Transfer Arm)

界面跟随游戏语言, 中文环境显示简体中文, 其他语言显示英文 / The interface follows the game language and defaults to English outside Chinese locales

## 调整范围

选中自动清扫器, 在侧栏分别设置四个方向的工作范围. 每个方向可设为 0 到 128 格, 默认 7 格

需要跨墙工作时, 开启 **允许范围穿过墙壁**. 该选项默认关闭

范围预览随设置更新, 通电运行的自动清扫器会在下一次扫描时更新可达格

## 旋转与复制

按 O 旋转建筑后, 滑条仍按地图方向计算. 例如向右设为 3 格, 无论安装朝向如何, 都从中心格向地图右侧延伸 3 格. 在不同朝向之间复制设置也遵循同一规则

设置随存档保存, 也可通过游戏的 **复制设置** 应用到其他自动清扫器

## 兼容性

模组通过 Harmony 修改 `SolidTransferArm.AsyncUpdate`, 与修改该方法的其他模组同时启用时可能发生冲突
