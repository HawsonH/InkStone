using UnityEngine;

using InkStone.SceneModules.CraftPresentation;
namespace InkStone.SceneModules.Design
{
    /// <summary>设计卡：外层纸张与内层纹样的布局视图，不处理输入手势。</summary>
    [ExecuteAlways]
    public sealed class DesignDrawingSheet : MonoBehaviour
    {
        [SerializeField] SpriteRenderer paperRenderer;
        [SerializeField] SpriteRenderer patternRenderer;
        [SerializeField, Range(0.1f, 1f)] float patternFitRatio = 0.9f;
        [SerializeField, Min(0.1f)] float paperWorldWidth = 4.5f;

        public SpriteRenderer PaperRenderer => paperRenderer;
        public SpriteRenderer PatternRenderer => patternRenderer;
        public float PaperWorldWidth => paperWorldWidth;
        public float PatternFitRatio
        {
            get => patternFitRatio;
            set
            {
                patternFitRatio = Mathf.Clamp(value, 0.1f, 1f);
                RefreshLayout();
            }
        }

        void OnEnable()
        {
            AutoBind();
            RefreshLayout();
        }

        void Awake()
        {
            AutoBind();
            RefreshLayout();
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            AutoBind();
            RefreshLayout();
        }
#endif

        public void AutoBind()
        {
            if (paperRenderer == null)
            {
                var paper = transform.Find("Paper");
                if (paper != null)
                    paperRenderer = paper.GetComponent<SpriteRenderer>();
            }

            if (patternRenderer == null && paperRenderer != null)
            {
                var pattern = paperRenderer.transform.Find("Pattern");
                if (pattern != null)
                    patternRenderer = pattern.GetComponent<SpriteRenderer>();
            }
        }

        public void SetPaperSprite(Sprite sprite)
        {
            AutoBind();
            if (paperRenderer == null)
                return;

            paperRenderer.sprite = sprite;
            paperRenderer.enabled = sprite != null;
            HandmakeSpriteUtil.EnsureUnlit(paperRenderer);
            RefreshLayout();
        }

        public void SetPatternSprite(Sprite sprite)
        {
            AutoBind();
            if (patternRenderer == null)
                return;

            patternRenderer.sprite = sprite;
            patternRenderer.enabled = sprite != null;
            HandmakeSpriteUtil.EnsureUnlit(patternRenderer);
            patternRenderer.color = Color.white;
            RefreshLayout();
        }

        public void SetSprites(Sprite paper, Sprite pattern)
        {
            if (paper != null)
                SetPaperSprite(paper);
            SetPatternSprite(pattern);
        }

        public void SetPaperWorldWidth(float width)
        {
            paperWorldWidth = Mathf.Max(0.1f, width);
            RefreshLayout();
        }

        public void SetSortingOrder(int paperOrder)
        {
            AutoBind();
            if (paperRenderer != null)
                paperRenderer.sortingOrder = paperOrder;
            if (patternRenderer != null)
                patternRenderer.sortingOrder = paperOrder + 1;
        }

        /// <summary>统一调整纸张和纹样透明度，保留各自原有色调。</summary>
        public void SetOpacity(float opacity)
        {
            AutoBind();
            ApplyOpacity(paperRenderer, opacity);
            ApplyOpacity(patternRenderer, opacity);
        }

        static void ApplyOpacity(SpriteRenderer renderer, float opacity)
        {
            if (renderer == null)
                return;

            var color = renderer.color;
            color.a = Mathf.Clamp01(opacity);
            renderer.color = color;
        }

        public void ApplyCardVisual(Sprite paper, Sprite pattern, float width, int paperOrder)
        {
            SetPaperWorldWidth(width);
            SetSprites(paper, pattern);
            SetSortingOrder(paperOrder);
        }

        /// <summary>
        /// Presents a design as the original inkstone artwork only. Paper remains in the prefab for
        /// backwards-compatible serialization, but is deliberately disabled for the orbit selector.
        /// </summary>
        public void ApplyInkstoneVisual(Sprite inkstone, float targetVisibleWidth, float targetVisibleHeight, int sortingOrder)
        {
            AutoBind();
            if (paperRenderer != null)
            {
                paperRenderer.enabled = false;
                paperRenderer.transform.localPosition = Vector3.zero;
                paperRenderer.transform.localRotation = Quaternion.identity;
                paperRenderer.transform.localScale = Vector3.one;
            }

            if (patternRenderer == null)
                return;

            patternRenderer.sprite = inkstone;
            patternRenderer.enabled = inkstone != null;
            HandmakeSpriteUtil.EnsureUnlit(patternRenderer);
            patternRenderer.color = Color.white;
            patternRenderer.sortingOrder = sortingOrder;
            patternRenderer.transform.localRotation = Quaternion.identity;
            if (inkstone == null)
                return;

            var visibleBounds = ResolveVisibleBounds(inkstone);
            var visibleWidth = Mathf.Max(0.0001f, visibleBounds.size.x);
            var visibleHeight = Mathf.Max(0.0001f, visibleBounds.size.y);
            var scale = Mathf.Min(targetVisibleWidth / visibleWidth, targetVisibleHeight / visibleHeight);
            patternRenderer.transform.localScale = Vector3.one * scale;
            patternRenderer.transform.localPosition = -(Vector3)visibleBounds.center * scale;
        }

