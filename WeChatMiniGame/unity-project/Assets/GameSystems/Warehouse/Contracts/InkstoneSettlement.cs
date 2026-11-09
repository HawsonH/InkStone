using System;
using System.Collections.Generic;

namespace InkStone.GameSystems.Warehouse.Contracts
{
public enum InkstoneQuality { Defective, Ordinary, Good, Superior, Treasure, Masterpiece }

public readonly struct InkstoneSettlementQuote
{
    public InkstoneSettlementQuote(int totalScore, InkstoneQuality quality, int value)
    {
        if (totalScore < 0 || totalScore > 100) throw new ArgumentOutOfRangeException(nameof(totalScore));
        if (value < 0) throw new ArgumentOutOfRangeException(nameof(value));
        TotalScore = totalScore; Quality = quality; Value = value;
    }
    public int TotalScore { get; }
    public InkstoneQuality Quality { get; }
    public int Value { get; }
}

public interface IInkstoneSettlementCalculator
{
    InkstoneSettlementQuote Calculate(StoneData sourceStone, IReadOnlyList<ProcessScore> processScores);
    InkstoneSettlementQuote FromLegacyScore(int score);
}

public sealed class InkstoneSettlementCalculator : IInkstoneSettlementCalculator
{
    public InkstoneSettlementQuote Calculate(StoneData sourceStone, IReadOnlyList<ProcessScore> processScores)
    {
        if (sourceStone == null) throw new ArgumentNullException(nameof(sourceStone));
        if (processScores == null) throw new ArgumentNullException(nameof(processScores));
        var craft = ScoreFor(processScores, ProductionStage.Carving, 40) + ScoreFor(processScores, ProductionStage.Polishing, 35) + ScoreFor(processScores, ProductionStage.Waxing, 25);
        var score = Math.Min(100, Math.Max(0, (int)Math.Round(Math.Min(20, Math.Max(0, sourceStone.BaseScore)) + craft * .8d, MidpointRounding.AwayFromZero)));
        return FromLegacyScore(score);
    }

    public InkstoneSettlementQuote FromLegacyScore(int score)
    {
        var normalized = Math.Min(100, Math.Max(0, score));
        var quality = normalized < 60 ? InkstoneQuality.Defective : normalized < 70 ? InkstoneQuality.Ordinary : normalized < 80 ? InkstoneQuality.Good : normalized < 90 ? InkstoneQuality.Superior : normalized < 95 ? InkstoneQuality.Treasure : InkstoneQuality.Masterpiece;
        var value = quality switch { InkstoneQuality.Defective => 150, InkstoneQuality.Ordinary => 240, InkstoneQuality.Good => 360, InkstoneQuality.Superior => 560, InkstoneQuality.Treasure => 850, InkstoneQuality.Masterpiece => 1300, _ => throw new ArgumentOutOfRangeException() };
        return new InkstoneSettlementQuote(normalized, quality, value);
    }

    private static int ScoreFor(IReadOnlyList<ProcessScore> scores, ProductionStage stage, int maximum)
    {
        for (var index = 0; index < scores.Count; index++) if (scores[index].Stage == stage) return Math.Min(maximum, Math.Max(0, scores[index].Score));
        return 0;
    }
}
}
