# 配方库存控制测试

在仓库根目录构建模组后, 用 PowerShell 7 运行 `./tests/RecipeStockControl/run.ps1 -LogicOnly` 可单独验证规则, 不启动游戏.

按[游戏内自动化测试](../../docs/agents/game-testing.md)准备已启用本地模组的专用存档. 需要有空地建造燃气灶、两座堆肥堆、储气库和藻类蒸馏器, 存档中不要已有自动控制莎莎酱的燃气灶.

在仓库根目录运行 `./tests/RecipeStockControl/run.ps1 -Save <存档绝对路径>`. 首次运行检查建筑接入、逻辑组合、边界、原料保底、燃气保留、其他配方制作、复制设置和侧栏交互. 检查临时目录中的 side.png、dialog.png、products.png 和 result.log. 再以该目录的 stock.sav 为输入执行同一命令, 验证存档重读后的多产物规则、燃料和自动扫描. 两次均应输出 PASS.
