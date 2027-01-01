# 构建与本地安装

已有模组 ZIP 可直接跳到[本地安装](#本地安装). 从源码构建时, 在仓库根目录运行下列 PowerShell 命令

## 准备环境

需要 PowerShell、.NET SDK 和本机安装的《缺氧》. 项目目标框架为 `net48`. 游戏目录指 `OxygenNotIncluded.exe` 所在目录, 编译引用取自其 `OxygenNotIncluded_Data/Managed/` 子目录

```powershell
# 列出默认批量构建的模组, 此命令无需设置游戏目录
./scripts/build.ps1 -List

# 首次配置时复制模板，已有 .env 时跳过
if (!(Test-Path -LiteralPath ./.env)) { Copy-Item ./.env.example ./.env }
```

在仓库根目录的 `.env` 中填写游戏安装目录的绝对路径。参考 [.env.example](../../.env.example)，路径包含空格时也可以直接用双引号包住。反斜杠无需转义。

```dotenv
ONI_GAME_DIR="D:\SteamLibrary\steamapps\common\OxygenNotIncluded"
```

[常用命令](../../.command)、IDE、测试项目、GitHub 和 Steam 本机发布脚本共用这份配置。读取顺序如下。

1. 单次运行传入的 `-GameDir`，直接构建模组项目时可传 `-p:ONIGameDir=...`。
2. 仓库根目录 `.env` 中的 `ONI_GAME_DIR`。
3. 当前进程继承的环境变量 `ONI_GAME_DIR`，GitHub Actions 沿用这种方式。

`.env` 由 Git 忽略，只读取 `ONI_GAME_DIR`，不会修改系统环境变量。每个文件只写一条游戏目录配置，注释单独成行。IDE 配置见[贡献指南](../../CONTRIBUTING.md#配置开发环境)。

## 构建模组

```powershell
# 构建一个模组, 目录名可替换为 -List 输出的任意一项
./scripts/build.ps1 -Mod better-wires

# 批量构建
./scripts/build.ps1
```

[构建脚本](../../scripts/build.ps1) 使用 Release 配置, 默认按模组显示结果并保留警告和错误

批量构建、批量安装和 `-List` 自动跳过[排除清单](../publish-exclusions.json)中的目录。开发时可用 `./scripts/build.ps1 -Mod endless-galaxy` 单独构建，追加 `-InsToGame` 可单独安装。将已安装的模组加入清单后，如需停用，请将旧版目录移出 `mods/Local/`。

| 参数 | 用途 |
| --- | --- |
| `-Mod` | 指定模组目录名或不带扩展名的项目名 |
| `-InsToGame` | 直接构建到当前用户文档目录下的 `Klei/OxygenNotIncluded/mods/Local/` |
| `-OutputRoot` | 自定义输出根目录, 与 `-InsToGame` 互斥 |
| `-Rebuild` | 全量重新编译 |
| `-Detailed` | 显示还原和编译日志 |
| `-MaxParallel` | 并发上限为 1 到 64, 默认取逻辑处理器数与 4 的较小值 |

PowerShell 7 构建多个模组时默认并行. 单个模组、`-MaxParallel 1` 或旧版 PowerShell 使用串行构建

## 检查产物

默认输出为 `dist/mods/<模组目录>/`. 核对以下内容

- 模组 DLL、`README.md`、[两张图标](mod-icons.md)、已有的 `COPYRIGHT.md` 和对应的许可文件齐全。使用自绘控件的模组还应包含 `UI-ICONS.md`
- [清单拆分脚本](../../scripts/split-manifest.ps1) 按[源清单](mod-conventions.md#源清单)生成 `mod.yaml` 和 `mod_info.yaml`, 两份文件都是无 BOM 的 UTF-8
- 构建目标会清理本模组旧的 `.pdb`. 游戏、Unity、Harmony 和 Newtonsoft.Json 等运行时程序集由游戏提供, 测试 DLL 也不应进入分发目录

## 本地安装

切换本地版和 Steam 创意工坊版前请备份存档。退出游戏后，取消原订阅或将旧版目录移出 `mods/Local/`，只保留一个来源。两个渠道沿用相同的模组标识和配置路径。切换后请在游戏的模组列表里重新确认启用状态。

1. 退出游戏. 将 ZIP 中的模组目录解压到 Windows 文档目录下的 `Klei/OxygenNotIncluded/mods/Local/`. 从源码构建时可将整个输出子目录复制到同一位置
2. 确认目录结构为 `Local/<模组目录>/mod.yaml`, 同级有模组 DLL 和 `mod_info.yaml`. 避免解压后多套一层目录
3. 查看[模组列表](../../README.md#模组列表)中对应的兼容性说明. 启动游戏, 在主菜单的模组列表中启用模组并重启

普通构建输出到工作区的 `dist/mods/`。退出游戏后, 加上 `-InsToGame` 可直接安装或更新本地模组

```powershell
# 安装一个模组
./scripts/build.ps1 -Mod better-wires -InsToGame

# 并行安装默认批次
./scripts/build.ps1 -MaxParallel 8 -InsToGame
```

## 清理与后续操作

[清理脚本](../../scripts/clean.ps1) 仅移除 `dist/mods/` 下对应的默认输出. 本地安装目录和自定义输出目录保持不变

```powershell
./scripts/clean.ps1 -Mod better-wires
./scripts/clean.ps1
```

需要验证游戏行为时查看[游戏内自动化测试](game-testing.md). 生成 ZIP、预览更新日志和正式发布见[打包与发布](publishing.md)
