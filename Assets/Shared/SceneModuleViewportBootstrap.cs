using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace InkStone.Shared
{
    /// <summary>
    /// Configures UI-only main scenes as soon as Unity loads them, including direct Play Mode entry.
    /// </summary>
    public static class SceneModuleViewportBootstrap
    {
        private static readonly IReadOnlyDictionary<string, string[]> StaticBackgroundNames =
            new Dictionary<string, string[]>(StringComparer.Ordinal)
            {
                ["Home"] = new[] { "Background" },
                ["Map"] = new[] { "MapPaper" },
                ["MaterialSelection"] = new[] { "Background" },
                ["Warehouse"] = new[] { "WarehouseBackground" },
                ["Order"] = new[] { "Background" },
                ["Polishing"] = new[] { "Background" },
                ["Waxing"] = new[] { "Background" },
                ["Settlement"] = new[] { "Background" },
                ["Shop"] = Array.Empty<string>()
            };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            SceneManager.sceneLoaded -= ConfigureLoadedScene;
            SceneManager.sceneLoaded += ConfigureLoadedScene;

            for (var index = 0; index < SceneManager.sceneCount; index++)
            {
                ConfigureLoadedScene(SceneManager.GetSceneAt(index), LoadSceneMode.Single);
            }
        }

        private static void ConfigureLoadedScene(Scene scene, LoadSceneMode _)
        {
            if (!StaticBackgroundNames.TryGetValue(scene.name, out var backgroundNames))
            {
                return;
            }

            SceneModuleViewport.EnsureCamera(scene);
            if (backgroundNames.Length > 0)
            {
                SceneModuleViewport.EnsureCover(scene, backgroundNames);
            }
        }
    }
}
