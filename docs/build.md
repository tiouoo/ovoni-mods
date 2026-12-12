# 构建与本地安装

## 构建

需要 PowerShell, .NET SDK 和本机的缺氧安装. 游戏目录指 `OxygenNotIncluded.exe` 所在目录, 编译引用取自其 `OxygenNotIncluded_Data/Managed/`, 目标框架为 `net48`

在仓库根目录运行

1. 用 `./scripts/build.ps1 -List` 列出模组
2. 设置游戏目录, 执行 `$env:ONI_GAME_DIR = 'D:/SteamLibrary/steamapps/common/OxygenNotIncluded'` (替换为本机路径)
3. 构建全部模组可运行 `./scripts/build.ps1`
4. 构建指定模组可运行 `./scripts/build.ps1 -Mod directional-transfer-arm`

`-List` 无需游戏目录. 构建使用 Release 配置, 可用 `-GameDir` 指定游戏目录, `-Mod` 接受目录名或不带扩展名的项目名

## 产物与安装

产物在 `dist/mods/<模组目录>/`, 包含模组 DLL, 两个 YAML 清单和 README. 游戏, Unity 和 Harmony 程序集由游戏提供

1. 退出游戏
2. 将整个模组目录复制到 Windows 文档目录下的 `Klei/OxygenNotIncluded/mods/Local/`
3. 启动游戏, 在主菜单的模组列表中启用模组

## 清理

- 清理全部模组的输出可运行 `./scripts/clean.ps1`
- 清理指定模组的输出可运行 `./scripts/clean.ps1 -Mod directional-transfer-arm`
