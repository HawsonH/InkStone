using UnityEngine;

namespace InkStone.Shared
{
/// <summary>Keeps a full-screen RectTransform inside the device safe area.</summary>
public sealed class SafeAreaRect : MonoBehaviour
{
    private Rect lastSafeArea;
    private Vector2Int lastScreenSize;
#if UNITY_EDITOR
    public static Rect? PreviewNormalizedArea { get; set; }
#endif

    private void OnEnable() => Apply();

    private void Update()
    {
        if (lastSafeArea != CurrentSafeArea() ||
            lastScreenSize.x != Screen.width || lastScreenSize.y != Screen.height)
        {
            Apply();
        }
    }

    private void Apply()
    {
        var rect = transform as RectTransform;
        if (rect == null || Screen.width <= 0 || Screen.height <= 0)
        {
            return;
        }

        lastSafeArea = CurrentSafeArea();
        lastScreenSize = new Vector2Int(Screen.width, Screen.height);
        rect.anchorMin = new Vector2(
            lastSafeArea.xMin / Screen.width,
            lastSafeArea.yMin / Screen.height);
        rect.anchorMax = new Vector2(
            lastSafeArea.xMax / Screen.width,
            lastSafeArea.yMax / Screen.height);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static Rect CurrentSafeArea()
    {
#if UNITY_EDITOR
        if (PreviewNormalizedArea.HasValue)
        {
            var value = PreviewNormalizedArea.Value;
            return new Rect(value.x * Screen.width, value.y * Screen.height, value.width * Screen.width, value.height * Screen.height);
        }
#endif
        return Screen.safeArea;
    }
}
}
