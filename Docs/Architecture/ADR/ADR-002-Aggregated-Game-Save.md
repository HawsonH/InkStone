# ADR-002：聚合式游戏存档

## 状态

已接受，2026-09-17。

## 背景

Currency、Stamina、Warehouse 与 Order 都拥有跨场景业务状态及 `CaptureSnapshot` / `Restore` 边界。若各系统独立写文件，应用在部分写入或崩溃后可能恢复到不同代际。把领域 Snapshot 直接作为 JSON 又会使领域重构成为永久文件格式变更。

## 决策

1. 一个 `autosave` 文件聚合所有参与系统的版本化 Section。
2. 每个系统提供一个 `ISaveParticipant`，负责 Snapshot、V1/V2 DTO、迁移、验证及 Prepare/Commit/Rollback；它不负责触发或文件 IO。
3. 协调器在 Unity 主线程、第一次 `await` 前同步捕获全部 Section。序列化及文件 IO 可在后台执行。
4. 保存只由手动、固定时间间隔、应用暂停（移动平台挂起保护）和应用退出触发；不监听业务 `Changed`，也不绑定订单交付。
5. 恢复先完整解析和 Prepare 全部 Section，再依次 Commit。Commit 失败后逆序 Rollback；补偿不完整时阻止当前会话继续保存，以保护最后有效存档。
6. 使用 Newtonsoft.Json；存档信封包含 SHA-256。文件写入采用同目录 `.tmp`，再原子替换 `.dat` 并保留 `.bak`。读取顺序为 `.dat`、`.tmp`、`.bak`。
7. 首版仅开放 `autosave` 槽；底层接口保留显式槽名，以便未来 ADR 扩展多槽。
8. 自动保存默认间隔为 120 秒，可由 Bootstrap 在初始化 `GameSaveLifecycle` 时覆盖。

## 依赖影响

- `InkStone.Persistence.Contracts` 不依赖 Unity 或具体业务系统。
- `InkStone.Persistence.Runtime` 只依赖 Persistence Contracts 与 Newtonsoft.Json。
- `InkStone.Persistence.Participants` 依赖 Persistence Contracts 和四个业务 Contracts，不依赖业务 Runtime。
- `InkStone.Persistence.Unity` 是 Bootstrap 可调用的基础设施组合入口。
- 业务系统和场景模块均不反向依赖具体 Store 或 Codec。

## 替代方案

- **各系统独立文件**：拒绝，因为无法保证跨系统代际一致。
- **监听所有 Changed 立即保存**：拒绝，因为会看到跨系统用例的中间状态，并放大 IO。
- **直接序列化领域 Snapshot**：拒绝，因为缺少稳定的长期 Schema 和独立迁移边界。
- **仅在退出时保存**：拒绝，因为移动平台和异常终止不保证退出回调。

## 后果与限制

- `Application.Quit` 不保证所有平台都给出足够写盘时间，因此定时保存与暂停保存仍是主要保护。
- 同步捕获要求调用保存入口的线程是业务状态所属的 Unity 主线程。
- 恢复调用各业务 `Restore` 时仍会发布各自 `Changed`；观察者必须遵守现有“不重入写业务状态”的约定。
- 若未来存在后台业务写入、云端冲突合并或严格事务隔离要求，需要新的 ADR 和系统级 Unit of Work，而不是扩展当前文件适配器。