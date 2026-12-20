# PiTweak 游戏内检查

使用 PowerShell 7、已登录的 Steam 和启用「眼冒金星！」的专用测试档。需要打印舱、允许补给包、存在未完成的基础研究，以及能放置电池、燃气灶、储物箱和储气库的可见空地。没有存活复制人时，测试在副本中生成一名普通复制人。

在仓库根目录执行以下命令，先退出游戏。脚本临时启用测试所需的本地模组并隔离其他模组，退出后恢复配置。不要把测试 DLL 放入发布包。

```powershell
./scripts/build.ps1 -Mod pi-tweak -InsToGame
./scripts/build.ps1 -Mod better-wires -InsToGame
$save = (Get-Item -LiteralPath (Read-Host '测试存档的绝对路径')).FullName
./tests/PiTweak/run.ps1 -Save $save -Defaults
./tests/PiTweak/run.ps1 -Save $save
./tests/PiTweak/run.ps1 -Save $save -Standalone
$run = Read-Host '上一步输出的 Test directory'
./tests/PiTweak/run.ps1 -Save (Join-Path $run 'printed.sav') -Standalone
```

- 选项测试检查单页分组、独立展开和收起、滚轮事件、滚动条范围和固定底栏。核对「线路功率」的条件显示、草稿保留、错误定位、恢复默认值、取消及保存。查看临时目录中的 options.png 和 wires.png。
- 默认配置覆盖原版功率、喷发周期、饥饿、技能点和水的相变。联用模式检查电线增容的提示页及不同线桥上限，独立模式检查不限功率。
- 启用规则后还检查电池容量、陨石伤害事件、即时拆除、储存、燃气灶配方、产量、保鲜、科研、日光和管道容量。生产测试通过游戏 API 设置设备运行条件并完成订单。
- 本机已安装工坊条目 3280056840 时，可额外执行 `./tests/PiTweak/run.ps1 -Save $save -Workshop`，核对加载记录、打印选项禁用和无重复按钮。
- 检查打印舱单卡与整组重抽、搜索、替换和打印。检查临时目录中的 offers.png、picker.png。第二次传入 printed.sav 检查上次补给记录能否重载。
- 游戏日志出现异常、断言失败或存档哈希不一致时脚本报错。超时恢复参照[游戏内自动化测试](../../docs/agents/game-testing.md#超时与恢复)。配置文件另位于 mods/config/OvoniPiTweak/config.json。
