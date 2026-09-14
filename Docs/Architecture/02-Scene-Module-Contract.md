# 02．场景模块输入／输出契约

## 1. 原子场景模块定义

原子场景模块是由一个 Unity Scene 与其同名文件夹组成的垂直切片。它提供一项可独立导航的场景能力：接收自身的 Request、执行自身交互、以单一强类型 Result 结束。模块不知道调用者、前一个／下一个模块，也不决定后续导航。

每次导航的职责分工如下：

```text
GameSystem（或其他上层调用方）建立 Request
        ↓
ISceneNavigator 加载目标场景（Additive）
        ↓
Navigator 将已组合的 Context 与 Request 交付给 SceneRoot
        ↓
模块执行自身流程
        ↓
SceneRoot 以单一 Result 完成
        ↓
Navigator 卸载模块场景，并将 Result 返回调用方
        ↓
GameSystem 根据 Result 决定重试、分支或下一次导航
```

`Bootstrap` 是唯一 Composition Root：它注册全局服务、模块实现、`SceneId` 映射和具体 GameSystem；它不编写具体玩法流程。`ISceneNavigator` 只负责加载、初始化、等待结果和卸载，不决定玩法的下一步。

模块不需要、也不应知道：谁启动它、前一个／下一个场景为何、其他模块的 `MonoBehaviour` 位于何处，或具体 GameSystem 的类型与状态。

## 2. 必备公开契约

每个模块至少需在自身 `Contracts` 中定义下列概念；类名可按实际功能调整，但职责不可省略。

| 契约 | 职责 | 规则 |
| --- | --- | --- |
| `SceneId` | 标识可导航的模块场景 | 使用稳定的逻辑 ID；不得使用 Build Index、`.unity` 路径或散落的场景名称字符串。 |
| `SceneRequest` | 通用导航输入基类或封套 | 只能包含可传递的业务数据，不含 Unity 场景对象或运行时协作对象。 |
| `<Module>Request` | 模块专属的强类型输入 | 只描述本次进入模块需要的数据；不可包含其他模块类、View、GameSystem、服务实现或回调。 |
| `SceneResult` | 通用导航输出基类或封套 | 表达完成、取消、失败等终态。 |
| `<Module>Result` | 模块专属的强类型输出 | 只返回上层流程真正需要的数据；不包含下一场景决定。 |
| `ISceneModule` | 接收注入、开始与结束的生命周期入口 | 每次加载只完成一次，完成后不可再次输出。 |
| `ISceneNavigator` | 全局导航抽象 | 供上层流程导航原子模块；负责加载、交付输入、等待结果和卸载。 |

### `SceneId` 规则

模块在自己的 Contracts Assembly 中公开逻辑 ID：

```csharp
public static class BattleSceneId
{
    public static readonly SceneId Value = new("module.battle");
}
```

GameSystem 只使用 `BattleSceneId.Value`。Unity 场景路径、Addressables Key 或其他加载信息由 Bootstrap 注册到 Navigator 的映射中：

```text
module.battle  ->  SceneModules/Battle/Scene/Battle.unity
```

更换场景文件位置或加载技术时，不得要求修改调用方的 `SceneId`。

## 3. Assembly 边界

模块的公开 API 与 Runtime 实现必须拆分：

```text
SceneModules/Battle/
  ├── Contracts/
  │   ├── BattleSceneId.cs
  │   ├── BattleRequest.cs
  │   ├── BattleResult.cs
  │   └── InkStone.Module.Battle.Contracts.asmdef
  ├── Domain/
  ├── Application/
  ├── Presentation/
  ├── Scene/
  └── InkStone.Module.Battle.asmdef
```

依赖规则：

```text
GameSystems.Adventure -> InkStone.Module.Battle.Contracts
GameSystems.Adventure -X-> InkStone.Module.Battle

InkStone.Module.Battle -> InkStone.Module.Battle.Contracts
InkStone.Module.Battle -X-> 其他 InkStone.Module.*
```

