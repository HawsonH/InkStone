using UnityEngine;

namespace InkStone.GameSystems.GameFlow.Unity
{
[RequireComponent(typeof(RectTransform))]
public sealed class SettingsEntrySafeArea : MonoBehaviour
{
    private Rect _lastSafeArea;
    private RectTransform _rectTransform;

    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
        Apply();
    }

    private void Update()
    {
        if (_lastSafeArea != Screen.safeArea) Apply();
    }

    private void Apply()
    {
        _lastSafeArea = Screen.safeArea;
        var minimum = _lastSafeArea.position;
        var maximum = _lastSafeArea.position + _lastSafeArea.size;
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