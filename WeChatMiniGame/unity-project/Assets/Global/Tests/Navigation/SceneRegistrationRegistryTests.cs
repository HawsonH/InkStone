using System;
using InkStone.Global.Contracts.Navigation;
using InkStone.Global.Runtime.Navigation;
using NUnit.Framework;

namespace InkStone.Global.Tests.Navigation
{

public sealed class SceneRegistrationRegistryTests
{
    [Test]
    public void Register_StoresTheRegistrationByLogicalSceneId()
    {
        var registry = new SceneRegistrationRegistry();
        var registration = new SceneRegistration(new SceneId("module.test"), "Assets/Test.unity");

        registry.Register(registration);

        Assert.That(registry.TryGet(new SceneId("module.test"), out var actual), Is.True);
        Assert.That(actual, Is.SameAs(registration));
    }

    [Test]
    public void Register_RejectsDuplicateLogicalSceneIds()
    {
        var registry = new SceneRegistrationRegistry();
        registry.Register(new SceneRegistration(new SceneId("module.test"), "Assets/First.unity"));

        Assert.That(
            () => registry.Register(new SceneRegistration(new SceneId("module.test"), "Assets/Second.unity")),
            Throws.TypeOf<InvalidOperationException>());
    }
}
}