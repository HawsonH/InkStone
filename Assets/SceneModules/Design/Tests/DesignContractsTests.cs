using System.Collections.Generic;
using System.Linq;
using InkStone.SceneModules.Design.Contracts;
using NUnit.Framework;

namespace InkStone.SceneModules.Design.Tests
{

public sealed class DesignContractsTests
{
    [Test]
    public void Request_PreservesItsStoneInputSnapshot()
    {
        var stone = new DesignStoneSnapshot(
            DesignStoneShape.Rectangular,
            DesignStoneMaterial.DuanStone,
            DesignStoneGrade.Common);

        var request = new DesignRequest(stone);

        Assert.That(request.Stone, Is.SameAs(stone));
        Assert.That(request.Stone.Shape, Is.EqualTo(DesignStoneShape.Rectangular));
        Assert.That(request.Stone.Material, Is.EqualTo(DesignStoneMaterial.DuanStone));
        Assert.That(request.Stone.Grade, Is.EqualTo(DesignStoneGrade.Common));
    }

    [Test]
    public void SuccessfulResult_ContainsSelectedRoute()
    {
        var route = DesignRouteCatalog.All[0];

        var result = DesignResult.Succeeded(route);

        Assert.That(result.Outcome, Is.EqualTo(DesignOutcome.Succeeded));
        Assert.That(result.Route, Is.SameAs(route));
    }

    [Test]
    public void Route_CopiesItsProcessInput()
    {
        var processes = new List<DesignProcess> { DesignProcess.Carving };
        var route = new DesignRoute("test-route", "Test", "Test route", processes);

        processes[0] = DesignProcess.Waxing;

        Assert.That(route.SubsequentProcesses, Is.EqualTo(new[] { DesignProcess.Carving }));
    }

    [Test]
    public void CancelledResult_HasNoRoute()
    {
        var result = DesignResult.Cancelled();

        Assert.That(result.Outcome, Is.EqualTo(DesignOutcome.Cancelled));
        Assert.That(result.Route, Is.Null);
    }

    [Test]
    public void ContractsAssembly_DoesNotReferenceUnityEngine()
    {
        var references = typeof(DesignRequest).Assembly.GetReferencedAssemblies();

        Assert.That(references.Any(reference => reference.Name.StartsWith("UnityEngine")), Is.False);
    }
}
}