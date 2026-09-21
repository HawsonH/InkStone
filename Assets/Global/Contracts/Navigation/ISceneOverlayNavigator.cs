using System.Threading;
using System.Threading.Tasks;

namespace InkStone.Global.Contracts.Navigation
{
/// <summary>
/// Loads a modal scene module over the active scene without ending that scene's navigation lifetime.
/// </summary>
public interface ISceneOverlayNavigator
{
    Task<TResult> NavigateOverlayAsync<TRequest, TResult>(
        SceneId destination,
        TRequest request,
        CancellationToken cancellationToken = default)
        where TRequest : SceneRequest
        where TResult : SceneResult;
}
}
