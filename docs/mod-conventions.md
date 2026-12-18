# 模组开发规范

## 目录与项目

- 每个模组在 `src/Mods/<模组目录>/` 下直接维护项目, 源码, 一份 `mod.yaml` 和 README
- 项目设置 `OvoniMod=true`, `ModDirectory`, `AssemblyName` 和 `RootNamespace`. `ModDirectory` 与实际目录名一致, 构建沿用 `src/Directory.Build.props` 和 `src/Directory.Build.targets`
- 公共源码放在 `src/Ovoni.Common/`, 由模组项目导入 `Ovoni.Common.projitems`
- 只在需要主菜单模组选项时导入 `src/Ovoni.Options/Ovoni.Options.projitems`, 共享项目直接引用游戏提供的 Unity UI、TextMeshPro 和 Newtonsoft.Json
- 将新项目加入 [Ovoni.slnx](../Ovoni.slnx) 的 `/Mods/` 分组, 配置 README 随包输出. 共享构建目标负责拆分清单, 项目无需复制源清单

## 模组配置

- 选项配置类统一继承 [OvoniOptions<T>](../src/Ovoni.Options/OvoniOptions.cs), 以自身类型作为 T, 由基类统一读写文件并在保存成功后更新实例
- 每个模组使用独立的 `mods/config/<AssemblyName>/config.json`, JSON 使用缩进格式. 模组不重复指定文件名, 路径或格式参数
- 新增选项时在模组内定义玩法默认值和范围, 界面限制和赋值校验共用同一组常量. 已发布的程序集名和配置属性名保持稳定, 如需更名应迁移旧配置

## 代码与文档

- 在 `Ovoni.Common` 命名空间补全 `OvoniMod` 分部类, 提供 `ModId` 和 `LocalizationType`, 按需实现 `Configure()`, 通过 `OvoniMod.Log` 记录日志, 文案和选项遵循[模组开发方法](mod-development.md)
- 保持现有模组的 `staticID` 稳定, 保留与改动无关的清单字段和行为
- 遵循 [`.editorconfig`](../.editorconfig). 本机路径, 游戏 DLL, 构建产物和个人 IDE 设置留在本机
- 模组 README 记录玩家用法, 默认行为和兼容性, 跨模组的开发说明放在 `docs/`
