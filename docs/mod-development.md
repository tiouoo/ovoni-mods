# 模组开发方法

## 新增模组

1. 参考[现有模组项目](../src/Mods/directional-transfer-arm/DirectionalTransferArm.csproj), 在 `src/Mods/` 下创建 SDK 样式的 C# 项目
2. 在 `mod.yaml` 中填写标题, 说明和 `staticID`
3. 在 `mod_info.yaml` 中按实际支持情况填写 `version`, `supportedContent`, `minimumSupportedBuild` 和 `APIVersion`
4. 按开发规范将项目接入解决方案

## 接入游戏

游戏通过 `KMod.UserMod2.OnLoad(Harmony)` 加载模组. 共享入口注册本地化键并通过 `base.OnLoad(harmony)` 应用补丁. 当前加载器会枚举所有继承 `UserMod2` 的类, 包括抽象类, 每个程序集只能有一个入口

- 以目标游戏版本的 `Assembly-CSharp.dll` 为准, 核对补丁目标签名, 调用时机和反射成员
- 按需使用 Prefix 或 Postfix, 修改方法体指令时使用 Transpiler
- 新增存档字段时为旧存档保留合理的默认值

## 游戏内验证

- 启用模组并进入存档, 检查加载日志, 默认行为和改动涉及的边界条件
- 涉及持久化或复制设置时, 验证读档和复制后的行为
- 游戏更新后重新核对补丁目标
