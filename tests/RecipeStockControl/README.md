# 验证配方库存控制

## 单独检查启停规则

在仓库根目录用 PowerShell 7 运行以下命令。此项无需启动游戏。

```powershell
./scripts/build.ps1 -Mod recipe-stock-control
./tests/RecipeStockControl/run.ps1 -LogicOnly
```

## 检查游戏内生产和读档

按[游戏内自动化测试](../../docs/agents/game-testing.md)准备已启用本地模组的专用存档。留出建造燃气灶、两座堆肥堆、储气库和藻类蒸馏器的空地。存档中应没有已自动控制莎莎酱的燃气灶。

退出游戏，在仓库根目录运行以下命令。

```powershell
$save = Read-Host '测试存档的绝对路径'
./tests/RecipeStockControl/run.ps1 -Save $save
```

1. 第一次运行检查生产建筑、组合条件与边界、原料保底、燃气保留、其他配方制作、复制设置和侧栏操作。查看脚本打印的临时目录中的 `side.png`、`dialog.png`、`products.png` 和 `result.log`。
2. 再次运行上面的命令，输入第一次临时目录中 `stock.sav` 的绝对路径。确认读档后多产物规则、燃料和自动扫描仍然有效。

两次运行的 `result.log` 末行都应为 `PASS`。
