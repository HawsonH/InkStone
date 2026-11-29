using System.Collections.Generic;
using UnityEngine;

namespace InkStone.SceneModules.CraftPresentation
{
    [RequireComponent(typeof(PolygonCollider2D))]
    public sealed class StoneInteractionSurface : MonoBehaviour
    {
        [SerializeField] SpriteRenderer stoneRenderer;
        PolygonCollider2D _collider;

        public SpriteRenderer Renderer => stoneRenderer;
        public Bounds Bounds => stoneRenderer != null ? stoneRenderer.bounds : new Bounds(transform.position, Vector3.one);

        void Awake()
        {
            _collider = GetComponent<PolygonCollider2D>();
            if (stoneRenderer == null)
                stoneRenderer = GetComponent<SpriteRenderer>();
        }

        public void Configure(SpriteRenderer renderer)
        {
            stoneRenderer = renderer;
            _collider = GetComponent<PolygonCollider2D>();
        }

        public void SetSprite(Sprite sprite)
        {
            if (stoneRenderer == null)
                return;
            stoneRenderer.sprite = sprite;
            stoneRenderer.enabled = sprite != null;
            RebuildCollider();
        }

        /// <summary>状态图播放器已经切换 Renderer 后，仅同步交互轮廓，不再二次改写 Sprite 或颜色。</summary>
        public void RefreshCollider()
        {
            RebuildCollider();
        }

        public bool ContainsWorldPoint(Vector2 worldPoint)
        {
            if (_collider == null || !_collider.enabled)
                return Bounds.Contains(worldPoint);
            return _collider.OverlapPoint(worldPoint);
        }

        public bool TryWorldToNormalized(Vector2 worldPoint, out Vector2 normalized)
        {
            normalized = default;
            if (!ContainsWorldPoint(worldPoint))
                return false;
            var bounds = Bounds;
            if (bounds.size.x <= 0.001f || bounds.size.y <= 0.001f)
                return false;
            normalized = new Vector2(
                Mathf.Clamp01((worldPoint.x - bounds.min.x) / bounds.size.x),
                Mathf.Clamp01((worldPoint.y - bounds.min.y) / bounds.size.y));
            return true;
        }

        public Vector3 NormalizedToWorld(Vector2 normalized, float z = 0f)
        {
            var bounds = Bounds;
            return new Vector3(
                bounds.min.x + Mathf.Clamp01(normalized.x) * bounds.size.x,
                bounds.min.y + Mathf.Clamp01(normalized.y) * bounds.size.y,
                z);
        }

        public bool TryRandomPoint(float edgePaddingNormalized, Vector2 previous, float minDistanceNormalized, out Vector2 point)
        {
            for (var i = 0; i < 32; i++)
            {
                var candidate = new Vector2(
                    Random.Range(edgePaddingNormalized, 1f - edgePaddingNormalized),
                    Random.Range(edgePaddingNormalized, 1f - edgePaddingNormalized));
                if (Vector2.Distance(candidate, previous) < minDistanceNormalized)
                    continue;
                if (ContainsWorldPoint(NormalizedToWorld(candidate)))
                {
                    point = candidate;
                    return true;
                }
            }

            var center = new Vector2(0.5f, 0.5f);
            point = center;
            return true;
        }

        void RebuildCollider()
        {
            if (_collider == null)
                _collider = GetComponent<PolygonCollider2D>();
            if (_collider == null)
                return;
            if (stoneRenderer == null || stoneRenderer.sprite == null)
            {
                _collider.enabled = false;
                return;
            }

            var sprite = stoneRenderer.sprite;
            var paths = new List<Vector2[]>();
            var physicsShapeCount = sprite.GetPhysicsShapeCount();
            for (var i = 0; i < physicsShapeCount; i++)
            {
                var path = new List<Vector2>();
                sprite.GetPhysicsShape(i, path);
                if (path.Count >= 3)
                    paths.Add(path.ToArray());
            }

            if (paths.Count == 0)
            {
                var extents = sprite.bounds.extents;
                paths.Add(new[]
                {
                    new Vector2(-extents.x, -extents.y), new Vector2(-extents.x, extents.y),
                    new Vector2(extents.x, extents.y), new Vector2(extents.x, -extents.y)
                });
            }

            _collider.pathCount = paths.Count;
            for (var i = 0; i < paths.Count; i++)
                _collider.SetPath(i, paths[i]);
            _collider.enabled = true;
        }
    }
}
