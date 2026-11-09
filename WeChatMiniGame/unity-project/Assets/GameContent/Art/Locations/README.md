# Locations

本目录保存跨地图与采石场景复用的地点视觉内容和地点汇总表。

## 身份规则

- 每个地点目录名称对应稳定 `LocationId`。
- 地点显示名不用于文件或目录查找。
- 地点资源可以引用或展示某种材质，但地点 ID 与材质 ID 不能混为一体。

## 当前结构

```text
Locations/
├── LocationCatalog.asset
├── Maps/
│   └── map.zhaoqing/
│       └── Overview.png
├── Icons/
│   └── location.duan-quarry.png
└── Sites/
    └── location.duan-quarry/
        ├── LocationAssets.asset
        ├── Background.png
        └── Stone.png
```

`LocationCatalog.asset` 是地点配置的唯一来源：它登记总地图、地点 ID、显示数据、体力与
解锁配置、地图坐标、图标和 `LocationAssets`。`LocationAssets.asset` 只保存矿场背景与
可敲击矿石的强引用。运行时不扫描文件夹。

当前专用图片尚未交付，因此汇总表显式引用既有工程图片；不得为了填充上述目录而复制或
生成图片。未来替换专用图时保留原有 `.meta` GUID，且每个新目录补充用途说明。
