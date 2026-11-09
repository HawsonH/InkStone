using UnityEngine;

namespace InkStone.SceneModules.CraftPresentation
{
    /// <summary>
    /// 原石品质描边与精良光点。
    /// </summary>
    public sealed class DuanStoneQualityPresenter : MonoBehaviour
    {
        [SerializeField] SpriteRenderer borderRenderer;
        [SerializeField] QualitySparkleRing sparkleRing;
        [SerializeField] float borderScale = 1.07f;
        [SerializeField] float glowRangeMultiplier = 1.2f;
        [SerializeField] int glowSortingOrder = 4;
        [SerializeField] Color normalBorderColor = Color.white;
        [SerializeField] Color fineBorderColor = new Color(0.35f, 0.88f, 0.42f, 1f);

        public Color FineBorderColor => fineBorderColor;

        public void Hide()
        {
            if (borderRenderer != null)
                borderRenderer.enabled = false;

            StopGlow();
        }

        public void Apply(DuanStoneQuality quality, Sprite sprite, bool showBorderSprite = true)
        {
            if (borderRenderer != null)
            {
                if (showBorderSprite && sprite != null)
                {
                    borderRenderer.sprite = sprite;
                    borderRenderer.enabled = true;
                    borderRenderer.color = DuanStonePresentation.Quality(quality).Color;
                    borderRenderer.transform.localScale = Vector3.one * borderScale;
                }
                else
                    borderRenderer.enabled = false;
            }

            var profile = DuanStonePresentation.Quality(quality);
            PlayGlow(sprite, profile.Color, profile.ParticleDensity);
        }

        void PlayGlow(Sprite sprite, Color color, int particleCount)
        {
            EnsureSparkleRing();
            if (sparkleRing == null)
                return;

            sparkleRing.Play(color, CalcGlowRadius(sprite), particleCount, glowSortingOrder);
        }

        void StopGlow()
        {
            if (sparkleRing != null)
                sparkleRing.Stop();
        }

        float CalcGlowRadius(Sprite sprite)
        {
            if (sprite == null)
                return 0.5f;

            var extents = sprite.bounds.extents;
            return Mathf.Max(extents.x, extents.y) * borderScale * glowRangeMultiplier;
        }

        void EnsureSparkleRing()
        {
            if (sparkleRing != null)
                return;

            var root = borderRenderer != null ? borderRenderer.transform.parent : transform.parent;
            if (root == null)
                root = transform;

            sparkleRing = root.GetComponentInChildren<QualitySparkleRing>(true);
            if (sparkleRing != null)
                return;

            var ringGo = new GameObject("QualitySparkles");
            ringGo.transform.SetParent(root, false);
            ringGo.transform.localPosition = new Vector3(0f, 0f, -0.05f);
            sparkleRing = ringGo.AddComponent<QualitySparkleRing>();
        }
    }
}
