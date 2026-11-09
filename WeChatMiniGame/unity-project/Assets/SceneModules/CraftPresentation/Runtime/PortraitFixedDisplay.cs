using UnityEngine;

namespace InkStone.SceneModules.CraftPresentation
{
    /// <summary>
    /// Locks display to a fixed 9:16 portrait aspect (letterbox/pillarbox).
    /// Attach to Main Camera.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [DisallowMultipleComponent]
    public sealed class PortraitFixedDisplay : MonoBehaviour
    {
        const float TargetAspect = 9f / 16f;

        Camera _camera;

        void Awake()
        {
            _camera = GetComponent<Camera>();

            Screen.orientation = ScreenOrientation.Portrait;
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = false;
            Screen.autorotateToLandscapeRight = false;
        }

        void Start() => ApplyViewport();

#if UNITY_EDITOR
        void Update()
        {
            if (!Application.isPlaying)
                ApplyViewport();
        }
#endif

        void OnRectTransformDimensionsChange() => ApplyViewport();

        void ApplyViewport()
        {
            if (_camera == null)
                return;

            var windowAspect = (float)Screen.width / Screen.height;

            if (windowAspect > TargetAspect)
            {
                // Wider than 9:16 -> pillarbox (side bars)
                var scale = TargetAspect / windowAspect;
                _camera.rect = new Rect((1f - scale) * 0.5f, 0f, scale, 1f);
            }
            else
            {
                // Taller than 9:16 -> letterbox (top/bottom bars)
                var scale = windowAspect / TargetAspect;
                _camera.rect = new Rect(0f, (1f - scale) * 0.5f, 1f, scale);
            }
        }
    }
}
