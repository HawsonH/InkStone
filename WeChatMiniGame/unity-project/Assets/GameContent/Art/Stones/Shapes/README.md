# Stone Shapes

本目录是原石及其端砚内容组的权威美术目录树。实际内容按形状和材质筛选，但以单个原石内容 ID 建立一对一内容组。

## 强制目录结构

```text
Shapes/
└── <shape-id>/
    ├── README.md
    └── Materials/
        ├── README.md
        └── <material-id>/
            ├── README.md
            └── Raw/
                ├── README.md
                ├── <raw-stone-content-id>.png
                └── <raw-stone-content-id>/
                    ├── README.md
                    └── Inkstones/
                        ├── README.md
                        └── <design-id>/
                            ├── README.md
                            ├── Draft/
                            │   └── README.md
                            ├── Process/
                            │   ├── README.md
                            │   ├── Carving/
                            │   │   └── README.md
                            │   ├── Polishing/
                            │   │   └── README.md
                            │   └── Waxing/
                            │       └── README.md
                            └── Finished/
                                └── README.md
```

## 单个原石的一对一约束

`Raw/` 内的一张原石图片与一个同名目录组成不可拆分的内容单元：

```text
Raw/
├── raw-stone.duan.rectangle.001.png
└── raw-stone.duan.rectangle.001/
    └── Inkstones/
```

两者的基础名必须完全等于同一个 `RawStoneContentId`。例如图片是：

```text
raw-stone.duan.rectangle.001.png
```

其内容目录必须是：

```text
raw-stone.duan.rectangle.001/
```

禁止采用下列共享结构：

```text
Raw/
├── raw-001.png
├── raw-002.png
└── Inkstones/        # 错误：两张原石共用一组内容
```

正确结构必须是：

```text
Raw/
├── raw-001.png
├── raw-001/
│   └── Inkstones/
├── raw-002.png
└── raw-002/
    └── Inkstones/
```

## 各级职责

### `<shape-id>/`

形状筛选目录。名称应对应稳定 `ShapeId`，使用小写 ASCII 与连字符。它只分组内容，不唯一标识原石。

### `Materials/<material-id>/`

材质筛选目录。名称应对应稳定 `MaterialId`。同一形状和材质下允许有多个原石，但每张原石必须有自己的同名内容目录。

### `Raw/`

直接保存原石主图和与之同名的内容目录。每张原石图只能对应一个目录，每个目录也只能对应一张原石图。

### `<raw-stone-content-id>/Inkstones/`

只保存该原石能够制作出的端砚。不得把这里的内容供同级其他原石目录共享。

### `<design-id>/Draft/`

保存该原石与该设计组合对应的端砚稿、缩略图、雕刻引导图或遮罩。具体用途文件名应在本级 `README.md` 中列出。

### `<design-id>/Process/`

保存该端砚各加工阶段的过程图。阶段固定分入：

- `Carving/`：雕刻过程图。
- `Polishing/`：打磨过程图。
- `Waxing/`：上蜡过程图。

多张过程图必须使用明确序号，例如 `001.png`、`002.png`，最终顺序仍应由未来 Catalog 显式记录。

### `<design-id>/Finished/`

保存该原石与设计组合的成品主图、缩略图和必要遮罩。结算、仓库、订单和商店应解析同一内容身份，不各自复制成品资源。

## README 要求

未来创建的每个形状、`Materials`、材质、`Raw`、原石内容、`Inkstones`、设计、稿件、过程阶段和成品目录，都必须包含自己的 `README.md`。说明至少包括：

1. 本目录对应的稳定 ID；
2. 父级原石内容 ID（适用于设计及后续目录）；
3. 允许的文件用途和命名；
4. 必填资源；
5. 可选资源；
6. 是否参与动态发布。
