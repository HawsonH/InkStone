# map.zhaoqing

肇庆府总地图的创作目录。运行时通过 `LocationCatalog` 的 `MapOverview` 强引用读取，
不按目录扫描，也不从业务代码拼接资源路径。
