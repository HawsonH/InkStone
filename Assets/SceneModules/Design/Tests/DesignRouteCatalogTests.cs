using System.Linq;
using InkStone.SceneModules.Design.Contracts;
using NUnit.Framework;

namespace InkStone.SceneModules.Design.Tests
{

public sealed class DesignRouteCatalogTests
{
    [Test]
    public void Catalog_ContainsTheTwoMvpRoutes()
    {
        Assert.That(DesignRouteCatalog.All, Has.Count.EqualTo(2));
        Assert.That(
            DesignRouteCatalog.All.Select(route => route.Id),
            Is.EquivalentTo(new[]
            {
                DesignRouteCatalog.ClassicRouteId,
                DesignRouteCatalog.LandscapeRouteId
            }));
        Assert.That(
            DesignRouteCatalog.All.Select(route => route.DisplayName),
            Is.EquivalentTo(new[] { "经典端砚", "山水端砚" }));
        Assert.That(DesignRouteCatalog.All.All(route => !string.IsNullOrWhiteSpace(route.Description)), Is.True);
    }

    [TestCase(DesignRouteCatalog.ClassicRouteId)]
    [TestCase(DesignRouteCatalog.LandscapeRouteId)]
    public void Route_ContainsCarvingPolishingAndWaxing(string routeId)
    {
        var route = DesignRouteCatalog.All.Single(candidate => candidate.Id == routeId);

        Assert.That(route.SubsequentProcesses, Does.Contain(DesignProcess.Carving));
        Assert.That(route.SubsequentProcesses, Does.Contain(DesignProcess.Polishing));
        Assert.That(route.SubsequentProcesses, Does.Contain(DesignProcess.Waxing));
    }
}
}