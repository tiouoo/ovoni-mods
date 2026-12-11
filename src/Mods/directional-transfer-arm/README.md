# Directional Transfer Arm（方向可调自动清扫器）

为自动清扫器添加四个独立范围值，并提供穿墙开关。

- 左、上、右、下分别设置，范围为 0–128 格。
- 穿墙选项开启时，固体格不会阻挡范围判定。
- 默认各方向 7 格，默认不穿墙。

## 构建

安装 .NET SDK 和 .NET Framework 4.7.2 Targeting Pack，从仓库根目录运行：

```powershell
.\scripts\build.ps1 -Mod directional-transfer-arm -GameDir 'D:\SteamLibrary\steamapps\common\OxygenNotIncluded'
```

也可以先设置 `ONI_GAME_DIR`，然后省略 `-GameDir`。直接使用 `dotnet build` 仍然可用。

构建包会生成到仓库根目录的 `dist/mods/directional-transfer-arm/`。把该目录复制到 `Documents/Klei/OxygenNotIncluded/src/Mods/Local/` 后，在游戏内启用模组。

## 实现与兼容性

模组用 Harmony patch `SolidTransferArm.IsCellReachable`，并在自动清扫器预制体上添加保存独立设置的控制组件。设置变更会同步更新游戏的扫描半径、工作范围和范围可视化，也会随复制设置一起复制。项目引用当前游戏目录内的 `Assembly-CSharp.dll`、Unity 和 Harmony 程序集，不把游戏 DLL 或 Harmony 副本打包进模组。

游戏更新可能改变目标方法或其程序集。若其他模组也替换了 `SolidTransferArm.IsCellReachable`，同时启用时可能出现冲突。

