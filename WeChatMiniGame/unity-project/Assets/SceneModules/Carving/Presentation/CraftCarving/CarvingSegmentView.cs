using UnityEngine;

using InkStone.SceneModules.CraftPresentation;
namespace InkStone.SceneModules.Carving
{
    public sealed class CarvingSegmentView : MonoBehaviour
    {
        [SerializeField] SpriteRenderer stoneRenderer;
        [SerializeField] SpriteRenderer[] segmentRenderers;
        [SerializeField] float stoneWorldWidth = 2.2f;

        void Awake()
        {
            AutoBind();
        }

        void AutoBind()
        {
            if (stoneRenderer == null)
            {
                var stone = transform.Find("Stone");
                if (stone != null)
                    stoneRenderer = stone.GetComponent<SpriteRenderer>();
            }

            if (segmentRenderers != null && segmentRenderers.Length > 0)
                return;

            var list = new System.Collections.Generic.List<SpriteRenderer>();
            for (var i = 0; i < 8; i++)
            {
                var child = transform.Find($"Seg{i}");
                if (child == null)
                    break;

                var renderer = child.GetComponent<SpriteRenderer>();
                if (renderer != null)
                    list.Add(renderer);
            }

            if (list.Count > 0)
                segmentRenderers = list.ToArray();
        }

        public Bounds StoneBounds
        {
            get
            {
                if (stoneRenderer != null && stoneRenderer.sprite != null)
                    return stoneRenderer.bounds;

                return new Bounds(transform.position, Vector3.one);
            }
        }

        public void ApplyStone(Sprite stone)
        {
            if (stoneRenderer == null)
                return;

            stoneRenderer.sprite = stone;
            stoneRenderer.enabled = stone != null;
            ScaleToWidth(stoneRenderer, stoneWorldWidth);
            HideSegments();
        }

        public void BindSegments(Sprite[] sprites)
        {
            if (segmentRenderers == null)
                return;

            for (var i = 0; i < segmentRenderers.Length; i++)
            {
                var renderer = segmentRenderers[i];
                if (renderer == null)
                    continue;

                var sprite = sprites != null && i < sprites.Length ? sprites[i] : null;
                renderer.sprite = sprite;
                renderer.enabled = false;
                renderer.sortingOrder = 4 + i;
                MatchStoneScale(renderer);
            }
        }

        public void RevealSegment(int index)
        {
            if (segmentRenderers == null || index < 0 || index >= segmentRenderers.Length)
                return;

            var renderer = segmentRenderers[index];
            if (renderer == null)
                return;

            renderer.enabled = renderer.sprite != null;
        }

        public void ShowCompleted(Sprite sprite)
        {
            HideSegments();
            ApplyStone(sprite);
        }

        public void HideSegments()
        {
            if (segmentRenderers == null)
                return;

            for (var i = 0; i < segmentRenderers.Length; i++)
            {
                if (segmentRenderers[i] != null)
                    segmentRenderers[i].enabled = false;
            }
        }

        public Vector3[] ToWorldPath(Vector2[] normalized)
        {
            if (normalized == null || normalized.Length == 0)
                return System.Array.Empty<Vector3>();

            var bounds = StoneBounds;
            var path = new Vector3[normalized.Length];
            for (var i = 0; i < normalized.Length; i++)
            {
                var u = normalized[i].x;
                var v = normalized[i].y;
                path[i] = new Vector3(
                    bounds.min.x + u * bounds.size.x,
                    bounds.min.y + v * bounds.size.y,
                    -0.02f);
            }

            return path;
        }

        void MatchStoneScale(SpriteRenderer renderer)
        {
            if (stoneRenderer == null)
                return;

            renderer.transform.position = stoneRenderer.transform.position;
            renderer.transform.localScale = stoneRenderer.transform.localScale;
        }

        static void ScaleToWidth(SpriteRenderer renderer, float worldWidth)
        {
            if (renderer == null || renderer.sprite == null)
                return;

            var spriteWidth = renderer.sprite.bounds.size.x;
            if (spriteWidth <= 0f)
                return;

            var scale = worldWidth / spriteWidth;
            renderer.transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
