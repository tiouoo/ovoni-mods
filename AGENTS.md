# 仓库协作指南

## 目录指引

- `src/Mods/` 存放每个独立模组。一个模组目录包含自己的 `.csproj`、源码、`mod.yaml`、`mod_info.yaml` 和说明文档，源码直接放在模组目录中，不再嵌套 `src/`。
- `src/Ovoni.Common/` 是共享项目。模组通过 `Ovoni.Common.projitems` 复用公共源码，`Ovoni.Common.shproj` 让 Visual Studio 能在解决方案中展示该项目。
- `docs/` 存放跨模组的开发说明。开始修改游戏 API、Harmony patch、程序集引用或发布流程前，先阅读 [`docs/mod-development.md`](docs/mod-development.md)。
- `dist/`、`bin/` 和 `obj/` 是生成目录，不提交到 Git。
- `Ovoni.slnx` 是统一解决方案。新增模组后要把项目路径加入该文件，并在模组项目中设置 `OvoniMod` 和 `ModDirectory`。

## 构建入口

从仓库根目录运行 `scripts/build.ps1 -List` 查看可用模组，使用 `scripts/build.ps1 -GameDir <游戏安装目录>` 构建全部模组，使用 `scripts/build.ps1 -Mod <模组目录>` 构建单个模组。`ONI_GAME_DIR` 环境变量可以代替 `-GameDir`。`scripts/clean.ps1` 用于清理生成输出。

项目默认跳过游戏目录检查，适合 IDE 加载和不需要立即解析游戏程序集的场景。实际构建模组时应通过 `-GameDir` 或 `ONI_GAME_DIR` 提供游戏目录，构建脚本会重新启用检查。

构建输出位于 `dist/mods/<模组目录>/`，其中应包含模组程序集和清单文件。游戏程序集、Unity 程序集和 Harmony 必须从本机游戏目录引用，不复制到模组包中。

## 修改约定

- 保留现有模组的行为和清单字段。涉及游戏类型或方法的改动需要同步检查 `docs/mod-development.md`。
- 新的模组入口类继承 `OvoniModBase`，提供本地化字符串类型，并通过 `ModLog` 输出带模组标识的日志。
- 公共逻辑优先放入 `src/Ovoni.Common/`。只服务于单个模组的逻辑留在对应模组目录。
- 不把本机绝对路径写入项目文件，不提交游戏 DLL、构建输出或用户专用 IDE 状态文件。
- 修改完成后至少执行静态配置检查和 `build.ps1 -List`。拥有 .NET SDK 和游戏目录时，再执行目标模组的实际构建。

## AI 助手工作说明

AI 助手处理任务时应先读取本文件和相关文档，再检查目标模组的项目文件、清单与源码。应沿用仓库现有的构建入口和共享代码，避免为了单个改动引入新的构建系统或重复工具。

AI 助手完成代码修改后应检查解决方案是否包含新增项目、共享项目导入是否正确、输出路径是否仍为 `dist/mods/<模组目录>/`，并在最终说明中列出实际执行过的验证命令和因环境缺失而未执行的验证。
