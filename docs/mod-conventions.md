# 模组开发规范

## 目录与项目

- 每个模组在 `src/Mods/<模组目录>/` 下直接维护项目, 源码, `mod.yaml`, `mod_info.yaml` 和 README
- 项目设置 `OvoniMod=true`, `ModDirectory`, `AssemblyName` 和 `RootNamespace`. `ModDirectory` 与实际目录名一致, 构建沿用 `src/Directory.Build.props` 和 `src/Directory.Build.targets`
- 公共源码放在 `src/Ovoni.Common/`, 由模组项目导入 `Ovoni.Common.projitems`
- 将新项目加入 [Ovoni.slnx](../Ovoni.slnx) 的 `/Mods/` 分组, 配置清单和 README 随包输出

## 代码与文档

- 在 `Ovoni.Common` 命名空间补全 `OvoniMod` 分部类, 提供 `ModId` 和 `LocalizationType`, 按需实现 `Configure()`, 通过 `ModLog` 记录日志
- 保持现有模组的 `staticID` 稳定, 保留与改动无关的清单字段和行为
- 遵循 [`.editorconfig`](../.editorconfig). 本机路径, 游戏 DLL, 构建产物和个人 IDE 设置留在本机
- 模组 README 记录玩家用法, 默认行为和兼容性, 跨模组的开发说明放在 `docs/`
