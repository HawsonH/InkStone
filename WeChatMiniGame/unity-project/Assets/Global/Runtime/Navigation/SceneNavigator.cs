using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace InkStone.Global.Runtime.Navigation
{

/// <summary>
/// Executes the technical lifetime of a single additive scene module.
/// It intentionally contains no gameplay flow decisions.
/// </summary>
public sealed class SceneNavigator : ISceneNavigator, ISceneOverlayNavigator
{
    private readonly SceneRegistrationRegistry _registrations;
    private readonly ISceneLoader _sceneLoader;
    private readonly ISceneModuleScopeFactory _scopeFactory;
    private readonly ISceneModuleLogger _logger;
    private int _isNavigating;
    private int _isOverlayNavigating;

    public SceneNavigator(
        SceneRegistrationRegistry registrations,
        ISceneLoader sceneLoader,
        ISceneModuleScopeFactory scopeFactory,
        ISceneModuleLogger logger)
    {
        _registrations = registrations ?? throw new ArgumentNullException(nameof(registrations));
        _sceneLoader = sceneLoader ?? throw new ArgumentNullException(nameof(sceneLoader));
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<TResult> NavigateAsync<TRequest, TResult>(
        SceneId destination,
        TRequest request,
        CancellationToken cancellationToken = default)
        where TRequest : SceneRequest
        where TResult : SceneResult
    {
        if (request == null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        if (Interlocked.CompareExchange(ref _isNavigating, 1, 0) != 0)
        {
            throw new InvalidOperationException(
                $"Cannot navigate to '{destination}' while another scene module navigation is active.");
        }

        try
        {
            return await NavigateCoreAsync<TRequest, TResult>(destination, request, cancellationToken);
        }
        finally
        {
            Volatile.Write(ref _isNavigating, 0);
        }
    }

    public async Task<TResult> NavigateOverlayAsync<TRequest, TResult>(
        SceneId destination,
        TRequest request,
        CancellationToken cancellationToken = default)
        where TRequest : SceneRequest
        where TResult : SceneResult
    {
        if (request == null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        if (Interlocked.CompareExchange(ref _isOverlayNavigating, 1, 0) != 0)
        {
            throw new InvalidOperationException(
                $"Cannot open overlay '{destination}' while another overlay is active.");
        }

        try
        {
            return await NavigateCoreAsync<TRequest, TResult>(destination, request, cancellationToken);
        }
        finally
        {
            Volatile.Write(ref _isOverlayNavigating, 0);
        }
    }
    private async Task<TResult> NavigateCoreAsync<TRequest, TResult>(
        SceneId destination,
        TRequest request,
        CancellationToken cancellationToken)
        where TRequest : SceneRequest
        where TResult : SceneResult
    {
        if (!_registrations.TryGet(destination, out var registration))
        {
            throw new SceneNavigationException(
                destination,
                SceneNavigationPhase.Registration,
                new KeyNotFoundException($"No scene registration exists for '{destination}'."));
        }

        ISceneModuleScope? scope = null;
        ISceneModule? module = null;
        var hasLoadedScene = false;
        var loadedScene = default(Scene);
        using var moduleCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        Exception? primaryFailure = null;
        TResult? result = null;
        var hasResult = false;

        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            scope = _scopeFactory.CreateScope();
            var context = scope.CreateContext(destination, moduleCancellation.Token);

            loadedScene = await ExecutePhaseAsync(
                destination,
                SceneNavigationPhase.Loading,
                () => _sceneLoader.LoadAdditiveAsync(registration.SceneLocation));
            hasLoadedScene = true;

            BindSceneFeedback(loadedScene, context);

            cancellationToken.ThrowIfCancellationRequested();

            var typedModule = FindSingleModule<TRequest, TResult>(loadedScene, destination);
            module = typedModule;

            ExecutePhase(
                destination,
                SceneNavigationPhase.Initialization,
                () => typedModule.Initialize(context));
            ExecutePhase(
                destination,
                SceneNavigationPhase.Initialization,
                () => typedModule.Initialize(context, request));
            ExecutePhase(destination, SceneNavigationPhase.Starting, typedModule.Start);
            BindSceneFeedback(loadedScene, context);

            result = await ExecutePhaseAsync(
                destination,
                SceneNavigationPhase.Completion,
                () => AwaitCompletionAsync(typedModule.Completion, cancellationToken));
            hasResult = true;
        }
        catch (Exception exception)
        {
            primaryFailure = exception;
        }

        var cleanupFailure = await CleanupAsync(
            destination,
            moduleCancellation,
            module,
            scope,
            hasLoadedScene,
            loadedScene);

        if (primaryFailure != null)
        {
            if (primaryFailure is OperationCanceledException)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(primaryFailure).Throw();
            }

            if (cleanupFailure != null)
            {
                throw new SceneNavigationException(
                    destination,
                    SceneNavigationPhase.Cleanup,
                    new AggregateException(primaryFailure, cleanupFailure));
            }

            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(primaryFailure).Throw();
        }

        if (cleanupFailure != null)
        {
            throw new SceneNavigationException(destination, SceneNavigationPhase.Cleanup, cleanupFailure);
        }

        if (!hasResult)
        {
            throw new SceneNavigationException(
                destination,
                SceneNavigationPhase.Completion,
                new InvalidOperationException("Navigation ended without a module result or an observed failure."));
        }

        return result!;
    }

    private static async Task<TResult> AwaitCompletionAsync<TResult>(
        Task<TResult> completion,
        CancellationToken cancellationToken)
    {
        if (completion == null)
        {
            throw new ArgumentNullException(nameof(completion));
        }

        // A result already observed as successful wins a simultaneous caller cancellation.
        if (completion.Status == TaskStatus.RanToCompletion)
        {
            return await completion;
        }

        var cancellationTask = Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        var completedTask = await Task.WhenAny(completion, cancellationTask);

        if (completedTask == completion)
        {
            return await GetCompletionResultAsync(completion, cancellationToken);
        }

        // Completion may have won between WhenAny and the cancellation continuation.
        if (completion.Status == TaskStatus.RanToCompletion)
        {
            return await completion;
        }

        cancellationToken.ThrowIfCancellationRequested();
        throw new InvalidOperationException("The navigation cancellation task completed without cancellation.");
    }

    private static async Task<TResult> GetCompletionResultAsync<TResult>(
        Task<TResult> completion,
        CancellationToken callerCancellationToken)
    {
        try
        {
            return await completion;
        }
        catch (OperationCanceledException exception) when (!callerCancellationToken.IsCancellationRequested)
        {
            throw new InvalidOperationException(
                "A scene module cancelled its Completion task. Expected module cancellation is a SceneResult.",
                exception);
        }
    }

    private static ISceneModule<TRequest, TResult> FindSingleModule<TRequest, TResult>(
        Scene scene,
        SceneId expectedId)
        where TRequest : SceneRequest
        where TResult : SceneResult
    {
        try
        {
            var matches = new List<ISceneModule<TRequest, TResult>>();
            foreach (var rootObject in scene.GetRootGameObjects())
            {
                foreach (var behaviour in rootObject.GetComponents<MonoBehaviour>())
                {
                    if (behaviour is ISceneModule<TRequest, TResult> module)
                    {
                        matches.Add(module);
                    }
                }
            }

            if (matches.Count != 1)
            {
                throw new InvalidOperationException(
                    $"Scene '{scene.path}' for '{expectedId}' must contain exactly one " +
                    $"ISceneModule<{typeof(TRequest).Name}, {typeof(TResult).Name}> root, but found {matches.Count}.");
            }

            var match = matches[0];
            if (match.Id != expectedId)
            {
                throw new InvalidOperationException(
                    $"The discovered module declares scene id '{match.Id}', but navigation requested '{expectedId}'.");
            }

            return match;
        }
        catch (SceneNavigationException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw new SceneNavigationException(expectedId, SceneNavigationPhase.RootDiscovery, exception);
        }
    }

    private static void BindSceneFeedback(Scene scene, SceneModuleContext context)
    {
        foreach (var sceneRoot in scene.GetRootGameObjects())
        foreach (var component in sceneRoot.GetComponentsInChildren<MonoBehaviour>(true))
            if (component is InkStone.Global.Contracts.Feedback.ISceneFeedbackReceiver receiver)
                receiver.BindFeedback(context.Feedback);
    }

    private static void ExecutePhase(SceneId sceneId, SceneNavigationPhase phase, Action action)
    {
        try
        {
            action();
        }
        catch (SceneNavigationException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw new SceneNavigationException(sceneId, phase, exception);
        }
    }

    private static async Task<T> ExecutePhaseAsync<T>(
        SceneId sceneId,
        SceneNavigationPhase phase,
        Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (SceneNavigationException)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw new SceneNavigationException(sceneId, phase, exception);
        }
    }

    private async Task<Exception?> CleanupAsync(
        SceneId destination,
        CancellationTokenSource moduleCancellation,
        ISceneModule? module,
        ISceneModuleScope? scope,
        bool hasLoadedScene,
        Scene loadedScene)
    {
        List<Exception>? failures = null;

        TryCleanup(moduleCancellation.Cancel, ref failures);
        if (module != null)
        {
            TryCleanup(module.Dispose, ref failures);
        }

        if (scope != null)
        {
            TryCleanup(scope.Dispose, ref failures);
        }

        if (hasLoadedScene)
        {
            try
            {
                await _sceneLoader.UnloadAsync(loadedScene);
            }
            catch (Exception exception)
            {
                (failures ??= new List<Exception>()).Add(exception);
            }
        }

        if (failures == null)
        {
            return null;
        }

        var aggregate = new AggregateException(failures);
        _logger.Error(destination, "Scene module cleanup encountered one or more errors.", aggregate);
        return aggregate;
    }

    private static void TryCleanup(Action action, ref List<Exception>? failures)
    {
        try
        {
            action();
        }
        catch (Exception exception)
        {
            (failures ??= new List<Exception>()).Add(exception);
        }
    }
}
}
