# Ovoni 研究队列 (Research Queue)

在研究界面安排跨分支的研究顺序, 支持中英文界面

## 添加研究

- 点击未排队的科技, 用它和未完成的前置科技替换队列. 按住 Shift 点击则追加到队尾, 共用的前置科技只添加一次
- 科技树标题中的方括号表示研究次序. 左侧 "队列" 标签显示总数、研究顺序和解锁内容

研究严格按顺序进行, 队首缺少设备或技能时不会自动跳过

## 管理队列

- 拖动一行调整顺序. 向上拖会带上越过的前置科技, 向下拖会带上越过的依赖项. 联动的项目会一起高亮, 在列表外松开可取消
- 点击队列行可定位科技, 悬停查看各类研究点的进度. 搜索或使用筛选预设时会返回 **分类**
- 在科技树中再次点击已排队的科技, 或点击队列行的 **×**, 会同时移除依赖它的研究, 保留其他分支和已有研究点

## 存档与兼容性

队列随存档保存. 从 Steam 版迁移时, 先停用 [Research Queue](https://steamcommunity.com/sharedfiles/filedetails/?id=1893887916), 再启用本模组. 两者使用相同的存档组件, 请勿同时启用. 建议先备份存档

适用于游戏构建 766861 起的研究界面. 修改研究队列、科技树点击行为或侧栏布局的其他模组可能与之冲突

## 来源

根据 Peter Han 的 [Research Queue](https://github.com/peterhaneve/ONIMods/tree/2daab1ecc44aec275958233c748077c71394ae1f/ResearchQueue) 和 Nick Weedon 的 [PR #756](https://github.com/peterhaneve/ONIMods/pull/756) 改编, 使用游戏自带的 Unity UI. 原作授权见 [MIT 许可证](LICENSE.txt)
