# 01．整体架构与文件划分

## 1. 架构目标

InkStone 采用“**原子场景模块提供能力、GameSystem 编排玩法流程、全局是独立核心**”的方式组织。每个原子场景模块对外公开稳定的 `SceneId`、Request 与 Result 契约，可被单独导航；模块之间不能直接引用具体实现。GameSystem 可以仅依赖原子场景模块的公开契约，并通过 `ISceneNavigator` 将多个原子模块编排为可插拔的业务流程。这可使不同成员在互不阻塞的情况下开发菜单、关卡、对话、战斗或其他未来功能。

设计原则：

1. **高内聚**：一个场景模块中的规则、View、Presenter/Controller、配置与测试只服务该模块。
2. **低耦合**：模块不知道调用者与下一个模块是谁，不查找或直接操作其他场景对象。
3. **明确数据流**：进入场景使用 `SceneRequest`；离开场景返回 `SceneResult`。不以静态字段、PlayerPrefs 或跨场景单例传递临时流程数据。
4. **依赖反转**：模块依赖全局的抽象契约，不依赖其具体实现或其他模块的实现。
5. **可替换组合**：在 Bootstrap／Composition Root 以配置决定实现，例如本地存档或云存档；场景模块本身不需要改动。

## 2. 目标文件结构

下列是正式开始实现时应建立的结构。尖括号内容代表未来按游戏功能命名的文件夹或文件。`Assets/SceneModules/` 当前保留为空，不创建场景模块、模块程序集或模块专属资源；只有确定某个场景交互进入实现阶段后，才按本结构创建对应模块。

```text
Assets/
├── Bootstrap/
│   ├── Scenes/
│   ├── Scripts/
│   └── Tests/
├── Global/
│   ├── Contracts/
│   ├── Runtime/
│   ├── Infrastructure/
│   └── Tests/
├── GameSystems/
│   └── <SystemName>/
│       ├── Contracts/                      # 对外边界
│       ├── Domain/                         # 业务规则与状态
│       ├── Application/                    # 业务流程
│       ├── Infrastructure/                 # 技术适配
│       └── Tests/
├── SceneModules/
│   └── <ModuleName>/
│       ├── Art/                            # 模块自有美术资源
│       ├── Prefabs/                        # 模块自有预制体
│       ├── Audio/                          # 模块自有音频资源
│       ├── Config/                         # 模块自有静态配置与资源引用
│       ├── Scene/
│       ├── Contracts/                      # 模块输入、输出与公开边界
│       ├── Domain/                         # 局部规则与状态
│       ├── Application/                    # 局部流程
│       ├── Presentation/                   # 场景与表现
│       ├── Infrastructure/                 # 模块内部适配
│       └── Tests/
├── Shared/
│   ├── Presentation/
│   └── Utilities/
└── ThirdParty/

Docs/
└── Architecture/                           # 本架构文档
```

## 3. 区块职责

| 区块 | 可以放入 | 不可以放入 | 所有者 |
| --- | --- | --- | --- |
| `Bootstrap` | 初始组合、常驻根对象、第一个导航请求 | 游戏玩法、关卡特例、模块 UI | 技术负责人／核心组 |
| `Global.Contracts` | 接口、DTO、值对象、跨场景标识符 | Unity 具体组件、散落的场景名称字符串、实现类 | 核心组 |
| `Global.Runtime` | 导航协调、服务生命周期、流程基础设施 | 特定模块业务规则与 View | 核心组 |
| `Global.Infrastructure` | 契约的具体 Adapter | 模块专属状态、直接控制场景 UI | 核心组／平台组 |
| `GameSystems/<SystemName>` | 跨场景、可持久化且具明确业务语义的规则、状态、服务与流程编排；可通过 `ISceneNavigator` 调用原子模块公开契约 | 场景 UI、关卡对象、直接访问模块 `SceneRoot`／View／Controller、对模块 Runtime 的引用 | 对应系统负责人 |
| `SceneModules/<ModuleName>` | 未来场景所需的全部垂直切片内容 | 对其他模块的直接引用、跨模块单例 | 模块小组 |
| `Shared` | 无游戏语义且可复用的基元 | 模块流程、服务定位器、上帝类 | 由贡献者维护、核心组审查 |

