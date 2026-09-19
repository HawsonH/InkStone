# Order Scene Module

`module.order` is an independent additive scene module that displays caller-provided orders and finished-inkstone snapshots. The player selects one of each and confirms delivery or returns with cancellation.

## Contract

- Input: `OrderRequest`, containing defensive read-only copies of orders and available finished inkstones.
- Matching: exact route id and a total score greater than or equal to the order minimum.
- Output: `OrderResult.Succeeded(order, inkstone)` with a pending reward, or `OrderResult.Cancelled()`.
- Scene id: `module.order`.

The module owns its snapshots and does not reference Settlement, Warehouse, or any other scene module.

## Explicit non-responsibilities

Order does not remove inventory, add currency, write a save, choose a next scene, or navigate. Future `OrderSystem`, `InventorySystem`, `CurrencySystem`, and `SaveService` implementations must consume the returned result and perform those operations.

## Editor setup

Run these repeatable menu commands in order:

1. `InkStone/Build Order Scene`
2. `InkStone/Configure Order Demo Bootstrap`

The scene builder preserves and de-duplicates existing Build Settings entries before appending Order. The Bootstrap builder preserves existing installer order and appends one unique `OrderDemoInstaller`.