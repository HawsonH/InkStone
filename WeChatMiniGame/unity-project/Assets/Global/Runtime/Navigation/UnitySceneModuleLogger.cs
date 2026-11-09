using System;
using InkStone.Global.Contracts.Navigation;
using UnityEngine;

namespace InkStone.Global.Runtime.Navigation
{

public sealed class UnitySceneModuleLogger : ISceneModuleLogger
{
    public void Info(SceneId sceneId, string message)
    {
        Debug.Log($"[Scene:{sceneId}] {message}");
    }

    public void Error(SceneId sceneId, string message, Exception exception)
    {
        Debug.LogError($"[Scene:{sceneId}] {message}\n{exception}");
    }
}
}