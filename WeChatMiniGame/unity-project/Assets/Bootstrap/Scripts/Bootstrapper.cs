using System;
using System.Collections.Generic;
using System.Threading;
using InkStone.Global.Contracts.Composition;
using InkStone.Global.Contracts.Navigation;
using InkStone.Global.Runtime.Composition;
using InkStone.Global.Runtime.Navigation;
using UnityEngine;

namespace InkStone.Bootstrap
{

/// <summary>
/// The sole Unity composition root. Add installer components in Bootstrap.unity as concrete
/// GameSystems and module registrations become available.
/// </summary>
public sealed class Bootstrapper : MonoBehaviour
{
    [SerializeField]
    private List<MonoBehaviour> _installers = new();

    private CancellationTokenSource? _lifetimeCancellation;
    private GameCompositionBuilder? _composition;

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
        _lifetimeCancellation = new CancellationTokenSource();

        var logger = new UnitySceneModuleLogger();
        var registrations = new SceneRegistrationRegistry();
        var navigator = new SceneNavigator(
            registrations,
            new SceneManagerSceneLoader(),
            new DefaultSceneModuleScopeFactory(logger, GetComponent<InkStone.Feedback.GameFeedbackController>()),
            logger);
        _composition = new GameCompositionBuilder(navigator, navigator, registrations);

        foreach (var installerComponent in _installers)
        {
            if (installerComponent == null)
            {
                throw new InvalidOperationException("Bootstrap contains an empty installer reference.");
            }

            if (installerComponent is not IGameInstaller installer)
            {
                throw new InvalidOperationException(
                    $"Bootstrap installer '{installerComponent.GetType().FullName}' must implement {nameof(IGameInstaller)}.");
            }

            installer.Install(_composition);
        }
    }

    private async void Start()
    {
        if (_composition?.EntryPoint == null || _lifetimeCancellation == null)
        {
            return;
        }

        var cancellationToken = _lifetimeCancellation.Token;
        try
        {
            await _composition.EntryPoint.RunAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Bootstrap destruction ends the initial flow normally.
        }
        catch (Exception exception)
        {
            Debug.LogException(exception, this);
        }
    }

    private void OnDestroy()
    {
        _lifetimeCancellation?.Cancel();
        _lifetimeCancellation?.Dispose();
        _lifetimeCancellation = null;
    }
}
}
