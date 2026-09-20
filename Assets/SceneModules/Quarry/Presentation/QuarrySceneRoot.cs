using System;
using System.Collections;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Quarry.Contracts;

namespace InkStone.SceneModules.Quarry
{
    /// <summary>采石场景根节点；开采结果只作为意图返回给 GameFlow。</summary>
    public sealed class QuarrySceneRoot : MonoBehaviour, ISceneModule<QuarryRequest, QuarryResult>
    {
        private const string MineId = "mine_duanxi_laokeng_demo";
        private const string MineName = "端溪 · 老坑";
        private const string StoneName = "端砚原石";
        private const string StoneDescription = "老坑石质细腻、纹理稳定，适合制作端砚。";
        private const string RawProcessState = "原石，尚未开始设计";
        private const float MaximumProgress = 100f;
        private const float StrikeCooldown = .18f;
        private const float ForceRoundTripDuration = 3f;

        [Serializable]
        private sealed class MinedStoneData
        {
            public string StoneId;
            public string DisplayName;
            public string MineId;
            public string MineDisplayName;
            public string Grade;
            public int StoneScore;
            public float ValueMultiplier;
            public string ProcessState;
            public string Description;
        }

        [Header("顶部信息与进度")]
        [SerializeField] private Text progressText;
        [SerializeField] private Image progressFill;
        [SerializeField] private Text strikeGainText;

        [Header("力度条")]
        [SerializeField] private RectTransform forceBar;
        [SerializeField] private RectTransform forcePointer;
        [SerializeField] private Image[] forceZoneImages;
        [SerializeField] private Text currentForceText;

        [Header("原石操作区")]
        [SerializeField] private Button stoneButton;
        [SerializeField] private RectTransform floatingStone;
        [SerializeField] private Image stoneHighlight;
        [SerializeField] private Image impactFlash;
        [SerializeField] private Image[] debrisImages;

        [Header("主页面按钮")]
        [SerializeField] private Button designButton;
        [SerializeField] private Button warehouseButton;
        [SerializeField] private Button viewStoneButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button returnButton;

        [Header("获得原石窗口")]
        [SerializeField] private CanvasGroup rewardWindow;
        [SerializeField] private RectTransform rewardCard;
        [SerializeField] private Image rewardGlow;
        [SerializeField] private Text rewardNameText;
        [SerializeField] private Text rewardIdText;
        [SerializeField] private Text rewardMineText;
        [SerializeField] private Text rewardGradeText;
        [SerializeField] private Text rewardScoreText;
        [SerializeField] private Text rewardMultiplierText;
        [SerializeField] private Text rewardStateText;
        [SerializeField] private Text rewardDescriptionText;
        [SerializeField] private Button rewardDesignButton;
        [SerializeField] private Button rewardWarehouseButton;
        [SerializeField] private Button rewardCloseButton;

        [Header("黑盒提示窗口")]
        [SerializeField] private CanvasGroup messageWindow;
        [SerializeField] private Text messageText;
        [SerializeField] private Button messageCloseButton;

        [Header("重新开采确认窗口")]
        [SerializeField] private CanvasGroup confirmWindow;
        [SerializeField] private Text confirmText;
        [SerializeField] private Button confirmRestartButton;
        [SerializeField] private Button cancelRestartButton;

        private static readonly int[] ZoneMultipliers = { 1, 2, 3, 3, 2, 1 };
        private static readonly Color[] ZoneBaseColors =
        {
            new Color(.30f, .39f, .36f, 1f), new Color(.51f, .43f, .24f, 1f), new Color(.66f, .17f, .12f, 1f),
            new Color(.66f, .17f, .12f, 1f), new Color(.51f, .43f, .24f, 1f), new Color(.30f, .39f, .36f, 1f)
        };

