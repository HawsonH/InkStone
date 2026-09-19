# Design Scene Module

`module.design` lets the player inspect an immutable stone snapshot and select a Duan inkstone design route.

## Public contract

- Input: `DesignRequest` containing a module-owned `DesignStoneSnapshot` (shape, material, and grade).
- Output: `DesignResult`, either `Succeeded` with a `DesignRoute` or `Cancelled`.
- Routes: `classic-inkstone` and `landscape-inkstone`.

The module never maps Quarry data directly and never selects or opens a subsequent scene. A future GameSystem owns the mapping into `DesignRequest` and decides what follows from `DesignResult`.