using System;
using InkStone.Global.Contracts.Navigation;

namespace InkStone.Global.Contracts.Composition
{

/// <summary>
/// Explicit composition API reserved for Bootstrap installers.
/// It is not a general service locator and must not be exposed to scene modules.
/// </summary>
public interface IGameCompositionBuilder
{
    ISceneNavigator Navigator { get; }

    ISceneOverlayNavigator OverlayNavigator { get; }

    void RegisterScene(SceneRegistration registration);

    void SetEntryPoint(IGameEntryPoint entryPoint);
}

/// <summary>
/// A Bootstrap-triggered initial game flow. Gameplay branching remains inside its implementation.
/// </summary>
public interface IGameEntryPoint
{
    System.Threading.Tasks.Task RunAsync(System.Threading.CancellationToken cancellationToken);
}
}