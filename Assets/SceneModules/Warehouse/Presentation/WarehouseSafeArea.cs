using UnityEngine;

namespace InkStone.SceneModules.Warehouse
{
[RequireComponent(typeof(RectTransform))]
public sealed class WarehouseSafeArea : MonoBehaviour
{
    private Rect lastSafeArea;
    private RectTransform rectTransform;
    private void Awake() { rectTransform = GetComponent<RectTransform>(); Apply(); }
    private void Update() { if (lastSafeArea != Screen.safeArea) Apply(); }
    private void Apply()
    {
        lastSafeArea = Screen.safeArea;
        var min = lastSafeArea.position; var max = lastSafeArea.position + lastSafeArea.size;
        min.x /= Screen.width; min.y /= Screen.height; max.x /= Screen.width; max.y /= Screen.height;
        rectTransform.anchorMin = min; rectTransform.anchorMax = max; rectTransform.offsetMin = Vector2.zero; rectTransform.offsetMax = Vector2.zero;
    }
}
}