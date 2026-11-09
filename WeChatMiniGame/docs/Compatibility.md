# 官方 SDK 与兼容性门禁

## 固定来源

- 官方仓库：https://github.com/wechat-miniprogram/minigame-tuanjie-transform-sdk
- 固定提交：`915d4bf4f60ef0cd1c29316a8d67257185d609a7`（仓库记录 2026-10-20）。
- 归档 SHA-256：`3370c85f7484bf82d9304f6c5c6933bd042efa8232606548e720b47eba37295f`。
- 授权文件原样保留：`unity-project/Packages/com.qq.weixin.minigame/LICENSE`。
- 仓库 `package.json` 写 `0.1.1`，CHANGELOG 首条写 `2026-9-16 v0.1.34`，因此以提交和归档哈希固定，不能只看包版本。
- 原 `minigame-unity-webgl-transform` 仓库 GitHub API 在本次检查返回 Repository access blocked（trademark）；不使用来历不明的镜像替代。
- 官方 CHANGELOG 有“支持 Unity6，预览版本不建议上线使用”记录，未查到 6000.5.0f1 的本项目验证证据。保留原始记录，不将其误写为已兼容。
- Unity 官方包注册表确认 Addressables `2.7.6` 可取得；本副本固定该版本，仍需实际导入编译。

## 必须先完成的小样

1. D 盘至少 20 GiB；只打开本目录 `unity-project`，Unity 必须为 `6000.5.0f1`。
2. 使用独立临时验证场景，不调用正式资产的全量迁移入口；启动官方 SDK，记录初始化结果和完整日志。
3. 验证 uGUI、Input System 鼠标／单指、透明 Sprite、中文字体、基础音频及有效手势解锁。
4. 用 HTTPS 托管一组 Addressables 测试资源，检查首次下载、缓存重开、断网及损坏缓存，记录下载量及失败行为。
5. 用官方转换面板导出小样，微信开发者工具实际运行；保存 SDK、Unity、基础库版本与截图。导出或编译失败立即停止，不切换编辑器。
6. 仅所有检查通过后才生成 `docs/reports/sdk-compatibility.json`，记录 `unityVersion`、`sdkCommit`、`status: passed` 和实际证据路径。该文件不得以模板冒充。

目前没有执行以上验证：磁盘不足，不存在可用的兼容通过报告。下载 SDK 源码不等于完成转换。

## 平台接入尚需完成

- `RemotePageSceneLoader` 保持一个会话固定目录版本，使用 Addressables 完成事件而不是 WebGL 不可靠的 `AsyncOperationHandle.Task`，通过原 `ISceneLoader` 接口接入；**尚未绑定 Bootstrap**。
- `TwoGenerationSaveStore` 已有独立故障注入测试；`INKSTONE_WECHAT` 仅在完成 SDK验证后启用。它不读取桌面存档，保留存档文档原字节。
- 震动桥复用现有节流和优先级；微信系统设置、不支持设备及真机触觉还未验收。
- 音频手势解锁、WX前后台与场景接触停止的端到端绑定仍需验证；不能以桌面 OnApplicationPause 行为代替。
