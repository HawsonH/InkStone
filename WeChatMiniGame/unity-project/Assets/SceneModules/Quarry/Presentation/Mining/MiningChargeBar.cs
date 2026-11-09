using UnityEngine;

using InkStone.SceneModules.CraftPresentation;
namespace InkStone.SceneModules.Quarry
{
    /// <summary>采石蓄力的只读顶部提示，不参与采石判定。</summary>
    [ExecuteAlways]
    public sealed class MiningChargeBar : MonoBehaviour
    {
        [SerializeField] Camera targetCamera;
        [SerializeField, Range(0f, 1f)] float screenY = 0.84f;
        [SerializeField] float barWorldWidth = 4.8f;
        [SerializeField] float barWorldHeight = 0.42f;
        [SerializeField] UnityEngine.UI.Image uiFill;
        [SerializeField] UnityEngine.UI.Text uiLabel;

        SpriteRenderer _fillRenderer;
        HandmakeWireRect _frame;
        TextMesh _label;
        Transform _visualRoot;
        float _charge;
        float _validThreshold;

        public float ScreenY => screenY;

        void OnEnable()
        {
            EnsureVisuals();
            ApplyLayout();
            ApplyValue();
        }

        void LateUpdate()
        {
            if (uiFill != null) return;
            ApplyLayout();
        }

        /// <summary>显示当前蓄力百分比与有效挥镐最低线。</summary>
        public void SetCharge(float normalizedCharge, float validThreshold)
        {
            _charge = Mathf.Clamp01(normalizedCharge);
            _validThreshold = Mathf.Clamp01(validThreshold);
            EnsureVisuals();
            ApplyValue();
        }

        void EnsureVisuals()
        {
            if (uiFill != null) return;
            if (_visualRoot == null)
            {
                var root = transform.Find("ChargeBarVisual");
                if (root == null)
                {
                    var rootObject = new GameObject("ChargeBarVisual");
                    rootObject.transform.SetParent(transform, false);
                    root = rootObject.transform;
                }
                _visualRoot = root;
            }

            if (_frame == null)
            {
                var frame = new GameObject("ChargeFrame");
                frame.transform.SetParent(_visualRoot, false);
                _frame = frame.AddComponent<HandmakeWireRect>();
            }

            if (_fillRenderer == null)
            {
                var fill = new GameObject("ChargeFill", typeof(SpriteRenderer));
                fill.transform.SetParent(_visualRoot, false);
                _fillRenderer = fill.GetComponent<SpriteRenderer>();
                _fillRenderer.sprite = RuntimeWhiteSprite.Get();
                _fillRenderer.sortingOrder = 24;
                HandmakeSpriteUtil.EnsureUnlit(_fillRenderer);
            }

            if (_label != null)
                return;

            var label = new GameObject("ChargeLabel", typeof(TextMesh));
            label.transform.SetParent(_visualRoot, false);
            _label = label.GetComponent<TextMesh>();
            _label.characterSize = 0.075f;
            _label.fontSize = 48;
            _label.anchor = TextAnchor.MiddleCenter;
            _label.alignment = TextAlignment.Center;
            var renderer = _label.GetComponent<MeshRenderer>();
            if (renderer != null)
                renderer.sortingOrder = 26;
        }

        void ApplyValue()
        {
            if (uiFill != null)
            {
                uiFill.fillAmount = _charge;
                InkStone.Shared.LocalizedText.Set(uiLabel, "力度 {0}%", Mathf.RoundToInt(_charge * 100f));
                return;
            }
            if (_fillRenderer == null || _label == null || _frame == null)
                return;

            _frame.Configure(barWorldWidth, barWorldHeight, new Color(0.78f, 0.63f, 0.36f, 0.96f), 0.035f, 25);
            var innerWidth = barWorldWidth * 0.9f;
            var fillWidth = Mathf.Max(0.001f, innerWidth * _charge);
            var fillHeight = barWorldHeight * 0.54f;
            var size = _fillRenderer.sprite.bounds.size;
            _fillRenderer.transform.localScale = new Vector3(
                fillWidth / Mathf.Max(0.001f, size.x),
                fillHeight / Mathf.Max(0.001f, size.y),
                1f);
            _fillRenderer.transform.localPosition = new Vector3(-innerWidth * 0.5f + fillWidth * 0.5f, 0f, -0.01f);
            var valid = _charge >= _validThreshold;
            _fillRenderer.color = valid
                ? new Color(0.94f, 0.72f, 0.28f, 1f)
                : new Color(0.45f, 0.34f, 0.23f, 1f);
            _label.color = valid ? new Color(1f, 0.9f, 0.56f, 1f) : new Color(0.91f, 0.83f, 0.65f, 1f);
            InkStone.Shared.LocalizedText.Set(_label, "力度 {0}%", Mathf.RoundToInt(_charge * 100f));
            _label.transform.localPosition = new Vector3(0f, barWorldHeight * 0.95f, 0f);
        }

        void ApplyLayout()
        {
            var camera = targetCamera != null ? targetCamera : Camera.main;
            if (camera == null || !camera.orthographic || _visualRoot == null)
                return;

            var halfHeight = camera.orthographicSize;
            var y = camera.transform.position.y - halfHeight + halfHeight * 2f * screenY;
            _visualRoot.position = new Vector3(camera.transform.position.x, y, 0f);
        }
    }
}
