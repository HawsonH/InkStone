# 云素材、发布与回滚

## 已完成与边界

当前 `cloud-release/staging/inkstone-20261106-001/` 是未修改原图的源素材归档及审计快照，不可作为运行时 AssetBundle 发布。真正 Addressables 产物尚未构建。

索引源自实际 Unity YAML，以结构化解析保留完整稳定 ID 和 64 位 Sprite fileID，不根据文件名重写纹样、掉落表或介绍。订单规则仍保留在副本原 `GameFlowInstaller.cs`，未编造第二套规则数据。玩家存档和云凭据都不进入包。

源 PNG、音频和字体都保持原字节。Addressables 源分组区分公共 UI／字体／音频、页面、地点、原石预览和每款设计工序。纹理 Alpha、可读性、画布和触摸边界未更改。

## 完成运行时迁移的必做项

1. 先通过 SDK兼容小样；后续操作仅在副本完成。
2. 将 `ArtSpriteCatalog` 强 Sprite 引用拆为稳定键索引和按需引用；保留所有编号记录，包括缺图错误，不可删掉空末帧掩盖缺口。
3. 导航前按 Request 下载页面和实际物品资源，设计确认前下载并校验完整设计工序及走线。资源失败不能向业务提交成功或触发扣款。
4. 将正式使用的 Resources 内容移出首包，并修正其加载调用；不能只加 Addressables 标签后保留原 Resources 副本。
5. Bootstrap 保留最小加载／错误／重试显示，异步准备完成再安装现有 GameFlow。反馈音乐配置与地点目录也不能强引用全部远程重资源。
6. 运行 `CloudProjectBuilder.Audit`，检查启动场景依赖及首包重复。工具当前会如实阻断现存强引用问题，不自动清空字段破坏页面。
7. 换接现有导航器的 `ISceneLoader`；释放页面句柄，工序图不要十款同时常驻。目录版本在本次会话固定，处理中不更新。
8. 保持业务 Request/Result、稳定 ID、评分、奖励、订单和存档文档结构不变，完成离线与故障回归。

## HTTPS 与 COS/CDN（手动配置）

使用已有 COS 桶和可用 HTTPS 域名，不由本工具创建收费服务。不要将 SecretId、SecretKey 或临时签名令牌写入客户端、配置示例或 Git。

- 把域名加入微信小游戏相应下载／请求合法域名，按平台后台要求配置 HTTPS。
- COS/CDN 放行所需的 GET/HEAD/OPTIONS 和 Range；按实际请求来源配置 CORS，不携带客户端云密钥。
- 用不可变路径 `<base>/<contentVersion>/WebGL/`；Bundle 使用长缓存，版本激活指针短缓存或不缓存。先上传完整版本并验证，再切换指针。
- `.bundle` 作为二进制处理；检查 Content-Length、Content-Type、Range 和跨域头，不将未知压缩叠加到文件上。
- 官方 Addressables 目录记录真正加载依赖；发布清单的依赖是发布完备性要求，不表示首次启动下载所有工序。

`seal-runtime` 需要真实构建结果和通过的依赖审计。`plan-upload` 生成本地文件、对象键、目标 URL 和 SHA-256，默认不执行上传。上传后应逐文件核验，开发者工具验证冷启动／缓存启动和断网。

回滚执行 `plan-rollback <旧版本>`，校验旧不可变包后仅切换后续会话使用的版本。保留当前会话版本与旧缓存，不在雕刻／磨蜡中途切包。没有旧封包时工具拒绝假回滚。

## 官方参考

- Unity 远程内容：https://docs.unity3d.com/Packages/com.unity.addressables@2.7/manual/RemoteContentDistribution.html
- COS 跨域：https://cloud.tencent.com/document/product/436/14106
- 微信小游戏本地存储：https://developers.weixin.qq.com/minigame/dev/guide/base-ability/storage.html
