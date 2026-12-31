# AGENTS.md

## 开始工作

接手 Ovoni 无尽星海时，先读[当前交接点与接续规则](docs/endless-galaxy/progress.md)、[项目首页](docs/endless-galaxy/README.md)和[游戏数据与接口速查](docs/endless-galaxy/runtime-reference.md)。先复用文档中的版本、接口和实测数据，按缺口查询。每次只做当前任务，按接续规则分步提交，完成后在当前 Codex 对话直接开始下一项。仅当大量无关历史已明显妨碍继续工作时，按[交接说明](docs/endless-galaxy/handoff.md#上下文过重时交接)自动开启新对话并发送接续提示词。

修改已有模组时, 从 [README 的模组列表](README.md#模组列表)确认模组, 按下载文件名找到 `src/Mods/<模组目录>/README.md` 阅读玩家说明, 核对同目录下的 `.csproj`、`mod.yaml` 和源码. 新增模组时从项目规范开始

## 按任务查阅

| 任务                                       | 开始前阅读                                                                                                             |
| ------------------------------------------ | ---------------------------------------------------------------------------------------------------------------------- |
| 新增模组                                   | [项目与清单](docs/agents/mod-conventions.md) 和 [接入游戏](docs/agents/mod-development.md#接入游戏)                    |
| 新增或修改模组名称、说明、标识及兼容性字段 | [清单命名规范](docs/agents/mod-conventions.md#命名规范) 和 [版本与兼容性](docs/agents/mod-conventions.md#版本与兼容性) |
| 调整项目、程序集引用或共享源码             | [模组开发规范](docs/agents/mod-conventions.md)                                                                         |
| 修改游戏 API、Harmony 补丁、界面文案或选项 | [模组开发方法](docs/agents/mod-development.md)                                                                         |
| 新增或调整窗口、控件、图标及交互           | [模组UI规范](docs/agents/mod-ui.md)                                                                                 |
| 构建、检查产物或本地安装                   | [构建与本地安装](docs/agents/build.md)                                                                                 |
| 修改游戏行为、编写或运行测试               | [游戏内自动化测试](docs/agents/game-testing.md)                                                                        |
| 打包、发布或维护更新日志                   | [打包与发布](docs/agents/publishing.md)                                                                                |
| 配置 IDE、维护文档或提交改动               | [贡献指南](CONTRIBUTING.md)                                                                                            |

## 工坊描述硬性限制

**每个模组的工坊描述绝对不能超过 7999 个 UTF-8 字节。** 按中英文正文加公共后缀并转换为 BBCode 后的总字节数计算。修改 `src/Mods/<模组目录>/README.md` 后必须运行 `./scripts/update-steam-description.ps1 -Mod <模组目录>`，修改公共后缀或转换逻辑后用 `-All`。只做本地预览，不加 `-Publish`。超限时精简正文并重新验证，通过后才能交付。详见[更新工坊描述](docs/agents/publishing.md#更新工坊描述)。

## README 模组链接

根 README 的模组名称只链接到对应的 Steam 创意工坊条目. 用 `mod.yaml` 的 `staticID` 在[工坊发布记录](docs/steam-hashes.json)中核对已发布条目的 `itemId`. 未取得或无法确认工坊链接时, 模组名称写纯文本, 保留说明和下载链接, 禁止用模组 README 路径或猜测的地址代替. 交付时列出缺少链接的模组, 首次发布后核对并补齐

在根 README 的模组列表新增条目时, 即使尚未发布, 也要同时添加 `[下载](https://github.com/tiouoo/ovoni-mods/releases/download/publish/<模组目录>.zip)`. 按 [发布脚本](scripts/publish.ps1) 核对仓库、标签和附件名, 其中 `<模组目录>` 取自 `src/Mods/` 下的实际目录名. 已发布的附件可对照 GitHub Release 的 `browser_download_url` 验证

## 交付

按[提交前验证](CONTRIBUTING.md#提交前验证)检查改动. 列出已执行的命令和结果, 说明未执行的检查及原因
