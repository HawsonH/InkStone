using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;

namespace InkStone.Global.Tests.Fakes
{

/// <summary>
/// Test-only navigator for GameSystem Edit Mode tests. Configure expected calls in order and
/// supply strongly typed results without loading Unity scenes.
/// </summary>
public sealed class FakeSceneNavigator : ISceneNavigator
{
    private readonly Queue<ExpectedNavigation> _expectedNavigations = new();

    public IReadOnlyList<NavigationCall> Calls => _calls;

    private readonly List<NavigationCall> _calls = new();

    public void Enqueue<TRequest, TResult>(SceneId destination, TRequest expectedRequest, TResult result)
        where TRequest : SceneRequest
        where TResult : SceneResult
    {
        _expectedNavigations.Enqueue(new ExpectedNavigation(
            destination,
            typeof(TRequest),
            typeof(TResult),
            expectedRequest,
            Task.FromResult<SceneResult>(result)));
    }

    public Task<TResult> NavigateAsync<TRequest, TResult>(
        SceneId destination,
        TRequest request,
        CancellationToken cancellationToken = default)
        where TRequest : SceneRequest
        where TResult : SceneResult
    {
        if (_expectedNavigations.Count == 0)
        {
            throw new InvalidOperationException($"Unexpected navigation to '{destination}'.");
        }

        var expected = _expectedNavigations.Dequeue();
        if (expected.Destination != destination ||
            expected.RequestType != typeof(TRequest) ||
            expected.ResultType != typeof(TResult) ||
            !Equals(expected.Request, request))
        {
            throw new InvalidOperationException(
                $"Navigation did not match the queued expectation for '{expected.Destination}'.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        _calls.Add(new NavigationCall(destination, request));
        return ConvertResult<TResult>(expected.Result);
    }

    public void VerifyComplete()
    {
        if (_expectedNavigations.Count != 0)
        {
            throw new InvalidOperationException($"{_expectedNavigations.Count} expected navigations were not performed.");
        }
    }

    private static async Task<TResult> ConvertResult<TResult>(Task<SceneResult> result)
        where TResult : SceneResult
    {
        return (TResult)await result;
    }

    private sealed class ExpectedNavigation
    {
        public ExpectedNavigation(
            SceneId destination,
            Type requestType,
            Type resultType,
            SceneRequest request,
            Task<SceneResult> result)
        {
            Destination = destination;
            RequestType = requestType;
            ResultType = resultType;
            Request = request;
            Result = result;
        }

        public SceneId Destination { get; }

        public Type RequestType { get; }

        public Type ResultType { get; }

        public SceneRequest Request { get; }

        public Task<SceneResult> Result { get; }
    }

    public sealed class NavigationCall
    {
        public NavigationCall(SceneId destination, SceneRequest request)
        {
            Destination = destination;
            Request = request;
        }

        public SceneId Destination { get; }

        public SceneRequest Request { get; }
    }
}
}