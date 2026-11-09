using System;

namespace InkStone.GameSystems.Warehouse.Contracts
{

/// <summary>
/// 玩家采得并放入仓库的一块石头。
/// 形状、材质和品级保存静态配置 ID，避免把尚在调整的策划选项固化为代码枚举。
/// </summary>
public sealed class StoneData
{
    /// <summary>
    /// 兼容旧调用的构造函数。旧数据没有独立内容身份时，以实例 ID 作为迁移期内容 ID。
    /// 新采石链路必须使用包含 rawStoneContentId 的重载。
    /// </summary>
    public StoneData(
        string stoneId,
        string shapeId,
        string materialId,
        string gradeId,
        int baseScore)
        : this(stoneId, stoneId, shapeId, materialId, gradeId, baseScore)
    {
    }

    public StoneData(
        string stoneId,
        string rawStoneContentId,
        string shapeId,
        string materialId,
        string gradeId,
        int baseScore)
    {
        StoneId = ContractGuards.RequireId(stoneId, nameof(stoneId));
        RawStoneContentId = ContractGuards.RequireId(rawStoneContentId, nameof(rawStoneContentId));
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

    /// <summary>美术与静态内容使用的原石身份；不同于玩家物品实例 StoneId。</summary>
    public string RawStoneContentId { get; }

    public string ShapeId { get; }

    public string MaterialId { get; }

    public string GradeId { get; }

    public int BaseScore { get; }
}
}