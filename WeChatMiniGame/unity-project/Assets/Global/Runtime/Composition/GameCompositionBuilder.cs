using System;
using InkStone.Global.Contracts.Composition;
using InkStone.Global.Contracts.Navigation;
using InkStone.Global.Runtime.Navigation;

namespace InkStone.Global.Runtime.Composition
{

/// <summary>
/// Explicit Bootstrap-only composition state. It deliberately supports registrations only.
/// </summary>
public sealed class GameCompositionBuilder : IGameCompositionBuilder
{
    private readonly SceneRegistrationRegistry _registrations;

    public GameCompositionBuilder(
        ISceneNavigator navigator,
        ISceneOverlayNavigator overlayNavigator,
        SceneRegistrationRegistry registrations)
    {
        Navigator = navigator ?? throw new ArgumentNullException(nameof(navigator));
        OverlayNavigator = overlayNavigator ?? throw new ArgumentNullException(nameof(overlayNavigator));
        _registrations = registrations ?? throw new ArgumentNullException(nameof(registrations));
    }

    public ISceneNavigator Navigator { get; }

    public ISceneOverlayNavigator OverlayNavigator { get; }

    public IGameEntryPoint? EntryPoint { get; private set; }

    public void RegisterScene(SceneRegistration registration)
    {
        _registrations.Register(registration);
    }

    public void SetEntryPoint(IGameEntryPoint entryPoint)
    {
        EntryPoint = entryPoint ?? throw new ArgumentNullException(nameof(entryPoint));
    }
}
}