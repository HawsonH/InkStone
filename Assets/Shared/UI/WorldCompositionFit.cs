using UnityEngine;

namespace InkStone.Shared.UI
{
    /// <summary>Fits an authored world-space composition without changing its children's animation state.</summary>
    public sealed class WorldCompositionFit : MonoBehaviour
    {
        [SerializeField] private RectTransform area;
        [SerializeField] private Camera targetCamera;
        [SerializeField] private Transform composition;
        [SerializeField] private Vector2 authorCenter;
        [SerializeField] private Vector2 authorSize = new(11f, 9f);
        private Matrix4x4 lastMatrix;
        private Rect lastRect;
        private float lastAspect;
        private float lastOrtho;
        private readonly Vector3[] corners = new Vector3[4];
        public void Configure(RectTransform frame, Camera camera, Transform target, Vector2 center, Vector2 size)
        {
            area = frame; targetCamera = camera; composition = target; authorCenter = center; authorSize = size;
            Refresh();
        }
        private void LateUpdate()
        {
            if (area != null && targetCamera != null && (area.localToWorldMatrix != lastMatrix || area.rect != lastRect ||
                !Mathf.Approximately(lastAspect, targetCamera.aspect) || !Mathf.Approximately(lastOrtho, targetCamera.orthographicSize))) Refresh();
        }
        public void Refresh()
        {
            if (area == null || targetCamera == null || composition == null) return;
            area.GetWorldCorners(corners);
            var canvas = area.GetComponentInParent<Canvas>();
            var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var distance = Vector3.Dot(composition.position - targetCamera.transform.position, targetCamera.transform.forward);
            var min = targetCamera.ScreenToWorldPoint(new Vector3(
                RectTransformUtility.WorldToScreenPoint(uiCamera, corners[0]).x,
                RectTransformUtility.WorldToScreenPoint(uiCamera, corners[0]).y, distance));
            var max = targetCamera.ScreenToWorldPoint(new Vector3(
                RectTransformUtility.WorldToScreenPoint(uiCamera, corners[2]).x,
                RectTransformUtility.WorldToScreenPoint(uiCamera, corners[2]).y, distance));
            var scale = Mathf.Min((max.x - min.x) / authorSize.x, (max.y - min.y) / authorSize.y);
            composition.localScale = Vector3.one * Mathf.Max(.001f, scale);
            var center = (min + max) * .5f - (Vector3)authorCenter * scale;
            composition.position = new Vector3(center.x, center.y, composition.position.z);
            lastMatrix = area.localToWorldMatrix; lastRect = area.rect;
            lastAspect = targetCamera.aspect; lastOrtho = targetCamera.orthographicSize;
        }
    }
}
