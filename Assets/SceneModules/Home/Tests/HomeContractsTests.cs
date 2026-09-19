using System;
using System.Linq;
using InkStone.SceneModules.Home.Contracts;
using NUnit.Framework;

namespace InkStone.SceneModules.Home.Tests
{

public sealed class HomeContractsTests
{
    [Test]
    public void Request_TrimsTitleAndSubtitleAndExposesGetterOnlyProperties()
    {
        var request = new HomeRequest("  Custom Title  ", "  Custom Subtitle  ");

        Assert.That(request.Title, Is.EqualTo("Custom Title"));
        Assert.That(request.Subtitle, Is.EqualTo("Custom Subtitle"));
        Assert.That(typeof(HomeRequest).GetProperties().All(property => !property.CanWrite), Is.True);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void Request_RejectsMissingTitle(string title)
    {
        Assert.Throws<ArgumentException>(() => new HomeRequest(title!, "Subtitle"));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void Request_RejectsMissingSubtitle(string subtitle)
    {
        Assert.Throws<ArgumentException>(() => new HomeRequest("Title", subtitle!));
    }

    [Test]
    public void ResultFactories_ReturnTheirRequiredActions()
    {
        Assert.That(HomeResult.OpenMap().Action, Is.EqualTo(HomeAction.OpenMap));
        Assert.That(HomeResult.OpenWarehouse().Action, Is.EqualTo(HomeAction.OpenWarehouse));
        Assert.That(HomeResult.QuitRequested().Action, Is.EqualTo(HomeAction.QuitRequested));
    }

    [Test]
    public void ActionsAndSceneId_AreStable()
    {
        Assert.That(Enum.GetNames(typeof(HomeAction)), Is.EqualTo(new[]
        {
            "OpenMap", "OpenWarehouse", "QuitRequested"
        }));
        Assert.That(HomeSceneId.Value.Value, Is.EqualTo("module.home"));
    }
}
}