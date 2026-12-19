# Ovoni 模组共享源码

用于《缺氧》的 SDK 风格 `net48` 模组项目. 源码随模组编译到同一个 DLL 中, 无需向玩家分发额外的 Ovoni DLL

- 只需要入口、日志和本地化时, 安装 `Ovoni.Common`
- 还需要主菜单选项和 JSON 配置时, 只安装 `Ovoni.Options`. NuGet 会自动引入相同版本的 `Ovoni.Common`

在模组项目目录运行 `dotnet add package Ovoni.Options` 或 `dotnet add package Ovoni.Common`. 同一个项目不要再导入对应的 `.projitems`

项目需使用 C# 9 或更高版本. 将 MSBuild 属性 `ManagedDir` 指向游戏的 `OxygenNotIncluded_Data/Managed` 目录, 并[引用基础程序集](https://github.com/tiouoo/ovoni-mods/blob/main/src/Directory.Build.targets). 选项包会从该目录引用 UI 和 JSON 程序集

在 `Ovoni.Common` 命名空间补全 `OvoniMod` 分部类, 将示例中的标识和字符串类型换成模组自己的值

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

注册选项时在分部类中实现 `partial void Configure()`. 详见[模组开发方法](https://github.com/tiouoo/ovoni-mods/blob/main/docs/agents/mod-development.md)
