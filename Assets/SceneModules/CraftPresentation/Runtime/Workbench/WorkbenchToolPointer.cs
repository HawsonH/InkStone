using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace InkStone.SceneModules.CraftPresentation
{
    public sealed class WorkbenchToolPointer : MonoBehaviour
    {
        [SerializeField] Sprite carvingTool;
        [SerializeField] Sprite polishingTool;
        [SerializeField] Sprite waxingTool;
        [SerializeField] float touchOffsetPixels = 48f;
        [Header("Prefab-visible pointer hierarchy")]
        [SerializeField] Canvas pointerCanvas;
        [SerializeField] RectTransform pointerAnchor;
        [SerializeField] Image toolImage;
        [Header("Normalized sprite hotspots")]
        [SerializeField] Vector2 carvingTipPivot = new Vector2(0.02f, 0.04f);
        [SerializeField] Vector2 polishingTipPivot = new Vector2(0.5f, 0.5f);
        [SerializeField] Vector2 waxingTipPivot = new Vector2(0.5f, 0.5f);
        [SerializeField] Vector2 toolSizePixels = new Vector2(120f, 120f);
        [SerializeField] StoneInteractionSurface interactionSurface;
        Func<bool> _operationAllowed;
        HandmakeWorkbenchStage _stage;

        public void SetOperationAllowed(Func<bool> predicate) => _operationAllowed = predicate;
        public RectTransform PointerAnchor => pointerAnchor;
        public Image ToolImage => toolImage;

        public void Configure(HandmakeWorkbenchStage stage)
        {
            _stage = stage;
            EnsureView();
            toolImage.sprite = SpriteForStage(stage);
            toolImage.rectTransform.pivot = PivotForStage(stage);
            toolImage.enabled = false;
        }

        /// <summary>由 Prefab 构建器调用，使热点层级能在 Prefab 模式直接查看与调整。</summary>
        public void ConfigurePrefabView(Canvas canvas, RectTransform anchor, Image image)
        {
            pointerCanvas = canvas;
            pointerAnchor = anchor;
            toolImage = image;
            if (toolImage != null)
            {
                toolImage.raycastTarget = false;
                toolImage.preserveAspect = true;
                toolImage.rectTransform.sizeDelta = toolSizePixels;
                toolImage.rectTransform.pivot = PivotForStage(_stage);
            }
        }

        void Awake()
        {
            EnsureView();
        }

        void Update()
        {
            EnsureView();
            var pointer = Pointer.current;
            if (pointer == null)
            {
                SetVisible(false);
                return;
            }

            var screenPoint = pointer.position.ReadValue();
            var camera = Camera.main;
            var validPoint = interactionSurface != null && camera != null &&
                interactionSurface.ContainsWorldPoint(camera.ScreenToWorldPoint(screenPoint));
            var pressed = pointer.press.isPressed && Time.timeScale > 0f && validPoint &&
                (_operationAllowed?.Invoke() ?? false);
            SetVisible(pressed);
            if (!pressed)
                return;

            pointerAnchor.position = screenPoint;
        }

        void OnDisable()
        {
            Cursor.visible = true;
        }

        void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
                Cursor.visible = true;
        }

        void SetVisible(bool visible)
        {
            if (toolImage == null)
                return;
            var hasSprite = toolImage.sprite != null;
            toolImage.enabled = visible && hasSprite;
            if (Mouse.current != null)
                Cursor.visible = !(visible && hasSprite);
        }

        Sprite SpriteForStage(HandmakeWorkbenchStage stage)
        {
            if (stage == HandmakeWorkbenchStage.Carving)
                return carvingTool != null ? carvingTool : Resources.Load<Sprite>("HandmakeInkstone/Workbench/Temp/tool_chisel");
            if (stage == HandmakeWorkbenchStage.Polishing)
                return polishingTool != null ? polishingTool : Resources.Load<Sprite>("HandmakeInkstone/Workbench/Temp/tool_polisher");
            return waxingTool != null ? waxingTool : Resources.Load<Sprite>("HandmakeInkstone/Workbench/Temp/tool_wax");
        }

        Vector2 PivotForStage(HandmakeWorkbenchStage stage)
        {
            if (stage == HandmakeWorkbenchStage.Carving)
                return carvingTipPivot;
            if (stage == HandmakeWorkbenchStage.Polishing)
                return polishingTipPivot;
            return waxingTipPivot;
        }

        void EnsureView()
        {
            if (toolImage != null && pointerAnchor != null)
                return;

            if (pointerCanvas == null)
            {
                var namedCanvas = transform.Find("ToolPointerCanvas");
                pointerCanvas = namedCanvas != null
                    ? namedCanvas.GetComponent<Canvas>()
                    : GetComponentInChildren<Canvas>(true);
            }
            if (pointerCanvas != null && pointerAnchor == null)
            {
                var foundAnchor = pointerCanvas.transform.Find("PointerAnchor");
                if (foundAnchor != null)
                    pointerAnchor = foundAnchor as RectTransform;
            }
            if (pointerAnchor != null && toolImage == null)
            {
                var foundIcon = pointerAnchor.Find("ToolIcon");
                if (foundIcon != null)
                    toolImage = foundIcon.GetComponent<Image>();
            }
            if (toolImage != null && pointerAnchor != null)
            {
                ConfigurePrefabView(pointerCanvas, pointerAnchor, toolImage);
                return;
            }

            var canvasGo = new GameObject("ToolPointerCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            pointerCanvas = canvasGo.GetComponent<Canvas>();
            pointerCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            pointerCanvas.sortingOrder = 200;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);

            var anchorGo = new GameObject("PointerAnchor", typeof(RectTransform));
            anchorGo.transform.SetParent(canvasGo.transform, false);
            pointerAnchor = anchorGo.GetComponent<RectTransform>();
            pointerAnchor.anchorMin = pointerAnchor.anchorMax = new Vector2(0.5f, 0.5f);
            pointerAnchor.sizeDelta = Vector2.zero;

            var imageGo = new GameObject("ToolIcon", typeof(Image));
            imageGo.transform.SetParent(anchorGo.transform, false);
            toolImage = imageGo.GetComponent<Image>();
            ConfigurePrefabView(pointerCanvas, pointerAnchor, toolImage);
        }
    }
}
