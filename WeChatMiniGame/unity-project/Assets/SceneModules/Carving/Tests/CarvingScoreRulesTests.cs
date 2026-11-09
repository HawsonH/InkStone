using NUnit.Framework;

namespace InkStone.SceneModules.Carving.Tests
{

public sealed class CarvingScoreRulesTests
{
    [TestCase(CarvingOperation.OutlineCarving, 30)]
    [TestCase(CarvingOperation.DetailCarving, 40)]
    [TestCase(CarvingOperation.PolishEdges, 30)]
    public void Operation_FirstUseAddsExpectedScore(CarvingOperation operation, int expectedScore)
    {
        var rules = new CarvingScoreRules();

        var applied = rules.TryApply(operation);

        Assert.That(applied, Is.True);
        Assert.That(rules.Score, Is.EqualTo(expectedScore));
        Assert.That(rules.IsCompleted(operation), Is.True);
    }

    [Test]
    public void Operation_RepeatedUseDoesNotAddScoreAgain()
    {
        var rules = new CarvingScoreRules();

        Assert.That(rules.TryApply(CarvingOperation.DetailCarving), Is.True);
        Assert.That(rules.TryApply(CarvingOperation.DetailCarving), Is.False);

        Assert.That(rules.Score, Is.EqualTo(40));
    }

    [Test]
    public void AllOperations_ProduceMaximumScoreOfOneHundred()
    {
        var rules = CompleteAllOperations();

        Assert.That(rules.Score, Is.EqualTo(100));
        Assert.That(rules.Score, Is.LessThanOrEqualTo(CarvingScoreRules.MaximumScore));
    }

    [Test]
    public void Finish_IsRejectedUntilAllOperationsAreComplete()
    {
        var rules = new CarvingScoreRules();
        rules.TryApply(CarvingOperation.OutlineCarving);
        rules.TryApply(CarvingOperation.DetailCarving);

        var finished = rules.TryFinish(out var score);

        Assert.That(finished, Is.False);
        Assert.That(rules.CanFinish, Is.False);
        Assert.That(score, Is.EqualTo(70));
    }

    [Test]
    public void Finish_SucceedsWithOneHundredAfterAllOperationsAreComplete()
    {
        var rules = CompleteAllOperations();

        var finished = rules.TryFinish(out var score);

        Assert.That(finished, Is.True);
        Assert.That(rules.CanFinish, Is.True);
        Assert.That(score, Is.EqualTo(100));
    }

    private static CarvingScoreRules CompleteAllOperations()
    {
        var rules = new CarvingScoreRules();
        rules.TryApply(CarvingOperation.OutlineCarving);
        rules.TryApply(CarvingOperation.DetailCarving);
        rules.TryApply(CarvingOperation.PolishEdges);
        return rules;
    }
}
}