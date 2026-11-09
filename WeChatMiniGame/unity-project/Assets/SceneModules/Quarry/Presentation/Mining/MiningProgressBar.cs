using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

using InkStone.SceneModules.CraftPresentation;
namespace InkStone.SceneModules.Quarry
{
    [ExecuteAlways]
    public sealed class MiningProgressBar : MonoBehaviour
    {
        const float SpriteWidth = 15.36f;
        const float SpriteHeight = 10.24f;

        [SerializeField] Camera targetCamera;
        [SerializeField] Transform innerTransform;
        [SerializeField] Transform fillTransform;
        [SerializeField] UnityEngine.UI.Image uiFill;
        [SerializeField] UnityEngine.UI.Text uiLabel;
        [Header("Top HUD Layout")]
        [Tooltip("归一化屏幕高度。采矿进度固定在力度条下方，避免占用下方挥镐操作区。")]
        [FormerlySerializedAs("bottomScreenFraction")]
        [SerializeField, Range(0f, 1f)] float screenY = 0.74f;
        [SerializeField] float barWorldWidth = 8.6f;
        [SerializeField] float barWorldHeight = 0.96f;
        [SerializeField] float fillHorizontalPadding = 0.04f;
        [SerializeField] float fillVerticalPadding = 0.18f;
        [SerializeField] float fillWidthFraction = 0.92f;
        [SerializeField] float fillHeightFraction = 0.64f;
        [SerializeField] float progressPerClick = 10f;
        [SerializeField] float maxProgress = 100f;
        [SerializeField] float screenShakeAmplitude = 0.18f;
        [SerializeField] float screenShakeDuration = 0.35f;

        float _progress;
        bool _completed;
        Vector3 _trackLocalPosition;
        Vector3 _trackFullScale;
        Vector3 _cameraRestLocalPosition;
        Coroutine _screenShakeRoutine;

        public float Progress => _progress;
        public float NormalizedProgress => maxProgress <= 0f ? 0f : _progress / maxProgress;
        public bool IsCompleted => _completed;
        public event Action Completed;

        /// <summary>将进度条对齐到上方 HUD 的下一行。</summary>
        public void PlaceBelow(float upperHudScreenY, float verticalOffset = 0.1f)
        {
            screenY = Mathf.Clamp01(upperHudScreenY - Mathf.Max(0f, verticalOffset));
            ApplyLayout();
        }

        /// <summary>开始下一轮采石时重置填充与完成锁定，不触发完成事件。</summary>
        public void ResetProgress()
        {
            _progress = 0f;
            _completed = false;
            ApplyFill();
        }

        void OnEnable()
        {
            CacheTrackLayout();
            CacheCameraRestPosition();
            ApplyLayout();
        }

        void Awake()
        {
            CacheTrackLayout();
            CacheCameraRestPosition();
            ApplyLayout();
        }

        void OnValidate()
        {
            CacheTrackLayout();
            ApplyLayout();
        }

        public void AddProgress(float amount)
        {
            if (_completed || amount <= 0f || fillTransform == null)
                return;

            _progress = Mathf.Min(_progress + amount, maxProgress);
            ApplyFill();

            if (_progress < maxProgress)
                return;

            _completed = true;
            Completed?.Invoke();
        }

        public void AddClickProgress()
        {
            if (_completed || fillTransform == null)
                return;

            AddProgress(progressPerClick);
        }

        public void TriggerScreenShake()
        {
            var cam = ResolveCamera();
            if (cam == null)
                return;

            CacheCameraRestPosition();

            if (_screenShakeRoutine != null)
                StopCoroutine(_screenShakeRoutine);

            _screenShakeRoutine = StartCoroutine(ScreenShakeRoutine(cam));
        }

        void CacheTrackLayout()
        {
            _trackLocalPosition = new Vector3(
                fillHorizontalPadding * SpriteWidth,
                fillVerticalPadding * SpriteHeight,
                0f);
            _trackFullScale = new Vector3(fillWidthFraction, fillHeightFraction, 1f);
        }

        void CacheCameraRestPosition()
        {
            var cam = ResolveCamera();
            if (cam != null)
                _cameraRestLocalPosition = cam.transform.localPosition;
        }

        void ApplyLayout()
        {
            transform.localScale = new Vector3(barWorldWidth / SpriteWidth, barWorldHeight / SpriteHeight, 1f);
            PlaceOnScreen();
            ApplyTrackLayout();
            ApplyFill();
        }

        void ApplyTrackLayout()
        {
            if (innerTransform != null)
            {
                innerTransform.localPosition = _trackLocalPosition;
                innerTransform.localScale = _trackFullScale;
            }

            if (fillTransform != null)
                fillTransform.localPosition = _trackLocalPosition;
        }

        void PlaceOnScreen()
        {
            var cam = ResolveCamera();
            if (cam == null || !cam.orthographic)
                return;

            var halfHeight = cam.orthographicSize;
            var y = -halfHeight + halfHeight * 2f * screenY;
            var camPos = cam.transform.position;
            transform.position = new Vector3(camPos.x, camPos.y + y, 0f);
        }

        void ApplyFill()
        {
            if (uiFill != null)
            {
                uiFill.fillAmount = NormalizedProgress;
                InkStone.Shared.LocalizedText.Set(uiLabel, "进度 {0}%", Mathf.RoundToInt(NormalizedProgress * 100f));
            }
            if (fillTransform == null)
                return;

            var scale = _trackFullScale;
            scale.x *= NormalizedProgress;
            fillTransform.localScale = scale;
        }

        IEnumerator ScreenShakeRoutine(Camera cam)
        {
            var elapsed = 0f;
            var rest = _cameraRestLocalPosition;

            while (elapsed < screenShakeDuration)
            {
                elapsed += Time.deltaTime;
                var decay = 1f - Mathf.Clamp01(elapsed / screenShakeDuration);
                var offset = UnityEngine.Random.insideUnitCircle * (screenShakeAmplitude * decay);
                cam.transform.localPosition = rest + new Vector3(offset.x, offset.y, 0f);
                yield return null;
            }

            cam.transform.localPosition = rest;
            _screenShakeRoutine = null;
        }

        Camera ResolveCamera()
        {
            return targetCamera != null ? targetCamera : Camera.main;
        }
    }
}
