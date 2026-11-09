# InkStone.Shared

只存放不含游戏业务语义、且已被至少两个调用方验证需要复用的组件或工具。

该 Assembly 不得引用 `Global`、`GameSystems` 或 `SceneModules`。当前为空是刻意设计；首个真实复用需求出现前不预置通用工具类。