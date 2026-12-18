# 贡献指南

## 报告问题

注明模组名称与版本、游戏构建号、启用的 DLC、复现步骤、预期结果和实际表现. 涉及模组冲突或加载失败时, 附上相关模组列表和 `Player.log` 中的错误上下文

## 配置开发环境

1. 按[构建说明](docs/build.md#准备环境)设置游戏目录. 命令行和 IDE 都能读取 `ONI_GAME_DIR`
2. 如需为 IDE 单独指定目录, 将 [Directory.Build.user.props.example](src/Directory.Build.user.props.example) 复制为同目录下的 `Directory.Build.user.props`, 设置 `ONIGameDir` 后打开 [Ovoni.slnx](Ovoni.slnx). 命令行脚本仍使用 `-GameDir` 或 `ONI_GAME_DIR`
3. 遵循 [.editorconfig](.editorconfig). 本机路径、游戏 DLL、构建产物、测试存档和个人 IDE 设置留在本机

## 维护文档

| 内容 | 维护位置 |
| --- | --- |
| 模组名称、功能和玩家说明入口 | [根 README 的模组列表](README.md#模组列表) |
| 玩家用法、默认值、兼容性、迁移和授权 | 各模组目录内随包分发的 `README.md` |
| 通用开发、构建、测试和发布流程 | [docs](docs/) 中对应的指南 |
| 任务与指南的对应关系 | [AGENTS.md](AGENTS.md) |

通用指南可以引用具体实现作为示例. 单个模组的测试前提、操作和断言留在 [tests](tests/) 下相应的测试项目中. 同一流程集中在一处维护, 其他页面链接到该章节

## 提交前验证

在仓库根目录运行

```powershell
git diff --check
./scripts/build.ps1 -List
```

根据改动范围补充检查

| 改动 | 检查内容 |
| --- | --- |
| 文档 | 检查相对路径、章节锚点和示例命令. 随包 README 中的相对链接也要能在分发目录中打开 |
| 项目或清单 | 按[命名规范](docs/mod-conventions.md#命名规范)核对标题、双语说明及标识, 检查项目属性、兼容性字段、解决方案条目、程序集引用和共享源码导入 |
| 模组或共享代码 | 环境具备时[构建受影响的模组](docs/build.md#构建模组)并[检查产物](docs/build.md#检查产物). 共享代码的影响范围包括所有导入它的项目 |
| 游戏行为 | 按[游戏内自动化测试](docs/game-testing.md)验证改动涉及的行为和边界条件 |

提交 Pull Request 时说明改动范围、已执行的命令和结果, 列出未执行的检查及原因. 新增模组时更新模组列表, 玩家可见行为变化时同步更新对应的玩家说明
