using UnityEngine;

namespace InkStone.SceneModules.Quarry
{
    /// <summary>
    /// Quarry uses the device's full portrait viewport instead of the shared fixed 9:16 framing.
    /// This component is intentionally Quarry-local so the other craft scenes retain their authored display policy.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [DisallowMultipleComponent]
    public sealed class QuarryFullscreenPortraitDisplay : MonoBehaviour
    {
        Camera _camera;

        void Awake()
        {
            _camera = GetComponent<Camera>();
            Apply();
        }

        void OnEnable() => Apply();

        void LateUpdate()
        {
            if (_camera == null)
                _camera = GetComponent<Camera>();

            if (_camera != null && _camera.rect != new Rect(0f, 0f, 1f, 1f))
                _camera.rect = new Rect(0f, 0f, 1f, 1f);
        }

        void Apply()
        {
            Screen.orientation = ScreenOrientation.Portrait;
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = false;
            Screen.autorotateToLandscapeRight = false;

            if (_camera != null)
                _camera.rect = new Rect(0f, 0f, 1f, 1f);
        }
    }
}
