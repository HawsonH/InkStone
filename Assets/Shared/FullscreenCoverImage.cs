using UnityEngine;
using UnityEngine.UI;

namespace InkStone.Shared
{
    /// <summary>
    /// Keeps a UI background large enough to cover its parent without distorting its sprite.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Image))]
    public sealed class FullscreenCoverImage : MonoBehaviour
    {
        private const float FallbackAspectRatio = 9f / 16f;

        private Image _image;
        private RectTransform _rectTransform;
        private RectTransform _parent;
        private Sprite _lastSprite;
        private Vector2 _lastParentSize;
        private bool _refreshing;

        private void Awake() => CacheReferences();

        private void CacheReferences()
        {
            _image ??= GetComponent<Image>();
            _rectTransform ??= (RectTransform)transform;
            _parent ??= transform.parent as RectTransform;
        }

        private void OnEnable() => Refresh();

        private void LateUpdate()
        {
            CacheReferences();
            if (_image == null || _parent == null)
            {
                return;
            }

            if (_image.sprite != _lastSprite || _parent.rect.size != _lastParentSize)
            {
                Refresh();
            }
        }

        private void OnRectTransformDimensionsChange() => Refresh();

        private void OnTransformParentChanged()
        {
            _parent = null;
            _lastParentSize = default;
            Refresh();
        }

        public void Refresh()
        {
            if (_refreshing) return;
            CacheReferences();
            if (_image == null || _parent == null)
            {
                return;
            }

            var parentSize = _parent.rect.size;
            if (parentSize.x <= 0f || parentSize.y <= 0f)
            {
                return;
            }

            var sprite = _image.sprite;
            var aspectRatio = sprite == null || sprite.rect.height <= 0f
                ? FallbackAspectRatio
                : sprite.rect.width / sprite.rect.height;
            var parentAspectRatio = parentSize.x / parentSize.y;
            var size = parentAspectRatio > aspectRatio
                ? new Vector2(parentSize.x, parentSize.x / aspectRatio)
                : new Vector2(parentSize.y * aspectRatio, parentSize.y);

            // Rect writes can synchronously invoke the dimensions callback again.
            _refreshing = true;
            try
            {
                _lastSprite = sprite;
                _lastParentSize = parentSize;
                var center = new Vector2(.5f, .5f);
                if (_rectTransform.anchorMin != center) _rectTransform.anchorMin = center;
                if (_rectTransform.anchorMax != center) _rectTransform.anchorMax = center;
                if (_rectTransform.pivot != center) _rectTransform.pivot = center;
                if (_rectTransform.anchoredPosition != Vector2.zero) _rectTransform.anchoredPosition = Vector2.zero;
                if ((_rectTransform.sizeDelta - size).sqrMagnitude > .0001f) _rectTransform.sizeDelta = size;
                _image.raycastTarget = false;
                if (_rectTransform.GetSiblingIndex() != 0)
                {
                    _rectTransform.SetAsFirstSibling();
                }
            }
            finally { _refreshing = false; }
        }
    }
}