因此，GameSystem 可以使用模块的 `SceneId`、Request 与 Result，但不得引用 `BattleSceneRoot`、Controller、View、场景资源或模块 Runtime Assembly。

## 4. 框架接口外形（实现规格，尚未建立）

以下签名是第一个 Global Contracts/Runtime 垂直切片应遵守的实现规格；它不是当前项目内已存在的代码。命名空间统一使用 `InkStone.Global.Contracts`；模块 Contracts 使用 `InkStone.Module.<Name>.Contracts`，模块 Runtime 使用 `InkStone.Module.<Name>`。`GameSystems` 使用 `InkStone.GameSystems.<Name>` 与（若存在）`InkStone.GameSystems.<Name>.Contracts`。

```csharp
public abstract record SceneRequest;

public abstract record SceneResult;

public interface ISceneModule : IDisposable
{
    SceneId Id { get; }
    void Initialize(SceneModuleContext context);
    void Start();
}

public interface ISceneModule<TRequest, TResult> : ISceneModule
    where TRequest : SceneRequest
    where TResult : SceneResult
{
    void Initialize(SceneModuleContext context, TRequest request);
    Task<TResult> Completion { get; }
}

public interface ISceneNavigator
{
    Task<TResult> NavigateAsync<TRequest, TResult>(
        SceneId destination,
        TRequest request,
        CancellationToken cancellationToken = default)
        where TRequest : SceneRequest
        where TResult : SceneResult;
}
```

`Completion` 是唯一的公开完成通道。模块 Runtime 可以在内部用 View 事件、`TaskCompletionSource<TResult>`、Coroutine 或其他机制实现它，但不得向上层暴露 `Completed` 事件或回调作为导航 API。每次加载的模块实例只能完成一次；重复完成、`Start()` 前完成、或 `Dispose()` 后继续完成均为 Runtime bug，应由模块测试覆盖。

`ISceneNavigator.NavigateAsync` 的泛型实参必须同时与 Request、Result 及目标 `SceneRoot` 实现的 `ISceneModule<TRequest, TResult>` 完全匹配。错误的 `SceneId` 映射、根对象不存在/重复、类型不匹配、加载失败或初始化失败均是导航基础设施错误，Navigator 在清理后抛出 `SceneNavigationException`（包含 `SceneId` 和操作阶段）。它**不**伪造某个模块专属的失败 `TResult`。调用方取消时抛出标准 `OperationCanceledException`；模块的业务失败、取消或成功则必须以该模块定义的 `TResult` 终态返回。

### `SceneModuleContext` 应包含什么

Context 只提供该模块明确允许使用的**抽象服务**与生命周期能力，例如取消令牌、模块记录器，以及已经进入 `Global.Contracts` 的 `IAudioService`、`ISaveRepository`、`IClock`。它不是流程数据容器，也不是万能 Service Locator；禁止 `GetService<T>()`、字符串键查询或将 DI Container 暴露给模块。每增加一项 Context 服务，都必须在模块的公开依赖说明中解释其必要性。

```text
Request  = 此次进入模块的业务输入数据。
Result   = 模块结束时产生的业务结果数据。
Context  = 模块运行期间使用的稳定抽象服务与生命周期能力。
```

Context 不得暴露具体 `GameSystem`、其他模块的 `SceneRoot`／Controller／View、场景对象或任意类型查询容器。

### `SceneId`、注册与加载后端

`SceneId` 是唯一由 GameSystem 使用的逻辑标识。Bootstrap 将其注册为 `SceneRegistration`，其中包括仅供加载后端使用的 `SceneLocation`（例如 SceneManager 场景路径或未来的 Addressables key）；调用方绝不看到 `SceneLocation`。

