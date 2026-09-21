using InkStone.GameSystems.Warehouse.Contracts;
using NUnit.Framework;

namespace InkStone.GameSystems.Warehouse.Tests
{
public sealed class InkstoneSettlementCalculatorTests
{
    private readonly InkstoneSettlementCalculator _calculator = new InkstoneSettlementCalculator();

    [TestCase(59, InkstoneQuality.Defective, 150)]
    [TestCase(60, InkstoneQuality.Ordinary, 240)]
    [TestCase(70, InkstoneQuality.Good, 360)]
    [TestCase(80, InkstoneQuality.Superior, 560)]
    [TestCase(90, InkstoneQuality.Treasure, 850)]
    [TestCase(95, InkstoneQuality.Masterpiece, 1300)]
    public void FromLegacyScore_MapsAllQualityBoundaries(int score, InkstoneQuality quality, int value)
    {
        var quote = _calculator.FromLegacyScore(score);

        Assert.That(quote.Quality, Is.EqualTo(quality));
        Assert.That(quote.Value, Is.EqualTo(value));
    }

    [Test]
    public void Calculate_UsesOnlyStoneAndCraftStages()
    {
        var stone = new StoneData("stone", "raw", "shape", "material", "grade", 20);
        var quote = _calculator.Calculate(stone, new[]
        {
            new ProcessScore(ProductionStage.Design, 100),
            new ProcessScore(ProductionStage.Carving, 40),
            new ProcessScore(ProductionStage.Polishing, 35),
            new ProcessScore(ProductionStage.Waxing, 25)
        });

        Assert.That(quote.TotalScore, Is.EqualTo(100));
        Assert.That(quote.Quality, Is.EqualTo(InkstoneQuality.Masterpiece));
    }
}
}