        private MinedStoneData currentStone;
        private float targetProgress;
        private float displayedProgress;
        private float nextStrikeTime;
        private float floatingBaseY;
        private float forceMotionStartTime;
        private int selectedZone = -1;
        private int selectedMultiplier = 1;
        private bool completed;
        private bool striking;
        private Coroutine rewardRoutine;
        private Coroutine strikeRoutine;
        private Coroutine gainRoutine;
        private Font runtimeChineseFont;
        private readonly TaskCompletionSource<QuarryResult> completion =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private SceneModuleContext context;
        private QuarryRequest request;
        private CancellationTokenRegistration cancellationRegistration;

        public SceneId Id => QuarrySceneId.Value;
        public Task<QuarryResult> Completion => completion.Task;

        public void Initialize(SceneModuleContext sceneContext)
        {
            context = sceneContext ?? throw new ArgumentNullException(nameof(sceneContext));
            if (context.SceneId != Id)
            {
                throw new ArgumentException("Quarry scene id does not match its navigation context.", nameof(sceneContext));
            }
        }

        public void Initialize(SceneModuleContext sceneContext, QuarryRequest sceneRequest)
        {
            if (!ReferenceEquals(context, sceneContext))
            {
                throw new InvalidOperationException("Initialize(context) must run before request initialization.");
            }

            request = sceneRequest ?? throw new ArgumentNullException(nameof(sceneRequest));
        }

        void ISceneModule.Start()
        {
            if (context == null || request == null)
            {
                throw new InvalidOperationException("Quarry must receive a request before it starts.");
            }

            cancellationRegistration = context.CancellationToken.Register(() => completion.TrySetResult(QuarryResult.Cancelled()));
        }

        private void Awake()
        {
            ReplaceFontsForChineseText();
            stoneButton.onClick.AddListener(OnStoneClicked);
            designButton.onClick.AddListener(OnDesign);
            warehouseButton.onClick.AddListener(OnWarehouse);
            viewStoneButton.onClick.AddListener(OpenCurrentStone);
            returnButton.onClick.AddListener(OnReturn);
            rewardDesignButton.onClick.AddListener(OnDesign);
            rewardWarehouseButton.onClick.AddListener(OnWarehouse);
            rewardCloseButton.onClick.AddListener(CloseReward);
            messageCloseButton.onClick.AddListener(HideMessage);
            restartButton.gameObject.SetActive(false);
            confirmWindow.gameObject.SetActive(false);

            floatingBaseY = floatingStone.anchoredPosition.y;
            SetWindowImmediate(rewardWindow, false);
            SetWindowImmediate(messageWindow, false);
            SetWindowImmediate(confirmWindow, false);
            forceMotionStartTime = Time.unscaledTime;
            UpdateAutomaticForce();
            ResetRound();
        }

        private void Update()
        {
            displayedProgress = Mathf.MoveTowards(displayedProgress, targetProgress, 70f * Time.unscaledDeltaTime);
            progressFill.fillAmount = displayedProgress / MaximumProgress;
            progressText.text = $"开采进度  {Mathf.RoundToInt(displayedProgress)}%";
            UpdateAutomaticForce();

            if (!striking)
            {
                var wave = Mathf.Sin(Time.unscaledTime * 1.8f);
                var position = floatingStone.anchoredPosition;
                position.y = floatingBaseY + wave * 7f;
                floatingStone.anchoredPosition = position;
                var color = stoneHighlight.color;
                color.a = .12f + (wave + 1f) * .07f;
                stoneHighlight.color = color;
            }
        }

        private void UpdateAutomaticForce()
        {
            if (forceBar == null) return;
            var rect = forceBar.rect;
            if (rect.height <= 0f) return;

            // 一个完整周期约 3 秒：顶部平滑移动到底部，再平滑返回顶部。
            var phase = Mathf.Repeat(Time.unscaledTime - forceMotionStartTime, ForceRoundTripDuration) / ForceRoundTripDuration;
            var normalizedTopToBottom = .5f - .5f * Mathf.Cos(phase * Mathf.PI * 2f);
            var y = Mathf.Lerp(rect.yMax, rect.yMin, normalizedTopToBottom);
            var zone = Mathf.Clamp(Mathf.FloorToInt(normalizedTopToBottom * 6f), 0, 5);
            if (zone != selectedZone) SetForceZone(zone);

            var pointerPosition = forcePointer.anchoredPosition;
            pointerPosition.y = y;
            forcePointer.anchoredPosition = pointerPosition;
        }

