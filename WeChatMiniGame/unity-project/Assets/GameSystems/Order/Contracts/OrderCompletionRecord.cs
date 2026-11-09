using System;
using InkStone.GameSystems.Warehouse.Contracts;

namespace InkStone.GameSystems.Order.Contracts
{

public sealed class OrderCompletionRecord
{
    public OrderCompletionRecord(
        string orderId,
        string definitionId,
        string inkstoneId,
        string rawStoneContentId,
        string designId,
        InkstoneQuality quality,
        int totalScore,
        int value,
        int rewardCoins,
        DateTimeOffset completedAtUtc)
    {
        OrderId = RequireText(orderId, nameof(orderId));
        DefinitionId = RequireText(definitionId, nameof(definitionId));
        InkstoneId = RequireText(inkstoneId, nameof(inkstoneId));
        RawStoneContentId = RequireText(rawStoneContentId, nameof(rawStoneContentId));
        DesignId = RequireText(designId, nameof(designId));
        if (!Enum.IsDefined(typeof(InkstoneQuality), quality))
        {
            throw new ArgumentOutOfRangeException(nameof(quality));
        }
        if (totalScore < 0 || totalScore > 100) throw new ArgumentOutOfRangeException(nameof(totalScore));
        if (value < 0) throw new ArgumentOutOfRangeException(nameof(value));
        if (rewardCoins <= 0) throw new ArgumentOutOfRangeException(nameof(rewardCoins));
        Quality = quality;
        TotalScore = totalScore;
        Value = value;
        RewardCoins = rewardCoins;
        CompletedAtUtc = completedAtUtc.ToUniversalTime();
    }

    public string OrderId { get; }
    public string DefinitionId { get; }
    public string InkstoneId { get; }
    public string RawStoneContentId { get; }
    public string DesignId { get; }
    public InkstoneQuality Quality { get; }
    public int TotalScore { get; }
    public int Value { get; }
    public int RewardCoins { get; }
    public DateTimeOffset CompletedAtUtc { get; }

    private static string RequireText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Text is required.", parameterName);
        }
        return value.Trim();
    }
}
}
