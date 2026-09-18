# Locations

本目录保存跨地图与采石场景复用的地点视觉内容。

## 身份规则

- 每个地点目录名称对应稳定 `LocationId`。
- 地点显示名不用于文件或目录查找。
- 地点资源可以引用或展示某种材质，但地点 ID 与材质 ID 不能混为一体。

## 建议结构

```text
Locations/
└── <location-id>/
    ├── README.md
    ├── MapPin/
    ├── Card/
    └── QuarryBackground/
```

未来创建地点及其用途子目录时，每个目录都必须添加 `README.md`，说明资源用途、尺寸约束以及是否属于动态发布内容。
