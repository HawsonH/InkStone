using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.Shared.UI
{
    /// <summary>Fits the imported sprite outline into a fixed item slot without changing its aspect.</summary>
    [RequireComponent(typeof(Image))]
    public sealed class VisibleSpriteImage : MonoBehaviour
    {
        [SerializeField] private float padding = 24;
        private static readonly Dictionary<Sprite, Bounds> VisibleBoundsCache = new();
        private Sprite lastSprite;
        private Vector2 lastSize;
        private void LateUpdate()
        {
            var image = GetComponent<Image>();
            var frame = transform.parent as RectTransform;
            if (frame == null || image.sprite == null) return;
            if (lastSprite == image.sprite && lastSize == frame.rect.size) return;
            lastSprite = image.sprite; lastSize = frame.rect.size;
            var bounds = GetVisibleBounds(image.sprite);
            var scale = Mathf.Min((lastSize.x - padding * 2) / Mathf.Max(.001f, bounds.size.x),
                (lastSize.y - padding * 2) / Mathf.Max(.001f, bounds.size.y));
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = image.sprite.rect.size / image.sprite.pixelsPerUnit * scale;
            rect.anchoredPosition = -(Vector2)(bounds.center - image.sprite.bounds.center) * scale;
            image.preserveAspect = true;
        }

        private static Bounds GetVisibleBounds(Sprite sprite)
        {
            if (VisibleBoundsCache.TryGetValue(sprite, out var cached)) return cached;

            var points = new List<Vector2>();
            var hasBounds = false;
            var bounds = new Bounds();
            for (var index = 0; index < sprite.GetPhysicsShapeCount(); index++)
            {
                sprite.GetPhysicsShape(index, points);
                foreach (var point in points)
                {
                    if (!hasBounds) { bounds = new Bounds(point, Vector3.zero); hasBounds = true; }
                    else bounds.Encapsulate(point);
                }
            }

            if (!hasBounds) bounds = GetAlphaBounds(sprite);
            VisibleBoundsCache[sprite] = bounds.size.x > 0f && bounds.size.y > 0f ? bounds : sprite.bounds;
            return VisibleBoundsCache[sprite];
        }

        private static Bounds GetAlphaBounds(Sprite sprite)
        {
            var texture = sprite.texture;
            if (texture == null || !texture.isReadable) return sprite.bounds;

            try
            {
                var textureRect = sprite.textureRect;
                var width = Mathf.RoundToInt(textureRect.width);
                var height = Mathf.RoundToInt(textureRect.height);
                var pixels = texture.GetPixels(Mathf.RoundToInt(textureRect.x), Mathf.RoundToInt(textureRect.y), width, height);
                var min = new Vector2(width, height);
                var max = new Vector2(-1f, -1f);
                for (var index = 0; index < pixels.Length; index++)
                {
                    if (pixels[index].a <= .01f) continue;
                    var point = new Vector2(index % width, index / width);
                    min = Vector2.Min(min, point);
                    max = Vector2.Max(max, point);
                }

                if (max.x < min.x || max.y < min.y) return sprite.bounds;
                var normalizedMin = min / new Vector2(width, height);
                var normalizedMax = (max + Vector2.one) / new Vector2(width, height);
                var size = Vector2.Scale(sprite.bounds.size, normalizedMax - normalizedMin);
                var center = sprite.bounds.min + new Vector3(
                    sprite.bounds.size.x * (normalizedMin.x + normalizedMax.x) * .5f,
                    sprite.bounds.size.y * (normalizedMin.y + normalizedMax.y) * .5f,
                    0f);
                return new Bounds(center, size);
            }
            catch (UnityException)
            {
                return sprite.bounds;
            }
        }
    }
}
