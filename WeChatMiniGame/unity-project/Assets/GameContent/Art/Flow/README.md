# Flow

本目录保存跨场景复用的玩法流程视觉，例如入口图标、流程状态图、横幅和通用背景。

## 预期流程身份

```text
flow.home
flow.map
flow.quarry
flow.warehouse
flow.design
flow.carving
flow.polishing
flow.waxing
flow.settlement
flow.order
flow.shop
```

打磨和上蜡即使由同一个组合场景承载，也必须保留两个不同的视觉身份。

## 规则

- 这里只放跨模块复用的流程资源。
- 仅服务于一个场景内部构图的背景或装饰，应放在对应 `SceneModules/<ModuleName>/Art/`。
- 新建每个流程目录及其用途子目录时必须添加 `README.md`，说明稳定流程 ID、使用场景和文件规格。
