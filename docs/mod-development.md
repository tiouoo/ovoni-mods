# 模组开发方法

## 新增模组

1. 参考[现有模组项目](../src/Mods/directional-transfer-arm/DirectionalTransferArm.csproj), 在 `src/Mods/` 下创建 SDK 样式的 C# 项目
2. 在 `mod.yaml` 第一段填写 `title`, `description` 和 `staticID`
3. 单独写一行 `---` 分隔两段, 在第二段按实际支持情况填写 `version`, `supportedContent`, `minimumSupportedBuild` 和 `APIVersion`
4. 按开发规范将项目接入解决方案

## 接入游戏

游戏通过 `KMod.UserMod2.OnLoad(Harmony)` 加载模组. 共享入口注册本地化键并通过 `base.OnLoad(harmony)` 应用补丁. 当前加载器会枚举所有继承 `UserMod2` 的类, 包括抽象类, 每个程序集只能有一个入口

- 以目标游戏版本的 `Assembly-CSharp.dll` 为准, 核对补丁目标签名, 调用时机和反射成员
- 按需使用 Prefix 或 Postfix, 修改方法体指令时使用 Transpiler
- 新增存档字段时为旧存档保留合理的默认值

## 日志与多语言

- 在入口分部类中将 `ModId` 设为清单的 `staticID`. 共享入口只执行一次 `new OvoniLogger(ModId)`, 之后用 `OvoniMod.Log.Info("Loaded")`, `Warning` 或 `Error` 记录消息
- 把玩家看到的标题, 按钮, 单位, 提示和选项放在模组的字符串类中. 例如 `public static LocString TITLE = OvoniLanguage.Current.Text("Auto-Sweeper Range", ("zh", "自动清扫器范围设置"));`
- 第一项为必填的英文原文, 之后可按需追加任意数量的 `(语言代码, 译文)`. 每条文案独立提供翻译, 例如 `Current.Text("Save", ("zh", "保存"), ("fr", "Enregistrer"))`. 所有译文保留相同的格式占位符, 数值从实际设置传入
- 语言代码忽略大小写, `_` 和 `-` 等价. 优先匹配完整代码, 再逐级尝试上级语言 (如 `zh_klei` 匹配 `zh`). 跳过空白译文, 没有匹配时使用英文原文
- 中文除非必要, 句尾不使用句号, 标点符号一律使用半角
- 英文句尾不使用句号
- `mod.yaml` 在模组加载前读取, 标题和说明直接并列中英文

## 可调选项

需要赋值的内容尽可能提供给用户调整, 尤其是范围, 用量和倍率. 说明默认值, 可选范围和生效时机, 读取配置时也要检查边界

单个建筑的设置可放在侧栏, 跨存档的模组选项可参考[喷泉压裂设置](../src/Mods/geyser-cracking/CrackingOptions.cs)

1. 导入 [Ovoni.Options.projitems](../src/Ovoni.Options/Ovoni.Options.projitems), 由共享源码提供主菜单选项按钮、分组、工具提示、整数滑块、精确输入和配置读写
2. 声明 `public sealed class MyOptions : OvoniOptions<MyOptions>`, 按[配置规范](mod-conventions.md#模组配置)沿用基类的文件设置. 给可读写的整数属性添加 `[Option(Min, Max)]`, 赋值时调用 `Clamp(value, Min, Max)`
3. 在入口的 `Configure()` 中用 `new OvoniOptionsBuilder<MyOptions>().Add(nameof(MyOptions.MaxPercent), Text.TITLE, Text.TOOLTIP).Register(this);` 注册. 多个选项可连续调用 `Add`, 第四个参数可指定分组名. 需要重启才能生效时用 `.Register(this, requiresRestart: true)`, 只有数值变化且保存成功才提示重启

## 游戏内验证

优先参照[游戏内自动化测试](game-testing.md), 用独立测试 DLL 加载测试存档副本并执行断言, 不使用 Computer Use.

- 分别用中文, 英文和未提供翻译的语言启动游戏, 检查文本, 占位符和面板宽度, 验证选项保存和恢复默认值
- 启用模组并进入存档, 检查加载日志, 默认行为和改动涉及的边界条件
- 涉及持久化或复制设置时, 验证读档和复制后的行为
- 游戏更新后重新核对补丁目标