        private void SetForceZone(int zone)
        {
            selectedZone = Mathf.Clamp(zone, 0, 5);
            selectedMultiplier = ZoneMultipliers[selectedZone];
            currentForceText.text = $"当前力度：×{selectedMultiplier}";

            for (var i = 0; i < forceZoneImages.Length; i++)
            {
                var selected = i == selectedZone;
                var sameMultiplier = ZoneMultipliers[i] == selectedMultiplier;
                forceZoneImages[i].color = selected
                    ? Color.Lerp(ZoneBaseColors[i], Color.white, .32f)
                    : Color.Lerp(ZoneBaseColors[i], Color.white, sameMultiplier ? .09f : 0f);
            }
        }

        private void OnStoneClicked()
        {
            if (completed)
            {
                OpenCurrentStone();
                return;
            }

            if (Time.unscaledTime < nextStrikeTime) return;
            // 在点击处理时再次采样，确保使用点击瞬间的指针倍率。
            UpdateAutomaticForce();
            nextStrikeTime = Time.unscaledTime + StrikeCooldown;
            var previousProgress = targetProgress;
            var progressGain = selectedMultiplier * 10;
            targetProgress = Mathf.Min(MaximumProgress, targetProgress + progressGain);
            ShowStrikeGain(progressGain);

            if (strikeRoutine != null) StopCoroutine(strikeRoutine);
            strikeRoutine = StartCoroutine(StrikeAnimation());

            if (previousProgress < MaximumProgress && targetProgress >= MaximumProgress)
                CompleteMiningOnce();
        }

        private void CompleteMiningOnce()
        {
            if (completed) return;
            completed = true;
            currentStone = DrawStoneOnce();
            UpdateCompletionControls();
            PopulateRewardWindow();
            OpenReward();
        }

        private static MinedStoneData DrawStoneOnce()
        {
            // 0～99 共 100 个等概率整数：50 + 30 + 14 + 5 + 1 = 100。
            var roll = UnityEngine.Random.Range(0, 100);
            string grade;
            int score;
            float multiplier;

            if (roll < 50)      { grade = "普通石"; score = 12; multiplier = 1.00f; }
            else if (roll < 80) { grade = "良质石"; score = 14; multiplier = 1.15f; }
            else if (roll < 94) { grade = "上质石"; score = 16; multiplier = 1.35f; }
            else if (roll < 99) { grade = "珍稀石"; score = 18; multiplier = 1.70f; }
            else                { grade = "极品石"; score = 20; multiplier = 2.20f; }

            return new MinedStoneData
            {
                StoneId = $"stone_quarry_{Guid.NewGuid():N}",
                DisplayName = StoneName,
                MineId = MineId,
                MineDisplayName = MineName,
                Grade = grade,
                StoneScore = score,
                ValueMultiplier = multiplier,
                ProcessState = RawProcessState,
                Description = StoneDescription
            };
        }

        private void PopulateRewardWindow()
        {
            if (currentStone == null) return;
            rewardNameText.text = currentStone.DisplayName;
            rewardIdText.text = $"原石 ID（开发信息）\n{currentStone.StoneId}";
            rewardMineText.text = $"矿坑名称：{currentStone.MineDisplayName}";
            rewardGradeText.text = $"原石品级：{currentStone.Grade}";
            rewardScoreText.text = $"石质分：{currentStone.StoneScore} / 20";
            rewardMultiplierText.text = $"价值倍率：×{currentStone.ValueMultiplier:F2}";
            rewardStateText.text = $"工序状态：{currentStone.ProcessState}";
            rewardDescriptionText.text = $"信息介绍：{currentStone.Description}";
            var exceptional = currentStone.Grade == "珍稀石" || currentStone.Grade == "极品石";
            rewardGlow.color = exceptional ? new Color(1f, .78f, .26f, .72f) : new Color(.80f, .66f, .36f, .30f);
        }

