# InkStone 微信小游戏独立迁移目录

原 Unity 工程位于父目录；本目录不使用符号链接。**当前交付是独立源码副本、平台适配基础、云素材预备包与发布工具，不是已转换完成的可运行小游戏。**

## 当前状态（2026-11-06）

- 已复制当前工作区全部 Assets、Packages、ProjectSettings；保留现有未提交成果、场景和 Prefab GUID。原工程与真实玩家存档有前后 SHA-256 校验。
- 已固定官方微信 SDK 源码提交及归档哈希；尚未在 Unity 中验证。Addressables 固定为 2.7.6。
- 已建立 396 个媒体文件、135 个精确美术键、十款设计、13 个页面的源资源索引；原图字节、导入设置和布局未修改。
- 已生成版本化源素材 staging 包，包含长度、SHA-256 和正式内容快照；**它不是 Addressables 运行包**。
- 副本新增双代小游戏本地存档适配、微信震动桥、可接现有导航器的 Addressables 场景加载器，以及仅限副本运行的配置／依赖审计／构建工具。
- 未完成：精简启动依赖、强引用目录按需化、Resources 迁移、下载重试 UI、微信音频／前后台联调、转换导出、开发者工具和真机验收。

## 阻断条件

当前 D 盘不足 20 GiB；工具会拒绝 Unity 导入、测试和构建，不会删除原工程来腾空间。还缺真实 AppID、HTTPS 资源域名。官方 SDK 对 Unity 6 的历史说明为预览支持，**不能据此认定 6000.5.0f1 兼容**。

`mini-game/` 未伪造 `game.js` 或可导入输出。没有上传云端、创建收费资源或构建 APK。旧工程既有测试报告不作为本次迁移通过证据。

## 目录

| 目录 | 内容 |
| --- | --- |
| `unity-project/` | 独立 Unity 源码；SDK 嵌入此副本的 Packages |
| `mini-game/` | 官方转换后的真实输出预留目录 |
| `cloud-release/` | 源索引、不可变 staging 及未来真实远程包 |
| `tools/` | 隔离复制、哈希检查、SDK固定、构建门禁、发布和回滚清单 |
| `docs/` | SDK来源、部署、剩余工作及实际验证记录 |

## 工具入口

在本目录运行 PowerShell；不得将 `-projectPath` 指向父工程：

```powershell
./tools/Prepare-Project.ps1
./tools/Fetch-OfficialSdk.ps1
./tools/Complete-Metadata.ps1
./tools/Test-Migration.ps1
```

`Prepare-Project` 只在初次建立副本时复制文件，之后不覆盖副本人工修改。正式场景、原 Sprite 和 Prefab 无任何布局重建。副本公司／产品名改为独立沙盒，避免 Editor 测试读取原游戏的存档和 PlayerPrefs。

配置：将 `tools/config.example.json` 复制为被忽略的 `tools/config.local.json`，填写 AppID、HTTPS 基地址和构建配置；不要填云密钥。

磁盘空间达到门槛后：

```powershell
./tools/Invoke-Unity.ps1 Import
./tools/Invoke-Unity.ps1 EditMode
./tools/Invoke-Unity.ps1 PlayMode
./tools/Invoke-Unity.ps1 ConfigureCloud
```

**先按 `docs/Compatibility.md` 验证 SDK。未通过不得导出，也不得擅自换 Unity 版本。** 场景加载器当前故意不替换 Bootstrap，`INKSTONE_WECHAT` 也未启用；不在未完成依赖迁移时产出错误的首包。

源素材与发布工具（先在 tools 中执行 `npm ci --ignore-scripts`）：

```powershell
node ./tools/content-inventory.mjs
node ./tools/release-package.mjs stage-source
./tools/Invoke-Unity.ps1 BuildCloud
node ./tools/release-package.mjs seal-runtime
node ./tools/release-package.mjs plan-upload
node ./tools/release-package.mjs plan-rollback <previous-version>
```

源素材版本重复运行仅验证，不覆盖。正式版本已存在则拒绝写入。发布／回滚命令只生成上传清单；没有真实 Unity 构建与依赖审计证据时拒绝封包。

实际测试范围和未验证项见 `docs/Acceptance.md` 与 `docs/reports/`。
