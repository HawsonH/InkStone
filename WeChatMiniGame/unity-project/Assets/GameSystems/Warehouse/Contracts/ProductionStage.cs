namespace InkStone.GameSystems.Warehouse.Contracts
{

/// <summary>
/// 一方端砚从设计到结算所处的稳定业务阶段。
/// 具体场景交互和阶段跳转规则由未来的制作流程系统负责。
/// </summary>
public enum ProductionStage
{
    Design = 0,
    Carving = 1,
    Polishing = 2,
    Waxing = 3,
    Settlement = 4
}
}