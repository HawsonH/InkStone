# SceneModules

`SceneModules` 只承载单场景表现和交互，不拥有跨场景路由、权威业务状态或存档。

```text
GameFlowController → SceneModuleGameFlowGateway → ISceneNavigator
→ <Module>SceneRoot → Result → Intent → GameFlowController
```

- 每个场景只有一个实际挂载的 `ISceneModule<TRequest, TResult>` 根组件。
- SceneRoot 只读取不可变 Request，并且只完成一次 Result；取消、销毁和取消令牌均收敛为同一终态。
- SceneRoot 不访问 GameSystems、PlayerPrefs、文件系统、SceneManager 或跨场景静态状态。
- Gateway 是唯一将 GameSystems 快照转换为 SceneModule Request 的位置；Operations 是唯一提交仓库、体力、货币和订单变化的位置。
- 图片以稳定内容 ID 通过 `ArtSpriteCatalog` 解析；动态内容缺图时使用类型保底图。模块内静态 UI 图可由场景序列化引用。
- Settings 是唯一的 Additive 模态模块，覆盖时阻断底层输入，关闭后恢复底层状态。

Bootstrap 中的 `GameFlowInstaller` 注册十一场景位置，加载存档后进入 Home。旧的 Order/Shop 演示根和演示场景构建器不再属于正式流程。