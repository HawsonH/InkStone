# 云资源交付

`staging/` 保存字节未变的素材及正式配置快照，供迁移和审计；**不是运行时 AssetBundle，不应直接当作小游戏资源包发布**。

`versions/<version>/` 仅接收 Addressables 的真实远程构建产物。发布清单包含长度、SHA-256、依赖及客户端兼容版本。不存在构建产物时工具拒绝生成“已发布”状态。

发布及回滚操作只生成清单，不自动创建 COS、CDN 或其他收费资源；不接收 SecretId/SecretKey。
