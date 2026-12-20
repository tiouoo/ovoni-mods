# 在《缺氧》模组中使用 Ovoni 共享源码

三个 NuGet 包都把源码编译进模组自己的 DLL。玩家安装模组时无需另装 Ovoni 运行库。

## 选择并安装一个包

在 SDK 风格的 net48 模组项目目录下运行对应命令。项目需要 C# 9 或更高版本。

- 只需要模组入口、日志和语言匹配时，运行 `dotnet add package Ovoni.Common`。
- 自绘窗口、标签、按钮和输入框时，运行 `dotnet add package Ovoni.UI`。图标许可文件 `UI-ICONS.md` 会随模组输出。只使用原生控件的开关提示时，可设置 `<OvoniNativeUIOnly>true</OvoniNativeUIOnly>`。
- 需要主菜单选项和 JSON 配置时，运行 `dotnet add package Ovoni.Options`。NuGet 会自动安装相同版本的 Ovoni.UI 和 Ovoni.Common。

如果项目原先通过 `.projitems` 导入了同一份源码，请移除对应导入，避免重复编译。

## 连接游戏并设置入口

1. 把 MSBuild 属性 `ManagedDir` 指向游戏安装目录中的 `OxygenNotIncluded_Data/Managed`，添加[基础程序集引用](https://github.com/tiouoo/ovoni-mods/blob/main/src/Directory.Build.targets)。Ovoni.UI 和 Ovoni.Options 会从同一目录引用界面和 JSON 程序集。
2. 在项目中添加以下分部类，把 `OvoniExample` 替换为模组清单的静态标识，把 `ExampleStrings` 替换为自己的字符串类型。

```csharp
namespace Ovoni.Common
{
    public sealed partial class OvoniMod
    {
        private const string ModId = "OvoniExample";
        private static System.Type LocalizationType => typeof(ExampleStrings);
    }
}
```

使用 Ovoni.Options 时，在同一分部类中实现 `partial void Configure()` 并注册选项。具体做法见[模组开发方法](https://github.com/tiouoo/ovoni-mods/blob/main/docs/agents/mod-development.md)。
