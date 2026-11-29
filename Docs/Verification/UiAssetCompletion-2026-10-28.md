# UI 资产局部补齐记录

日期：2026-10-28。项目：InkStone。Unity：6000.5.0f1（88b47c5e7076）。基准提交：`84a86600bc9bee43767772ad6f5b1766b3e7c57a`，包含本次开始前已有的未提交修改。

本次完成资产绑定、构建工具同步和静态检查。Unity 在执行测试前因许可证无效退出，返回码 198，因此当前运行效果、交互测试和新截图仍待验证。未构建 APK。

## 修改范围

核查 Home、Settings、Map、Quarry、MaterialSelection、Design、Carving、Polishing、Waxing、Warehouse、Order、Settlement、Shop 全部 13 个页面，以及 Slider、Toggle、ProgressBar 共用预制体，共检查 134 个 Image 组件。

| 位置 | 数量 | 调整 |
|---|---:|---|
| Settings | 7 | 两个滑块手柄、两个填充条、触觉开关勾选图、两个语言选中层 |
| Map | 2 | Surface、Dialog 使用已有无字九宫格纸面板 |
| Polishing | 4 | 补齐进度填充图及三个可着色工序标记 |
| Waxing | 4 | 补齐进度填充图及三个可着色工序标记 |
| Warehouse | 1 | 滚动条手柄使用端石样式资产 |
| 共用 Slider／Toggle／ProgressBar | 4 | 对应手柄、填充及选中图 |

合计 22 个 Image，涉及 5 个场景和 3 个预制体。另 8 个页面的场景文件与工作前哈希一致。地图全屏暗幕、透明点击区、遮罩、运行时商品图片及刮擦纹理均保留。

逐组件比对 8 个序列化文件的 992 个对象，只有批准的 Image 属性变化：sprite、type、preserveAspect，以及手柄恢复白色着色。所有 RectTransform、文字、事件、交互数值、填充方向、填充量、业务组件字段保持原值。原有 GUID、布局、背景及端砚素材保留。

## 资产来源

资源目录：`Assets/GameContent/Art/UI/Controls/`。

| 文件 | 像素尺寸 | 来源与处理 |
|---|---|---|
| ink_checkmark.png | 272×220 | GPT 生图；提取透明通道、裁剪、缩放，墨色勾选图 |
| stone_thumb.png | 166×264 | GPT 生图；去除边缘白底，保留内部拖动线，九宫格边距 32／40／32／40 |
| ink_layer_marker.png | 269×272 | GPT 生图；提取笔触为白色透明蒙版，沿用原有工序状态颜色 |
| brush_fill.png | 512×45 | 复用现有 CraftPresentation/UIv04/progress_brush_fill.png 的透明轮廓，转为可着色蒙版 |

地图面板复用 Settlement/UIv04/Generated/settlement_panel_generated.png，沿用其导入设置及 GUID。

实际调用过原生 GPT 生图工具，但未取得可读取文件，随后按用户授权使用本地 Sub2API Responses 链路，三次分别返回可解码 PNG。请求和响应记录模型均为 `gpt-image-2`。本次本地服务正常，无需修改或重启服务器。源图均已打开检查，最终资产另外检查了小尺寸清晰度、透明通道和切片边距；图片没有烘焙按钮文字。

提示词、生成时间、响应信息及 SHA256 见 `Work/UiAssetCompletion-20261028/generated/*.png.json`、上级目录的三个 `*-prompt.txt` 以及 `asset-processing.json`。源图不作为程序截图。`asset-qa.png` 是资产预览，不是运行截图。

## 构建工具

新增编辑器工具 `AuthoredUiControlArt`，按明确页面及控件绑定资产，不写布局或业务状态。Settings、Map、Warehouse、PolishingWaxing 构建工具及现有资产恢复、迁移工具接入该工具。新建未保存场景通过明确页面参数绑定，保证第一次保存也包含图片。

本轮未执行全项目迁移、重建页面或修改运行时覆盖逻辑。UiSurfaceStyle 与 CraftUiSkinCatalog 原有保留已绑定图片的行为保持原状。四个页面编辑器程序集增加 Shared.Editor 引用，87 个项目程序集依赖静态检查未发现环。

## 已完成验证

- 7 个受影响编辑器及测试程序集使用 Unity 自带 Roslyn、当前源文件和已有缓存引用离线编译，全部零错误、零警告。输出仅写入 Work，未替换 Library 中的编译产物。
- 8 个场景／预制体按唯一组件 ID 与本轮原始备份比较，全部符合 22 项变更清单，其他序列化值相等。
- 对工作前记录的 2309 个项目文件重新计算哈希，现有文件仅 18 个获准的资产绑定、编辑器工具及程序集配置发生变化，未删除原有项目文件。
- 4 张新增／派生 PNG 的解码、RGBA、透明像素、有效切片边距、Sprite 导入配置、哈希和 GUID 唯一性静态检查通过；最终小尺寸资产预览已人工查看。
- 新增 14 个 EditMode 测试用例，覆盖场景绑定保存重载、几何与输入状态保持、共用控件状态与进度值、首次保存及透明 Sprite 导入。这些用例完成编译，尚未在 Unity 中执行。

离线编译不等同于 Unity 导入成功或运行测试通过。全部工作区的 git diff 包含既有 Unity YAML 空字段尾空格，本轮未清理无关格式；序列化检查以本次工作前备份为准。

## 未完成验证

本次启动 PlayMode 基线采集时，UPM IPC 问题已在授权环境消除，随后 Unity 明确报告 `No valid Unity Editor license found` 并退出，未生成测试 XML 或当前截图。用户回复继续后完成了独立于许可证的工作。

按钮正常／按下／禁用、语言切换、弹窗详情、滚动、工序切换，以及中英文和六种尺寸的视觉验收均仍待运行。旧的 2026-10-23 截图及测试结果没有作为本次通过依据，也未作为当前前后对照图。

许可证恢复后，可运行 `Work/UiAssetCompletion-20261028/rerun_unity_validation.ps1`，依次执行现有 UI 和新增 EditMode 检查、受影响模块 PlayMode 测试、13 页面截图测试。脚本使用独立时间戳目录保存结果，不在后台自动运行。截图测试覆盖 720×1280、1080×1920、1080×2400、1080×2520、1536×2048、1600×2560 及中英文。运行通过后仍需逐张人工核查拉伸、遮挡、选中态和点击区。

## 交付记录

独立工作目录：`Work/UiAssetCompletion-20261028/`。

- `control-changes.json`：22 个控件的路径、前后属性、目标资产和修改原因。
- `inventory-before.json`、`before-files/`、`workspace-before.json`：本次静态基线及 8 个序列化文件原始备份。
- `verification-results.json`、`final-scene-changes.diff`：最终检查结果及本次场景差异。
- `compiler-results.json`、`compiler/*.log`：离线编译原始记录。
- `baseline-playmode.log`：本次真实 Unity 启动失败日志。
- `asset-qa.png`、`asset-processing.json`、`generated/`：资产预览、处理记录及实际生图文件。
- `rerun_unity_validation.ps1`：许可证恢复后的顺序验证入口。

交付状态：代码及资产已落入项目；运行测试与真实前后截图受许可证阻塞，尚不能认定视觉验收完成。
