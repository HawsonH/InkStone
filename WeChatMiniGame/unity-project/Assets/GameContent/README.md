# GameContent

本目录保存带有游戏业务语义、会被多个场景模块共同使用的内容资源。

## 边界

- 可包含石砚、地点、流程和跨模块游戏 UI 等内容。
- 不放运行时玩家状态、存档或下载缓存。
- 不放仅属于单个场景模块的资源；模块私有资源应留在 `Assets/SceneModules/<ModuleName>/`。
- 不放无业务语义的通用代码或资源；此类内容应根据现有架构放入 `Assets/Shared/`。
- GameFlow 纯 C# 核心不得直接依赖本目录中的 Unity 资源。

## 美术映射架构

`Runtime/` 中的 `InkStone.GameContent.Art` 提供不依赖具体场景模块的 Sprite 查询边界：

- `ArtAssetKey`：用稳定业务内容 ID 和图片角色生成查询键；
- `ArtSpriteCatalog`：把查询键映射为 Unity `Sprite` 强引用；
- `IArtSpriteCatalog`：场景表现层应依赖的最小查询接口；
- `ArtFallbackKind`：精确资源缺失时的分类保底策略。

编辑器菜单 `Tools/InkStone/Game Content/Rebuild Art Sprite Catalog` 会扫描 `Art/` 的约定目录，校验目录结构，并生成或更新：

```text
Assets/GameContent/Config/ArtSpriteCatalog.asset
```

运行时不得使用 `AssetDatabase`、`Resources.Load` 或字符串拼接 `Assets/` 路径。未来切换 Addressables 时，应替换 Catalog 后端，不修改业务实体或存档身份。

## 身份边界

- `StoneId`：玩家仓库内某一块石头的实例 ID，会写入存档，但不能用于美术目录分组。
- `RawStoneContentId`：策划分配的原石内容 ID，用于原石主图及其专属端砚内容组。
- `DesignId`：设计 ID；端砚图片必须以 `RawStoneContentId + DesignId` 组合查询。
- Unity GUID、文件路径和 `Sprite` 引用不得进入业务存档或跨场景契约。

示例：

```csharp
var raw = catalog.GetRequired(ArtAssetKey.RawStone(stone.RawStoneContentId));
var finished = catalog.GetRequired(ArtAssetKey.Finished(
    stone.RawStoneContentId,
    finishedInkstone.DesignId,
    FinishedSpriteRole.Thumbnail));
```

## 依赖方向

- `GameSystems` 和 `SceneModules.Contracts` 不引用 `InkStone.GameContent.Art`。
- 具体场景的 Presentation 层可引用 `InkStone.GameContent.Art`，并通过序列化字段或场景组合根获得 Catalog。
- Catalog 不负责玩家状态、业务判断、存档或网络下载。
- `Editor/` 只在编辑器运行，负责从创作目录生成显式映射。

未来新增 `Audio/`、`Prefabs/` 或动态发布后端时，应沿用相同的“稳定键 + 独立 Catalog + 可替换加载边界”，不要把所有 Unity 资源塞进一个无类型资源表。
