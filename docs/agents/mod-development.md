# 模组开发方法

新增模组时先按[项目规范](mod-conventions.md#新增模组)创建项目和清单. 修改已有模组时先核对其玩家说明、源码和当前游戏版本

## 接入游戏

游戏通过 `KMod.UserMod2.OnLoad(Harmony)` 加载模组. 加载器会枚举所有继承 `UserMod2` 的类, 包括抽象类. 每个程序集只保留一个入口

在 `Ovoni.Common` 命名空间补全 [OvoniMod](../../src/Ovoni.Common/OvoniMod.cs) 分部类

- `ModId` 与源清单的 `staticID` 一致
- `LocalizationType` 指向模组的字符串类型
- 按需实现 `partial void Configure()`, 例如注册主菜单选项

共享入口先注册本地化键, 再调用 `base.OnLoad(harmony)` 应用补丁, 随后执行 `Configure()` 并记录加载结果. 入口已创建日志实例, 其他代码直接使用 `OvoniMod.Log.Info(...)`、`Warning(...)` 或 `Error(...)`

## 补丁与存档

1. 以目标游戏版本的 `Assembly-CSharp.dll` 为准, 核对补丁目标的签名、调用时机和反射访问的字段或方法. 游戏更新后重新核对
2. 调用前修改参数或决定是否执行原方法时使用 `Prefix`. 调用后处理结果时使用 `Postfix`. 需要修改方法体指令时使用 `Transpiler`
3. 新增存档字段时为旧存档保留合理的默认值. 涉及读档、复制设置或模组兼容性时, 按[改动类型选择断言](game-testing.md#按改动选择断言)

## 界面文案

窗口布局、圆角、图标、搜索、排序和按键交互见[模组 UI 规范](mod-ui.md). 根据[界面类型](mod-ui.md#如何推广到其他模组)选择适用规则

把标题、按钮、单位、提示和选项集中到模组的字符串类中. [OvoniLanguage](../../src/Ovoni.Common/OvoniLanguage.cs) 要求第一个参数为英文原文, 之后可按需追加语言代码和译文

```csharp
public static LocString SAVE = OvoniLanguage.Current.Text(
    "Save", ("zh", "保存"), ("fr", "Enregistrer"));
```

- 语言代码忽略大小写, `_` 与 `-` 等价. 先匹配完整代码再逐级尝试上级语言, 例如 `zh_klei` 可匹配 `zh`. 跳过空白译文, 没有匹配时使用英文
- 每条文案独立提供翻译, 各译文保留相同的格式占位符. 从实际设置传入数值
- 中文使用半角标点, 除非必要, 句尾不加句号. 英文句尾不加句号
- 模组列表中的标题和说明遵循[源清单规范](mod-conventions.md#源清单)

## 可调选项

范围、用量和倍率等数值尽量允许玩家调整. 在玩家说明中写清默认值、可选范围和生效时机. 单个建筑的设置可放在侧栏, 跨存档的选项使用共享选项页

1. 按[共享源码与引用](mod-conventions.md#共享源码与引用)导入选项项目, 沿用[配置文件约定](mod-conventions.md#模组配置)
2. 配置类继承 `OvoniOptions<T>`, 以自身类型作为 `T`. 为可读写的整数属性添加 `[Option(Min, Max)]`, 在 setter 中调用 `Clamp(value, Min, Max)`. 界面和读入配置共用同一组边界常量, 可参考[配置类示例](../../src/Mods/geyser-cracking/CrackingOptions.cs)
3. 在 `Configure()` 中使用 [OvoniOptionsBuilder](../../src/Ovoni.Options/OvoniOptionsBuilder.cs) 注册. 以下示例中的 `Text` 指向模组的字符串类

```csharp
new OvoniOptionsBuilder<MyOptions>()
    .Add(nameof(MyOptions.MaxPercent), Text.TITLE, Text.TOOLTIP)
    .Register(this);
```

可连续调用 `Add`, 第四个参数为可选的分组名. 共享界面提供工具提示、整数滑块和精确输入. 注册非空选项页后, 主菜单、暂停菜单和右上角切换菜单共用同一页. 各程序集通过 [OptionsMenu](../../src/Ovoni.Options/OptionsMenu.cs) 共享注册表, 跨程序集回调只使用框架和游戏类型. [OptionsNavigation](../../src/Ovoni.Options/OptionsNavigation.cs) 在选择时通过 KPlayerPrefs 保存静态标识到 `Ovoni.Options.LastMod`, 主菜单和暂停菜单共用, 无需保存选项草稿

默认在保存后立即生效. 玩法逻辑可直接读取 `MyOptions.Instance`, 缓存旧配置的对象在 `OnSaved(MyOptions previous)` 中刷新, 注意主菜单中没有存档对象. 如需重新读档, 使用 `.Register(this, requiresReload: true)`. 如需重启游戏, 使用 `.Register(this, requiresRestart: true)`. 游戏内在选项下方显示对应提示, 主菜单只有数值变化且保存成功才提示重启

完成后[构建并检查产物](build.md#构建模组), 涉及游戏行为时按[游戏内自动化测试](game-testing.md)验证
