using UnityEngine;

namespace InkStone.SceneModules.Settings
{
[RequireComponent(typeof(RectTransform))]
public sealed class SettingsSafeArea : MonoBehaviour
{
    private Rect _lastSafeArea;
    private RectTransform _rectTransform;

    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
        ApplySafeArea();
    }

    private void Update()
    {
        if (_lastSafeArea != Screen.safeArea) ApplySafeArea();
    }

    private void ApplySafeArea()
    {
        var safeArea = Screen.safeArea;
        _lastSafeArea = safeArea;
        var minimum = safeArea.position;
        var maximum = safeArea.position + safeArea.size;
        minimum.x /= Screen.width;
        minimum.y /= Screen.height;
        maximum.x /= Screen.width;
        maximum.y /= Screen.height;
        _rectTransform.anchorMin = minimum;
        _rectTransform.anchorMax = maximum;
        _rectTransform.offsetMin = Vector2.zero;
        _rectTransform.offsetMax = Vector2.zero;
    }
}
}