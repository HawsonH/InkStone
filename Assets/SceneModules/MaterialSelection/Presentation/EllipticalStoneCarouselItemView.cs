using InkStone.SceneModules.MaterialSelection.Contracts;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace InkStone.SceneModules.MaterialSelection
{
    public sealed class EllipticalStoneCarouselItemView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private Image stoneImage;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Button button;
        [SerializeField] private Vector2 visibleContentSize = new(420f, 500f);

        private EllipticalStoneCarousel _owner;
        private int _itemIndex;

        public int ItemIndex => _itemIndex;
        public Image StoneImage => stoneImage;
        public Vector2 VisibleContentSize => visibleContentSize;

        public void Bind(EllipticalStoneCarousel owner, int itemIndex, MaterialSelectionItemSnapshot item, Sprite sprite)
        {
            if (_owner == owner && _itemIndex == itemIndex && stoneImage != null && stoneImage.sprite == sprite)
                return;
            _owner = owner;
            _itemIndex = itemIndex;
            name = $"OrbitStone_{itemIndex + 1:D2}";
            if (stoneImage != null)
            {
                stoneImage.sprite = sprite;
                stoneImage.enabled = sprite != null;
                stoneImage.preserveAspect = true;
                SizeToVisibleContent(sprite);
            }

            if (button == null) return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => _owner?.SelectFromItem(_itemIndex));
        }

        public void SetVisual(Vector2 anchoredPosition, float scale, float alpha, int siblingIndex)
        {
            var rect = transform as RectTransform;
            if (rect != null)
            {
                rect.anchoredPosition = anchoredPosition;
                rect.localScale = new Vector3(scale, scale, 1f);
                rect.SetSiblingIndex(siblingIndex);
            }

            if (canvasGroup != null)
            {
                canvasGroup.alpha = alpha;
                canvasGroup.blocksRaycasts = alpha > .05f;
                canvasGroup.interactable = alpha > .05f;
            }
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            if (button != null) button.onClick.RemoveAllListeners();
            _owner = null;
            gameObject.SetActive(false);
        }

        public void OnBeginDrag(PointerEventData eventData) => _owner?.ForwardBeginDrag(eventData);
        public void OnDrag(PointerEventData eventData) => _owner?.ForwardDrag(eventData);
        public void OnEndDrag(PointerEventData eventData) => _owner?.ForwardEndDrag(eventData);

        private void SizeToVisibleContent(Sprite sprite)
        {
            if (stoneImage == null) return;
            var content = stoneImage.rectTransform;
            if (sprite == null)
            {
                content.sizeDelta = Vector2.zero;
                return;
            }

            var size = sprite.rect.size;
            if (size.x <= 0f || size.y <= 0f) return;
            var visibleBounds = SpriteVisibleBounds.GetNormalized(sprite);
            var scale = Mathf.Min(visibleContentSize.x / Mathf.Max(1f, size.x * visibleBounds.width),
                visibleContentSize.y / Mathf.Max(1f, size.y * visibleBounds.height));
            content.sizeDelta = size * scale;
            content.anchoredPosition = new Vector2(
                -(visibleBounds.center.x - .5f) * content.sizeDelta.x,
                -(visibleBounds.center.y - .5f) * content.sizeDelta.y);
        }
    }
}
