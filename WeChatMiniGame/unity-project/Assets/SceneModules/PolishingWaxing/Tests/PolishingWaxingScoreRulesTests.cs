using System;
using NUnit.Framework;

namespace InkStone.SceneModules.PolishingWaxing.Tests
{

public sealed class PolishingWaxingScoreRulesTests
{
    [TestCase(PolishingWaxingOperation.SurfacePolish, 35)]
    [TestCase(PolishingWaxingOperation.EdgeRefinement, 30)]
    [TestCase(PolishingWaxingOperation.ApplyWax, 35)]
    public void Operation_FirstUseAddsExpectedScore(PolishingWaxingOperation operation, int expectedScore)
    {
        var rules = new PolishingWaxingScoreRules();

        var applied = rules.TryApply(operation);

        Assert.That(applied, Is.True);
        Assert.That(rules.Score, Is.EqualTo(expectedScore));
        Assert.That(rules.IsCompleted(operation), Is.True);
    }

    [Test]
    public void Operation_RepeatedUseDoesNotAddScoreAgain()
    {
        var rules = new PolishingWaxingScoreRules();

        Assert.That(rules.TryApply(PolishingWaxingOperation.SurfacePolish), Is.True);
        Assert.That(rules.TryApply(PolishingWaxingOperation.SurfacePolish), Is.False);
        Assert.That(rules.Score, Is.EqualTo(35));
    }

    [Test]
    public void AllOperations_ProduceMaximumScoreOfOneHundred()
    {
        var rules = CompleteAllOperations();

        Assert.That(rules.Score, Is.EqualTo(100));
        Assert.That(rules.Score, Is.LessThanOrEqualTo(PolishingWaxingScoreRules.MaximumScore));
    }

    [Test]
    public void Finish_IsRejectedUntilAllOperationsAreComplete()
    {
        var rules = new PolishingWaxingScoreRules();
        rules.TryApply(PolishingWaxingOperation.SurfacePolish);
        rules.TryApply(PolishingWaxingOperation.EdgeRefinement);

        var finished = rules.TryFinish(out var score);

        Assert.That(finished, Is.False);
        Assert.That(rules.CanFinish, Is.False);
        Assert.That(score, Is.EqualTo(65));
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

    [Test]
    public void UnknownOperation_IsRejected()
    {
        var rules = new PolishingWaxingScoreRules();

        Assert.Throws<ArgumentOutOfRangeException>(() => rules.TryApply((PolishingWaxingOperation)999));
    }

    private static PolishingWaxingScoreRules CompleteAllOperations()
    {
        var rules = new PolishingWaxingScoreRules();
        rules.TryApply(PolishingWaxingOperation.SurfacePolish);
        rules.TryApply(PolishingWaxingOperation.EdgeRefinement);
        rules.TryApply(PolishingWaxingOperation.ApplyWax);
        return rules;
    }
}
}