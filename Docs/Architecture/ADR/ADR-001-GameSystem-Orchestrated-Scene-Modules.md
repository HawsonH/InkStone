# ADR-001：由 GameSystem 编排原子 SceneModule

- **状态**：已接受
- **日期**：2026-09-13
- **决策者**：InkStone 核心组

## 背景

InkStone 需要让可独立导航的场景能力（例如角色选择、战斗、结算）由不同成员并行实现，同时允许同一批模块被不同游戏模式或流程复用。若场景模块直接跳转到下一个场景，或 Navigator/Bootstrap 根据模块输出决定下一步，流程规则会散落在技术基础设施和多个场景中；模块 Runtime 也会成为调用方的编译时依赖，难以替换和测试。

项目当前是 Unity 6.5 的空白工程：没有既有 C#、asmdef、DI 容器、Addressables 或导航实现。因此可在第一行框架代码前固定这一边界，避免产生兼容性迁移成本。

## 决策

1. 每个原子 SceneModule 在 `InkStone.Module.<Name>.Contracts` 中公开稳定的 `SceneId`、不可变 Request 和带明确终态的 Result；其 Unity Scene 与 Runtime 位于 `InkStone.Module.<Name>`。
2. 跨场景玩法流程由可插拔的 `InkStone.GameSystems.<Name>` 拥有。System 只依赖 `ISceneNavigator` 和实际所需的模块 **Contracts**，并独占 Result → Request 映射、步骤选择、重试、分支、取消和流程结果聚合。
3. `ISceneNavigator` 是技术执行抽象：根据 Bootstrap 注册的 `SceneId` 映射加载 Additive 场景，定位唯一兼容 SceneRoot，传入 Context 和 Request，等待单一 Result，再执行清理和卸载。Navigator 与 Bootstrap 不包含玩法分支。
4. 模块公开完成 API 使用 `Task<TResult> Completion`。模块可以内部使用 Unity 事件、Coroutine 或 `TaskCompletionSource<TResult>`，但不得以回调/事件作为上层导航契约。
5. Bootstrap 是唯一 Composition Root。它可以引用具体模块 Runtime、加载 Adapter 和 GameSystem 以进行安装/注册，但仅决定安装集合和初始入口；其他 Assembly 不得仿效此引用方向。
6. 模块 Runtime 可以在保持其 Contracts 不变的条件下替换（不同 UI、表现、加载资源或局部实现）。同一 `SceneId` 的具体场景位置/Addressables key 仅由 Bootstrap 的注册映射负责。

## 关键运行语义

- Navigator 首版一次仅允许一个活跃功能模块；重叠导航立即失败，不隐式排队或替换现有场景。
- 模块的预期成功、取消与业务失败通过自身 Result 表达。加载、注册、根对象定位、类型匹配、初始化和生命周期错误以 `SceneNavigationException` 抛出；调用方取消以 `OperationCanceledException` 抛出。
- Navigator 无论成功、取消或异常均负责取消模块生命周期、调用 `Dispose()`、释放 Scope 并卸载已加载的 Additive Scene。模块不得自行卸载自己的场景。

## 替代方案

### 方案 A：模块直接导航下一个模块

拒绝。它会让模块依赖其他模块 Runtime 或场景名称，并把流程分支分散在 UI/Controller 中，无法为同一模块提供不同玩法流程。

### 方案 B：Navigator 或 Bootstrap 根据 Result 决定下一步

拒绝。两者是技术/组合边界，不拥有游戏业务语义；将流程放入其中会形成难以测试的全局 `GameManager`。

### 方案 C：全局事件总线或静态状态传递流程

拒绝。无强类型、所有权和生命周期的事件/静态对象会绕开 Request/Result 边界，增加 Additive 场景残留引用与隐式耦合风险。

### 方案 D：由每个模块 Runtime 公开接口给 GameSystem

拒绝。GameSystem 将与 Unity SceneRoot、View 或 Controller 编译耦合，阻碍模块 Runtime 替换与独立流程测试。

## 依赖影响

```text
GameSystems.<Name> -> Module.<Name>.Contracts
GameSystems.<Name> -X-> Module.<Name>

Module.<Name> -> Module.<Name>.Contracts
Module.<Name> -X-> Module.<OtherName>
Module.<Name> -X-> GameSystems.<Name>

Bootstrap -> Global.*, GameSystems.<Name>, Module.<Name>
Global.* -X-> GameSystems.* / Module.*
```

该规则必须通过 asmdef 引用限制和 Edit Mode 架构/流程测试共同验证。GameSystem 测试使用 Fake `ISceneNavigator`，不依赖 Unity 场景；真实 Navigator 的加载、根对象定位、取消和卸载使用 Play Mode 测试验证。

## 迁移方式

当前没有实现需要迁移。首个框架垂直切片按以下顺序建立：

1. 创建 `InkStone.Global.Contracts`、`InkStone.Shared`、`InkStone.Global.Runtime` 与对应 Tests asmdef。
2. 实现 `SceneId`、Request/Result、`SceneModuleContext`、`ISceneModule`、`ISceneNavigator`、`SceneRegistration`、`ISceneLoader` 和 `SceneNavigationException`。
3. 以 `SceneManager` Additive Adapter 实现 Navigator，并覆盖成功、取消、加载/初始化失败和重复导航测试。
4. 与首个真实模块 Contracts 一起实现 Fake Navigator 和第一个 GameSystem 的 Result → Request 流程测试。
5. 仅在导入 Addressables 后新增 `ISceneLoader` Adapter；保持 Contracts、SceneId 与调用方不变。

## 后果

### 正面后果

- 模块与 GameSystem 可在契约确认后并行开发、独立测试和独立替换。
- 玩法编排保留在具有业务语义的 System 中，导航基础设施保持通用。
- 场景路径、Build Index 和加载供应商不会泄漏到流程代码。
- 生命周期和取消责任明确，减少 Additive 场景残留对象与事件订阅。

### 代价与限制

- 每个模块必须维护 Contracts/Runtime asmdef 和明确的 Result 终态，初期文件数量更多。
- 单活跃模块限制不支持并行 Overlay；未来需要时必须设计独立导航域并新增 ADR。
- `Task` 导航边界要求 Unity 生命周期与异常/取消语义有完善的 Play Mode 覆盖。