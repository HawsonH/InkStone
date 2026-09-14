# InkStone 预架构

此文件夹定义 InkStone 在游戏内容尚未开始制作前的程序与场景边界。目标是让团队能并行开发多个场景模块，并将跨场景需求集中于全局核心，避免项目在功能增加后形成相互引用的单体结构。

> 本文档描述的是目标架构与建立顺序；目前不包含任何游戏玩法、实现脚本、Assembly Definition 或正式场景。

## 文档导航

| 文档 | 用途 |
| --- | --- |
| [01-Architecture.md](01-Architecture.md) | 整体分层、职责边界、依赖规则与目标文件结构。 |
| [02-Scene-Module-Contract.md](02-Scene-Module-Contract.md) | 场景模块的输入、输出、注入与卸载契约。 |
| [03-Team-Workflow.md](03-Team-Workflow.md) | 模块建立、多人协作、审查与整合流程。 |
| [ADR/ADR-001-GameSystem-Orchestrated-Scene-Modules.md](ADR/ADR-001-GameSystem-Orchestrated-Scene-Modules.md) | GameSystem 编排原子模块及 Runtime 可替换性的决策记录。 |

## 架构摘要

```text
Bootstrap Scene
      |
      v
Composition Root（安装全局服务、注册模块与 GameSystem、发起初始入口）
      |
      v
GameSystem（持有跨场景流程状态，基于 Result 决定下一步）
      |
      +-- ISceneNavigator.NavigateAsync(SceneId, Request)
      |       |
      |       +-- 加载、初始化、等待并卸载 Scene Module A
      |       +-- 返回 A 的 Result
      |
      +-- Result -> Request 映射后导航 Scene Module B

Scene Module A  -X->  Scene Module B
```

- **场景模块**：一个可独立加载、初始化、执行与卸载的功能单元。它只知道自己的输入、输出与被注入的抽象接口。
- **全局核心**：跨场景存活的基础服务与共用值对象。它不知道各个关卡、UI 或玩法细节。
- **GameSystem**：跨场景玩法流程的所有者。它只依赖模块 Contracts 和 `ISceneNavigator`，负责 Result 到下一 Request 的映射、重试、分支、取消和最终结果聚合。
- **Scene Navigator**：技术执行者。它只负责加载、定位唯一 SceneRoot、传入 Context/Request、等待 Result 并卸载；它不选择下一玩法步骤。
- **组合根（Composition Root）**：唯一允许具体类彼此组合的位置。它安装全局服务、场景映射、模块 Runtime 与具体 GameSystem，并仅决定初始入口；不包含玩法分支。

## 建议导入顺序

1. 建立 `Bootstrap` 常驻场景，作为唯一构建进入点。
2. 建立 `Global` 的 Contracts、Runtime、Infrastructure 与 Tests Assembly Definition。
3. 实现最小的 `SceneId`、Request/Result、`ISceneNavigator` 与 SceneModule 生命周期契约。
4. 使用 `SceneManager` Additive 加载器实现最小 `SceneNavigator`，以测试替身验证其生命周期和清理；尚未导入 Addressables 时，不预先耦合 Addressables API。
5. 按照 [02-Scene-Module-Contract.md](02-Scene-Module-Contract.md) 建立第一个垂直切片模块 Contracts，再以 Fake `ISceneNavigator` 实现首个 GameSystem 流程测试。
6. 以 Play Mode 测试验证“加载 → 定位根对象 → 注入 → 返回结果 → 卸载”完整循环，再扩展真实模块与流程。

## 非目标

本预架构刻意不预先决定以下内容：

- 具体游戏类型、角色、关卡、战斗或 UI 流程。
- 第三方 DI、事件总线或异步加载套件。
- Addressables、云存档、多人联机及分析服务的供应商。

如未来要导入上述能力，应先以既有全局接口扩展 Adapter，而非让场景模块直接依赖供应商 SDK。