using System;
using System.Collections;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using InkStone.Global.Contracts.Navigation;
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
        private Font runtimeChineseFont;
        private Coroutine transitionRoutine;
        private Coroutine feedbackRoutine;
        private readonly TaskCompletionSource<PolishingWaxingResult> completion =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private SceneModuleContext context;
        private PolishingWaxingRequest request;
        private CancellationTokenRegistration cancellationRegistration;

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
            cancellationRegistration = context.CancellationToken.Register(() => completion.TrySetResult(PolishingWaxingResult.Cancelled()));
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
            toolPageWidth = Mathf.Max(1f, toolSwipeArea.rect.width);
            ResetPresentation();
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
            progressText.text = $"总流程：{Mathf.RoundToInt(shownProgress * 100f)}%";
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
            stageHintText.text = StageHints[3];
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
                stageHintText.text = StageHints[selectedLayer];
                RefreshTools();
                yield return Pulse(stoneViewport, 1.025f, .22f);
            }
            else if (completedLayer == 2)
            {
                selectedLayer = -1;
                state = ProcessState.AwaitingWaxingSwipe;
                stageHintText.text = "打磨已完成，请点击“← 上蜡”或在工具栏向左滑动";
                stageRateText.text = "打磨完成度：100%";
                stageTimeText.text = "打磨各阶段耗时与得分均已锁定";
                RefreshTools();
                yield return Pulse(toolSwipeArea, 1.025f, .28f);
            }
            else if (completedLayer == 3)
            {
                selectedLayer = 4;
                state = ProcessState.WaxingTwo;
                stageHintText.text = StageHints[4];
                RefreshTools();
                yield return Pulse(stoneViewport, 1.025f, .22f);
            }
            else
            {
                selectedLayer = -1;
                state = ProcessState.Completed;
                settlementButton.interactable = true;
                stageHintText.text = "打磨与上蜡均已完成，最终完成端砚已显现";
                stageRateText.text = "全部工序完成度：100%";
                stageTimeText.text = $"上蜡总用时：{waxingLockedTime:0.0} 秒（已锁定）";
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
                polishingButtonImages[i].color = current ? ToolSelected : layerCompleted[i] || i > selectedLayer ? ToolLocked : ToolIdle;
            }
            for (var i = 0; i < waxingButtons.Length; i++)
            {
                var layer = i + 3;
                var current = selectedLayer == layer;
                waxingButtons[i].interactable = current && !transitionActive;
                waxingButtonImages[i].color = current ? ToolSelected : layerCompleted[layer] || layer > selectedLayer ? ToolLocked : ToolIdle;
            }
            nextToolbarButton.interactable = state == ProcessState.AwaitingWaxingSwipe && !transitionActive;
        }

        private void RefreshStageReadout()
        {
            if (selectedLayer < 0 || state == ProcessState.Completed || state == ProcessState.AwaitingWaxingSwipe) return;
            stageRateText.text = $"{LayerNames[selectedLayer]}完成度：{Mathf.FloorToInt(eraseRates[selectedLayer] * 100f)}%";
            stageTimeText.text = selectedLayer < 3
                ? $"{LayerNames[selectedLayer]}用时：{polishingTimes[selectedLayer]:0.0} 秒"
                : $"上蜡总用时：{waxingElapsed:0.0} 秒";
        }

        private void RefreshScores()
        {
            var polishing = Mathf.Clamp(polishingScores[0] + polishingScores[1] + polishingScores[2], 0f, 35f);
            polishingScoreText.text = $"打磨原始分：{FormatScore(polishing)} / 35";
            waxingScoreText.text = $"上蜡原始分：{FormatScore(waxingRawScore)} / 25";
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
            feedbackText.text = message;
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

        private void ResetPresentation()
        {
            state = ProcessState.CoarsePolishing;
            selectedLayer = 0;
            shownProgress = 0f;
            toolPages.anchoredPosition = Vector2.zero;
            stoneNameText.text = $"石头名称：{request?.SourceStone.DisplayName ?? "端砚原石"}";
            stoneGradeText.text = $"品级：{request?.SourceStone.GradeDisplayName ?? "普通石"}";
            draftNameText.text = $"设计稿：{request?.DesignDisplayName ?? "未选择"}";
            completionStateText.text = "前置状态：已完成";
            stageHintText.text = StageHints[0];
            progressFill.fillAmount = 0f;
            settlementButton.interactable = false;
            feedbackPanel.alpha = 0f;
            feedbackPanel.gameObject.SetActive(false);
            completionGlowImage.gameObject.SetActive(false);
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
            validSampleCount = 0;
            for (var y = 0; y < TextureHeight; y++)
            for (var x = 0; x < TextureWidth; x++)
                if (IsValidStoneSample(x, y)) validSampleCount++;

            completedTexture = CreateStoneTexture(5, out _);
            completedSprite = CreateSprite(completedTexture, "最终完成端砚运行时图");
            completedStoneImage.sprite = completedSprite;
            completedStoneImage.color = Color.white;
            for (var layer = 0; layer < LayerCount; layer++)
            {
                maskTextures[layer] = CreateStoneTexture(layer, out var pixels);
                maskPixels[layer] = pixels;
                erasedSamples[layer] = new bool[pixels.Length];
                maskSprites[layer] = CreateSprite(maskTextures[layer], $"{LayerNames[layer]}运行时图");
                maskImages[layer].sprite = maskSprites[layer];
                maskImages[layer].color = Color.white;
            }
        }

        private static Texture2D CreateStoneTexture(int visualLayer, out Color32[] pixels)
        {
            var texture = new Texture2D(TextureWidth, TextureHeight, TextureFormat.RGBA32, false, false)
            {
                name = visualLayer == 5 ? "最终完成端砚纹理" : $"{LayerNames[visualLayer]}纹理",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            pixels = new Color32[TextureWidth * TextureHeight];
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
                if (!IsValidStoneSample(x, y)) { pixels[index] = new Color32(0, 0, 0, 0); continue; }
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

        private static bool IsValidStoneSample(int x, int y)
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
            runtimeChineseFont = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Arial Unicode MS" }, 30);
            if (runtimeChineseFont == null) return;
            foreach (var text in GetComponentsInChildren<Text>(true)) text.font = runtimeChineseFont;
        }

        private void OnDestroy()
        {
            Dispose();
            for (var i = 0; i < LayerCount; i++)
            {
                if (maskSprites[i] != null) Destroy(maskSprites[i]);
                if (maskTextures[i] != null) Destroy(maskTextures[i]);
            }
            if (completedSprite != null) Destroy(completedSprite);
            if (completedTexture != null) Destroy(completedTexture);
            if (runtimeChineseFont != null) Destroy(runtimeChineseFont);
        }

        public void Dispose()
        {
            cancellationRegistration.Dispose();
            completion.TrySetResult(PolishingWaxingResult.Cancelled());
        }
    }

    /// <summary>把工具按钮表面的拖动事件转交给合并黑盒 Controller。</summary>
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
