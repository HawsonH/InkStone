using System.Threading;
using System.Threading.Tasks;

namespace InkStone.Global.Contracts.Navigation
{

/// <summary>
/// Loads one registered scene module, waits for its result, and then unloads it.
/// This abstraction never selects the next gameplay step.
/// </summary>
public interface ISceneNavigator
{
    Task<TResult> NavigateAsync<TRequest, TResult>(
        SceneId destination,
        TRequest request,
        CancellationToken cancellationToken = default)
        where TRequest : SceneRequest
        where TResult : SceneResult;
}
}