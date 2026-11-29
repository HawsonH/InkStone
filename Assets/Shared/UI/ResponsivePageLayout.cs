using UnityEngine;
using UnityEngine.UI;

namespace InkStone.Shared.UI
{
    [DisallowMultipleComponent, RequireComponent(typeof(Canvas))]
    public sealed class ResponsivePageLayout : MonoBehaviour
    {
        [SerializeField] private RectTransform safeArea;
        [SerializeField] private RectTransform content;
        private Vector2 lastSize = new(-1f, -1f);
        private Rect lastSafeArea = new(float.NaN, float.NaN, float.NaN, float.NaN);
        private const float LayoutEpsilon = .01f;
        public RectTransform Content => content;
        public void Configure(RectTransform safe, RectTransform body) { safeArea = safe; content = body; Refresh(); }
        private void OnEnable() => Refresh();
        private void LateUpdate() => RefreshIfNeeded();
        public void RefreshIfNeeded()
        {
            if (safeArea == null) return;
            var current = safeArea.rect;
            if (!Approximately(current.size, lastSize) || !Approximately(current, lastSafeArea)) Refresh();
        }
        public void Refresh()
        {
            if (safeArea == null || content == null) return;
            lastSize = safeArea.rect.size;
            lastSafeArea = safeArea.rect;
            content.anchorMin = new Vector2(.5f, 0f);
            content.anchorMax = new Vector2(.5f, 1f);
            content.pivot = new Vector2(.5f, .5f);
            content.sizeDelta = new Vector2(Mathf.Min(UiTheme.MaximumContentWidth, Mathf.Max(0f, lastSize.x)), 0f);
            content.anchoredPosition = Vector2.zero;
        }

        private static bool Approximately(Rect left, Rect right) =>
            Mathf.Abs(left.x - right.x) <= LayoutEpsilon &&
            Mathf.Abs(left.y - right.y) <= LayoutEpsilon &&
            Mathf.Abs(left.width - right.width) <= LayoutEpsilon &&
            Mathf.Abs(left.height - right.height) <= LayoutEpsilon;

        private static bool Approximately(Vector2 left, Vector2 right) =>
            (left - right).sqrMagnitude <= LayoutEpsilon * LayoutEpsilon;
    }
}
