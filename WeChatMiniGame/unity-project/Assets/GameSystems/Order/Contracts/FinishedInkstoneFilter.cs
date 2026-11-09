using System;
using InkStone.GameSystems.Warehouse.Contracts;

namespace InkStone.GameSystems.Order.Contracts
{

/// <summary>
/// 订单对成品端砚的筛选条件。
/// 配置 ID 为空表示不限制；总分边界为空表示该方向不限制。
/// </summary>
public sealed class FinishedInkstoneFilter
{
    public FinishedInkstoneFilter(
        string shapeId = null,
        string materialId = null,
        string gradeId = null,
        string designId = null,
        int? minimumTotalScore = null,
        int? maximumTotalScore = null)
    {
        ShapeId = NormalizeOptionalId(shapeId);
        MaterialId = NormalizeOptionalId(materialId);
        GradeId = NormalizeOptionalId(gradeId);
        DesignId = NormalizeOptionalId(designId);

        if (minimumTotalScore < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(minimumTotalScore),
                "最低总分不能小于零。");
        }

        if (maximumTotalScore < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maximumTotalScore),
                "最高总分不能小于零。");
        }

        if (minimumTotalScore.HasValue && maximumTotalScore.HasValue &&
            minimumTotalScore.Value > maximumTotalScore.Value)
        {
            throw new ArgumentException("最低总分不能大于最高总分。");
        }

        MinimumTotalScore = minimumTotalScore;
        MaximumTotalScore = maximumTotalScore;
    }

    public string ShapeId { get; }

    public string MaterialId { get; }

    public string GradeId { get; }

    public string DesignId { get; }

    public int? MinimumTotalScore { get; }

    public int? MaximumTotalScore { get; }

    /// <summary>判断给定成品是否满足全部非空筛选条件。</summary>
    public bool Matches(FinishedInkstoneData inkstone)
    {
        if (inkstone == null)
        {
            throw new ArgumentNullException(nameof(inkstone));
        }

        return MatchesId(ShapeId, inkstone.SourceStone.ShapeId) &&
               MatchesId(MaterialId, inkstone.SourceStone.MaterialId) &&
               MatchesId(GradeId, inkstone.SourceStone.GradeId) &&
               MatchesId(DesignId, inkstone.DesignId) &&
               (!MinimumTotalScore.HasValue || inkstone.TotalScore >= MinimumTotalScore.Value) &&
               (!MaximumTotalScore.HasValue || inkstone.TotalScore <= MaximumTotalScore.Value);
    }

    private static string NormalizeOptionalId(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static bool MatchesId(string expected, string actual)
    {
        return expected == null || string.Equals(expected, actual, StringComparison.Ordinal);
    }
}
}