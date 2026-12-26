# PiTweak 游戏内检查

使用 PowerShell 7、已登录的 Steam 和启用「眼冒金星！」的专用测试档。需要打印舱、允许补给包、存在未完成的基础研究，以及能放置电池、燃气灶、储物箱、储气库、传感器和装载器的可见空地。为自然砖和播种测试预留竖向连续四格的空地。没有存活复制人时，测试在副本中生成一名普通复制人。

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
- 检查全部开关的空白快捷键、单键录入、重复键、Esc 清空、保存和重置。模拟按键切换即时设置和需重启的设置，检查第四条提示挤出最早一条、暂停时淡出及销毁。查看 shortcuts.png。
- 默认配置覆盖原版功率、喷发周期、饥饿、技能点和水的相变。联用模式检查电线增容的提示页及不同线桥上限，独立模式检查不限功率。
- 默认配置下保持全局相变开启，在「液管与气管」中分别切换管内不相变和免相变损伤。检查 200 K 和 500 K 的水、300 K 的蒸汽在模拟更新后仍保留原物态和质量。单侧关闭后直接触发管道相变，核对排放和耐久。启用大容量时另测两个相变回调和管桥输送。查看 pipes.png。
- 启用规则后，在暂停时检查挖掘工具的「格子」与「中子质」可独立勾选，切换总开关会刷新筛选并在关闭时取消中子质任务。查看 dig.png。直接调用挖掘完成回调，验证 20 吨中子质无掉落、200 千克砂岩掉落 100 千克，不挖穿世界边界。
- 通过保存选项来回切换暗角和速度，确认暂停状态不变。直接触发日食切换检查遮光规则。检查地砖装饰、八种跨越架、榨汁机、运输管、干板和变温板的建筑定义，以及液桶抽出器容量。建造面板和管理列表截图保存在 build.png、jobsInfo.png、vitalsInfo.png、consumablesInfo.png 和 scheduleInfo.png。
- 通过游戏侧栏输入超出滑块范围的气压值，检查克与千克换算、计时器范围和恢复原设置。设置装载器的逻辑信号并检查收货条件。播种测试生成自然砖，打开种子选择面板，检查搬运订单，然后用游戏 API 送入种子并完成工地，检查野生米虱木和无效地点退种。查看 plant.png。
- 建造跨三格的液管桥和两端液管，向入口注入 4 千克水并调用管桥更新，检查出口质量。在装载器出口建造运输轨道，模拟供电等条件满足且逻辑信号为红，检查库存送出后恢复原有分配模式。
- 安装 VignetteBegone、Resize Dup UI、Controlled Buildings 和 Drywall Hides Pipes 时，可执行 `./tests/PiTweak/run.ps1 -Save $save -Coexist -Defaults`，检查四个工坊模组的 DLL、对应选项禁用和运行时让渡。此组合只测兼容性。
- 启用规则后还检查电池容量、陨石伤害事件、即时拆除、储存、燃气灶配方、产量、保鲜、科研、日光和管道容量。生产测试通过游戏 API 设置设备运行条件并完成订单。
- 本机已安装工坊条目 3280056840 时，可额外执行 `./tests/PiTweak/run.ps1 -Save $save -Workshop`，核对加载记录、打印选项禁用和无重复按钮。
- 检查打印舱单卡与整组重抽、搜索、替换和打印。检查临时目录中的 offers.png、picker.png。第二次传入 printed.sav 检查上次补给记录能否重载，同时验证清除沙盒和调试标记仅影响写出的存档。
- 游戏日志出现异常、断言失败或存档哈希不一致时脚本报错。超时恢复参照[游戏内自动化测试](../../docs/agents/game-testing.md#超时与恢复)。配置文件另位于 mods/config/OvoniPiTweak/config.json。

## 画作与背景墙的读档检查

启用本地调校台，在当前星球选择已有画作与干板墙或变温板重叠的存档。用 `./tests/PiTweak/run.ps1 -Save $save -Paintings` 单独运行。此模式沿用当前模组和设置，只加载副本并暂停检查，不写出存档。重复运行同一存档，对照每次临时目录中的 `paintings.png` 和 `result.log`。

测试核对三种画布的建筑定义，并逐格检查已有画作与背景墙的深度。已分配绘制批次的部分还会核对批次间距能否覆盖游戏的最大深度偏移。分别检查只开干板遮挡、只开变温板遮挡、两者同时开启及全部关闭的情况。
