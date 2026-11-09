using UnityEngine;

using InkStone.SceneModules.CraftPresentation;
namespace InkStone.SceneModules.Quarry
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class HideSpriteInPlayMode : MonoBehaviour
    {
        void Awake()
        {
            GetComponent<SpriteRenderer>().enabled = false;
        }
    }
}
