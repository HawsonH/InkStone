# SceneModules

`SceneModules` 是独立组装的场景表现模块；它们不拥有跨场景流程、权威业务状态、存档或 Bootstrap 入口。

## 正式调用链

```text
GameFlowController
  → SceneModuleGameFlowGateway
  → ISceneNavigator.NavigateAsync<Request, Result>
  → <Module>SceneRoot
  → Result
  → GameFlowController
```

- `GameFlowController` 是唯一跨场景路由状态机。
- `SceneModuleGameFlowGateway` 是唯一了解十组场景 `Request` / `Result` 的适配层；它从权威业务系统读取快照、创建 Request，并把 Result 转成稳定 Intent。
- 每个场景只能有一个实现 `ISceneModule<TRequest, TResult>` 的 `*SceneRoot`。它读取 Request、驱动模块内部 UI/交互，并只完成一个 Result。
- `GameFlowOperations` 在 Result 转为 Intent 后重查权威数据、校验条件并提交货币、体力、仓库、订单和存档相关业务操作。

## 目录与程序集

- `Contracts/`：唯一的跨模块场景契约程序集 `InkStone.SceneModules.Contracts`。只依赖 `InkStone.Global.Contracts`，不引用 UnityEngine 或具体模块。
- `<Module>/Presentation/`：场景根节点、View 和模块内交互控制器。
- `<Module>/Scenes/`：场景资产。
- `<Module>/Domain/`、`Resources/`、`Tests/`：仅限模块内部实现、资源和测试。

模块运行时程序集只能引用 `InkStone.SceneModules.Contracts`、`InkStone.Global.Contracts` 和本模块明确需要的 Unity/UI 程序集；不得恢复已删除的 `InkStone.<Module>.Contracts` 私有程序集。

## 场景实现约束

1. `SceneRoot` 只读取匹配的不可变 Request，并且只通过完成匹配的 Result 离开场景。
2. 模块不得调用 `SceneManager.LoadScene`、`ISceneNavigator` 或直接决定下一场景。
3. 模块不得访问静态跨场景 Session、`PlayerPrefs`、文件系统或 `DontDestroyOnLoad`，也不得直接修改货币、体力、仓库、订单或存档。
4. 场景 UI 的新增行为应落在模块内部 View/Controller，由 `SceneRoot` 协调；不得引入 Demo EntryPoint 或 Demo Installer。
5. Result 中的 ID、分数和玩家选择都只是意图/玩法产出。GameFlow 在业务提交前必须重新查询和校验权威状态。

## Bootstrap 与场景接入

正式入口只保留 `Bootstrap.unity` 中的 `GameFlowInstaller`。Installer 注册十个场景位置，恢复聚合存档后启动 `GameFlowController`；不得把单模块 Demo Bootstrap 当作正式启动方式。

场景/UI成果接入时，保留场景、资源和模块内交互，改造控制器以遵守上述 Request/Result 边界；新增流程字段先进入集中 Contracts，再由 Gateway 映射。