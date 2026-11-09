using System;

namespace InkStone.Global.Contracts.Navigation
{

/// <summary>
/// Minimal logging capability intentionally exposed to scene modules.
/// </summary>
public interface ISceneModuleLogger
{
    void Info(SceneId sceneId, string message);

    void Error(SceneId sceneId, string message, Exception exception);
}
}