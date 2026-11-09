using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using InkStone.Global.Contracts.Navigation;
using InkStone.Shared;
using InkStone.SceneModules.PolishingWaxing.Contracts;

namespace InkStone.SceneModules.PolishingWaxing
{
    /// <summary>打磨上蜡场景根节点；保留遮罩交互，只返回工序分数。</summary>
    public sealed class PolishingWaxingSceneRoot : MonoBehaviour,
        IPointerDownHandler, IDragHandler, IPointerUpHandler,
        ISceneModule<PolishingWaxingRequest, PolishingWaxingResult>
    {
        private enum ProcessState
        {
            CoarsePolishing,
            MediumPolishing,
            FinePolishing,
            AwaitingWaxingSwipe,
            WaxingOne,
            WaxingTwo,
            Completed
        }

        private const int TextureWidth = 512;
        private const int TextureHeight = 320;
        private const float BrushRadius = 31f;
        private const int LayerCount = 5;

        [Header("可配置完成与评分规则")]
        [SerializeField, Range(.5f, 1f)] private float completionRatio = .95f;
        [SerializeField] private float[] coarseScoreTimes = { 4f, 5f, 6f, 7f };
        [SerializeField] private float[] coarseScores = { 8f, 7.6f, 6.8f, 5.6f, 4f };
        [SerializeField] private float[] mediumScoreTimes = { 5f, 6f, 7f, 8f };
        [SerializeField] private float[] mediumScores = { 11f, 10.45f, 9.35f, 7.7f, 5.5f };
        [SerializeField] private float[] fineScoreTimes = { 6f, 8f, 10f, 12f };
        [SerializeField] private float[] fineScores = { 16f, 15.2f, 13.6f, 11.2f, 8f };
        [SerializeField] private float[] waxingScoreTimes = { 5f, 6f, 7f, 9f, 11f };
        [SerializeField] private float[] waxingScores = { 25f, 24f, 22f, 20f, 17f, 12f };

        [Header("顶部信息")]
        [SerializeField] private Text stoneNameText;
        [SerializeField] private Text stoneGradeText;
        [SerializeField] private Text draftNameText;
        [SerializeField] private Text completionStateText;
        [SerializeField] private Text polishingScoreText;
        [SerializeField] private Text waxingScoreText;
        [SerializeField] private Text progressText;
        [SerializeField] private Image progressFill;

        [Header("操作区域")]
        [SerializeField] private RectTransform drawingArea;
        [SerializeField] private Image drawingAreaBackground;
        [SerializeField] private RectTransform stoneViewport;
        [SerializeField] private Image completedStoneImage;
        [SerializeField] private Image waxingSecondMaskImage;
        [SerializeField] private Image waxingFirstMaskImage;
        [SerializeField] private Image fineMaskImage;
        [SerializeField] private Image mediumMaskImage;
        [SerializeField] private Image coarseMaskImage;
        [SerializeField] private Image completionGlowImage;
        [SerializeField] private Image brushFeedbackImage;
        [SerializeField] private Text stageHintText;
        [SerializeField] private Text stageRateText;
        [SerializeField] private Text stageTimeText;

        [Header("工具栏")]
        [SerializeField] private RectTransform toolSwipeArea;
        [SerializeField] private RectTransform toolPages;
        [SerializeField] private RectTransform polishingToolPage;
        [SerializeField] private RectTransform waxingToolPage;
        [SerializeField] private Button coarseToolButton;
        [SerializeField] private Button mediumToolButton;
        [SerializeField] private Button fineToolButton;
        [SerializeField] private Button waxingToolOneButton;
        [SerializeField] private Button waxingToolTwoButton;
        [SerializeField] private Button nextToolbarButton;
        [SerializeField] private Image coarseToolImage;
        [SerializeField] private Image mediumToolImage;
        [SerializeField] private Image fineToolImage;
        [SerializeField] private Image waxingToolOneImage;
        [SerializeField] private Image waxingToolTwoImage;

        [Header("操作按钮和反馈")]
        [SerializeField] private Button returnButton;
        [SerializeField] private Button settlementButton;
        [SerializeField] private CanvasGroup feedbackPanel;
        [SerializeField] private Text feedbackText;
        [SerializeField] private Button feedbackCloseButton;

        private static readonly string[] LayerNames = { "粗磨", "中磨", "细磨", "上蜡第一层", "上蜡第二层" };
        private static readonly string[] StageHints =
        {
            "阶段 1：使用粗磨工具擦除表层",
            "阶段 2：使用中磨工具擦除中层",
            "阶段 3：使用细磨工具擦除细层",
            "上蜡阶段 1：使用上蜡工具 1 擦除第一层",
            "上蜡阶段 2：使用上蜡工具 2 擦除第二层"
        };
        private static readonly Color ToolIdle = new Color(.10f, .25f, .22f, 1f);
        private static readonly Color ToolSelected = new Color(.69f, .16f, .12f, 1f);
        private static readonly Color ToolLocked = new Color(.16f, .18f, .17f, .72f);

        private readonly Texture2D[] maskTextures = new Texture2D[LayerCount];
        private readonly Sprite[] maskSprites = new Sprite[LayerCount];
        private readonly Color32[][] maskPixels = new Color32[LayerCount][];
        private readonly bool[][] erasedSamples = new bool[LayerCount][];
        private readonly bool[] validStoneSamples = new bool[TextureWidth * TextureHeight];
        private readonly int[] erasedCounts = new int[LayerCount];
        private readonly float[] eraseRates = new float[LayerCount];
        private readonly float[] polishingTimes = new float[3];
        private readonly float[] polishingScores = new float[3];
        private readonly bool[] layerCompleted = new bool[LayerCount];
        private readonly bool[] polishingTimerStarted = new bool[3];

        private Image[] maskImages;
        private Button[] polishingButtons;
        private Image[] polishingButtonImages;
        private Button[] waxingButtons;
        private Image[] waxingButtonImages;
        private ProcessState state;
        private int selectedLayer;
        private int validSampleCount;
        private bool erasePointerActive;
        private bool swipePointerActive;
        private bool transitionActive;
        private bool applicationPaused;
        private bool waxingTimerStarted;
        private Vector2 previousTexturePoint;
        private Vector2 swipeStartScreenPoint;
        private Vector2 toolPagesStartPosition;
        private float waxingElapsed;
        private float waxingLockedTime;
        private float waxingRawScore;
        private float shownProgress;
        private float brushFeedbackAlpha;
        private float toolPageWidth;
        private Texture2D completedTexture;
        private Sprite completedSprite;
        private readonly List<Sprite> runtimeArtworkSprites = new List<Sprite>();
        private Font runtimeChineseFont;
        private Coroutine transitionRoutine;
        private Coroutine feedbackRoutine;
        private readonly TaskCompletionSource<PolishingWaxingResult> completion =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private SceneModuleContext context;
        private PolishingWaxingRequest request;
        private CancellationTokenRegistration cancellationRegistration;
        private bool requestReady;
        private bool presentationReady;
        private bool requestPresentationApplied;

        public SceneId Id => PolishingWaxingSceneId.Value;
        public Task<PolishingWaxingResult> Completion => completion.Task;

        public void Initialize(SceneModuleContext sceneContext)
        {
            context = sceneContext ?? throw new ArgumentNullException(nameof(sceneContext));
            if (context.SceneId != Id) throw new ArgumentException("PolishingWaxing scene id does not match its navigation context.", nameof(sceneContext));
        }

        public void Initialize(SceneModuleContext sceneContext, PolishingWaxingRequest sceneRequest)
        {
            if (!ReferenceEquals(context, sceneContext)) throw new InvalidOperationException("Initialize(context) must run before request initialization.");
            request = sceneRequest ?? throw new ArgumentNullException(nameof(sceneRequest));
        }

        void ISceneModule.Start()
        {
            if (context == null || request == null) throw new InvalidOperationException("PolishingWaxing must receive a request before it starts.");
            SceneModuleViewport.EnsureCamera(gameObject.scene);
            SceneModuleViewport.EnsureCover(gameObject.scene, "OpaqueInkBackground", "Background");
            cancellationRegistration = context.CancellationToken.Register(() => completion.TrySetResult(PolishingWaxingResult.Cancelled()));
            requestReady = true;
            TryApplyRequestPresentation();
        }
        private void Awake()
        {
            maskImages = new[] { coarseMaskImage, mediumMaskImage, fineMaskImage, waxingFirstMaskImage, waxingSecondMaskImage };
            polishingButtons = new[] { coarseToolButton, mediumToolButton, fineToolButton };
            polishingButtonImages = new[] { coarseToolImage, mediumToolImage, fineToolImage };
            waxingButtons = new[] { waxingToolOneButton, waxingToolTwoButton };
            waxingButtonImages = new[] { waxingToolOneImage, waxingToolTwoImage };
            CreateRuntimeStoneSprites();
            BindButtons();
        }

        private IEnumerator Start()
        {
            ReplaceFontsForChineseText();
            yield return null;
            Canvas.ForceUpdateCanvases();
            ApplyArtworkPresentation();
            toolPageWidth = Mathf.Max(1f, toolSwipeArea.rect.width);
            presentationReady = true;
            TryApplyRequestPresentation();
        }

        private void Update()
        {
            if (!applicationPaused && !feedbackPanel.gameObject.activeSelf)
            {
                if (selectedLayer >= 0 && selectedLayer < 3 && polishingTimerStarted[selectedLayer] && !layerCompleted[selectedLayer])
                    polishingTimes[selectedLayer] += Time.unscaledDeltaTime;
                if (waxingTimerStarted && (state == ProcessState.WaxingOne || state == ProcessState.WaxingTwo))
                    waxingElapsed += Time.unscaledDeltaTime;
            }

            var targetProgress = CalculateTotalProgress();
            shownProgress = Mathf.MoveTowards(shownProgress, targetProgress, Time.unscaledDeltaTime * .9f);
            progressFill.fillAmount = shownProgress;
            InkStone.Shared.LocalizedText.Set(progressText, $"进度条  {Mathf.RoundToInt(shownProgress * 100f)}%");
            RefreshStageReadout();

            if (brushFeedbackImage != null)
            {
                brushFeedbackAlpha = Mathf.MoveTowards(brushFeedbackAlpha, 0f, Time.unscaledDeltaTime * 4.5f);
                var color = brushFeedbackImage.color;
                color.a = brushFeedbackAlpha;
                brushFeedbackImage.color = color;
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            applicationPaused = pauseStatus;
        }

        /// <summary>将既有玩法节点换成端砚工坊的统一石框美术，不改动擦除遮罩与按钮事件。</summary>
        private void ApplyArtworkPresentation()
        {
            ApplyImageArtwork("OpaqueInkBackground", "CarvingUI/CarvingBackground", false, false);
            SetImageAlpha("Header", 0f);
            SetImageAlpha("ToolArea", 0f);
            SetImageAlpha("ActionArea", 0f);
            SetImageAlpha("TopInkWash", 0f);
            SetImageAlpha("BottomInkWash", 0f);
            SetImageAlpha("GoldTopRule", 0f);
            SetImageAlpha("GoldRule", 0f);

            ApplyArtworkToText("StoneName", "PolishingWaxingUI/Buttons/ZiduanTitle", true, false);
            ApplyImageArtwork("ProgressBack", "CarvingUI/Frames/ProgressFrame", false, true);
            ConfigureProgressArtwork();

            ApplyImageArtwork("ProcessFrame", "CarvingUI/Frames/MainFrame", false, true);
            SetImageAlpha("DrawingArea", 0f);

            ApplyButtonArtwork(coarseToolButton, "PolishingWaxingUI/Buttons/GrindingTool1");
            ApplyButtonArtwork(mediumToolButton, "PolishingWaxingUI/Buttons/GrindingTool2");
            ApplyButtonArtwork(fineToolButton, "PolishingWaxingUI/Buttons/GrindingTool3");
            ApplyButtonArtwork(waxingToolOneButton, "PolishingWaxingUI/Buttons/WaxTool1");
            ApplyButtonArtwork(waxingToolTwoButton, "PolishingWaxingUI/Buttons/WaxTool2");
            ApplyButtonArtwork(nextToolbarButton, "PolishingWaxingUI/Buttons/SwipeToWax");
            ApplyButtonArtwork(returnButton, "CarvingUI/Buttons/Return");
            ApplyButtonArtwork(settlementButton, "CarvingUI/Buttons/Store");

            HideTextObjects("Title", "StoneGrade", "DraftName", "CompletionState", "PolishingScore",
                "WaxingScore", "ToolTitle", "StageHint", "StageRate", "StageTime");
            RemovePlainGreenBackgrounds();
        }

        private void RemovePlainGreenBackgrounds()
        {
            // 旧场景存在多个没有 Sprite 的深绿 Image（不仅是 Header）。这些节点只是
            // 原型期的纯色底，不是玩法遮罩；带有端砚图、按钮图和工艺图的节点不会命中。
            foreach (var image in GetUiRoot().GetComponentsInChildren<Image>(true))
            {
                if (image.sprite != null) continue;
                var color = image.color;
                if (color.a <= 0f || color.g <= color.r * 1.25f || color.g <= color.b * 1.05f) continue;
                color.a = 0f;
                image.color = color;
            }
        }

        private void ConfigureProgressArtwork()
        {
            if (progressFill == null) return;
            var rect = progressFill.rectTransform;
            rect.anchorMin = new Vector2(.08f, .30f);
            rect.anchorMax = new Vector2(.92f, .70f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Horizontal;
            progressFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            progressFill.color = new Color(.86f, .64f, .25f, .95f);
            if (progressText == null) return;
            progressText.enabled = true;
            progressText.alignment = TextAnchor.MiddleCenter;
            progressText.fontStyle = FontStyle.Bold;
            progressText.color = new Color(.13f, .12f, .10f, 1f);
        }

        private void ApplyImageArtwork(string objectName, string resourcePath, bool preserveAspect, bool sliced)
        {
            var target = FindObjectTransform(objectName);
            if (target != null) ApplySprite(target.GetComponent<Image>(), resourcePath, preserveAspect, sliced);
        }

        private void ApplyArtworkToText(string objectName, string resourcePath, bool preserveAspect, bool sliced)
        {
            var target = FindObjectTransform(objectName);
            if (target == null) return;
            var image = target.GetComponent<Image>();
            if (image == null)
            {
                var artwork = target.Find("Artwork");
                if (artwork == null)
                {
                    var artworkObject = new GameObject("Artwork", typeof(RectTransform), typeof(Image));
                    artworkObject.transform.SetParent(target, false);
                    artwork = artworkObject.transform;
                    var rect = artwork.GetComponent<RectTransform>();
                    rect.anchorMin = Vector2.zero;
                    rect.anchorMax = Vector2.one;
                    rect.offsetMin = Vector2.zero;
                    rect.offsetMax = Vector2.zero;
                    artwork.SetAsFirstSibling();
                }
                image = artwork.GetComponent<Image>();
            }
            image.raycastTarget = false;
            ApplySprite(image, resourcePath, preserveAspect, sliced);
            foreach (var text in target.GetComponents<Text>()) text.enabled = false;
        }

        private void ApplyButtonArtwork(Button button, string resourcePath)
        {
            if (button == null) return;
            ApplySprite(button.GetComponent<Image>(), resourcePath, true, false);
            foreach (var text in button.GetComponentsInChildren<Text>(true)) text.enabled = false;
        }

        private void ApplySprite(Image image, string resourcePath, bool preserveAspect, bool sliced)
        {
            if (image == null) return;
            var sprites = Resources.LoadAll<Sprite>(resourcePath);
            if (sprites.Length > 0 && sprites[0] != null)
            {
                image.sprite = sprites[0];
            }
            else
            {
                var texture = Resources.Load<Texture2D>(resourcePath);
                if (texture == null)
                {
                    Debug.LogWarning($"[PolishingWaxing] Missing artwork at Resources/{resourcePath}.");
                    return;
                }
                var border = resourcePath.Contains("MainFrame", StringComparison.Ordinal)
                    ? new Vector4(110f, 110f, 110f, 110f)
                    : resourcePath.Contains("ProgressFrame", StringComparison.Ordinal)
                        ? new Vector4(90f, 90f, 90f, 90f)
                        : Vector4.zero;
                var sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(.5f, .5f), 100f, 0u, SpriteMeshType.FullRect, border);
                runtimeArtworkSprites.Add(sprite);
                image.sprite = sprite;
            }
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.preserveAspect = preserveAspect;
            image.color = Color.white;
        }

        private void SetImageAlpha(string objectName, float alpha)
        {
            var target = FindObjectTransform(objectName);
            var image = target == null ? null : target.GetComponent<Image>();
            if (image == null) return;
            var color = image.color;
            color.a = alpha;
            image.color = color;
        }

        private void HideTextObjects(params string[] objectNames)
        {
            foreach (var text in GetUiRoot().GetComponentsInChildren<Text>(true))
            {
                foreach (var objectName in objectNames)
                {
                    if (text.name != objectName) continue;
                    text.enabled = false;
                    break;
                }
            }
        }

        private Transform FindObjectTransform(string objectName)
        {
            foreach (var candidate in GetUiRoot().GetComponentsInChildren<Transform>(true))
                if (candidate.name == objectName) return candidate;
            return null;
        }

        private Transform GetUiRoot()
        {
            var canvas = GetComponentInParent<Canvas>();
            return canvas != null ? canvas.transform : transform.root;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (state == ProcessState.AwaitingWaxingSwipe && RectTransformUtility.RectangleContainsScreenPoint(toolSwipeArea, eventData.position, null))
            {
                swipePointerActive = true;
                swipeStartScreenPoint = eventData.position;
                toolPagesStartPosition = toolPages.anchoredPosition;
                return;
            }

            if (!CanErase()) return;
            if (!TryScreenToTexture(eventData.position, out var texturePoint)) return;
            erasePointerActive = true;
            previousTexturePoint = texturePoint;
            EraseSegment(texturePoint, texturePoint);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (swipePointerActive)
            {
                var delta = eventData.position - swipeStartScreenPoint;
                var x = Mathf.Clamp(delta.x, -toolPageWidth, 0f);
                toolPages.anchoredPosition = toolPagesStartPosition + Vector2.right * x;
                return;
            }

            if (!erasePointerActive || !CanErase()) return;
            if (!TryScreenToTexture(eventData.position, out var texturePoint)) return;
            EraseSegment(previousTexturePoint, texturePoint);
            previousTexturePoint = texturePoint;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            erasePointerActive = false;
            if (!swipePointerActive) return;
            swipePointerActive = false;
            var delta = eventData.position - swipeStartScreenPoint;
            var accepted = delta.x <= -toolPageWidth * .2f && Mathf.Abs(delta.x) > Mathf.Abs(delta.y) * 1.25f;
            StartCoroutine(SettleToolPages(accepted));
        }

        private IEnumerator SettleToolPages(bool showWaxing)
        {
            transitionActive = true;
            RefreshTools();
            var start = toolPages.anchoredPosition;
            var target = showWaxing ? new Vector2(-toolPageWidth, start.y) : new Vector2(0f, start.y);
            for (var elapsed = 0f; elapsed < .24f; elapsed += Time.unscaledDeltaTime)
            {
                var t = Mathf.SmoothStep(0f, 1f, elapsed / .24f);
                toolPages.anchoredPosition = Vector2.Lerp(start, target, t);
                yield return null;
            }
            toolPages.anchoredPosition = target;
            transitionActive = false;
            if (!showWaxing)
            {
                RefreshTools();
                yield break;
            }
            state = ProcessState.WaxingOne;
            selectedLayer = 3;
            InkStone.Shared.LocalizedText.Set(stageHintText, StageHints[3]);
            RefreshTools();
            yield return Pulse(stoneViewport, 1.025f, .22f);
        }

        private bool CanErase()
        {
            if (transitionActive || selectedLayer < 0 || selectedLayer >= LayerCount || layerCompleted[selectedLayer]) return false;
            if (selectedLayer < 3) return (int)state == selectedLayer;
            return state == ProcessState.WaxingOne && selectedLayer == 3 || state == ProcessState.WaxingTwo && selectedLayer == 4;
        }

        private bool TryScreenToTexture(Vector2 screenPoint, out Vector2 texturePoint)
        {
            texturePoint = default;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(stoneViewport, screenPoint, null, out var localPoint)) return false;
            var rect = stoneViewport.rect;
            if (!rect.Contains(localPoint)) return false;
            var u = Mathf.InverseLerp(rect.xMin, rect.xMax, localPoint.x);
            var v = Mathf.InverseLerp(rect.yMin, rect.yMax, localPoint.y);
            texturePoint = new Vector2(u * (TextureWidth - 1), v * (TextureHeight - 1));
            MoveBrushFeedback(localPoint);
            return IsValidStoneSample(Mathf.RoundToInt(texturePoint.x), Mathf.RoundToInt(texturePoint.y));
        }

        private void EraseSegment(Vector2 from, Vector2 to)
        {
            var distance = Vector2.Distance(from, to);
            var count = Mathf.Max(1, Mathf.CeilToInt(distance / Mathf.Max(5f, BrushRadius * .32f)));
            var changed = false;
            for (var i = 0; i <= count; i++) changed |= StampBrush(Vector2.Lerp(from, to, i / (float)count));
            if (!changed) return;

            if (selectedLayer < 3)
                polishingTimerStarted[selectedLayer] = true;
            else
                waxingTimerStarted = true;

            maskTextures[selectedLayer].SetPixels32(maskPixels[selectedLayer]);
            maskTextures[selectedLayer].Apply(false, false);
            eraseRates[selectedLayer] = erasedCounts[selectedLayer] / (float)validSampleCount;
            brushFeedbackAlpha = .9f;
            if (eraseRates[selectedLayer] >= completionRatio) CompleteCurrentLayer();
        }

        private bool StampBrush(Vector2 centre)
        {
            var minX = Mathf.Max(0, Mathf.FloorToInt(centre.x - BrushRadius));
            var maxX = Mathf.Min(TextureWidth - 1, Mathf.CeilToInt(centre.x + BrushRadius));
            var minY = Mathf.Max(0, Mathf.FloorToInt(centre.y - BrushRadius));
            var maxY = Mathf.Min(TextureHeight - 1, Mathf.CeilToInt(centre.y + BrushRadius));
            var radiusSquared = BrushRadius * BrushRadius;
            var changed = false;
            for (var y = minY; y <= maxY; y++)
            for (var x = minX; x <= maxX; x++)
            {
                var dx = x - centre.x;
                var dy = y - centre.y;
                if (dx * dx + dy * dy > radiusSquared || !IsValidStoneSample(x, y)) continue;
                var index = y * TextureWidth + x;
                if (erasedSamples[selectedLayer][index]) continue;
                erasedSamples[selectedLayer][index] = true;
                maskPixels[selectedLayer][index].a = 0;
                erasedCounts[selectedLayer]++;
                changed = true;
            }
            return changed;
        }

        private void CompleteCurrentLayer()
        {
            var completedLayer = selectedLayer;
            if (layerCompleted[completedLayer]) return;
            erasePointerActive = false;
            layerCompleted[completedLayer] = true;
            eraseRates[completedLayer] = 1f;

            if (completedLayer < 3)
            {
                var times = completedLayer == 0 ? coarseScoreTimes : completedLayer == 1 ? mediumScoreTimes : fineScoreTimes;
                var scores = completedLayer == 0 ? coarseScores : completedLayer == 1 ? mediumScores : fineScores;
                polishingScores[completedLayer] = ScoreByThresholds(polishingTimes[completedLayer], times, scores);
                RefreshScores();
            }
            else if (completedLayer == 4)
            {
                waxingLockedTime = waxingElapsed;
                waxingRawScore = Mathf.Clamp(ScoreByThresholds(waxingLockedTime, waxingScoreTimes, waxingScores), 0f, 25f);
                waxingTimerStarted = false;
                RefreshScores();
            }

            transitionActive = true;
            if (transitionRoutine != null) StopCoroutine(transitionRoutine);
            transitionRoutine = StartCoroutine(CompleteLayerRoutine(completedLayer));
        }

        private IEnumerator CompleteLayerRoutine(int completedLayer)
        {
            var image = maskImages[completedLayer];
            var original = image.color;
            for (var elapsed = 0f; elapsed < .35f; elapsed += Time.unscaledDeltaTime)
            {
                var color = original;
                color.a = 1f - elapsed / .35f;
                image.color = color;
                yield return null;
            }
            image.gameObject.SetActive(false);
            image.color = original;
            transitionActive = false;

            if (completedLayer < 2)
            {
                selectedLayer = completedLayer + 1;
                state = (ProcessState)selectedLayer;
                InkStone.Shared.LocalizedText.Set(stageHintText, StageHints[selectedLayer]);
                RefreshTools();
                yield return Pulse(stoneViewport, 1.025f, .22f);
            }
            else if (completedLayer == 2)
            {
                selectedLayer = -1;
                state = ProcessState.AwaitingWaxingSwipe;
                InkStone.Shared.LocalizedText.Set(stageHintText, "打磨已完成，请点击“← 上蜡”或在工具栏向左滑动");
                InkStone.Shared.LocalizedText.Set(stageRateText, "打磨完成度：100%");
                InkStone.Shared.LocalizedText.Set(stageTimeText, "打磨各阶段耗时与得分均已锁定");
                RefreshTools();
                yield return Pulse(toolSwipeArea, 1.025f, .28f);
            }
            else if (completedLayer == 3)
            {
                selectedLayer = 4;
                state = ProcessState.WaxingTwo;
                InkStone.Shared.LocalizedText.Set(stageHintText, StageHints[4]);
                RefreshTools();
                yield return Pulse(stoneViewport, 1.025f, .22f);
            }
            else
            {
                selectedLayer = -1;
                state = ProcessState.Completed;
                settlementButton.interactable = true;
                InkStone.Shared.LocalizedText.Set(stageHintText, "打磨与上蜡均已完成，最终完成端砚已显现");
                InkStone.Shared.LocalizedText.Set(stageRateText, "全部工序完成度：100%");
                InkStone.Shared.LocalizedText.Set(stageTimeText, $"上蜡总用时：{waxingLockedTime:0.0} 秒（已锁定）");
                RefreshTools();
                yield return CompletionCelebration();
            }
            transitionRoutine = null;
        }

        private void SelectPolishingTool(int index)
        {
            if (transitionActive || index != selectedLayer || index >= 3) return;
            StartCoroutine(Pulse(polishingButtons[index].transform, 1.06f, .16f));
        }

        private void SelectWaxingTool(int index)
        {
            var layer = index + 3;
            if (transitionActive || layer != selectedLayer) return;
            StartCoroutine(Pulse(waxingButtons[index].transform, 1.06f, .16f));
        }

        private void ShowWaxingToolbar()
        {
            if (transitionActive || state != ProcessState.AwaitingWaxingSwipe) return;
            swipePointerActive = false;
            StartCoroutine(SettleToolPages(true));
        }

        private void RefreshTools()
        {
            for (var i = 0; i < polishingButtons.Length; i++)
            {
                var current = selectedLayer == i && i < 3;
                polishingButtons[i].interactable = current && !transitionActive;
                ApplyToolArtworkState(polishingButtonImages[i], polishingButtons[i], current,
                    layerCompleted[i] || i > selectedLayer);
            }
            for (var i = 0; i < waxingButtons.Length; i++)
            {
                var layer = i + 3;
                var current = selectedLayer == layer;
                waxingButtons[i].interactable = current && !transitionActive;
                ApplyToolArtworkState(waxingButtonImages[i], waxingButtons[i], current,
                    layerCompleted[layer] || layer > selectedLayer);
            }
            nextToolbarButton.interactable = state == ProcessState.AwaitingWaxingSwipe && !transitionActive;
        }

        private static void ApplyToolArtworkState(Image image, Button button, bool selected, bool locked)
        {
            if (image == null || button == null) return;
            image.color = locked ? new Color(1f, 1f, 1f, .45f) : Color.white;
            button.transform.localScale = selected ? Vector3.one * 1.04f : Vector3.one;
        }

        private void RefreshStageReadout()
        {
            if (selectedLayer < 0 || state == ProcessState.Completed || state == ProcessState.AwaitingWaxingSwipe) return;
            InkStone.Shared.LocalizedText.Set(stageRateText, $"{LayerNames[selectedLayer]}完成度：{Mathf.FloorToInt(eraseRates[selectedLayer] * 100f)}%");
            InkStone.Shared.LocalizedText.Set(stageTimeText, selectedLayer < 3
                ? $"{LayerNames[selectedLayer]}用时：{polishingTimes[selectedLayer]:0.0} 秒"
                : $"上蜡总用时：{waxingElapsed:0.0} 秒");
        }

        private void RefreshScores()
        {
            var polishing = Mathf.Clamp(polishingScores[0] + polishingScores[1] + polishingScores[2], 0f, 35f);
            InkStone.Shared.LocalizedText.Set(polishingScoreText, $"打磨原始分：{FormatScore(polishing)} / 35");
            InkStone.Shared.LocalizedText.Set(waxingScoreText, $"上蜡原始分：{FormatScore(waxingRawScore)} / 25");
        }

        private float CalculateTotalProgress()
        {
            var sum = 0f;
            for (var i = 0; i < LayerCount; i++) sum += layerCompleted[i] ? 1f : eraseRates[i];
            return Mathf.Clamp01(sum / LayerCount);
        }

        private static float ScoreByThresholds(float elapsed, float[] thresholds, float[] scores)
        {
            if (thresholds == null || scores == null || scores.Length != thresholds.Length + 1) return 0f;
            for (var i = 0; i < thresholds.Length; i++) if (elapsed <= thresholds[i]) return scores[i];
            return scores[scores.Length - 1];
        }

        private static string FormatScore(float score)
        {
            return Mathf.Approximately(score, Mathf.Round(score)) ? score.ToString("0.0") : score.ToString("0.##");
        }

        private void BindButtons()
        {
            coarseToolButton.onClick.AddListener(() => SelectPolishingTool(0));
            mediumToolButton.onClick.AddListener(() => SelectPolishingTool(1));
            fineToolButton.onClick.AddListener(() => SelectPolishingTool(2));
            waxingToolOneButton.onClick.AddListener(() => SelectWaxingTool(0));
            waxingToolTwoButton.onClick.AddListener(() => SelectWaxingTool(1));
            nextToolbarButton.onClick.AddListener(ShowWaxingToolbar);
            returnButton.onClick.AddListener(() => completion.TrySetResult(PolishingWaxingResult.Cancelled()));
            settlementButton.onClick.AddListener(OnSettlement);
            feedbackCloseButton.onClick.AddListener(HideFeedback);
        }

        private void OnSettlement()
        {
            if (state != ProcessState.Completed) return;
            var waxingScore = Mathf.RoundToInt(Mathf.Clamp(waxingRawScore, 0f, 25f));
            if (request != null && request.StartStep == InkStone.SceneModules.Contracts.Common.ProductionStep.Waxing)
            {
                completion.TrySetResult(PolishingWaxingResult.CompletedWaxing(waxingScore));
                return;
            }

            completion.TrySetResult(PolishingWaxingResult.CompletedBoth(
                Mathf.RoundToInt(Mathf.Clamp(polishingScores[0] + polishingScores[1] + polishingScores[2], 0f, 35f)),
                waxingScore));
        }

        private void ShowFeedback(string message)
        {
            InkStone.Shared.LocalizedText.Set(feedbackText, message);
            if (feedbackRoutine != null) StopCoroutine(feedbackRoutine);
            feedbackRoutine = StartCoroutine(ShowFeedbackRoutine());
        }

        private IEnumerator ShowFeedbackRoutine()
        {
            feedbackPanel.gameObject.SetActive(true);
            feedbackPanel.blocksRaycasts = true;
            feedbackPanel.interactable = true;
            for (var elapsed = 0f; elapsed < .2f; elapsed += Time.unscaledDeltaTime)
            {
                var t = elapsed / .2f;
                feedbackPanel.alpha = t;
                feedbackPanel.transform.localScale = Vector3.one * Mathf.Lerp(.9f, 1f, t);
                yield return null;
            }
            feedbackPanel.alpha = 1f;
            feedbackPanel.transform.localScale = Vector3.one;
            feedbackRoutine = null;
        }

        private void HideFeedback()
        {
            if (!feedbackPanel.gameObject.activeSelf) return;
            if (feedbackRoutine != null) StopCoroutine(feedbackRoutine);
            feedbackRoutine = StartCoroutine(HideFeedbackRoutine());
        }

        private IEnumerator HideFeedbackRoutine()
        {
            feedbackPanel.blocksRaycasts = false;
            feedbackPanel.interactable = false;
            var startAlpha = feedbackPanel.alpha;
            for (var elapsed = 0f; elapsed < .16f; elapsed += Time.unscaledDeltaTime)
            {
                var t = elapsed / .16f;
                feedbackPanel.alpha = Mathf.Lerp(startAlpha, 0f, t);
                feedbackPanel.transform.localScale = Vector3.one * Mathf.Lerp(1f, .94f, t);
                yield return null;
            }
            feedbackPanel.alpha = 0f;
            feedbackPanel.gameObject.SetActive(false);
            feedbackPanel.transform.localScale = Vector3.one;
            feedbackRoutine = null;
        }

        private void TryApplyRequestPresentation()
        {
            if (!requestReady || !presentationReady || requestPresentationApplied) return;
            requestPresentationApplied = true;
            ResetPresentation();
        }

        private void ResetPresentation()
        {
            for (var index = 0; index < LayerCount; index++)
            {
                layerCompleted[index] = false;
                eraseRates[index] = 0f;
                erasedCounts[index] = 0;
                maskImages[index].gameObject.SetActive(true);
            }
            for (var index = 0; index < polishingTimes.Length; index++)
            {
                polishingTimes[index] = 0f;
                polishingScores[index] = 0f;
                polishingTimerStarted[index] = false;
            }

            transitionActive = false;
            erasePointerActive = false;
            swipePointerActive = false;
            waxingTimerStarted = false;
            waxingElapsed = 0f;
            waxingLockedTime = 0f;
            waxingRawScore = 0f;
            shownProgress = 0f;
            toolPages.anchoredPosition = Vector2.zero;
            InkStone.Shared.LocalizedText.Set(stoneNameText, $"石头名称：{request.SourceStone.DisplayName}");
            InkStone.Shared.LocalizedText.Set(stoneGradeText, $"品级：{request.SourceStone.GradeDisplayName}");
            InkStone.Shared.LocalizedText.Set(draftNameText, $"设计稿：{request.DesignDisplayName}");
            InkStone.Shared.LocalizedText.Set(completionStateText, "前置状态：已完成");
            progressFill.fillAmount = 0f;
            settlementButton.interactable = false;
            feedbackPanel.alpha = 0f;
            feedbackPanel.gameObject.SetActive(false);
            completionGlowImage.gameObject.SetActive(false);

            if (request.StartStep == InkStone.SceneModules.Contracts.Common.ProductionStep.Waxing)
            {
                for (var index = 0; index < 3; index++)
                {
                    layerCompleted[index] = true;
                    eraseRates[index] = 1f;
                    maskImages[index].gameObject.SetActive(false);
                }

                foreach (var score in request.CompletedScores)
                {
                    if (score.Step == InkStone.SceneModules.Contracts.Common.ProductionStep.Polishing)
                    {
                        polishingScores[0] = score.Score;
                        break;
                    }
                }

                state = ProcessState.WaxingOne;
                selectedLayer = 3;
                toolPages.anchoredPosition = new Vector2(-toolPageWidth, 0f);
                InkStone.Shared.LocalizedText.Set(stageHintText, StageHints[3]);
                InkStone.Shared.LocalizedText.Set(stageRateText, "上蜡第一层完成度：0%");
                InkStone.Shared.LocalizedText.Set(stageTimeText, "打磨已完成，继续上蜡。");
            }
            else
            {
                state = ProcessState.CoarsePolishing;
                selectedLayer = 0;
                InkStone.Shared.LocalizedText.Set(stageHintText, StageHints[0]);
                InkStone.Shared.LocalizedText.Set(stageRateText, "粗磨完成度：0%");
                InkStone.Shared.LocalizedText.Set(stageTimeText, "粗磨用时：0.0 秒");
            }

            RefreshScores();
            RefreshTools();
        }

        private void MoveBrushFeedback(Vector2 localPoint)
        {
            brushFeedbackImage.rectTransform.anchoredPosition = localPoint;
            brushFeedbackAlpha = .9f;
        }

        private IEnumerator CompletionCelebration()
        {
            completionGlowImage.gameObject.SetActive(true);
            var color = completionGlowImage.color;
            for (var elapsed = 0f; elapsed < .65f; elapsed += Time.unscaledDeltaTime)
            {
                var t = elapsed / .65f;
                color.a = Mathf.Sin(t * Mathf.PI) * .58f;
                completionGlowImage.color = color;
                stoneViewport.localScale = Vector3.one * Mathf.Lerp(1f, 1.045f, Mathf.Sin(t * Mathf.PI));
                yield return null;
            }
            color.a = 0f;
            completionGlowImage.color = color;
            stoneViewport.localScale = Vector3.one;
            completionGlowImage.gameObject.SetActive(false);
        }

        private static IEnumerator Pulse(Transform target, float peak, float duration)
        {
            for (var elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                var t = elapsed / duration;
                target.localScale = Vector3.one * Mathf.Lerp(1f, peak, Mathf.Sin(t * Mathf.PI));
                yield return null;
            }
            target.localScale = Vector3.one;
        }

        private void CreateRuntimeStoneSprites()
        {
            // 每一张端砚工序图都是完整、不透明的上层。擦除当前层后，下层工序图会
            // 通过相同位置的透明笔触露出，形成真正的“逐层打磨 / 上蜡”效果。
            var layerArtwork = new[]
            {
                "CarvingStage2", "GrindingStage1", "GrindingStage2", "GrindingStage3", "WaxingStage1"
            };

            completedTexture = CreateArtworkTexture("Completed") ?? CreateFallbackStoneTexture(5);
            completedSprite = CreateSprite(completedTexture, "端砚结算图");
            completedStoneImage.sprite = completedSprite;
            completedStoneImage.color = Color.white;
            for (var layer = 0; layer < LayerCount; layer++)
            {
                maskTextures[layer] = CreateArtworkTexture(layerArtwork[layer]) ?? CreateFallbackStoneTexture(layer);
                var pixels = maskTextures[layer].GetPixels32();
                maskPixels[layer] = pixels;
                erasedSamples[layer] = new bool[pixels.Length];
                maskSprites[layer] = CreateSprite(maskTextures[layer], $"{LayerNames[layer]}端砚图层");
                maskImages[layer].sprite = maskSprites[layer];
                maskImages[layer].color = Color.white;
            }

            validSampleCount = 0;
            for (var index = 0; index < validStoneSamples.Length; index++)
            {
                validStoneSamples[index] = maskPixels[0][index].a > 8;
                if (validStoneSamples[index]) validSampleCount++;
            }
        }

        private static Texture2D CreateArtworkTexture(string artworkName)
        {
            const string root = "PolishingWaxingUI/Stones/SquareInkstone/";
            var source = Resources.Load<Texture2D>(root + artworkName);
            if (source == null)
            {
                var sprites = Resources.LoadAll<Sprite>(root + artworkName);
                source = sprites.Length > 0 ? sprites[0].texture : null;
            }
            if (source == null) return null;

            // 交互纹理是横向的 512×320，而端砚资产是方形。先在 GPU 中无损缩放至
            // 320×320，再放到中央透明区域，保证五层资产完全重合且不被拉伸。
            var squareSize = TextureHeight;
            var target = RenderTexture.GetTemporary(squareSize, squareSize, 0, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            Graphics.Blit(source, target);
            RenderTexture.active = target;
            var square = new Texture2D(squareSize, squareSize, TextureFormat.RGBA32, false, false);
            square.ReadPixels(new Rect(0f, 0f, squareSize, squareSize), 0, 0, false);
            square.Apply(false, false);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);

            var texture = new Texture2D(TextureWidth, TextureHeight, TextureFormat.RGBA32, false, false)
            {
                name = $"端砚资产_{artworkName}",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[TextureWidth * TextureHeight];
            var sourcePixels = square.GetPixels32();
            var horizontalOffset = (TextureWidth - squareSize) / 2;
            for (var y = 0; y < squareSize; y++)
            for (var x = 0; x < squareSize; x++)
                pixels[y * TextureWidth + x + horizontalOffset] = sourcePixels[y * squareSize + x];
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            Destroy(square);
            return texture;
        }

        private static Texture2D CreateFallbackStoneTexture(int visualLayer)
        {
            var texture = new Texture2D(TextureWidth, TextureHeight, TextureFormat.RGBA32, false, false)
            {
                name = visualLayer == 5 ? "最终完成端砚纹理" : $"{LayerNames[visualLayer]}纹理",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[TextureWidth * TextureHeight];
            var palette = new[]
            {
                new Color(.25f, .26f, .24f, 1f), new Color(.19f, .23f, .21f, 1f),
                new Color(.13f, .19f, .18f, 1f), new Color(.35f, .24f, .13f, 1f),
                new Color(.19f, .15f, .09f, 1f), new Color(.045f, .12f, .115f, 1f)
            };
            var baseColor = palette[visualLayer];
            for (var y = 0; y < TextureHeight; y++)
            for (var x = 0; x < TextureWidth; x++)
            {
                var index = y * TextureWidth + x;
                if (!IsDefaultStoneSample(x, y)) { pixels[index] = new Color32(0, 0, 0, 0); continue; }
                var u = x / (float)(TextureWidth - 1);
                var v = y / (float)(TextureHeight - 1);
                var edge = Mathf.Min(Mathf.Min(u, 1f - u) / .09f, Mathf.Min(v, 1f - v) / .14f);
                var grain = Mathf.Sin(x * .13f + y * .07f) * .018f + Mathf.Sin(y * .19f) * .012f;
                var shade = Mathf.Lerp(.70f, 1.10f, Mathf.Clamp01(edge)) + grain;
                var color = baseColor * shade;
                color.a = 1f;
                if (visualLayer == 5 && u > .17f && u < .83f && v > .20f && v < .80f)
                    color = Color.Lerp(color, new Color(.018f, .072f, .068f, 1f), .62f);
                if (visualLayer >= 3) color = Color.Lerp(color, new Color(.72f, .56f, .25f, 1f), .08f + .05f * Mathf.Sin((u + v) * 8f));
                pixels[index] = color;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        private static Sprite CreateSprite(Texture2D texture, string spriteName)
        {
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect);
            sprite.name = spriteName;
            return sprite;
        }

        private bool IsValidStoneSample(int x, int y)
        {
            return x >= 0 && x < TextureWidth && y >= 0 && y < TextureHeight &&
                validStoneSamples[y * TextureWidth + x];
        }

        private static bool IsDefaultStoneSample(int x, int y)
        {
            if (x < 0 || x >= TextureWidth || y < 0 || y >= TextureHeight) return false;
            var nx = (x + .5f) / TextureWidth;
            var ny = (y + .5f) / TextureHeight;
            const float left = .055f, right = .945f, bottom = .075f, top = .925f, radiusX = .085f, radiusY = .14f;
            var nearestX = Mathf.Clamp(nx, left + radiusX, right - radiusX);
            var nearestY = Mathf.Clamp(ny, bottom + radiusY, top - radiusY);
            var dx = (nx - nearestX) / radiusX;
            var dy = (ny - nearestY) / radiusY;
            return dx * dx + dy * dy <= 1f;
        }

        private void ReplaceFontsForChineseText()
        {
            runtimeChineseFont = InkStone.Shared.UI.UiTheme.SharedFont;
            if (runtimeChineseFont == null) return;
            foreach (var text in GetComponentsInChildren<Text>(true)) text.font = runtimeChineseFont;
        }

        private void OnDestroy()
        {
            Dispose();
            foreach (var sprite in runtimeArtworkSprites)
            {
                if (sprite != null) Destroy(sprite);
            }
            for (var i = 0; i < LayerCount; i++)
            {
                if (maskSprites[i] != null) Destroy(maskSprites[i]);
                if (maskTextures[i] != null) Destroy(maskTextures[i]);
            }
            if (completedSprite != null) Destroy(completedSprite);
            if (completedTexture != null) Destroy(completedTexture);
        }

        public void Dispose()
        {
            cancellationRegistration.Dispose();
            completion.TrySetResult(PolishingWaxingResult.Cancelled());
        }
    }

    /// <summary>把工具按钮表面的拖动事件转交给本场景的工序 Controller。</summary>
    public sealed class PolishingWaxingToolSwipeForwarder : MonoBehaviour,
        IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private PolishingWaxingSceneRoot controller;

        public void Bind(PolishingWaxingSceneRoot target)
        {
            controller = target;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (controller != null) controller.OnPointerDown(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (controller != null) controller.OnDrag(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (controller != null) controller.OnPointerUp(eventData);
        }
    }
}