        private void OpenCurrentStone()
        {
            if (currentStone == null)
            {
                ShowMessage("本轮尚未获得原石。\n完成开采后可查看原石信息。");
                return;
            }
            PopulateRewardWindow();
            OpenReward();
        }

        private void OpenReward()
        {
            if (rewardRoutine != null) StopCoroutine(rewardRoutine);
            rewardRoutine = StartCoroutine(AnimateReward(true));
        }

        private void CloseReward()
        {
            if (rewardRoutine != null) StopCoroutine(rewardRoutine);
            rewardRoutine = StartCoroutine(AnimateReward(false));
        }

        private IEnumerator AnimateReward(bool show)
        {
            rewardWindow.gameObject.SetActive(true);
            rewardWindow.blocksRaycasts = true;
            rewardWindow.interactable = show;
            var startAlpha = rewardWindow.alpha;
            var endAlpha = show ? 1f : 0f;
            var startScale = rewardCard.localScale;
            var endScale = show ? Vector3.one : Vector3.one * .94f;
            if (show && startAlpha <= .01f)
            {
                startScale = Vector3.one * .86f;
                rewardCard.localScale = startScale;
            }
            for (var time = 0f; time < .24f; time += Time.unscaledDeltaTime)
            {
                var t = Mathf.SmoothStep(0f, 1f, time / .24f);
                rewardWindow.alpha = Mathf.Lerp(startAlpha, endAlpha, t);
                rewardCard.localScale = Vector3.Lerp(startScale, endScale, t);
                yield return null;
            }
            rewardWindow.alpha = endAlpha;
            rewardCard.localScale = endScale;
            rewardWindow.interactable = show;
            rewardWindow.blocksRaycasts = show;
            rewardWindow.gameObject.SetActive(show);
            rewardRoutine = null;
        }

        private void OnDesign()
        {
            if (currentStone == null) return;
            CloseRewardImmediate();
            completion.TrySetResult(QuarryResult.Succeeded(ToResultStone(currentStone)));
        }

        private void OnWarehouse()
        {
            if (currentStone == null) return;
            CloseRewardImmediate();
            completion.TrySetResult(QuarryResult.Succeeded(ToResultStone(currentStone)));
        }

        private void OnReturn()
        {
            completion.TrySetResult(QuarryResult.Cancelled());
        }

        private QuarriedStoneSnapshot ToResultStone(MinedStoneData stone)
        {
            var grade = stone.Grade switch
            {
                "极品石" => ("grade.supreme", "极品石"),
                "珍稀石" => ("grade.rare", "珍稀石"),
                "上质石" => ("grade.superior", "上质石"),
                "良质石" => ("grade.fine", "良质石"),
                _ => ("grade.common", "普通石")
            };
            return new QuarriedStoneSnapshot(
                $"raw-stone.{request.MaterialId}.rectangle",
                "shape.rectangle",
                "矩形",
                request.MaterialId,
                request.MaterialDisplayName,
                grade.Item1,
                grade.Item2,
                stone.StoneScore);
        }

        private void RequestRestart()
        {
            if (!completed || currentStone == null) return;
            confirmText.text = "开始开采下一块原石？\n当前获得的原石信息将仅保留在本次黑盒展示中。";
            SetWindowImmediate(confirmWindow, true);
        }

        private void ConfirmRestart()
        {
            SetWindowImmediate(confirmWindow, false);
            CloseRewardImmediate();
            ResetRound();
            ShowMessage("已开始新一轮开采。\n新的原石只会在进度首次达到 100% 时抽取。");
        }

        private void HideRestartConfirmation()
        {
            SetWindowImmediate(confirmWindow, false);
        }

