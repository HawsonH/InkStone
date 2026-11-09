using System;
using UnityEngine;
using UnityEngine.UI;

using InkStone.SceneModules.CraftPresentation;
namespace InkStone.SceneModules.Quarry
{
    /// <summary>采石完成后常驻在右下角的地点入口，不会中断下一轮采石。</summary>
    public sealed class MiningCompletionActionView : MonoBehaviour
    {
        [SerializeField] private Button authoredButton;
        [SerializeField] private Text authoredLabel;
        Canvas _canvas;
        GameObject _buttonObject;
        Button _button;
        Text _label;

        public void Show(Action openIdentification)
        {
            Show("前往选料", openIdentification);
        }

        public void Show(string label, Action action)
        {
            EnsureView();
            _button.onClick.RemoveAllListeners();
            _button.onClick.AddListener(() => action?.Invoke());
            InkStone.Shared.LocalizedText.Set(_label, string.IsNullOrWhiteSpace(label) ? "继续" : label);
            _buttonObject.SetActive(true);
        }

        public void Hide()
        {
            if (_buttonObject != null)
                _buttonObject.SetActive(false);
        }

        void EnsureView()
        {
            if (authoredButton != null)
            {
                _button = authoredButton;
                _label = authoredLabel != null ? authoredLabel : authoredButton.GetComponentInChildren<Text>(true);
                _buttonObject = authoredButton.gameObject;
                return;
            }

            if (_buttonObject != null)
                return;

            var canvasObject = new GameObject("MiningCompletionCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            _canvas = canvasObject.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 300;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            var safeObject = new GameObject("SafeArea", typeof(RectTransform), typeof(MobileSafeAreaLayout));
            safeObject.transform.SetParent(canvasObject.transform, false);
            var safe = safeObject.GetComponent<RectTransform>();
            safe.anchorMin = Vector2.zero;
            safe.anchorMax = Vector2.one;
            safe.offsetMin = Vector2.zero;
            safe.offsetMax = Vector2.zero;

            _buttonObject = new GameObject("OpenIdentificationButton", typeof(RectTransform), typeof(Image), typeof(Button));
            _buttonObject.transform.SetParent(safe, false);
            var rect = _buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = new Vector2(-42f, 56f);
            rect.sizeDelta = new Vector2(300f, 88f);

            var image = _buttonObject.GetComponent<Image>();
            image.color = new Color(0.27f, 0.43f, 0.82f, 0.97f);
            HandmakeUiSkin.ApplyButton(image, true);
            _button = _buttonObject.GetComponent<Button>();

            var labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelObject.transform.SetParent(_buttonObject.transform, false);
            var labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            _label = labelObject.GetComponent<Text>();
            _label.font = InkStone.Shared.UI.UiTheme.SharedFont;
            InkStone.Shared.LocalizedText.Set(_label, "前往选料");
            _label.fontSize = 28;
            _label.alignment = TextAnchor.MiddleCenter;
            _label.color = new Color(0.22f, 0.13f, 0.07f, 1f);
            _label.raycastTarget = false;

            _buttonObject.SetActive(false);
        }

#if UNITY_EDITOR
        public void ConfigureAuthored(Button button, Text label)
        {
            authoredButton = button;
            authoredLabel = label;
            _button = button;
            _label = label;
            _buttonObject = button != null ? button.gameObject : null;
        }
#endif
    }
}
