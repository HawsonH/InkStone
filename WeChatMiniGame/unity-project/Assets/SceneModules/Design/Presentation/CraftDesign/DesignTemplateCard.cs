using UnityEngine;

using InkStone.SceneModules.CraftPresentation;
namespace InkStone.SceneModules.Design
{
    /// <summary>
    /// 设计页模板卡片：缩略图 + 选中框。
    /// </summary>
    [ExecuteAlways]
    public sealed class DesignTemplateCard : MonoBehaviour
    {
        [SerializeField] SpriteRenderer thumbnailRenderer;
        [SerializeField] SpriteRenderer frameRenderer;

        public SpriteRenderer ThumbnailRenderer => thumbnailRenderer;
        public SpriteRenderer FrameRenderer => frameRenderer;

        void Reset()
        {
            AutoBind();
        }

        void OnEnable()
        {
            AutoBind();
        }

        public void AutoBind()
        {
            if (thumbnailRenderer == null)
            {
                var thumb = transform.Find("Thumbnail");
                if (thumb != null)
                    thumbnailRenderer = thumb.GetComponent<SpriteRenderer>();
            }

            if (frameRenderer == null)
            {
                var frame = transform.Find("Frame");
                if (frame != null)
                    frameRenderer = frame.GetComponent<SpriteRenderer>();
            }

            if (thumbnailRenderer == null)
                thumbnailRenderer = GetComponentInChildren<SpriteRenderer>(true);
        }

        public void ApplyItem(Sprite thumbnail, Sprite frameSprite, float itemWorldSize, float frameWorldSize)
        {
            AutoBind();

            if (thumbnailRenderer != null)
            {
                thumbnailRenderer.sprite = thumbnail;
                thumbnailRenderer.sortingOrder = 12;
                thumbnailRenderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                ApplyWorldSize(thumbnailRenderer, itemWorldSize);
            }

            if (frameRenderer != null)
            {
                frameRenderer.sprite = frameSprite;
                frameRenderer.sortingOrder = 11;
                frameRenderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                ApplyWorldSize(frameRenderer, frameWorldSize);
            }
        }

        public void SetSelected(bool selected, Color selectedFrameColor, Color unselectedItemColor)
        {
            AutoBind();

            if (frameRenderer != null)
            {
                frameRenderer.enabled = selected && frameRenderer.sprite != null;
                frameRenderer.color = selectedFrameColor;
            }

            if (thumbnailRenderer != null)
                thumbnailRenderer.color = selected ? Color.white : unselectedItemColor;
        }

        static void ApplyWorldSize(SpriteRenderer renderer, float worldSize)
        {
            if (renderer == null || renderer.sprite == null)
                return;

            var spriteSize = Mathf.Max(renderer.sprite.bounds.size.x, renderer.sprite.bounds.size.y);
            var scale = worldSize / Mathf.Max(spriteSize, 0.001f);
            renderer.transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
