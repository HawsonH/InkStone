using System;
using InkStone.Global.Contracts.Navigation;
using NUnit.Framework;

namespace InkStone.Global.Tests.Navigation
{

public sealed class SceneIdTests
{
    [Test]
    public void Constructor_TrimsTheStableLogicalValue()
    {
        var sceneId = new SceneId("  module.test  ");

        Assert.That(sceneId.Value, Is.EqualTo("module.test"));
        Assert.That(sceneId.ToString(), Is.EqualTo("module.test"));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase(" \t ")]
    public void Constructor_RejectsMissingValues(string value)
    {
        Assert.That(() => new SceneId(value), Throws.TypeOf<ArgumentException>());
    }
}
}