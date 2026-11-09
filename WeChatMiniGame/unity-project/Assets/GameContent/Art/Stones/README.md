# Stones

本目录保存石砚生产链中跨场景复用的全部视觉内容。

## 子目录

- `Shapes/`：按形状、材质筛选的原石内容树，以及每块原石独占的端砚内容组。
- `Grades/`：独立于主体图的品级徽章、边框、颜色和光效。

## 当前内容分组

- `Shapes/rectangle/Materials/material.duan/Raw/raw-stone.material.duan.rectangle/`：方砚原石与当前正式启用的五款设计。稳定设计 ID 保持不变：`plain`、`cloud`、`crane`、`landscape`、`bamboo` 分别对应栖鸟、流川、清篁、玄兽、疏梅。
- `Shapes/bar/Materials/material.duan/Raw/raw-stone.material.duan.bar/`：条砚原石与古璧、岚壑、玄麟、疏梅、素心设计组。该组已按完整内容目录导入，但尚未加入地点掉落表或当前设计入口。

每个设计组使用同一套职责目录：

```text
Draft/Main.png
Draft/Thumbnail.png
Finished/Main.png
Finished/Thumbnail.png
Process/Carving/001.png ...
Process/Polishing/001.png ...
Process/Waxing/001.png ...
```

`Process` 中的编号来自原始工程图，必须从 `001` 开始连续递增；不同设计或工序允许有不同帧数，禁止为了凑帧复制或生成替代图。

## 身份规则

- `ShapeId` 和 `MaterialId` 是筛选维度，不是某张原石图片的唯一身份。
- 每个原石内容组必须拥有独立、稳定的 `RawStoneContentId`。
- 每个玩家物品的 `StoneId` 是实例 ID，不得作为美术资源目录名或资产映射键。
- 一张原石图只对应自己的一个同名内容目录；不同原石不得共享同一个端砚内容组。
- 一方端砚的视觉身份由 `RawStoneContentId + DesignId` 共同确定。

## 禁止

- 不得在同一形状/材质目录下放多张原石图，再让它们共同引用一个 `Inkstones/`。
- 不得仅按 `DesignId` 全局查找成品图或过程图。
- 不得使用显示名、文件路径或 Unity GUID 作为存档中的业务身份。