首个实现采用 `SceneManager` 的 Additive 加载后端：已注册功能场景必须进入 Build Settings，`Bootstrap.unity` 是唯一启动场景。当前工程尚未安装 Addressables，故不得在 Global Contracts 或模块 Contracts 中引用 `Unity.Addressables`。未来切换时新增 `ISceneLoader` Adapter，由 Bootstrap 将同一 `SceneId` 映射到 Addressables location；`ISceneNavigator`、GameSystem 和模块 Contracts 不变。

### Request／Result 设计准则

- 采用不可变数据：构造函数设置，或只读属性／`record`。
- 可序列化与可记录，但不得包含 `GameObject`、`MonoBehaviour`、`ScriptableObject` 实例等跨场景对象引用。
- 不得包含 GameSystem、具体服务实现、`Action`、`Func`、事件订阅、回调或其他运行时协作对象。
- Result 必须有明确终态，例如 `Completed`、`Cancelled`、`Failed`；不要用 `null` 表示不同语义。
- 数据量保持小。大量共用持久状态应通过明确的全局 Repository 读写，而非塞入 Request。
- 模块 API 改动时，将契约视同版本化 API；先更新调用方与测试，再移除旧字段。

## 5. 场景内组合方式

每个功能场景根对象建议只有一个 `<Module>SceneRoot`。它负责接住 Navigator 交付的 Context 和 Request，建立该模块内部的 Controller／Presenter，并将 View 事件转为 Application 层操作。

```text
<Module>SceneRoot (Presentation / Composition Boundary)
  ├── <Module>Controller or Flow
  ├── Views / UI / Cameras / Input Adapter
  └── Module Lifetime Scope
```

限制：

1. View 只发出用户意图与呈现状态，不直接调用存档、加载其他场景或修改全局静态数据。
2. Controller／Use Case 通过接口使用服务，不直接使用其他模块类或具体 GameSystem。
3. `SceneRoot` 完成时只完成一次强类型 `Completion` Task；Navigator 是唯一卸载场景的一方。
4. 原子模块不能调用 Navigator 来决定下一个玩法场景；需要退出、取消或失败时，以 Result 的终态表达。
5. 所有事件订阅、Input Action、异步工作、Coroutine、音效 Handle 都要在 `Dispose`／卸载时取消或解除，防止 Additive 场景残留引用。

### SceneRoot 定位和生命周期

Navigator 在目标 Additive Scene **仅在该 Scene 范围内**枚举启用/未启用对象上的 `MonoBehaviour`，并筛选可转换为当前封闭泛型 `ISceneModule<TRequest, TResult>` 的对象。结果必须恰好一个；零个或多个均属于 `SceneNavigationException`，不得以全局 `FindAnyObjectByType`、标签或层级路径猜测根对象。

对一次成功导航，严格执行：

```text
创建模块 CancellationTokenSource 与生命周期 Scope
    -> Additive 加载注册场景
    -> 定位唯一兼容 SceneRoot
    -> root.Initialize(context)
    -> root.Initialize(context, request)
    -> root.Start()
    -> await root.Completion
    -> root.Dispose()
    -> 释放 Scope
    -> 卸载该 Additive Scene
    -> 向调用方返回 Result
```

`Initialize(SceneModuleContext)` 用于不依赖 Request 的公共装配；泛型 `Initialize(context, request)` 接收本次输入。两者都成功后才可 `Start()`。若任一步失败，Navigator 必须按同一反向清理路径释放已经获得的资源；`Dispose()` 必须可重复调用且不得因部分初始化而失败。

### 并发、取消与竞态策略

