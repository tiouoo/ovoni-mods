# 模组开发规范

## 目录与项目

每个模组使用独立的 `src/Mods/<模组目录>/`. 构建脚本在这一层发现项目, 发布脚本要求每个模组目录只有一个 `.csproj`

| 文件 | 用途 |
| --- | --- |
| `<项目名>.csproj` | SDK 样式的 C# 项目, 声明模组属性、共享源码和额外引用 |
| `*.cs` | 模组入口分部类、补丁、字符串和玩法实现 |
| `mod.yaml` | 一份源清单, 构建时拆分为两份游戏清单 |
| `README.md` | 随模组分发的玩家说明, 维护范围见[贡献指南](../../CONTRIBUTING.md#维护文档) |

## 新增模组

1. 参考[现有项目](../../src/Mods/directional-transfer-arm/DirectionalTransferArm.csproj)创建项目, 设置下表中的属性, 导入[共享源码](#共享源码与引用)
2. 按[命名规范](#命名规范)填写[源清单](#源清单), 按[开发方法](mod-development.md#接入游戏)补全入口
3. 将项目加入 [Ovoni.slnx](../../Ovoni.slnx) 的 `/Mods/` 分组. 在项目中用 `CopyToOutputDirectory="PreserveNewest"` 输出 README 和需要分发的许可文件. 源清单交给共享构建目标处理
4. 按[图标制作规范](mod-icons.md)绘制并导出图标。共享构建目标会复制 `icon.png`、`preview.png` 和已有的 `COPYRIGHT.md`。第三方许可原文仍由各项目单独声明。
5. 更新[模组列表](../../README.md#模组列表), 按[提交前验证](../../CONTRIBUTING.md#提交前验证)核对项目与产物

| 项目属性 | 约定 |
| --- | --- |
| `OvoniMod` | 设为 `true`, 启用模组构建目标 |
| `ModDirectory` | 与项目所在目录名一致 |
| `AssemblyName` | DLL 文件名去掉扩展名, 也用于区分配置目录 |
| `RootNamespace` | 模组自身源码的根命名空间 |

## 源清单

每个模组只维护一份 `mod.yaml`, 使用无 BOM 的 UTF-8. 两段之间写一行独立的 `---`. 第一段输出到 `mod.yaml`, 第二段输出到 `mod_info.yaml`. 字段名区分大小写, 按下列示例的顺序书写

```yaml
title: "Ovoni 电线增容 (Better Wires)"
description: "可以支持所有导线, 可分别设置各类导线, 线桥和接合板的额定功率, 每项默认 100 kW / Set individual limits for all wires, bridges and joint plates, each defaulting to 100 kW"
staticID: "OvoniBetterWires"
---
supportedContent: ALL
minimumSupportedBuild: 766861
version: 20261218
APIVersion: 2
```

### 命名规范

游戏在加载模组前读取第一段, 直接在清单中填写中英文. 三个字段的值都使用英文双引号

| 字段 | 写法 | 示例 |
| --- | --- | --- |
| `title` | `Ovoni 中文名 (英文名)`. 前缀后和左括号前各留一个半角空格, 使用半角圆括号, 括号内不重复前缀 | `Ovoni 电线增容 (Better Wires)` |
| `description` | `中文说明 / English description`. 斜杠两侧各留一个半角空格. 两种语言说明相同的功能, 默认值和单位保持一致 | `调整额定功率 / Adjust power ratings` |
| `staticID` | 必须以 `Ovoni` 开头, 后接英文名的 PascalCase 形式, 单词间不加空格、连字符或下划线 | `OvoniBetterWires` |

前缀统一写作 `Ovoni`, 首字母大写. 每个模组的 `staticID` 必须唯一, 与入口的 `ModId` 逐字一致. 修改显示名称或说明时保留已发布的 `staticID` 和程序集名, 避免影响模组识别和配置路径

### 版本与兼容性

| 字段 | 填写依据 |
| --- | --- |
| `supportedContent` | 按实际支持的游戏内容填写, 全部支持时使用 `ALL` |
| `minimumSupportedBuild` | 模组所需的最低游戏构建号, 根据所用游戏 API 和补丁目标确定 |
| `version` | 源清单沿用 `YYYYMMDD` 格式. [发布脚本](publishing.md#版本与提交范围)会在发布产物中写入统一版本号 |
| `APIVersion` | 当前使用 `KMod.UserMod2` 的项目填写 `2` |

示例中的构建号和版本号仅适用于该示例. 修改已有清单时保留与本次改动无关的字段

## 共享源码与引用

- [src/Directory.Build.props](../../src/Directory.Build.props) 从根目录的 `.env` 或环境变量读取[游戏目录](build.md#准备环境)，统一设置目标框架和程序集目录。[测试项目](../../tests/Directory.Build.props) 也引入这份配置。[Directory.Build.targets](../../src/Directory.Build.targets) 提供模组的基础程序集引用、输出路径和清单拆分
- 每个模组导入 [Ovoni.Common.projitems](../../src/Ovoni.Common/Ovoni.Common.projitems), 共享入口、日志和语言匹配逻辑
- 在 Ovoni.Common 之后导入 [Ovoni.UI.projitems](../../src/Ovoni.UI/Ovoni.UI.projitems)，共享[窗口和控件](mod-ui.md)、Unity UI 和 TextMeshPro 引用。仅用原生控件开关提示时设置 `<OvoniNativeUIOnly>true</OvoniNativeUIOnly>`，跳过自绘组件、图集和相关引用
- 需要主菜单模组选项时再导入 [Ovoni.Options.projitems](../../src/Ovoni.Options/Ovoni.Options.projitems), 使用完整的 Ovoni.UI，另引用 Unity 输入和 Newtonsoft.Json 程序集
- 额外游戏引用从 `$(ManagedDir)` 解析, 设置 `Private="false"`, 避免把游戏提供的 DLL 分发给玩家
- 共享源码分别编译进导入它的程序集. 修改共享项目时检查所有使用方

## 模组配置

[OvoniOptions<T>](../../src/Ovoni.Options/OvoniOptions.cs) 按程序集名读写 `mods/config/<AssemblyName>/config.json`, 使用缩进格式的 JSON, 保存成功后更新实例. 沿用基类的目录、文件名和格式

保持已发布的程序集名和配置属性名稳定. 必须更名时迁移旧配置. 默认值、范围校验和界面注册见[可调选项](mod-development.md#可调选项)
