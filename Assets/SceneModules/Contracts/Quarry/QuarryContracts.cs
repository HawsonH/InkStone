using System;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Contracts.Common;

namespace InkStone.SceneModules.Quarry.Contracts
{
public static class QuarrySceneId
{
    public static readonly SceneId Value = new SceneId("module.quarry");
}

public sealed class QuarryRequest : SceneRequest
{
    public QuarryRequest(
        string locationId,
        string locationDisplayName,
        string materialId,
        string materialDisplayName,
        int currentStamina,
        int staminaCost)
    {
        LocationId = ContractGuards.RequireText(locationId, nameof(locationId));
        LocationDisplayName = ContractGuards.RequireText(locationDisplayName, nameof(locationDisplayName));
        MaterialId = ContractGuards.RequireText(materialId, nameof(materialId));
        MaterialDisplayName = ContractGuards.RequireText(materialDisplayName, nameof(materialDisplayName));
        ContractGuards.EnsureNonNegative(currentStamina, nameof(currentStamina));
        if (staminaCost <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(staminaCost));
        }

        CurrentStamina = currentStamina;
        StaminaCost = staminaCost;
    }

    public string LocationId { get; }
    public string LocationDisplayName { get; }
    public string MaterialId { get; }
    public string MaterialDisplayName { get; }
    public int CurrentStamina { get; }
    public int StaminaCost { get; }
    public bool CanStart => CurrentStamina >= StaminaCost;
}

public sealed class QuarriedStoneSnapshot
{
    public QuarriedStoneSnapshot(
        string rawStoneContentId,
        string shapeId,
        string shapeDisplayName,
        string materialId,
        string materialDisplayName,
        string gradeId,
        string gradeDisplayName,
        int baseScore)
    {
        RawStoneContentId = ContractGuards.RequireText(rawStoneContentId, nameof(rawStoneContentId));
        ShapeId = ContractGuards.RequireText(shapeId, nameof(shapeId));
        ShapeDisplayName = ContractGuards.RequireText(shapeDisplayName, nameof(shapeDisplayName));
        MaterialId = ContractGuards.RequireText(materialId, nameof(materialId));
        MaterialDisplayName = ContractGuards.RequireText(materialDisplayName, nameof(materialDisplayName));
        GradeId = ContractGuards.RequireText(gradeId, nameof(gradeId));
        GradeDisplayName = ContractGuards.RequireText(gradeDisplayName, nameof(gradeDisplayName));
        ContractGuards.EnsureNonNegative(baseScore, nameof(baseScore));
        BaseScore = baseScore;
    }

    /// <summary>原石美术内容身份，不是玩家物品实例 ID。</summary>
    public string RawStoneContentId { get; }
    public string ShapeId { get; }
    public string ShapeDisplayName { get; }
    public string MaterialId { get; }
    public string MaterialDisplayName { get; }
    public string GradeId { get; }
    public string GradeDisplayName { get; }
    public int BaseScore { get; }
}

public enum QuarryOutcome
{
    Succeeded,
    Cancelled
}

public sealed class QuarryResult : SceneResult
{
    private QuarryResult(QuarryOutcome outcome, QuarriedStoneSnapshot stone)
    {
        Outcome = outcome;
        Stone = stone;
    }

    public QuarryOutcome Outcome { get; }
    public QuarriedStoneSnapshot Stone { get; }

    public static QuarryResult Succeeded(QuarriedStoneSnapshot stone) =>
        new QuarryResult(QuarryOutcome.Succeeded, stone ?? throw new ArgumentNullException(nameof(stone)));

    public static QuarryResult Cancelled() => new QuarryResult(QuarryOutcome.Cancelled, null);
}
}