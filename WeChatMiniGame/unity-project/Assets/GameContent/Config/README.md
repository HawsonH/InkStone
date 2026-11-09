# GameContent Config

本目录保存 GameContent 的 Unity 配置资产。

`ArtSpriteCatalog.asset` 由菜单 `Tools/InkStone/Game Content/Rebuild Art Sprite Catalog` 生成和更新，保存稳定美术键到 `Sprite` 的显式引用。不要手工调整生成列表；应修改 `Assets/GameContent/Art/` 中的内容和命名后重新构建。

具体场景的 Presentation 根应通过序列化字段引用该 Catalog。只有被场景、Prefab 或其他构建内资产引用的 ScriptableObject 才会随 Player 构建发布；禁止依赖其固定磁盘路径进行运行时加载。