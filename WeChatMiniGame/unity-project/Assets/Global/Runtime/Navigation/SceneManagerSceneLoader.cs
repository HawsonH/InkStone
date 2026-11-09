using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace InkStone.Global.Runtime.Navigation
{

/// <summary>
/// SceneManager-based additive loader used until an alternative loader adapter is installed.
/// </summary>
public sealed class SceneManagerSceneLoader : ISceneLoader
{
    public async Task<Scene> LoadAdditiveAsync(string sceneLocation)
    {
        if (string.IsNullOrWhiteSpace(sceneLocation))
        {
            throw new ArgumentException("A scene location cannot be null, empty, or whitespace.", nameof(sceneLocation));
        }

        var operation = SceneManager.LoadSceneAsync(sceneLocation, LoadSceneMode.Additive);
        if (operation == null)
        {
            throw new InvalidOperationException($"Unity could not begin loading scene '{sceneLocation}'.");
        }

        await operation.AsTask();

        var scene = SceneManager.GetSceneByPath(sceneLocation);
        if (!scene.IsValid())
        {
            scene = SceneManager.GetSceneByName(System.IO.Path.GetFileNameWithoutExtension(sceneLocation));
        }

        if (!scene.IsValid() || !scene.isLoaded)
        {
            throw new InvalidOperationException($"Unity loaded '{sceneLocation}', but no loaded scene could be resolved.");
        }

        return scene;
    }

    public async Task UnloadAsync(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded)
        {
            return;
        }

        var operation = SceneManager.UnloadSceneAsync(scene);
        if (operation == null)
        {
            throw new InvalidOperationException($"Unity could not begin unloading scene '{scene.path}'.");
        }

        await operation.AsTask();
    }
}

internal static class AsyncOperationExtensions
{
    public static Task AsTask(this AsyncOperation operation)
    {
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        operation.completed += _ => completion.TrySetResult(true);
        return completion.Task;
    }
}
}