# 植物自动收获测试

按 [游戏内自动化测试](../../docs/agents/game-testing.md) 准备 Steam 和测试存档. 测试会在副本中找到 8 × 5 的空地并创建密封种植区. 使用有米虱木、毛刺花和淤泥根的游戏版本. 测试 DLL 临时随本地模组加载

从仓库根目录执行

    ./scripts/build.ps1 -Mod plant-auto-harvest -InsToGame
    ./tests/PlantAutoHarvest/run.ps1 -Save $save -Standalone

将 $save 设为专用存档的绝对路径. -Standalone 只加载本模组, -LocalOnly 保留玩家启用的本地模组, 省略两者则沿用原有组合. 脚本会临时启用本模组并还原配置

首轮核对选项的全选和清空、单种类例外、倍率范围、取消和保存, 通过植物菜单与原版拖选工具验证单株覆盖、跨种类复制和恢复默认. 用游戏 API 提高成熟度并等待模拟检查收获、掉落、原版任务和再生状态. 分别强制种子判定成功或失败. 测试一次性食物, 加载土星动物捕草时另测延迟产物

将 $run 设为首轮输出的临时目录, 保留同目录的 cell.txt, 再执行

    ./tests/PlantAutoHarvest/run.ps1 -Save "$run/plants.sav" -Standalone

确认重新读档后单株选择、复制结果、跟随默认值的植物仍相互独立. 两轮都应输出 PASS 和 SHA-256 检查结果. 查看临时目录的 options.png 和 result.log, 按公共指南检查 Player.log 和还原结果
