# 游戏内自动化测试

使用独立的临时测试 DLL, 通过游戏的 KMod 加载器和 Harmony 自动读档、运行断言、写日志并退出. 不使用 Computer Use、鼠标或键盘. 游戏仍会打开窗口. 测试项目放在 tests 下, 不加入模组发布目录, 不改写游戏 DLL, 不把自动读档或退出逻辑编入正式模组.

## 运行机械臂测试

在 Windows PowerShell 7 中运行. 先退出游戏, 保持 Steam 登录, 按[构建说明](build.md)设置 ONI_GAME_DIR. 确认当前 DLC 已启用本地方向可调自动清扫器. 选用专门的测试存档, 需要已探索区域内有四处可放置机械臂的位置, 每处右边一格有地面可放铜. 测试时避免启动第二个游戏实例或修改配置.

```powershell
$root = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Klei/OxygenNotIncluded'
./scripts/build.ps1 -Mod directional-transfer-arm -OutputRoot "$root/mods/Local"
$save = Get-Item "$root/cloud_save_files/*/测试/测试.sav"
./tests/DirectionalTransferArm/run.ps1 -Save $save.FullName
```

若有多个账号, 将 -Save 指向单个测试存档的绝对路径. [运行脚本](../tests/DirectionalTransferArm/run.ps1)测试本地已安装的版本, 默认保留当前模组组合. 要复测 Show Building Ranges, 分别在禁用和启用它时运行, 从 Player.log 核对 Loading MOD dll: ShowRange.dll, 仅有订阅记录不能证明加载成功.

## 工作流程与判定

1. 脚本创建独立临时目录, 复制存档为 input.sav, 备份 mods/mods.json 和 kplayerprefs.yaml. 编译 net48 的 [ArmProbe](../tests/DirectionalTransferArm/ArmProbe.cs), 将 ArmProbe.dll 和一次性 ArmProbe.run 放到已启用的本地模组目录. 同一目录可包含多个程序集, 每个程序集只有一个 UserMod2 入口.
2. 通过 Steam 的 -applaunch 457140 启动, 沿用玩家的启动选项. 测试入口读取并移除标记. MainMenu.OnSpawn 后调用 LoadScreen.DoLoad 加载副本. Game.OnSpawnComplete 后用协程建造四种朝向, 等待组件完成 OnSpawn 再扫描, 避免读取尚未初始化的 gameCell.
3. 在右侧一格生成铜, 临时设置运行条件并让模拟推进, 等待物品可达状态更新. 暂停后调用滑条、穿墙开关和 AsyncUpdate, 对照 RenderRangeVisualizer 生成的遮挡纹理、可见格数与 IsCellReachable. 默认 7 格、不对称范围、穿墙开关、缩到 0、超过 64 格宽及跨朝向复制都要通过. 左 1、上 4、右 6、下 2 穿墙时应有 8 × 7 = 56 格.
4. 右侧范围从 0 调到 1, 确认铜从取物候选列表外变为列表内. 测试覆盖取物筛选, 未模拟完整送货任务. 游戏 API 直接指定 O 键对应的四个朝向, 不检查键位绑定.
5. 查看临时目录的 result.log, 末行必须为 PASS. 检查 Player.log 中的加载记录与异常. 游戏退出后脚本核对原档和副本的 SHA-256, 清理测试 DLL, 恢复两份配置. 临时目录保留日志、备份和存档副本, 不提交.

## 故障恢复

若 5 分钟超时, 检查 Player.log 是否进入模组安全模式、Steam 初始化失败或缺少测试 DLL. 若游戏仍运行, 脚本不会强制关闭. 退出后移除本次添加的 ArmProbe.dll 和残留的 ArmProbe.run, 从脚本打印的临时目录将 mods.json 还原到 mods 目录, kplayerprefs.yaml 还原到游戏文档根目录. 如果物品移动或不可取, 检查地形、物品可达状态和模拟是否推进. 游戏更新后重新核对私有方法、字段和 Harmony 补丁目标.
