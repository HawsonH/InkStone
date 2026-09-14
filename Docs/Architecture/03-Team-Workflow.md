# 03．团队协作与场景注入流程

## 1. 所有权模型

每个 `SceneModules/<ModuleName>` 由一个明确的小组或负责人拥有。除了全局契约与组合入口外，其他人不应直接修改该模块内部。跨模块需求以“扩展契约”而非“读取对方私有组件”处理。

| 变更类型 | 默认负责人 | 必要审查 |
| --- | --- | --- |
| 模块内 View、规则、配置、测试 | 模块小组 | 模块负责人 |
| Request／Result 契约 | 提案模块小组 | 调用方与核心组 |
| `Global.Contracts` | 核心组 | 至少一位使用该契约的模块负责人 |
| Navigator、Bootstrap、Assembly 引用 | 核心组 | 技术负责人 |
| `GameSystems/<SystemName>` 的 Domain／Application | 对应 System 负责人 | 涉及模块契约的调用方负责人 |
| GameSystem 对模块 `Contracts` 的依赖或映射 | 对应 System 负责人 | 模块负责人、核心组 |
| `GameSystems/<SystemName>.Contracts` | 对应 System 负责人 | 使用该契约的模块／System 负责人 |
| `Shared` 新增内容 | 提案者 | 核心组确认其确实没有业务语义 |

## 2. 新增场景模块的标准流程

1. **建立模块提案**：写下模块名称、单一职责、所有者、输入、输出、允许依赖的全局接口与预定场景名称。
2. **建立骨架**：按 `01-Architecture.md` 建立专属文件夹、空场景、`Contracts`／Runtime／Test asmdef 与模块 README。
3. **先定义契约**：在 `InkStone.Module.<Name>.Contracts` 建立或审查 `SceneId`、`<Module>Request`、`<Module>Result` 及 Result 终态。契约确认后，模块 Runtime 与使用该契约的 GameSystem 可并行开发。
4. **提供 Installer**：模块小组可提供只负责注册的 Module Installer；只有 Bootstrap/Composition Root 可以调用它，并登记 `SceneId`、场景引用与模块实现。Installer 不得启动玩法或立即导航。
5. **各自开发与测试**：模块小组只在自己的目录中完成垂直切片；System 负责人可使用 Fake `ISceneNavigator` 开发 Result→Request 映射与流程测试，二者不互相修改 Runtime。
6. **注入测试**：以测试 Request 启动，验证服务注入、完成返回及卸载。
7. **整合审查**：确认 Assembly 依赖、Build Settings、Additive 加载、内存／事件清理，以及真实 Navigator 与 GameSystem 的跨场景流程。

> 项目尚未选择 DI 框架时，首个实现可使用由 Bootstrap 独占的显式 `IGameInstaller` / `IGameCompositionBuilder`；它只提供已声明服务、`SceneRegistration` 和 GameSystem 的注册能力，绝不传入 SceneModule Context 或暴露给业务代码。若后续引入第三方容器，须以 ADR 说明迁移方式，且不得改变 Assembly 依赖方向。

## 3. 新增 GameSystem 的标准流程

1. **确认边界**：仅当能力具有跨场景游戏业务语义、需要跨场景状态，或需要编排多个原子模块时，才建立 `GameSystems/<SystemName>`。
2. **定义所有权与状态**：记录负责人、流程入口、需要长期保存的业务状态，以及其最终输出。
3. **声明依赖**：只引用实际需要的 `InkStone.Module.<Name>.Contracts`、`Global.Contracts` 与无游戏语义的 `Shared`；不得引用模块 Runtime。
4. **先写流程测试**：使用 Fake `ISceneNavigator` 覆盖成功、取消、失败、重试和分支；测试 Result→Request 映射，不依赖 Unity 场景。
5. **实现编排**：由 System 的 Application 层持有流程状态，决定步骤、重试、取消、最终结果聚合和下一次导航。
6. **提供 Installer**：System 团队可提供只负责注册的 GameSystem Installer；只有 Bootstrap 可以调用并决定是否安装该 System。
7. **整合验证**：以真实 Navigator 和已注册模块验证完整流程；Bootstrap 仅提供初始入口，不包含玩法判断。

## 4. Pull Request 检查表

### 模块 PR

- [ ] 变更限制于 `SceneModules/<ModuleName>`，或已说明必要的契约变更。
- [ ] 模块 Contracts 未引用模块 Runtime、其他模块或具体 GameSystem；模块 Runtime 未引用其他模块 Runtime。
- [ ] 新增／修改的公开 Request、Result 与服务接口均有文档与测试。
- [ ] Request／Result 不包含 Unity 场景对象、GameSystem、具体服务实现、`Action`、`Func` 或回调。
- [ ] 场景可由空白或最小合法 Request 加载，不依赖 Editor 选中对象。
- [ ] 模块不调用 Navigator 决定下一个玩法场景；完成、取消、失败均通过单一 Result 表达。
- [ ] 卸载后会释放 Input、事件、异步与临时对象。
- [ ] 已执行相关 Edit Mode 与 Play Mode 测试，并附上结果。

### GameSystem PR