        private void ResetRound()
        {
            completed = false;
            currentStone = null;
            targetProgress = 0f;
            displayedProgress = 0f;
            nextStrikeTime = 0f;
            progressFill.fillAmount = 0f;
            progressText.text = "开采进度  0%";
            strikeGainText.text = "点击原石开始开采";
            strikeGainText.color = new Color(.94f, .90f, .79f, 1f);
            UpdateCompletionControls();
        }

        private void UpdateCompletionControls()
        {
            designButton.interactable = completed;
            warehouseButton.interactable = completed;
            viewStoneButton.interactable = completed;
            restartButton.interactable = completed;
        }

        private void ShowStrikeGain(int amount)
        {
            if (gainRoutine != null) StopCoroutine(gainRoutine);
            gainRoutine = StartCoroutine(StrikeGainAnimation(amount));
        }

        private IEnumerator StrikeGainAnimation(int amount)
        {
            strikeGainText.text = $"本次开采 +{amount}%";
            for (var time = 0f; time < .65f; time += Time.unscaledDeltaTime)
            {
                var color = new Color(1f, .78f, .30f, 1f - time / .65f * .35f);
                strikeGainText.color = color;
                yield return null;
            }
            strikeGainText.text = completed ? "开采完成 · 已获得原石" : "点击原石继续开采";
            strikeGainText.color = new Color(.94f, .90f, .79f, 1f);
            gainRoutine = null;
        }

        private IEnumerator StrikeAnimation()
        {
            striking = true;
            floatingStone.anchoredPosition = new Vector2(floatingStone.anchoredPosition.x, floatingBaseY);
            impactFlash.gameObject.SetActive(true);
            var flashColor = impactFlash.color;
            flashColor.a = .9f;
            impactFlash.color = flashColor;
            for (var i = 0; i < debrisImages.Length; i++)
            {
                debrisImages[i].gameObject.SetActive(true);
                var color = debrisImages[i].color;
                color.a = 1f;
                debrisImages[i].color = color;
            }

            for (var time = 0f; time < .26f; time += Time.unscaledDeltaTime)
            {
                var t = time / .26f;
                var punch = t < .28f ? Mathf.Lerp(1f, .90f, t / .28f) : Mathf.Lerp(.90f, 1f, (t - .28f) / .72f);
                floatingStone.localScale = Vector3.one * punch;
                flashColor.a = Mathf.Lerp(.9f, 0f, t);
                impactFlash.color = flashColor;
                for (var i = 0; i < debrisImages.Length; i++)
                {
                    var angle = (25f + i * 43f) * Mathf.Deg2Rad;
                    debrisImages[i].rectTransform.anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (35f + 105f * t);
                    var color = debrisImages[i].color;
                    color.a = 1f - t;
                    debrisImages[i].color = color;
                }
                yield return null;
            }
            floatingStone.localScale = Vector3.one;
            impactFlash.gameObject.SetActive(false);
            foreach (var debris in debrisImages) debris.gameObject.SetActive(false);
            striking = false;
            strikeRoutine = null;
        }

        private void ShowMessage(string text)
        {
            messageText.text = text;
            SetWindowImmediate(messageWindow, true);
        }

        private void HideMessage()
        {
            SetWindowImmediate(messageWindow, false);
        }

        private void CloseRewardImmediate()
        {
            if (rewardRoutine != null) StopCoroutine(rewardRoutine);
            rewardRoutine = null;
            rewardCard.localScale = Vector3.one;
            SetWindowImmediate(rewardWindow, false);
        }

        private static void SetWindowImmediate(CanvasGroup group, bool visible)
        {
            group.alpha = visible ? 1f : 0f;
            group.interactable = visible;
            group.blocksRaycasts = visible;
            group.gameObject.SetActive(visible);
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
            if (runtimeChineseFont != null) Destroy(runtimeChineseFont);
        }

        public void Dispose()
        {
            cancellationRegistration.Dispose();
            completion.TrySetResult(QuarryResult.Cancelled());
        }
    }
}
