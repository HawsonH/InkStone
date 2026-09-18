using System;
using System.Collections.Generic;

namespace InkStone.SceneModules.Contracts.Common
{
public enum ProductionStep
{
    Design = 0,
    Carving = 1,
    Polishing = 2,
    Waxing = 3,
    Settlement = 4
}

public sealed class StoneSnapshot
{
    /// <summary>兼容旧场景数据；新适配器应显式传递 rawStoneContentId。</summary>
    public StoneSnapshot(
        string stoneId,
        string displayName,
        string shapeId,
        string shapeDisplayName,
        string materialId,
        string materialDisplayName,
        string gradeId,
        string gradeDisplayName,
        int baseScore)
        : this(
            stoneId,
            stoneId,
            displayName,
            shapeId,
            shapeDisplayName,
            materialId,
            materialDisplayName,
            gradeId,
            gradeDisplayName,
            baseScore)
    {
    }

    public StoneSnapshot(
        string stoneId,
        string rawStoneContentId,
        string displayName,
        string shapeId,
        string shapeDisplayName,
        string materialId,
        string materialDisplayName,
        string gradeId,
        string gradeDisplayName,
        int baseScore)
    {
        StoneId = ContractGuards.RequireText(stoneId, nameof(stoneId));
        RawStoneContentId = ContractGuards.RequireText(rawStoneContentId, nameof(rawStoneContentId));
        DisplayName = ContractGuards.RequireText(displayName, nameof(displayName));
        ShapeId = ContractGuards.RequireText(shapeId, nameof(shapeId));
        ShapeDisplayName = ContractGuards.RequireText(shapeDisplayName, nameof(shapeDisplayName));
        MaterialId = ContractGuards.RequireText(materialId, nameof(materialId));
        MaterialDisplayName = ContractGuards.RequireText(materialDisplayName, nameof(materialDisplayName));
        GradeId = ContractGuards.RequireText(gradeId, nameof(gradeId));
        GradeDisplayName = ContractGuards.RequireText(gradeDisplayName, nameof(gradeDisplayName));
        ContractGuards.EnsureNonNegative(baseScore, nameof(baseScore));
        BaseScore = baseScore;
    }

    public string StoneId { get; }
    public string RawStoneContentId { get; }
    public string DisplayName { get; }
    public string ShapeId { get; }
    public string ShapeDisplayName { get; }
    public string MaterialId { get; }
    public string MaterialDisplayName { get; }
    public string GradeId { get; }
    public string GradeDisplayName { get; }
    public int BaseScore { get; }
}

public sealed class ProcessScoreSnapshot
{
    public ProcessScoreSnapshot(ProductionStep step, string displayName, int score)
    {
        ContractGuards.EnsureDefined(step, nameof(step));
        Step = step;
        DisplayName = ContractGuards.RequireText(displayName, nameof(displayName));
        ContractGuards.EnsureScore(score, nameof(score));
        Score = score;
    }

    public ProductionStep Step { get; }
    public string DisplayName { get; }
    public int Score { get; }
}

public sealed class DesignOptionSnapshot
{
    public DesignOptionSnapshot(string designId, string displayName, string description)
    {
        DesignId = ContractGuards.RequireText(designId, nameof(designId));
        DisplayName = ContractGuards.RequireText(displayName, nameof(displayName));
        Description = ContractGuards.RequireText(description, nameof(description));
    }

    public string DesignId { get; }
    public string DisplayName { get; }
    public string Description { get; }
}

public sealed class FinishedInkstoneSnapshot
{
    private readonly IReadOnlyList<ProcessScoreSnapshot> _processScores;

    public FinishedInkstoneSnapshot(
        string inkstoneId,
        string displayName,
        StoneSnapshot sourceStone,
        string designId,
        string designDisplayName,
        IEnumerable<ProcessScoreSnapshot> processScores,
        int totalScore)
    {
        InkstoneId = ContractGuards.RequireText(inkstoneId, nameof(inkstoneId));
        DisplayName = ContractGuards.RequireText(displayName, nameof(displayName));
        SourceStone = sourceStone ?? throw new ArgumentNullException(nameof(sourceStone));
        DesignId = ContractGuards.RequireText(designId, nameof(designId));
        DesignDisplayName = ContractGuards.RequireText(designDisplayName, nameof(designDisplayName));
        _processScores = ContractGuards.CopyNotNull(processScores, nameof(processScores));
        ContractGuards.EnsureNonNegative(totalScore, nameof(totalScore));
        TotalScore = totalScore;
    }

    public string InkstoneId { get; }
    public string DisplayName { get; }
    public StoneSnapshot SourceStone { get; }
    public string DesignId { get; }
    public string DesignDisplayName { get; }
    public IReadOnlyList<ProcessScoreSnapshot> ProcessScores => _processScores;
    public int TotalScore { get; }
}
}