## 4. 强制依赖方向

```text
Bootstrap
  ├─> Global.Contracts
  ├─> Global.Runtime
  ├─> Global.Infrastructure
  ├─> GameSystems.<Name>             （只用于注册具体系统）
  └─> Module.<Name>                 （只用于注册与场景入口）

Global.Runtime ──────> Global.Contracts
Global.Infrastructure -> Global.Contracts
GameSystems.<Name>.Contracts ──────> Global.Contracts  （仅在确有基础契约需求时）
GameSystems.<Name> ────────────────> GameSystems.<Name>.Contracts
GameSystems.<Name> ────────────────> Global.Contracts
GameSystems.<Name> ────────────────> Shared             （仅当 Shared 没有游戏语义时）
GameSystems.<Name> ────────────────> Module.<Name>.Contracts
                                      （仅可依赖实际需要的 SceneId、Request、Result）

Module.<Name>.Contracts ───────────> Global.Contracts
Module.<Name> ─────────────────────> Module.<Name>.Contracts
Module.<Name> ─────────────────────> Global.Contracts
Module.<Name> ─────────────────────> GameSystems.<Name>.Contracts
                                      （仅引用实际需要的系统契约）
Module.<Name> ─────────────────────> Shared
                                      （仅当 Shared 没有游戏语义时）

Module.A -X-> Module.B
GameSystems.A -X-> Module.<Name>                   （模块具体实现）
Module.<Name> -X-> GameSystems.<Name>              （系统具体实现）
Global.Contracts -X-> Global.Runtime / Infrastructure / Module.*
Global.* -X-> GameSystems.*
Shared -X-> Global.* / GameSystems.* / Module.*
```

> `Bootstrap` 可以引用具体模块与具体 GameSystem，因为它是 Composition Root；其他代码一律不可仿效。模块与 GameSystem 可分别提供只负责注册的 Installer，Installer 只能由 Bootstrap 调用。Bootstrap 只决定安装哪些实现与初始入口，不包含具体玩法流程。

## 5. Assembly Definition 规则

使用 `.asmdef` 将上述规则变成编译器可检查的限制，而不只依赖口头约定。

| Assembly | 允许引用 |
| --- | --- |
| `InkStone.Global.Contracts` | Unity 必要模块；不可引用项目内其他 Assembly。 |
| `InkStone.Shared` | 必要 Unity 模块；不可引用 `Global` 或 `Module`。 |
| `InkStone.Global.Runtime` | `InkStone.Global.Contracts`、`InkStone.Shared`。 |
| `InkStone.Global.Infrastructure` | `InkStone.Global.Contracts`、必要 Unity 套件。 |
| `InkStone.GameSystems.<Name>.Contracts` | `InkStone.Global.Contracts`（仅在确有需要时）；不得引用任何具体系统、模块或 Infrastructure。 |
| `InkStone.GameSystems.<Name>` | 自身 `.Contracts`、`InkStone.Global.Contracts`、`InkStone.Shared`、所需 `InkStone.Module.<Name>.Contracts`；不得引用任何 `InkStone.Module.<Name>` 的具体实现。 |
| `InkStone.Module.<Name>.Contracts` | `InkStone.Global.Contracts`；只包含稳定公开的 `SceneId`、Request、Result 与必要接口；不得引用模块 Runtime、其他模块或具体系统。 |
| `InkStone.Module.<Name>` | 自身 `.Contracts`、`InkStone.Global.Contracts`、`InkStone.Shared`、所需 `InkStone.GameSystems.<Name>.Contracts`；不得引用其他模块或具体 GameSystem。 |
| `InkStone.Bootstrap` | 所有需要在 Composition Root 组合的 Assembly。 |
| `*.Tests` | 对应 Production Assembly、Unity Test Framework；测试 Assembly 不得成为 Production 依赖。 |

