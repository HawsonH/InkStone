using UnityEngine;

namespace InkStone.SceneModules.Quarry
{
    /// <summary>
    /// Keeps the quarry backdrop and its authored mining stone in one world-space composition.
    /// Only this root is fitted to the real device viewport; the stone remains free to animate locally.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class QuarryFullscreenComposition : MonoBehaviour
    {
        [SerializeField] Camera presentationCamera;
        [SerializeField] SpriteRenderer backgroundRenderer;
        [SerializeField] Transform stone;
        [SerializeField, Min(1f)] float coverOverscan = 1.03f;

        Vector2 _authoredStoneLocalSize;
        bool _hasAuthoredStoneLocalSize;
        int _lastScreenWidth = -1;
        int _lastScreenHeight = -1;
        float _lastCameraOrthoSize = -1f;
        float _lastCameraAspect = -1f;
        Rect _lastCameraRect;
        Sprite _lastBackgroundSprite;

        public bool IsConfigured => presentationCamera != null && backgroundRenderer != null && stone != null;

        public void Configure(Camera camera, SpriteRenderer background, Transform miningStone)
        {
            if (camera != null)
                presentationCamera = camera;
            if (background != null)
                backgroundRenderer = background;
            if (miningStone != null)
                stone = miningStone;

            CaptureAuthoredStoneLocalSize();
        }

        public void NormalizeStoneSprite(Sprite sprite)
        {
            if (stone == null || sprite == null)
                return;

            CaptureAuthoredStoneLocalSize();
            var sourceSize = GetVisibleSpriteSize(sprite);
            if (!_hasAuthoredStoneLocalSize || sourceSize.x <= 0f || sourceSize.y <= 0f)
                return;

            stone.localScale = new Vector3(
                _authoredStoneLocalSize.x / sourceSize.x,
                _authoredStoneLocalSize.y / sourceSize.y,
                stone.localScale.z);
        }

        public void Refresh(bool force = false)
        {
            if (!IsConfigured || !presentationCamera.orthographic || backgroundRenderer.sprite == null)
                return;

            if (!force && !LayoutInputsChanged())
                return;

            var spriteSize = GetLocalSpriteSize(backgroundRenderer);
            if (spriteSize.x <= 0f || spriteSize.y <= 0f)
                return;

            var viewportSize = GetViewportWorldSize(presentationCamera, transform.position.z);
            var scale = CalculateCoverScale(spriteSize, viewportSize, coverOverscan);
            transform.localScale = new Vector3(scale, scale, 1f);

            // Sprite pivots are not guaranteed to be centred. Align the actual background bounds,
            // rather than the root origin, so Cover remains correct for every location asset.
            var viewportCenter = GetViewportWorldCenter(presentationCamera, transform.position.z);
            transform.position += viewportCenter - backgroundRenderer.bounds.center;
            CacheLayoutInputs();
        }

        public static float CalculateCoverScale(Vector2 backgroundSize, Vector2 viewportSize, float overscan = 1f)
        {
            if (backgroundSize.x <= 0f || backgroundSize.y <= 0f ||
                viewportSize.x <= 0f || viewportSize.y <= 0f)
                return 1f;

            return Mathf.Max(viewportSize.x / backgroundSize.x, viewportSize.y / backgroundSize.y) *
                   Mathf.Max(1f, overscan);
        }

        void LateUpdate()
        {
            if (Application.isPlaying)
                Refresh();
        }

        void CaptureAuthoredStoneLocalSize()
        {
            if (_hasAuthoredStoneLocalSize || stone == null)
                return;

            var renderer = stone.GetComponent<SpriteRenderer>();
            if (renderer == null || renderer.sprite == null)
                return;

            var sourceSize = GetVisibleSpriteSize(renderer.sprite);
            if (sourceSize.x <= 0f || sourceSize.y <= 0f)
                return;

            _authoredStoneLocalSize = new Vector2(
                sourceSize.x * Mathf.Abs(stone.localScale.x),
                sourceSize.y * Mathf.Abs(stone.localScale.y));
            _hasAuthoredStoneLocalSize = true;
        }

        bool LayoutInputsChanged()
        {
            return _lastScreenWidth != Screen.width ||
                   _lastScreenHeight != Screen.height ||
                   !Mathf.Approximately(_lastCameraOrthoSize, presentationCamera.orthographicSize) ||
                   !Mathf.Approximately(_lastCameraAspect, presentationCamera.aspect) ||
                   _lastCameraRect != presentationCamera.rect ||
                   _lastBackgroundSprite != backgroundRenderer.sprite;
        }

        void CacheLayoutInputs()
        {
            _lastScreenWidth = Screen.width;
            _lastScreenHeight = Screen.height;
            _lastCameraOrthoSize = presentationCamera.orthographicSize;
            _lastCameraAspect = presentationCamera.aspect;
            _lastCameraRect = presentationCamera.rect;
            _lastBackgroundSprite = backgroundRenderer.sprite;
        }

        static Vector2 GetLocalSpriteSize(SpriteRenderer renderer)
        {
            var size = renderer.sprite.bounds.size;
            return new Vector2(
                size.x * Mathf.Abs(renderer.transform.localScale.x),
                size.y * Mathf.Abs(renderer.transform.localScale.y));
        }

        static Vector2 GetVisibleSpriteSize(Sprite sprite)
        {
            if (sprite == null)
                return Vector2.zero;

            var fallback = sprite.bounds.size;
            var texture = sprite.texture;
            if (texture == null || !texture.isReadable)
                return fallback;

            try
            {
                var rect = sprite.textureRect;
                var pixels = texture.GetPixels(
                    Mathf.RoundToInt(rect.x),
                    Mathf.RoundToInt(rect.y),
                    Mathf.RoundToInt(rect.width),
                    Mathf.RoundToInt(rect.height));
                var minX = pixels.Length;
                var minY = pixels.Length;
                var maxX = -1;
                var maxY = -1;
                var width = Mathf.RoundToInt(rect.width);

                for (var index = 0; index < pixels.Length; index++)
                {
                    if (pixels[index].a <= .01f)
                        continue;

                    var x = index % width;
                    var y = index / width;
                    minX = Mathf.Min(minX, x);
                    minY = Mathf.Min(minY, y);
                    maxX = Mathf.Max(maxX, x);
                    maxY = Mathf.Max(maxY, y);
                }

                if (maxX < minX || maxY < minY || sprite.pixelsPerUnit <= 0f)
                    return fallback;

                return new Vector2(
                    (maxX - minX + 1f) / sprite.pixelsPerUnit,
                    (maxY - minY + 1f) / sprite.pixelsPerUnit);
            }
            catch (UnityException)
            {
                // Some platform-imported textures are deliberately non-readable at runtime.
                return fallback;
            }
        }

        static Vector2 GetViewportWorldSize(Camera camera, float planeZ)
        {
            var distance = Mathf.Abs(planeZ - camera.transform.position.z);
            distance = Mathf.Max(camera.nearClipPlane, distance);
            var minimum = camera.ViewportToWorldPoint(new Vector3(0f, 0f, distance));
            var maximum = camera.ViewportToWorldPoint(new Vector3(1f, 1f, distance));
            return new Vector2(Mathf.Abs(maximum.x - minimum.x), Mathf.Abs(maximum.y - minimum.y));
        }

        static Vector3 GetViewportWorldCenter(Camera camera, float planeZ)
        {
            var distance = Mathf.Abs(planeZ - camera.transform.position.z);
            distance = Mathf.Max(camera.nearClipPlane, distance);
            return camera.ViewportToWorldPoint(new Vector3(.5f, .5f, distance));
        }

#if UNITY_EDITOR
        void OnValidate() => coverOverscan = Mathf.Max(1f, coverOverscan);
#endif
    }
}
