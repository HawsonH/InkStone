using System.Collections.Generic;
using UnityEngine;

namespace InkStone.SceneModules.MaterialSelection
{
    internal static class SpriteVisibleBounds
    {
        private static readonly Dictionary<Sprite, Rect> Cache = new();

        public static Rect GetNormalized(Sprite sprite)
        {
            if (sprite == null) return new Rect(0f, 0f, 1f, 1f);
            if (Cache.TryGetValue(sprite, out var cached)) return cached;

            var fallback = new Rect(0f, 0f, 1f, 1f);
            var texture = sprite.texture;
            if (texture == null || !texture.isReadable)
            {
                Cache[sprite] = fallback;
                return fallback;
            }

            try
            {
                var textureRect = sprite.textureRect;
                var width = Mathf.RoundToInt(textureRect.width);
                var height = Mathf.RoundToInt(textureRect.height);
                var pixels = texture.GetPixels(
                    Mathf.RoundToInt(textureRect.x),
                    Mathf.RoundToInt(textureRect.y),
                    width,
                    height);
                var minX = width;
                var minY = height;
                var maxX = -1;
                var maxY = -1;
                for (var pixelIndex = 0; pixelIndex < pixels.Length; pixelIndex++)
                {
                    if (pixels[pixelIndex].a <= .01f) continue;
                    var x = pixelIndex % width;
                    var y = pixelIndex / width;
                    minX = Mathf.Min(minX, x);
                    minY = Mathf.Min(minY, y);
                    maxX = Mathf.Max(maxX, x);
                    maxY = Mathf.Max(maxY, y);
                }

                if (maxX < minX || maxY < minY)
                {
                    Cache[sprite] = fallback;
                    return fallback;
                }

                cached = Rect.MinMaxRect(
                    minX / (float)width,
                    minY / (float)height,
                    (maxX + 1f) / width,
                    (maxY + 1f) / height);
                Cache[sprite] = cached;
                return cached;
            }
            catch (UnityException)
            {
                Cache[sprite] = fallback;
                return fallback;
            }
        }
    }
}
