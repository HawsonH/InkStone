using System.Threading;
using System.Threading.Tasks;

namespace InkStone.GameSystems.GameFlow.Application
{

/// <summary>GameFlow 对存档与应用退出的最小平台边界。</summary>
public interface IGameFlowSessionLifecycle
{
    /// <summary>在权威业务状态成功变更后立即请求保存。</summary>
    Task<bool> SaveAfterMutationAsync(CancellationToken cancellationToken);

    /// <summary>结束当前应用会话。</summary>
    void Quit();
}

internal sealed class NoOpGameFlowSessionLifecycle : IGameFlowSessionLifecycle
{
    public Task<bool> SaveAfterMutationAsync(CancellationToken cancellationToken) =>
        Task.FromResult(true);

    public void Quit()
    {
    }
}
}
