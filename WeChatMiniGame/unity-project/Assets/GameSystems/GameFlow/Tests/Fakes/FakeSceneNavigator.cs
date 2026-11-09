using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;

namespace InkStone.GameSystems.GameFlow.Tests.Fakes
{

internal sealed class FakeSceneNavigator : ISceneNavigator
{
    private readonly Queue<Expectation> _expectations = new Queue<Expectation>();

    public SceneRequest LastRequest { get; private set; }

    public void Enqueue<TRequest, TResult>(SceneId destination, TResult result)
        where TRequest : SceneRequest
        where TResult : SceneResult
    {
        _expectations.Enqueue(new Expectation(destination, typeof(TRequest), result));
    }

    public Task<TResult> NavigateAsync<TRequest, TResult>(
        SceneId destination,
        TRequest request,
        CancellationToken cancellationToken = default)
        where TRequest : SceneRequest
        where TResult : SceneResult
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_expectations.Count == 0) throw new InvalidOperationException("发生了未预期的导航。");
        var expected = _expectations.Dequeue();
        if (expected.Destination != destination || expected.RequestType != typeof(TRequest))
        {
            throw new InvalidOperationException("导航目的地或请求类型与预期不符。");
        }

        LastRequest = request;
        return Task.FromResult((TResult)expected.Result);
    }

    private sealed class Expectation
    {
        public Expectation(SceneId destination, Type requestType, SceneResult result)
        {
            Destination = destination;
            RequestType = requestType;
            Result = result;
        }

        public SceneId Destination { get; }
        public Type RequestType { get; }
        public SceneResult Result { get; }
    }
}
}