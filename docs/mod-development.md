# 《缺氧》模组开发结构

## 游戏如何加载模组

本地模组位于用户目录下的 `Documents/Klei/OxygenNotIncluded/src/Mods/Local/`，Steam 创意工坊模组位于同级 `src/Mods/Steam/`。每个模组是一个独立目录。`mod.yaml` 描述标题、说明和稳定的 `staticID`，`mod_info.yaml` 提供创意工坊侧的版本和兼容性元数据。模组程序集与清单一起放在模组目录中。

C# 模组通常提供继承自 `KMod.UserMod2` 的入口类。游戏加载时调用 `OnLoad(Harmony)`，模组可以在此调用 Harmony 的 `PatchAll()`。

## Harmony、PLib 与游戏 API

Harmony 是运行时 patch .NET 方法的库。当前本机《缺氧》安装的 `OxygenNotIncluded_Data/Managed/0Harmony.dll` 版本为 2.2.2.0。模组用 `[HarmonyPatch]` 指定游戏目标方法，并通过 Prefix、Postfix 或 Transpiler 修改行为。

用户给出的 Workshop 模组包中包含 `TransferArm.dll`、`PLib.dll` 和 `mod.yaml`。其 `TransferArm.dll` 引用了 Harmony、PLib 和游戏程序集。反射检查确认它为 `SolidTransferArm` 添加了控制组件，并 patch `SolidTransferArm.AsyncUpdate` 路径。新模组仍使用 Harmony，但其滑块和复选框直接实现游戏 `Assembly-CSharp.dll` 中的 `ISliderControl`、`IIntSliderControl` 和 `ICheckboxControl` 接口，因此源码不需要依赖 PLib。

游戏 C# 类型位于 `OxygenNotIncluded_Data/Managed/Assembly-CSharp.dll`，Unity 和 Harmony 程序集也在该目录中。构建时应引用本机游戏版本，避免将游戏程序集或 Harmony 副本打包进模组。

## 仓库约定

每个模组在 `src/src/Mods/` 下建立独立目录，含自己的 `.csproj`、源码、清单和说明。单个项目构建到根目录 `dist/src/Mods/<模组目录>/`，该输出目录可直接复制到游戏的本地模组目录。不同模组可以维护各自的依赖和发布节奏。

仓库级的 `Directory.Build.props` 和 `Directory.Build.targets` 负责统一 `net472`、C# 语言版本、游戏程序集路径和输出规则。模组项目只需要声明 `OvOvoniMod`、`ModDirectory`、程序集名称和命名空间。游戏目录通过 `ONI_GAME_DIR` 或 `build.ps1 -GameDir` 提供，不应把本机路径提交到项目文件。

`shared/Ovoni.Common/Ovoni.Common.shproj` 是共享项目。模组项目通过导入 `Ovoni.Common.projitems` 复用 `OvoniModBase` 和 `ModLog`，不生成额外的运行时依赖 DLL。模组入口类继承 `OvoniModBase`，提供本地化字符串类型，基类会统一注册本地化键、执行 Harmony patch 并输出带模组标识的加载日志。

从仓库根目录运行 `scripts/build.ps1 -List` 可以查看模组，运行 `scripts/build.ps1 -GameDir <游戏目录>` 构建全部模组。使用 `-Mod <目录名>` 选择单个模组，`-Clean` 清理对应输出，`scripts/clean.ps1` 提供只清理的快捷入口。`Ovoni.slnx` 可直接由支持 `.slnx` 的 Visual Studio 打开。

项目默认跳过游戏目录检查。实际构建时通过 `-GameDir` 或 `ONI_GAME_DIR` 提供游戏目录，构建脚本会启用程序集检查。

ONI 更新可能改变类型和方法签名，涉及 Harmony patch 的模组应在游戏更新后重新构建并做实际游戏验证。

