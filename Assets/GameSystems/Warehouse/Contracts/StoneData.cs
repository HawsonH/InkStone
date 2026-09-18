using System;

namespace InkStone.GameSystems.Warehouse.Contracts
{

/// <summary>
/// 玩家采得并放入仓库的一块石头。
/// 形状、材质和品级保存静态配置 ID，避免把尚在调整的策划选项固化为代码枚举。
/// </summary>
public sealed class StoneData
{
    public StoneData(
        string stoneId,
        string shapeId,
        string materialId,
        string gradeId,
        int baseScore)
    {
        StoneId = ContractGuards.RequireId(stoneId, nameof(stoneId));
        ShapeId = ContractGuards.RequireId(shapeId, nameof(shapeId));
        MaterialId = ContractGuards.RequireId(materialId, nameof(materialId));
        GradeId = ContractGuards.RequireId(gradeId, nameof(gradeId));
        if (baseScore < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(baseScore), "石头基础分不能小于零。");
        }

        BaseScore = baseScore;
    }

    public string StoneId { get; }

    public string ShapeId { get; }

    public string MaterialId { get; }

    public string GradeId { get; }

    public int BaseScore { get; }
}
}