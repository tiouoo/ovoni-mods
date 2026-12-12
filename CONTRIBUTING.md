# 贡献指南

## 配置 IDE

1. 将 [`src/Directory.Build.user.props.example`](src/Directory.Build.user.props.example) 复制为同目录下的 `Directory.Build.user.props`
2. 将 `ONIGameDir` 设为游戏安装目录

## Issue 与 Pull Request

- Issue 请注明模组版本, 游戏构建号和复现步骤, 按需附游戏日志及相关模组列表
- Pull Request 请说明改动范围和验证结果
- 新增模组时更新根 README 的模组列表, 修改玩家可见行为时更新对应的模组 README

## 提交前验证

- 运行 `git diff --check` 和构建手册中的模组列表命令
- 核对受影响的项目, 清单, 解决方案条目和共享源码导入, 文档改动需检查链接
- 环境具备时构建受影响的模组并检查产物
- 改动游戏行为时进行游戏内验证, 在 PR 中注明未执行的检查及原因
