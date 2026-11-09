using System;
using System.Threading;

namespace InkStone.Global.Contracts.Navigation
{

/// <summary>
/// Per-navigation lifetime owner created before a scene is loaded.
/// </summary>
public interface ISceneModuleScope : IDisposable
{
    SceneModuleContext CreateContext(SceneId sceneId, CancellationToken cancellationToken);
}

/// <summary>
/// Creates isolated per-module lifetimes. Implementations belong to composition/runtime code.
/// </summary>
public interface ISceneModuleScopeFactory
{
    ISceneModuleScope CreateScope();
}
}