        public void SetRearBlur(bool enabled, float blurSize)
        {
            AutoBind();
            if (paperRenderer != null)
                HandmakeSpriteUtil.EnsureUnlit(paperRenderer);
            if (patternRenderer != null)
                HandmakeSpriteUtil.EnsureUnlit(patternRenderer);
        }

        /// <summary>Resets old prefab material instances so catalog art never inherits an error shader.</summary>
        public void NormalizePresentation()
        {
            AutoBind();
            if (paperRenderer != null)
            {
                HandmakeSpriteUtil.EnsureUnlit(paperRenderer);
                paperRenderer.color = Color.white;
            }

            if (patternRenderer != null)
            {
                HandmakeSpriteUtil.EnsureUnlit(patternRenderer);
                patternRenderer.color = Color.white;
            }
        }

        /// <summary>外层纸在世界空间中的最短边长度。</summary>
        public float GetPaperNarrowWorldSize()
        {
            AutoBind();
            if (paperRenderer == null || paperRenderer.sprite == null)
                return 0f;

            var size = paperRenderer.sprite.bounds.size;
            var scale = paperRenderer.transform.lossyScale;
            return Mathf.Min(size.x * Mathf.Abs(scale.x), size.y * Mathf.Abs(scale.y));
        }

        public void RefreshLayout()
        {
            AutoBind();
            if (paperRenderer == null)
                return;

            paperRenderer.transform.localPosition = Vector3.zero;
            paperRenderer.transform.localRotation = Quaternion.identity;

            if (paperRenderer.sprite != null)
            {
                var spriteWidth = paperRenderer.sprite.bounds.size.x;
                if (spriteWidth > 0f)
                    paperRenderer.transform.localScale = Vector3.one * (paperWorldWidth / spriteWidth);
            }

            if (patternRenderer == null || patternRenderer.sprite == null)
                return;

            patternRenderer.transform.localPosition = Vector3.zero;
            patternRenderer.transform.localRotation = Quaternion.identity;

            var paperSize = paperRenderer.sprite != null ? paperRenderer.sprite.bounds.size : Vector3.one;
            var paperScale = paperRenderer.transform.localScale.x;
            var outerNarrow = Mathf.Min(paperSize.x, paperSize.y) * paperScale;
            var patternSize = patternRenderer.sprite.bounds.size;
            var patternLong = Mathf.Max(patternSize.x, patternSize.y);
            if (patternLong <= 0f || outerNarrow <= 0f)
                return;

            patternRenderer.transform.localScale = Vector3.one * (outerNarrow * patternFitRatio / patternLong);
        }

        static Bounds ResolveVisibleBounds(Sprite sprite)
        {
            var shapeCount = sprite.GetPhysicsShapeCount();
            if (shapeCount <= 0)
                return ResolveAlphaBounds(sprite);

            var points = new System.Collections.Generic.List<Vector2>();
            var initialized = false;
            var min = Vector2.zero;
            var max = Vector2.zero;
            for (var shape = 0; shape < shapeCount; shape++)
            {
                points.Clear();
                sprite.GetPhysicsShape(shape, points);
                for (var pointIndex = 0; pointIndex < points.Count; pointIndex++)
                {
                    var point = points[pointIndex];
                    if (!initialized)
                    {
                        min = max = point;
                        initialized = true;
                    }
                    else
                    {
                        min = Vector2.Min(min, point);
                        max = Vector2.Max(max, point);
                    }
                }
            }

            return initialized
                ? new Bounds((min + max) * 0.5f, max - min)
                : ResolveAlphaBounds(sprite);
        }

        static Bounds ResolveAlphaBounds(Sprite sprite)
        {
            var texture = sprite.texture;
            if (texture == null || !texture.isReadable)
                return sprite.bounds;

            var rect = sprite.textureRect;
            var x = Mathf.RoundToInt(rect.x);
            var y = Mathf.RoundToInt(rect.y);
            var width = Mathf.RoundToInt(rect.width);
            var height = Mathf.RoundToInt(rect.height);
            if (width <= 0 || height <= 0)
                return sprite.bounds;

            var pixels = texture.GetPixels(x, y, width, height);
            var found = false;
            var minX = width;
            var minY = height;
            var maxX = 0;
            var maxY = 0;
            for (var index = 0; index < pixels.Length; index++)
            {
                if (pixels[index].a <= 0.01f)
                    continue;

                var pixelX = index % width;
                var pixelY = index / width;
                minX = Mathf.Min(minX, pixelX);
                minY = Mathf.Min(minY, pixelY);
                maxX = Mathf.Max(maxX, pixelX);
                maxY = Mathf.Max(maxY, pixelY);
                found = true;
            }

            if (!found)
                return sprite.bounds;

            var pixelsPerUnit = Mathf.Max(0.0001f, sprite.pixelsPerUnit);
            var pivot = sprite.pivot;
            var min = new Vector2((minX - pivot.x) / pixelsPerUnit, (minY - pivot.y) / pixelsPerUnit);
            var max = new Vector2((maxX + 1 - pivot.x) / pixelsPerUnit, (maxY + 1 - pivot.y) / pixelsPerUnit);
            return new Bounds((min + max) * 0.5f, max - min);
        }
    }
}
