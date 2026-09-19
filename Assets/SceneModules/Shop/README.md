# Shop Scene Module

`Shop` is an additive, independently assembled Unity scene module. Its lifecycle is controlled exclusively by the global `ISceneNavigator` through `ISceneModule<ShopRequest, ShopResult>`.

## Boundary

- The sole request payload is a defensive, read-only copy of `SellableFinishedInkstones`.
- Each immutable snapshot carries the completed inkstone identity, display name, route, total score, suggested sale price, and currency display name.
- The scene presents completed inkstones and returns either `SaleRequested` or `Cancelled`.
- `SaleRequested` carries `SelectedInkstone`, `SalePrice`, and `CurrencyDisplayName`. It is only the player's sale **intent**; it does not mean a transaction has completed.
- The scene does not remove an inkstone, add currency, write save data, or navigate elsewhere. Future global business systems must validate and apply the intent.

## Build and configure

Use Unity `6000.5.4f1`:

1. `InkStone/Build Shop Scene`
2. `InkStone/Configure Shop Demo Bootstrap`

Both commands are idempotent. The scene command appends one Shop scene to Build Settings. The Bootstrap command only normalizes `ShopDemoInstaller`; all non-Shop installer references are preserved exactly and Shop is appended last.

## Assemblies

- `InkStone.Shop.Contracts`: pure C# request/result contracts; depends only on Global Contracts.
- `InkStone.Shop`: runtime presentation; depends only on Global Contracts, Shop Contracts, and UGUI.
- `InkStone.Shop.Editor`: Unity scene builder.
- `InkStone.Shop.Tests`: EditMode contract, lifecycle, scene, and architecture tests.
- `InkStone.Shop.PlayModeTests`: real Bootstrap → Navigator → additive Shop flow tests.