## 6. 场景、资源与命名

- 当前已实现 Home、Map、Quarry、Warehouse、Design、Carving、PolishingWaxing、Settlement、Order、Shop 十个主场景模块，以及 Additive 的 Settings 模态模块。场景模块必须继续通过集中 Contracts、Gateway 与 GameFlow 连接，不得彼此直接导航。

- 场景文件使用 PascalCase：`MainMenu.unity`、`Gameplay.unity`、`Dialogue.unity`。
- 原子场景模块文件夹名称必须与其场景及 Runtime Assembly 后缀相同：`SceneModules/MainMenu` 对应 `MainMenu.unity`、`InkStone.Module.MainMenu.asmdef` 与 `InkStone.Module.MainMenu.Contracts.asmdef`。
- 不以 Build Index 表达流程；代码使用集中定义的 `SceneId` 或场景引用资产。
- `Bootstrap.unity` 是唯一常驻启动场景；功能场景以 Additive 加载并由 Navigator 卸载。
- 模块专属资源默认留在所属 `SceneModules/<ModuleName>/`，并按需要放入 `Art/`、`Prefabs/`、`Audio/` 或 `Config/`。
- `Config/` 仅存放静态配置与资源引用；可变运行状态由业务代码与持久化机制管理。
- 只有确认不含业务语义且可复用的内容，才可移入 `Shared/`。

## 7. 全局服务的边界

可列入全局核心的服务必须同时符合“跨多个场景使用”及“没有特定玩法规则”两项，例如导航、存档、音频、用户设置与平台能力。

避免一开始建立万能 `GameManager`、可从任意地方取得的服务定位器，或不具类型与所有权的全局事件字符串。这些模式会模糊输入／输出边界，并使场景无法独立测试。

## 8. GameSystems 代码架构规范

`GameSystems` 位于 `Global` 与 `SceneModules` 的同级，用于承载跨多个场景使用、具有明确游戏业务语义、通常需要长期保存状态，但**不以 Unity 场景为入口**的代码系统。

```text
Global       ：技术能力与运行基础设施。
GameSystems  ：跨场景的游戏业务规则与长期业务状态。
SceneModules ：场景内交互、表现与局部流程。
Shared       ：无游戏业务语义的通用组件与工具。
```

### 8.1 建立条件

只有同时符合以下条件时，才创建 `GameSystems/<SystemName>`：

1. 能力会被两个或更多场景模块使用，或需要跨场景保持业务状态。
2. 它包含明确的游戏业务语义与规则，因此不应进入 `Global` 或 `Shared`。
3. 它不需要通过独立 Unity 场景提供主要交互入口。
4. 其状态、规则和测试可在不依赖具体场景模块的条件下独立维护。

不要因“未来可能需要”而预先创建空系统；在首个真实调用方出现时建立系统，在第二个调用方出现时复核其跨场景边界。

### 8.2 系统内部层级

| 层级 | 职责 |
| --- | --- |
| `Contracts` | 对外公开的稳定边界。 |
| `Domain` | 业务规则与业务状态。 |
| `Application` | 业务流程与用例协调。 |
| `Infrastructure` | 对外部能力的技术适配。 |
| `Tests` | 系统行为验证。 |

### 8.3 协作与组合

- 系统只通过 `Contracts` 对外提供能力；其他模块或系统不得依赖其内部层级。
- 系统之间只依赖必要的公开契约，不能相互引用具体实现。
- 场景内流程由场景模块协调；跨场景的业务状态与规则留在所属系统。
- GameSystem 的 `Application` 层可通过 `ISceneNavigator` 编排多个已注册的原子 SceneModule；它只能使用模块 `Contracts` 中的 `SceneId`、Request 与 Result。
- 原子 SceneModule 不知道自己是否由某个 GameSystem 调用，不决定下一场景，也不访问具体 GameSystem；流程状态、步骤选择、重试、取消和最终结果聚合由 GameSystem 持有。
- 具体实现及其生命周期由 `Bootstrap` 组合和管理。
