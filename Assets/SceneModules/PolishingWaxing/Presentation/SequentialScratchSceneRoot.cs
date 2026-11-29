using System;
using System.Collections;
using System.Threading;
using System.Threading.Tasks;
using InkStone.GameContent.Art;
using InkStone.Global.Contracts.Navigation;
using InkStone.Global.Contracts.Feedback;
using InkStone.SceneModules.Contracts.Common;
using InkStone.SceneModules.PolishingWaxing.Contracts;
using InkStone.SceneModules.CraftPresentation;
using InkStone.Shared;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace InkStone.SceneModules.PolishingWaxing
{
    /// <summary>打磨或上蜡场景的顺序刮除玩法。</summary>
    public sealed class SequentialScratchSceneRoot : MonoBehaviour,
        IPointerDownHandler, IDragHandler, IPointerUpHandler,
        ISceneModule<PolishingWaxingRequest, PolishingWaxingResult>
    {
        public enum CraftMode { Polishing, Waxing }

        private const int CompatibilityScore = 100;
        private const byte AlphaThreshold = 8;
        private const float ReferenceTextureWidth = 512f;

        [Header("工序")]
        [SerializeField] private CraftMode mode;
        [SerializeField, Range(.5f, 1f)] private float completionRatio = .95f;
        [SerializeField, Min(.05f)] private float transitionDelay = .35f;
        [SerializeField, Min(4f)] private float brushRadius = 31f;

        [Header("静态场景控件")]
        [SerializeField] private RectTransform scratchSurface;
        [SerializeField] private RectTransform stoneWorkArea;
        [SerializeField] private Image stoneImage;
        [SerializeField] private Image toolImage;
        [SerializeField] private Image progressFill;
        [SerializeField] private Image.FillMethod progressFillMethod = Image.FillMethod.Horizontal;
        [SerializeField] private int progressFillOrigin = (int)Image.OriginHorizontal.Left;
        [SerializeField] private Image[] layerIndicators;
        [SerializeField] private Text stageLabel;
        [SerializeField] private Text progressLabel;
        [SerializeField] private Text instructionLabel;
        [SerializeField] private Button returnButton;
        [SerializeField] private Image layerCompleteFlash;

        [Header("内容")]
        [SerializeField] private ArtSpriteCatalog artCatalog;

        [Header("反馈")]
        [SerializeField] private ParticleSystem scratchParticles;
        [SerializeField] private ParticleSystem layerCompleteParticles;

        private readonly TaskCompletionSource<PolishingWaxingResult> completion =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private Color32[][] statePixels = Array.Empty<Color32[]>();

        private SceneModuleContext context;
        private PolishingWaxingRequest request;
        private CancellationTokenRegistration cancellationRegistration;
        private Texture2D runtimeTexture;
        private Sprite runtimeSprite;
        private int runtimeWidth;
        private int runtimeHeight;
        private int layerCount = 3;
        private Color32[] workingPixels;
        private bool[] validSamples;
        private bool[] changedSamples;
        private Vector2 previousTexturePoint;
        private int validSampleCount;
        private int changedSampleCount;
        private int activeLayerIndex;
        private float activeLayerProgress;
        private bool pointerActive;
        private bool transitionActive;
        private bool artReady;
        private bool started;
        private bool disposed;
        private ISceneFeedback Feedback => context?.Feedback ?? NullSceneFeedback.Instance;
        private Coroutine transitionRoutine;
        private RectInt referenceAlphaBounds;
        private Vector2 layoutAreaSize;
        private Vector3 layoutAreaCenter;
        private Matrix4x4 layoutAreaToParent;

        public SceneId Id => mode == CraftMode.Polishing ? PolishingSceneId.Value : WaxingSceneId.Value;
        public Task<PolishingWaxingResult> Completion => completion.Task;
        public CraftMode Mode => mode;
        public int ActiveLayerIndex => activeLayerIndex;
        public float ActiveLayerProgress => activeLayerProgress;
        public int LayerCount => layerCount;
        public Image StoneImage => stoneImage;

        public void Initialize(SceneModuleContext sceneContext)
        {
            context = sceneContext ?? throw new ArgumentNullException(nameof(sceneContext));
            if (context.SceneId != Id)
                throw new ArgumentException($"{mode} scene id does not match its navigation context.", nameof(sceneContext));
        }

        public void Initialize(SceneModuleContext sceneContext, PolishingWaxingRequest sceneRequest)
        {
            if (!ReferenceEquals(context, sceneContext))
                throw new InvalidOperationException("Initialize(context) must run before request initialization.");
            request = sceneRequest ?? throw new ArgumentNullException(nameof(sceneRequest));
        }

        void ISceneModule.Start()
        {
            if (started) return;
            if (context == null || request == null)
                throw new InvalidOperationException("The polishing or waxing scene must receive a request before it starts.");
            ValidateRequestStep();
            ValidateAuthoredReferences();
            started = true;
            var sceneCamera = SceneModuleViewport.EnsureCamera(gameObject.scene);
            SceneModuleViewport.EnsureCover(gameObject.scene, "Background");
            var canvas = FindSceneCanvas();
            if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceCamera)
            {
                canvas.worldCamera = sceneCamera;
                sceneCamera.cullingMask |= 1 << canvas.gameObject.layer;
            }

            cancellationRegistration = context.CancellationToken.Register(Cancel);
            try
            {
                BuildRuntimeLayers();
                artReady = true;
                ResetPresentation();
            }
            catch (Exception exception)
            {
                EnterArtError(exception.Message);
            }
        }

        private void Awake()
        {
            if (returnButton != null) returnButton.onClick.AddListener(Cancel);
            if (toolImage != null)
            {
                toolImage.raycastTarget = false;
                toolImage.gameObject.SetActive(false);
            }
            if (layerCompleteFlash != null)
            {
                layerCompleteFlash.raycastTarget = false;
                layerCompleteFlash.gameObject.SetActive(false);
            }
        }

        private void LateUpdate()
        {
            if (!artReady || stoneWorkArea == null) return;
            var centre = stoneWorkArea.TransformPoint(stoneWorkArea.rect.center);
            var areaToParent = scratchSurface.parent.worldToLocalMatrix * stoneWorkArea.localToWorldMatrix;
            if (layoutAreaSize != stoneWorkArea.rect.size || layoutAreaCenter != centre || layoutAreaToParent != areaToParent)
            {
                pointerActive = false;
                if (toolImage != null) toolImage.gameObject.SetActive(false);
                Feedback.StopContact();
                FitScratchSurfaceToSource();
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!CanScratch() ||
                !TryScreenToTexture(eventData.position, eventData.pressEventCamera, out var point, out var localPoint))
                return;
            pointerActive = true;
            previousTexturePoint = point;
            SetToolPosition(localPoint, true);
            ScratchSegment(point, point);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!pointerActive || !CanScratch()) return;
            if (!TryScreenToTexture(eventData.position, eventData.pressEventCamera, out var point, out var localPoint))
            {
                Feedback.StopContact();
                SetToolVisible(false);
                return;
            }
            SetToolPosition(localPoint, true);
            ScratchSegment(previousTexturePoint, point);
            previousTexturePoint = point;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Feedback.StopContact();
            pointerActive = false;
            SetToolVisible(false);
        }

        private void ValidateRequestStep()
        {
            var expected = mode == CraftMode.Polishing ? ProductionStep.Polishing : ProductionStep.Waxing;
            if (request.StartStep != expected)
                throw new InvalidOperationException($"{mode} scene received {request.StartStep} request data.");
        }

        private Canvas FindSceneCanvas()
        {
            foreach (var rootObject in gameObject.scene.GetRootGameObjects())
            {
                var canvas = rootObject.GetComponentInChildren<Canvas>(true);
                if (canvas != null) return canvas;
            }
            return null;
        }

        private void ValidateAuthoredReferences()
        {
            if (scratchSurface == null || stoneImage == null || progressFill == null ||
                stageLabel == null || progressLabel == null || instructionLabel == null || returnButton == null)
                throw new InvalidOperationException($"{mode} scene has missing authored UI references.");
            if (layerIndicators == null || layerIndicators.Length == 0 ||
                Array.Exists(layerIndicators, indicator => indicator == null))
                throw new InvalidOperationException($"{mode} scene requires authored progress indicators.");
        }

        private void BuildRuntimeLayers()
        {
            ReleaseRuntimeLayers();
            var stage = mode == CraftMode.Polishing
                ? ProcessVisualStage.Polishing
                : ProcessVisualStage.Waxing;
            var rawStoneId = request.SourceStone.RawStoneContentId;
            if (!AuthoredProcessArt.TryGetSequence(
                    artCatalog,
                    rawStoneId,
                    request.DesignId,
                    stage,
                    out var frames,
                    out var error))
            {
                throw new InvalidOperationException(error);
            }

            layerCount = frames.Count - 1;
            if (layerIndicators.Length < layerCount)
                throw new InvalidOperationException(
                    $"{mode} has {layerCount} authored transitions but only {layerIndicators.Length} indicators.");

            statePixels = new Color32[frames.Count][];
            for (var stateIndex = 0; stateIndex < frames.Count; stateIndex++)
                statePixels[stateIndex] = ReadStatePixels(frames[stateIndex], stateIndex == 0);

            workingPixels = (Color32[])statePixels[0].Clone();
            referenceAlphaBounds = FindAlphaBounds(statePixels[0], runtimeWidth, runtimeHeight);
            validSamples = new bool[workingPixels.Length];
            changedSamples = new bool[workingPixels.Length];
            validSampleCount = 0;
            for (var index = 0; index < workingPixels.Length; index++)
            {
                var valid = statePixels[layerCount][index].a > AlphaThreshold;
                validSamples[index] = valid;
                if (valid) validSampleCount++;
            }
            if (validSampleCount == 0)
                throw new InvalidOperationException($"{mode} final stone sprite has no visible pixels.");

            runtimeTexture = new Texture2D(runtimeWidth, runtimeHeight, TextureFormat.RGBA32, false, false)
            {
                name = $"{mode}SequentialStone",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            runtimeTexture.SetPixels32(workingPixels);
            runtimeTexture.Apply(false, false);
            runtimeSprite = Sprite.Create(runtimeTexture, new Rect(0f, 0f, runtimeWidth, runtimeHeight),
                new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect);
            runtimeSprite.name = $"{mode} sequential stone";
            stoneImage.sprite = runtimeSprite;
            stoneImage.preserveAspect = false;
            stoneImage.raycastTarget = false;
            FitScratchSurfaceToSource();
        }

        private Color32[] ReadStatePixels(Sprite sourceSprite, bool establishSize)
        {
            var sourceTexture = ReadSprite(sourceSprite);
            if (establishSize)
            {
                runtimeWidth = sourceTexture.width;
                runtimeHeight = sourceTexture.height;
            }
            else if (sourceTexture.width != runtimeWidth || sourceTexture.height != runtimeHeight)
            {
                Destroy(sourceTexture);
                throw new InvalidOperationException(
                    $"{mode} authored process frames must share one canvas size. " +
                    $"Expected {runtimeWidth}x{runtimeHeight}.");
            }

            var result = sourceTexture.GetPixels32();
            Destroy(sourceTexture);
            return result;
        }

        private void FitScratchSurfaceToSource()
        {
            var maximumWidth = stoneWorkArea != null ? stoneWorkArea.rect.width * .8f : 720f;
            var maximumHeight = stoneWorkArea != null ? stoneWorkArea.rect.height * .9f : 1040f;
            var center = scratchSurface.localPosition;
            if (stoneWorkArea != null)
            {
                // Measure and place in the surface parent's coordinates, not the work area's.
                layoutAreaToParent = scratchSurface.parent.worldToLocalMatrix * stoneWorkArea.localToWorldMatrix;
                var area = stoneWorkArea.rect;
                maximumWidth = layoutAreaToParent.MultiplyVector(Vector3.right * area.width).magnitude * .8f;
                maximumHeight = layoutAreaToParent.MultiplyVector(Vector3.up * area.height).magnitude * .9f;
                center = layoutAreaToParent.MultiplyPoint3x4(area.center);
            }
            var alpha = referenceAlphaBounds;
            var scale = Mathf.Min(maximumWidth / alpha.width, maximumHeight / alpha.height);
            scratchSurface.localScale = Vector3.one;
            scratchSurface.localRotation = Quaternion.identity;
            scratchSurface.sizeDelta = new Vector2(runtimeWidth * scale, runtimeHeight * scale);
            if (stoneWorkArea != null)
            {
                layoutAreaSize = stoneWorkArea.rect.size;
                layoutAreaCenter = stoneWorkArea.TransformPoint(stoneWorkArea.rect.center);
                var offset = new Vector3(alpha.center.x - runtimeWidth * scratchSurface.pivot.x,
                    alpha.center.y - runtimeHeight * scratchSurface.pivot.y, 0f) * scale;
                scratchSurface.localPosition = new Vector3(center.x - offset.x, center.y - offset.y, scratchSurface.localPosition.z);
            }
            var stoneRect = stoneImage.rectTransform;
            stoneRect.anchorMin = Vector2.zero;
            stoneRect.anchorMax = Vector2.one;
            stoneRect.offsetMin = Vector2.zero;
            stoneRect.offsetMax = Vector2.zero;
        }

        private static Texture2D ReadSprite(Sprite sprite)
        {
            var width = Mathf.Max(1, Mathf.RoundToInt(sprite.rect.width));
            var height = Mathf.Max(1, Mathf.RoundToInt(sprite.rect.height));
            if (sprite.texture.isReadable)
            {
                var readableRect = sprite.textureRect;
                var sourcePixels = sprite.texture.GetPixels32();
                var pixels = new Color32[width * height];
                var sourceWidth = sprite.texture.width;
                var sourceHeight = sprite.texture.height;
                var startX = Mathf.RoundToInt(readableRect.x);
                var startY = Mathf.RoundToInt(readableRect.y);
                for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                {
                    var sourceX = Mathf.Clamp(
                        startX + Mathf.FloorToInt((x + .5f) / width * readableRect.width),
                        0,
                        sourceWidth - 1);
                    var sourceY = Mathf.Clamp(
                        startY + Mathf.FloorToInt((y + .5f) / height * readableRect.height),
                        0,
                        sourceHeight - 1);
                    pixels[y * width + x] = sourcePixels[sourceY * sourceWidth + sourceX];
                }

                var readableResult = new Texture2D(width, height, TextureFormat.RGBA32, false, false);
                readableResult.SetPixels32(pixels);
                readableResult.Apply(false, false);
                return readableResult;
            }

            var target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            GL.Clear(true, true, Color.clear);
            GL.PushMatrix();
            GL.LoadPixelMatrix(0f, width, 0f, height);
            var textureRect = sprite.textureRect;
            var uv = new Rect(
                textureRect.x / sprite.texture.width,
                textureRect.y / sprite.texture.height,
                textureRect.width / sprite.texture.width,
                textureRect.height / sprite.texture.height);
            Graphics.DrawTexture(new Rect(0f, 0f, width, height), sprite.texture, uv, 0, 0, 0, 0);
            GL.PopMatrix();
            var result = new Texture2D(width, height, TextureFormat.RGBA32, false, false);
            result.ReadPixels(new Rect(0f, 0f, width, height), 0, 0, false);
            result.Apply(false, false);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            return result;
        }

        private static RectInt FindAlphaBounds(Color32[] source, int width, int height)
        {
            var minX = width;
            var minY = height;
            var maxX = -1;
            var maxY = -1;
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                if (source[y * width + x].a <= AlphaThreshold) continue;
                minX = Mathf.Min(minX, x);
                minY = Mathf.Min(minY, y);
                maxX = Mathf.Max(maxX, x);
                maxY = Mathf.Max(maxY, y);
            }
            return maxX >= minX && maxY >= minY
                ? new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1)
                : new RectInt(0, 0, width, height);
        }

        private void ResetPresentation()
        {
            activeLayerIndex = 0;
            activeLayerProgress = 0f;
            changedSampleCount = 0;
            pointerActive = false;
            transitionActive = false;
            Array.Clear(changedSamples, 0, changedSamples.Length);
            Array.Copy(statePixels[0], workingPixels, workingPixels.Length);
            ApplyWorkingPixels();
            ConfigureProgressFill();
            returnButton.interactable = true;
            stoneImage.gameObject.SetActive(true);
            stoneImage.color = Color.white;
            RefreshReadout();
        }

        private bool CanScratch() =>
            started && artReady && !disposed && !transitionActive && !completion.Task.IsCompleted && Time.timeScale > 0f &&
            activeLayerIndex >= 0 && activeLayerIndex < layerCount;

        private void EnterArtError(string detail)
        {
            ReleaseRuntimeLayers();
            artReady = false;
            pointerActive = false;
            transitionActive = false;
            SetToolVisible(false);
            if (stoneImage != null)
            {
                stoneImage.sprite = null;
                stoneImage.gameObject.SetActive(false);
            }
            if (progressFill != null)
                progressFill.fillAmount = 0f;
            if (layerIndicators != null)
                for (var index = 0; index < layerIndicators.Length; index++)
                    if (layerIndicators[index] != null)
                        layerIndicators[index].gameObject.SetActive(false);
            if (stageLabel != null)
                InkStone.Shared.LocalizedText.Set(stageLabel, mode == CraftMode.Polishing ? "打磨资源缺失" : "上蜡资源缺失");
            if (progressLabel != null)
                InkStone.Shared.LocalizedText.Set(progressLabel, "无法开始");
            if (instructionLabel != null)
                InkStone.Shared.LocalizedText.Set(instructionLabel, detail);
            if (returnButton != null)
                returnButton.interactable = true;
            Debug.LogError($"{mode} authored process art is invalid: {detail}", this);
        }

        private bool TryScreenToTexture(
            Vector2 screenPoint, Camera eventCamera, out Vector2 texturePoint, out Vector2 localPoint)
        {
            texturePoint = default;
            localPoint = default;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    scratchSurface, screenPoint, eventCamera, out localPoint))
                return false;
            var rect = scratchSurface.rect;
            if (!rect.Contains(localPoint)) return false;
            var u = Mathf.InverseLerp(rect.xMin, rect.xMax, localPoint.x);
            var v = Mathf.InverseLerp(rect.yMin, rect.yMax, localPoint.y);
            texturePoint = new Vector2(u * (runtimeWidth - 1), v * (runtimeHeight - 1));
            return IsValidSample(Mathf.RoundToInt(texturePoint.x), Mathf.RoundToInt(texturePoint.y));
        }

        private void ScratchSegment(Vector2 from, Vector2 to)
        {
            var distance = Vector2.Distance(from, to);
            var radius = BrushRadiusPixels();
            var stampCount = Mathf.Max(1, Mathf.CeilToInt(distance / Mathf.Max(5f, radius * .32f)));
            var changed = false;
            for (var index = 0; index <= stampCount; index++)
                changed |= StampBrush(Vector2.Lerp(from, to, index / (float)stampCount));
            if (!changed) { Feedback.StopContact(); return; }

            ApplyWorkingPixels();
            activeLayerProgress = changedSampleCount / (float)validSampleCount;
            RefreshReadout();
            EmitScratchFeedback();
            if (activeLayerProgress >= completionRatio) BeginLayerCompletion();
        }

        // Kept for the existing play-mode reflection test.
        private void EraseSegment(Vector2 from, Vector2 to) => ScratchSegment(from, to);

        private bool StampBrush(Vector2 centre)
        {
            var radius = BrushRadiusPixels();
            var minX = Mathf.Max(0, Mathf.FloorToInt(centre.x - radius));
            var maxX = Mathf.Min(runtimeWidth - 1, Mathf.CeilToInt(centre.x + radius));
            var minY = Mathf.Max(0, Mathf.FloorToInt(centre.y - radius));
            var maxY = Mathf.Min(runtimeHeight - 1, Mathf.CeilToInt(centre.y + radius));
            var radiusSquared = radius * radius;
            var changed = false;
            var nextState = statePixels[activeLayerIndex + 1];
            for (var y = minY; y <= maxY; y++)
            for (var x = minX; x <= maxX; x++)
            {
                var dx = x - centre.x;
                var dy = y - centre.y;
                if (dx * dx + dy * dy > radiusSquared || !IsValidSample(x, y)) continue;
                var sampleIndex = y * runtimeWidth + x;
                if (changedSamples[sampleIndex]) continue;
                changedSamples[sampleIndex] = true;
                workingPixels[sampleIndex] = nextState[sampleIndex];
                changedSampleCount++;
                changed = true;
            }
            return changed;
        }

        private bool IsValidSample(int x, int y)
        {
            if (x < 0 || x >= runtimeWidth || y < 0 || y >= runtimeHeight) return false;
            return validSamples[y * runtimeWidth + x];
        }

        private float BrushRadiusPixels() => brushRadius * runtimeWidth / ReferenceTextureWidth;

        private void ApplyWorkingPixels()
        {
            runtimeTexture.SetPixels32(workingPixels);
            runtimeTexture.Apply(false, false);
        }

        private void BeginLayerCompletion()
        {
            if (transitionActive) return;
            Feedback.StopContact();
            pointerActive = false;
            transitionActive = true;
            activeLayerProgress = 1f;
            Array.Copy(statePixels[activeLayerIndex + 1], workingPixels, workingPixels.Length);
            ApplyWorkingPixels();
            SetToolVisible(false);
            RefreshReadout();
            if (transitionRoutine != null) StopCoroutine(transitionRoutine);
            transitionRoutine = StartCoroutine(CompleteLayerRoutine());
        }

        private IEnumerator CompleteLayerRoutine()
        {
            PlayLayerCompleteFeedback();
            yield return new WaitForSecondsRealtime(transitionDelay);
            activeLayerIndex++;
            activeLayerProgress = 0f;
            changedSampleCount = 0;
            Array.Clear(changedSamples, 0, changedSamples.Length);
            transitionRoutine = null;
            if (activeLayerIndex >= layerCount)
            {
                CompleteStage();
                yield break;
            }
            transitionActive = false;
            RefreshReadout();
        }

        private void CompleteStage()
        {
            transitionActive = true;
            returnButton.interactable = false;
            stoneImage.gameObject.SetActive(true);
            stoneImage.color = Color.white;
            InkStone.Shared.LocalizedText.Set(stageLabel, mode == CraftMode.Polishing ? "打磨完成" : "上蜡完成");
            InkStone.Shared.LocalizedText.Set(progressLabel, mode == CraftMode.Waxing ? "{0}%" : "总进度 {0}%", 100);
            progressFill.fillAmount = 1f;
            RefreshLayerIndicators(true);
            InkStone.Shared.LocalizedText.Set(instructionLabel, mode == CraftMode.Polishing ? "正在进入上蜡工序" : "正在生成成品端砚");
            var result = mode == CraftMode.Polishing
                ? PolishingWaxingResult.CompletedPolishing(CompatibilityScore)
                : PolishingWaxingResult.CompletedWaxing(CompatibilityScore);
            completion.TrySetResult(result);
        }

        private void RefreshReadout()
        {
            var displayLayer = Mathf.Clamp(activeLayerIndex + 1, 1, layerCount);
            var layerPercentage = Mathf.Clamp(Mathf.FloorToInt(activeLayerProgress * 100f), 0, 100);
            var overallProgress = Mathf.Clamp01((activeLayerIndex + activeLayerProgress) / layerCount);
            InkStone.Shared.LocalizedText.Set(stageLabel, "第 {0} / {1} 层  ·  当前层 {2}%", displayLayer, layerCount, layerPercentage);
            InkStone.Shared.LocalizedText.Set(progressLabel, mode == CraftMode.Waxing ? "{0}%" : "总进度 {0}%", Mathf.FloorToInt(overallProgress * 100f));
            progressFill.fillAmount = overallProgress;
            RefreshLayerIndicators(false);
            InkStone.Shared.LocalizedText.Set(instructionLabel, mode == CraftMode.Polishing
                ? "滑动磨具，处理当前打磨层"
                : "滑动蜡具，处理当前蜡层");
        }

        private void ConfigureProgressFill()
        {
            if (progressFill == null) return;
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = progressFillMethod;
            progressFill.fillOrigin = progressFillOrigin;
        }

        private void RefreshLayerIndicators(bool completed)
        {
            for (var index = 0; index < layerIndicators.Length; index++)
            {
                layerIndicators[index].gameObject.SetActive(index < layerCount);
                if (index >= layerCount) continue;
                var isComplete = completed || index < activeLayerIndex;
                var isActive = !completed && index == activeLayerIndex;
                layerIndicators[index].color = isComplete
                    ? new Color(.82f, .63f, .22f, 1f)
                    : isActive
                        ? new Color(.92f, .84f, .58f, 1f)
                        : new Color(.24f, .22f, .18f, .62f);
            }
        }

        private void SetToolPosition(Vector2 localPoint, bool visible)
        {
            if (toolImage == null) return;
            toolImage.rectTransform.anchoredPosition = localPoint;
            SetToolVisible(visible);
            if (scratchParticles != null)
                scratchParticles.transform.position = scratchSurface.TransformPoint(localPoint);
        }

        private void SetToolVisible(bool visible)
        {
            if (toolImage != null && toolImage.gameObject.activeSelf != visible)
                toolImage.gameObject.SetActive(visible);
        }

        private void EmitScratchFeedback()
        {
            if (scratchParticles != null) scratchParticles.Emit(2);
            Feedback.ReportContact(mode == CraftMode.Polishing ? FeedbackCue.PolishingContact : FeedbackCue.WaxingContact);
        }

        private void PlayLayerCompleteFeedback()
        {
            if (layerCompleteParticles != null) layerCompleteParticles.Emit(28);
            Feedback.Play(activeLayerIndex == layerCount - 1 ? FeedbackCue.StageComplete : FeedbackCue.LayerComplete);
            if (layerCompleteFlash != null) StartCoroutine(FlashLayerComplete());
        }

        private IEnumerator FlashLayerComplete()
        {
            layerCompleteFlash.gameObject.SetActive(true);
            for (var elapsed = 0f; elapsed < transitionDelay; elapsed += Time.unscaledDeltaTime)
            {
                var color = layerCompleteFlash.color;
                color.a = Mathf.Sin(elapsed / transitionDelay * Mathf.PI) * .6f;
                layerCompleteFlash.color = color;
                yield return null;
            }
            layerCompleteFlash.gameObject.SetActive(false);
        }

        private void Cancel()
        {
            if (disposed || completion.Task.IsCompleted) return;
            Feedback.StopContact();
            transitionActive = true;
            pointerActive = false;
            returnButton.interactable = false;
            completion.TrySetResult(PolishingWaxingResult.Cancelled());
        }

        private void ReleaseRuntimeLayers()
        {
            if (runtimeSprite != null) Destroy(runtimeSprite);
            if (runtimeTexture != null) Destroy(runtimeTexture);
            runtimeSprite = null;
            runtimeTexture = null;
            workingPixels = null;
            validSamples = null;
            changedSamples = null;
            for (var index = 0; index < statePixels.Length; index++) statePixels[index] = null;
            statePixels = Array.Empty<Color32[]>();
            artReady = false;
        }

        private void OnDestroy()
        {
            Dispose();
            ReleaseRuntimeLayers();
        }

        public void Dispose()
        {
            if (disposed) return;
            Feedback.StopContact();
            disposed = true;
            cancellationRegistration.Dispose();
            completion.TrySetResult(PolishingWaxingResult.Cancelled());
        }
    }
}
