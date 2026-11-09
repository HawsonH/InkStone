using System;
using System.Threading.Tasks;

namespace InkStone.Global.Contracts.Navigation
{

/// <summary>
/// Non-generic lifecycle contract implemented by the single root of an additive scene module.
/// </summary>
public interface ISceneModule : IDisposable
{
    SceneId Id { get; }

    void Initialize(SceneModuleContext context);

    void Start();
}

/// <summary>
/// Strongly typed lifecycle contract implemented by the single root of an additive scene module.
/// </summary>
public interface ISceneModule<TRequest, TResult> : ISceneModule
    where TRequest : SceneRequest
    where TResult : SceneResult
{
    void Initialize(SceneModuleContext context, TRequest request);

    Task<TResult> Completion { get; }
}
}