using System;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.CraftPresentation
{
    public sealed class HandmakeWorkbench : MonoBehaviour
    {
        [SerializeField] Camera targetCamera;
        [SerializeField] SpriteRenderer backgroundRenderer;
        [SerializeField] SpriteRenderer pedestalRenderer;
        [SerializeField] StoneInteractionSurface stoneSurface;
        [SerializeField] CraftStageFramePlayer framePlayer;
        [SerializeField] Canvas canvas;
        [SerializeField] Text titleText;
        [SerializeField] Text stageText;
        [SerializeField] Image progressFill;
        [SerializeField] Text progressText;
        [SerializeField] Button actionButton;
        [SerializeField] Text actionText;
        [SerializeField] Sprite backgroundSprite;
        [SerializeField] Sprite pedestalSprite;
        [SerializeField] RectTransform stoneWorkArea;
        Bounds _referenceVisibleBounds;
        bool _hasReferenceBounds;
        [SerializeField, Range(0.5f, 0.9f)] float stoneViewportWidthRatio = 0.8f;
        Sprite _scaledStoneSprite;
        float _scaledViewportWidth = -1f;
        float _scaledParentWorldScale = -1f;
        Rect _scaledWorkRect;
        Matrix4x4 _scaledWorkMatrix;
        Matrix4x4 _scaledCameraMatrix;
        Rect _scaledCameraPixels;

        public StoneInteractionSurface StoneSurface => stoneSurface;
        public CraftStageFramePlayer FramePlayer => framePlayer;
        public Camera TargetCamera => targetCamera != null ? targetCamera : Camera.main;

        public void SetStoneViewportWidthRatio(float ratio)
        {
            stoneViewportWidthRatio = Mathf.Clamp(ratio, .5f, .9f);
        }

        void Awake()
        {
            EnsureView();
        }

        void LateUpdate()
        {
            ScaleBackground();
            if (stoneSurface == null || stoneSurface.Renderer == null || stoneSurface.Renderer.sprite == null)
                return;

            var renderer = stoneSurface.Renderer;
            var viewportWidth = ResolveViewportWorldWidth(TargetCamera);
            var parentWorldScale = ResolveParentWorldScale(renderer.transform);
            var areaUnchanged = stoneWorkArea == null || (stoneWorkArea.rect == _scaledWorkRect &&
                stoneWorkArea.localToWorldMatrix == _scaledWorkMatrix && TargetCamera != null &&
                TargetCamera.worldToCameraMatrix == _scaledCameraMatrix && TargetCamera.pixelRect == _scaledCameraPixels);
            if (areaUnchanged && renderer.sprite == _scaledStoneSprite &&
                Mathf.Approximately(viewportWidth, _scaledViewportWidth) &&
                Mathf.Approximately(parentWorldScale, _scaledParentWorldScale))
                return;

            ApplyStoneScale(renderer, renderer.sprite, viewportWidth, parentWorldScale);
        }

        public void ConfigureStage(HandmakeWorkbenchStage stage)
        {
            EnsureView();
            var title = stage == HandmakeWorkbenchStage.Carving ? "雕刻进程" : stage == HandmakeWorkbenchStage.Polishing ? "打磨进程" : "上蜡进程";
            var step = stage == HandmakeWorkbenchStage.Carving ? "工序：雕刻" : stage == HandmakeWorkbenchStage.Polishing ? "工序：打磨" : "工序：上蜡";
            InkStone.Shared.LocalizedText.Set(titleText, title);
            InkStone.Shared.LocalizedText.Set(stageText, step);
            SetProgress(0f);
            HideAction();
        }

        public void SetStoneSprite(Sprite sprite, bool immediate = true)
        {
            EnsureView();
            Canvas.ForceUpdateCanvases();
            if (sprite == null)
                return;
            var renderer = stoneSurface.Renderer;
            renderer.sprite = sprite;
            ApplyStoneScale(
                renderer,
                sprite,
                ResolveViewportWorldWidth(TargetCamera),
                ResolveParentWorldScale(renderer.transform));
            stoneSurface.SetSprite(sprite);
            if (immediate)
                framePlayer.SetImmediate(sprite);
            else
                framePlayer.TransitionTo(sprite);
        }

        public void ClearStone()
        {
            EnsureView();
            _hasReferenceBounds = false;
            stoneSurface.SetSprite(null);
            framePlayer.SetImmediate(null);
            HideAction();
        }

        public void ShowStageSprite(Sprite sprite, bool immediate = false)
        {
            if (sprite == null)
                return;
            if (immediate)
                framePlayer.SetImmediate(sprite);
            else
                framePlayer.TransitionTo(sprite);
            var renderer = stoneSurface.Renderer;
            ApplyStoneScale(
                renderer,
                sprite,
                ResolveViewportWorldWidth(TargetCamera),
                ResolveParentWorldScale(renderer.transform));
            stoneSurface.RefreshCollider();
        }

        public void SetProgress(float value)
        {
            SetProgress(value, null);
        }

        public void SetProgress(float value, string detail, params object[] arguments)
        {
            EnsureView();
            var progress = Mathf.Clamp01(value);
            if (progressFill != null) progressFill.fillAmount = progress;
            InkStone.Shared.LocalizedText.Set(progressText, "{0}%", Mathf.RoundToInt(progress * 100f));
            if (!string.IsNullOrEmpty(detail))
                InkStone.Shared.LocalizedText.Set(stageText, detail, arguments);
        }

        public void ShowAction(string label, Action callback)
        {
            EnsureView();
            InkStone.Shared.LocalizedText.Set(actionText, label);
            actionButton.gameObject.SetActive(true);
            actionButton.onClick.RemoveAllListeners();
            actionButton.onClick.AddListener(() => callback?.Invoke());
        }

        public void HideAction()
        {
            if (actionButton != null)
                actionButton.gameObject.SetActive(false);
        }

        void EnsureView()
        {
            if (targetCamera == null)
                targetCamera = Camera.main;
            EnsureWorld();
            EnsureCanvas();
        }

        void EnsureWorld()
        {
            if (backgroundRenderer == null)
            {
                var background = CreateSpriteChild("Background", -100, transform);
                backgroundRenderer = background;
                background.transform.localPosition = Vector3.zero;
                if (backgroundSprite == null)
                    backgroundSprite = Resources.Load<Sprite>("HandmakeInkstone/Workbench/Temp/workbench_background");
                backgroundRenderer.sprite = backgroundSprite;
                ScaleBackground();
            }

            if (pedestalRenderer == null)
            {
                pedestalRenderer = CreateSpriteChild("Pedestal", 2, transform);
                pedestalRenderer.transform.localPosition = new Vector3(0f, -2.35f, 0f);
                if (pedestalSprite == null)
                    pedestalSprite = Resources.Load<Sprite>("HandmakeInkstone/Workbench/Temp/workbench_pedestal");
                pedestalRenderer.sprite = pedestalSprite;
                ScaleWidth(pedestalRenderer, 4.6f);
            }

            if (stoneSurface == null)
            {
                var stone = CreateSpriteChild("StoneSlot", 4, transform);
                stone.transform.localPosition = new Vector3(0f, 0.15f, 0f);
                stoneSurface = stone.gameObject.AddComponent<StoneInteractionSurface>();
                stoneSurface.Configure(stone);
                var rear = CreateSpriteChild("StoneTransition", 3, stone.transform);
                rear.transform.localPosition = Vector3.zero;
                framePlayer = stone.gameObject.AddComponent<CraftStageFramePlayer>();
                framePlayer.Configure(stone, rear);
            }

            // Backgrounds are authored in scenes. Re-evaluate cover after scene
            // layout and camera initialization instead of relying on a legacy size.
            ScaleBackground();
        }

        void EnsureCanvas()
        {
            if (canvas != null)
                return;
            var canvasGo = new GameObject("WorkbenchCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            titleText = CreateText("Title", canvas.transform, new Vector2(0.5f, 0.93f), new Vector2(760f, 70f), 38, TextAnchor.MiddleCenter);
            stageText = CreateText("Stage", canvas.transform, new Vector2(0.5f, 0.875f), new Vector2(600f, 56f), 30, TextAnchor.MiddleCenter);
            var progressBack = CreateImage("ProgressBack", canvas.transform, new Vector2(0.5f, 0.155f), new Vector2(760f, 36f), new Color(0.12f, 0.10f, 0.08f, 0.78f));
            HandmakeUiSkin.ApplyProgressTrack(progressBack);
            progressFill = CreateImage("ProgressFill", progressBack.transform, new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Color(0.79f, 0.57f, 0.25f, 1f));
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Horizontal;
            progressFill.fillOrigin = 0;
            progressFill.fillAmount = 0f;
            var fillRect = progressFill.rectTransform;
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(1f, 1f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            progressText = CreateText("ProgressText", canvas.transform, new Vector2(0.5f, 0.195f), new Vector2(500f, 45f), 27, TextAnchor.MiddleCenter);
            actionButton = CreateButton(canvas.transform);
            actionText = actionButton.GetComponentInChildren<Text>();
        }

        Button CreateButton(Transform parent)
        {
            var go = new GameObject("ActionButton", typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.055f);
            rect.anchorMax = new Vector2(0.5f, 0.055f);
            rect.sizeDelta = new Vector2(330f, 100f);
            var image = go.GetComponent<Image>();
            image.color = new Color(0.92f, 0.87f, 0.75f, 0.96f);
            HandmakeUiSkin.ApplyButton(image, true);
            var label = CreateText("Label", go.transform, new Vector2(0.5f, 0.5f), new Vector2(330f, 100f), 33, TextAnchor.MiddleCenter);
            label.color = new Color(0.17f, 0.13f, 0.09f, 1f);
            return go.GetComponent<Button>();
        }

        static SpriteRenderer CreateSpriteChild(string name, int sortingOrder, Transform parent)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sortingOrder = sortingOrder;
            HandmakeSpriteUtil.EnsureUnlit(renderer);
            return renderer;
        }

        static Text CreateText(string name, Transform parent, Vector2 anchor, Vector2 size, int fontSize, TextAnchor alignment)
        {
            var go = new GameObject(name, typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.sizeDelta = size;
            var text = go.GetComponent<Text>();
            text.font = InkStone.Shared.UI.UiTheme.SharedFont;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = new Color(0.97f, 0.91f, 0.76f, 1f);
            return text;
        }

        static Image CreateImage(string name, Transform parent, Vector2 anchor, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        void ScaleBackground()
        {
            if (backgroundRenderer == null || backgroundRenderer.sprite == null || TargetCamera == null)
                return;

            // Authored craft scenes own their room backgrounds. Older scenes serialized this
            // renderer as disabled, which exposed the camera clear colour behind the stone.
            backgroundRenderer.enabled = true;
            HandmakeSpriteUtil.EnsureUnlit(backgroundRenderer);
            HandmakeSpriteUtil.ScaleToCoverCamera(backgroundRenderer, TargetCamera);
        }

        static void ScaleWidth(SpriteRenderer renderer, float worldWidth)
        {
            if (renderer == null || renderer.sprite == null)
                return;
            var width = Mathf.Max(0.001f, renderer.sprite.bounds.size.x);
            var scale = worldWidth / width;
            renderer.transform.localScale = new Vector3(scale, scale, 1f);
        }

        void ApplyStoneScale(SpriteRenderer renderer, Sprite sprite, float viewportWidth, float parentWorldScale)
        {
            if (renderer == null || sprite == null)
                return;

            if (!_hasReferenceBounds)
            {
                _referenceVisibleBounds = ResolveVisibleBounds(sprite);
                _hasReferenceBounds = true;
            }
            var availableWidth = viewportWidth;
            var availableHeight = TargetCamera != null ? TargetCamera.orthographicSize * 1.5f : 12f;
            Vector3? center = null;
            if (stoneWorkArea != null && TargetCamera != null)
            {
                var corners = new Vector3[4];
                stoneWorkArea.GetWorldCorners(corners);
                var canvas = stoneWorkArea.GetComponentInParent<Canvas>();
                var uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
                var bottom = RectTransformUtility.WorldToScreenPoint(uiCamera, corners[0]);
                var top = RectTransformUtility.WorldToScreenPoint(uiCamera, corners[2]);
                var distance = Mathf.Abs(TargetCamera.transform.position.z - renderer.transform.position.z);
                var min = TargetCamera.ScreenToWorldPoint(new Vector3(bottom.x, bottom.y, distance));
                var max = TargetCamera.ScreenToWorldPoint(new Vector3(top.x, top.y, distance));
                availableWidth = Mathf.Abs(max.x - min.x);
                availableHeight = Mathf.Abs(max.y - min.y);
                center = (min + max) * .5f;
            }
            var worldScale = Mathf.Min(availableWidth * stoneViewportWidthRatio / Mathf.Max(.01f, _referenceVisibleBounds.size.x),
                availableHeight * .9f / Mathf.Max(.01f, _referenceVisibleBounds.size.y));
            var localScale = worldScale / Mathf.Max(parentWorldScale, 0.001f);
            renderer.transform.localScale = new Vector3(localScale, localScale, 1f);
            if (center.HasValue)
            {
                var target = center.Value - _referenceVisibleBounds.center * worldScale;
                target.z = renderer.transform.position.z;
                renderer.transform.position = target;
            }
            _scaledStoneSprite = sprite;
            _scaledViewportWidth = viewportWidth;
            _scaledParentWorldScale = parentWorldScale;
            if (stoneWorkArea != null) { _scaledWorkRect = stoneWorkArea.rect; _scaledWorkMatrix = stoneWorkArea.localToWorldMatrix; }
            if (TargetCamera != null) { _scaledCameraMatrix = TargetCamera.worldToCameraMatrix; _scaledCameraPixels = TargetCamera.pixelRect; }
        }

        static float ResolveViewportWorldWidth(Camera camera)
        {
            return camera != null && camera.orthographic
                ? camera.orthographicSize * 2f * camera.aspect
                : 10f;
        }

        static float ResolveParentWorldScale(Transform target)
        {
            return target != null && target.parent != null
                ? Mathf.Abs(target.parent.lossyScale.x)
                : 1f;
        }

        static float ResolveVisibleSpriteWidth(Sprite sprite)
        {
            if (sprite == null)
                return 1f;
            var minX = float.PositiveInfinity;
            var maxX = float.NegativeInfinity;
            var path = new System.Collections.Generic.List<Vector2>();
            for (var shapeIndex = 0; shapeIndex < sprite.GetPhysicsShapeCount(); shapeIndex++)
            {
                path.Clear();
                sprite.GetPhysicsShape(shapeIndex, path);
                foreach (var point in path)
                {
                    minX = Mathf.Min(minX, point.x);
                    maxX = Mathf.Max(maxX, point.x);
                }
            }
            var physicsWidth = maxX - minX;
            return physicsWidth > 0.01f ? physicsWidth : Mathf.Max(0.01f, sprite.bounds.size.x);
        }

        static Bounds ResolveVisibleBounds(Sprite sprite)
        {
            var points = new System.Collections.Generic.List<Vector2>();
            var bounds = new Bounds();
            var initialized = false;
            for (var index = 0; index < sprite.GetPhysicsShapeCount(); index++)
            {
                points.Clear();
                sprite.GetPhysicsShape(index, points);
                foreach (var point in points)
                {
                    if (!initialized) { bounds = new Bounds(point, Vector3.zero); initialized = true; }
                    else bounds.Encapsulate(point);
                }
            }
            return initialized ? bounds : sprite.bounds;
        }
    }
}