- **单活跃模块**：首个版本的 Navigator 在整个进程内一次只允许一笔尚未完成的导航。第二笔请求立即以 `InvalidOperationException` 失败；不得排队、覆盖或隐式卸载前一个模块。需要并行 Overlay/Loading UI 时，应在未来以独立、经 ADR 批准的导航域设计。
- **加载期间取消**：若调用方在场景加载完成前取消，Navigator 取消/等待加载操作能安全结束，卸载任何已加载场景，释放 Scope，然后抛出 `OperationCanceledException`。
- **活动期间取消**：Navigator 取消 `SceneModuleContext` 的生命周期令牌，调用 `root.Dispose()`，卸载场景，最后抛出 `OperationCanceledException`。模块必须监听 Context 的令牌并停止自身异步工作。
- **完成与取消竞争**：若 Navigator 已先观察到 `Completion` 的成功结果，则返回该 Result；否则取消优先。无论结果如何，清理只执行一次。
- **异常处理**：模块在 `Completion` 中报告的异常、或生命周期调用抛出的异常，不转换为业务 `TResult`；Navigator 在清理后包装/抛出 `SceneNavigationException`，并保留原始异常。业务预期失败须由模块主动产生其 `Failed` Result 终态。

## 6. GameSystem 编排多个模块

GameSystem 持有跨场景流程状态，负责步骤选择、Result 到下一个 Request 的映射、分支、重试、取消和最终结果聚合。它只依赖 `ISceneNavigator`、全局 Contracts 和实际需要的模块 Contracts。它应明确处理三类导航结果：模块返回的业务终态、调用方取消导致的 `OperationCanceledException`，以及表示配置/加载/模块生命周期错误的 `SceneNavigationException`；后两者不应被误当作模块的业务 `Failed` Result。

```csharp
public sealed class AdventureGameSystem
{
    private readonly ISceneNavigator _navigator;

    public AdventureGameSystem(ISceneNavigator navigator)
    {
        _navigator = navigator;
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var character = await _navigator.NavigateAsync<
            CharacterSelectRequest,
            CharacterSelectResult>(
            CharacterSelectSceneId.Value,
            new CharacterSelectRequest(),
            cancellationToken);

        if (character.Outcome == CharacterSelectOutcome.Cancelled)
        {
            return;
        }

        var battle = await _navigator.NavigateAsync<
            BattleRequest,
            BattleResult>(
            BattleSceneId.Value,
            new BattleRequest(
                CharacterId: character.CharacterId,
                EnemyId: "slime",
                EnemyHp: 30),
            cancellationToken);

        // 由 GameSystem 根据 battle.Outcome 决定结算、重试或结束流程。
    }
}
```

数据流如下：

```text
CharacterSelectResult { CharacterId }
        ↓ GameSystem 映射
BattleRequest { CharacterId, EnemyId, EnemyHp }
        ↓
BattleResult { Outcome, RemainingHp, Rewards }
        ↓ GameSystem 映射
SettlementRequest { RemainingHp, Rewards }
```

模块之间不直接交互：

```text
Module A Result
        ↓
GameSystem 映射、保存或判断流程状态
        ↓
Module B Request
```

Module B 不知道数据是否来自 Module A，也不知道 GameSystem 接下来会执行什么。

## 7. 模块完成定义（Definition of Done）

在声明一个场景模块可整合前，必须确认：

- [ ] 场景、文件夹、Assembly 名称一致且符合命名规则。
- [ ] `SceneId`、Request、Result、公开服务依赖均已记录于模块 README 或 PR。
- [ ] Contracts 与 Runtime 已拆分为独立 Assembly，且 Runtime 不泄漏为其他模块或 System 的依赖。
- [ ] 没有引用其他 `InkStone.Module.*` Runtime Assembly，也不引用具体 GameSystem。
- [ ] 不使用硬编码 Build Index、`.unity` 路径或直接 `SceneManager.LoadScene`。
- [ ] Request／Result 不包含 Unity 对象、GameSystem、回调或具体服务实现。
- [ ] 以 Play Mode 测试覆盖初始化、成功完成、取消／失败、卸载清理。
- [ ] 用 Edit Mode 测试覆盖不依赖 Unity API 的 Domain／Application 规则。
- [ ] 卸载后没有残留事件订阅、重复 Input 触发或常驻场景对象。