# GameContent Art

本目录保存跨场景复用、带游戏内容语义的美术资源。

## 子目录

- `Stones/`：原石、端砚稿、加工过程图、成品图和品级表现。
- `Locations/`：地点地图标记、卡片和场景背景等。
- `Flow/`：首页、地图、采石、设计、加工、结算、订单和商店等流程视觉。
- `UI/`：具有本项目美术风格且跨模块复用的 UI 资源。
- `Fallbacks/`：内容缺失或动态资源加载失败时使用的保底资源。

## 规则

- 目录用于创作和发布管理，不应被业务代码拼接成运行时加载路径。
- 文件和目录名称使用稳定 ID 或规定的用途名称，不使用本地化显示名。
- 新建任何子目录时，都必须在该目录内添加 `README.md` 解释其职责和内容结构。
- 发布后动态下载的文件不写回 `Assets/`；运行时存储将另行规划在 `Application.persistentDataPath` 下。

## 导入程序

美术提交完成并通过目录自查后，运行：

```text
Tools/InkStone/Game Content/Rebuild Art Sprite Catalog
```

构建器只扫描 Unity 已按 `Sprite (2D and UI)` 导入的图片。普通 Texture 不会进入 Sprite Catalog。生成失败时应修正目录或命名，禁止为绕过校验而在业务代码中直接加载文件路径。
