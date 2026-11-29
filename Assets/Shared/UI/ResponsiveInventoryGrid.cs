using UnityEngine;
using UnityEngine.UI;

namespace InkStone.Shared.UI
{
    [RequireComponent(typeof(GridLayoutGroup))]
    public sealed class ResponsiveInventoryGrid : MonoBehaviour
    {
        [SerializeField] private RectTransform viewport;
        private Vector2 lastSize = new(-1, -1);
        public void Configure(RectTransform frame) { viewport = frame; Refresh(); }
        private void OnEnable() => Refresh();
        private void LateUpdate() { if (viewport != null && viewport.rect.size != lastSize) Refresh(); }
        public void Refresh()
        {
            if (viewport == null) return;
            lastSize = viewport.rect.size;
            var grid = GetComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.spacing = new Vector2(24, 24);
            var width = Mathf.Max(1, (lastSize.x - grid.padding.horizontal - 48) / 3);
            var height = Mathf.Max(1, (lastSize.y - grid.padding.vertical - 72) / 4);
            grid.cellSize = new Vector2(width, height);
        }
    }
}
