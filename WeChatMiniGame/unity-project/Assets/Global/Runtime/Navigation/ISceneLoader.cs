using System.Threading.Tasks;
using UnityEngine.SceneManagement;

namespace InkStone.Global.Runtime.Navigation
{

/// <summary>
/// Loader adapter boundary. Replacing SceneManager with Addressables only changes this layer.
/// </summary>
public interface ISceneLoader
{
    Task<Scene> LoadAdditiveAsync(string sceneLocation);

    Task UnloadAsync(Scene scene);
}
}