- [ ] System 只引用实际需要的 `InkStone.Module.<Name>.Contracts`，不引用模块 Runtime、`SceneRoot`、View、Controller 或 Unity 场景资源。
- [ ] Result→Request 映射、分支、重试、取消和最终结果聚合均位于 System 的 Application 层。
- [ ] 已使用 Fake `ISceneNavigator` 覆盖成功、取消、失败、重试及关键分支的流程测试。
- [ ] 若修改模块 Contracts，已由模块负责人、所有直接调用方与核心组审查。
- [ ] System Installer 只负责注册；Bootstrap 只决定安装和初始入口，不包含玩法判断。

### 全局／组合 PR

- [ ] 说明为何此需求属于跨场景，而不是单一模块内部需求。
- [ ] 新增服务先定义于 `Global.Contracts`，实现在 Runtime 或 Infrastructure。
- [ ] 不把模块流程判断、UI 行为或关卡规则塞进全局服务。
- [ ] 新增 Assembly 引用后已确认没有形成循环依赖。
- [ ] 新增 System 或模块安装时，仅 Bootstrap 调用对应 Installer；未将具体实现泄漏给其他 Assembly。
- [ ] 已验证从 Bootstrap 进入、场景切换与回到主流程。
- [ ] 已验证未注册 SceneId、缺失/重复 SceneRoot、初始化异常和调用方取消时，Navigator 都释放 Scope 并卸载已加载场景。

## 5. 场景注入约定

### 场景加载

- 所有功能场景由 `ISceneNavigator` 以 Additive 方式加载。
- `Bootstrap` 在整个游戏生命周期中保留；功能场景不设为独立启动入口。
- 新场景加入 Build Settings 或 Addressables Catalog 的动作，集中在核心组的整合 PR，避免多人冲突同一配置资产。
- 首个加载 Adapter 使用 `SceneManager` 与已登记的场景路径；当前没有 Addressables 包或 Catalog。加载技术只能存在于 Global Infrastructure/Runtime 的 `ISceneLoader` Adapter 中，不得泄漏至模块或 GameSystem Contracts。
- Navigator 首版只支持一个活跃的功能模块。若已有导航尚未结束，新的调用必须失败，而不是隐式排队或替换现有场景。

### 模块初始化

1. Navigator 建立模块的生命周期 Scope。
2. Navigator 取得该场景的唯一 `SceneRoot`。
3. Navigator 传入经检查的 Request 和明确列出的全局抽象服务。
4. `SceneRoot.Initialize(...)` 成功后才调用 `Start()`。
5. 若初始化失败，Navigator 负责记录错误、释放 Scope、卸载场景，并以 `SceneNavigationException` 交由上层处理；不得构造模块专属失败 Result。

### 模块结束

1. 模块以一次 `Task<TResult> Completion` 表示终态。
2. Navigator 停止接受该模块的新输入，取消其工作并调用 `Dispose()`。
3. Navigator 卸载 Additive 场景及生命周期 Scope。
4. Navigator 将 Result 返回调用它的上层流程；它不映射下一个 Request，也不决定玩法流程。
5. GameSystem 根据 Result 映射下一个 Request，并决定重试、取消、分支、结算或结束流程。

### 取消和错误约定

- 调用方取消会使 `NavigateAsync` 在清理已加载资源后抛出 `OperationCanceledException`；System 应让该取消向自己的上层传播或在入口处明确终止流程。
- 请求的 `SceneId` 未注册、场景加载失败、SceneRoot 缺失/重复、Request/Result 类型不匹配及初始化异常均由 Navigator 清理后以 `SceneNavigationException` 报告。这些是整合/技术错误，不是模块业务状态。
- 模块的预期成功、用户取消和业务失败都由其单一强类型 Result 表达。Navigator 不得构造或猜测模块专属 Result。
- 清理顺序为：停止接收模块输入、取消模块生命周期、`Dispose()`、释放模块 Scope、卸载 Additive Scene。所有步骤必须容忍部分初始化及重复清理。

## 6. 禁止的捷径

以下做法会直接破坏可组合性，除非核心组以 ADR（Architecture Decision Record）批准，否则禁止使用：

- 从一个模块用 `FindAnyObjectByType`、标签或层级路径寻找另一个模块的对象。
- 在功能模块直接调用 `SceneManager.LoadScene`、`UnloadSceneAsync` 或按 Build Index 跳转。
- 用公开 `static` 字段或 `DontDestroyOnLoad` 的玩法对象传递流程参数。
- 将具体 GameSystem、模块 Runtime、`SceneRoot`、View、Controller、`Action`／`Func` 回调或 Unity 场景对象放入 Request／Result。
- 让 GameSystem 引用模块 Runtime，或让模块引用具体 GameSystem。
- 让 Navigator 或 Bootstrap 承担 Result→Request 映射、重试、关卡分支或其他具体玩法流程。
- 让 `Global` 引用某个 `SceneModules/<ModuleName>` Assembly。
- 用无类型字符串事件做关键流程控制，且没有发送方、接收方与生命周期定义。
- 因为“可能会共用”就把尚未被两个模块使用的功能移至 `Shared` 或 `Global`。

## 7. 架构决策记录（ADR）

任何会改变依赖规则、全局服务范围、第三方基础套件或导航模型的决策，都应新增：

```text
Docs/Architecture/ADR/ADR-<序号>-<短名称>.md
```

ADR 至少包含：背景、决策、替代方案、依赖影响、迁移方式与后果。它能让后续加入的成员理解“为何如此划分”，而非只看到当前的目录样貌。