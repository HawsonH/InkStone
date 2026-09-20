using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using UnityEngine;
using UnityEngine.UI;
using InkStone.SceneModules.Settlement.Contracts;
using InkStone.SceneModules.Contracts.Common;

namespace InkStone.SceneModules.Settlement
{
    /// <summary>结算场景根节点；展示评分并将确认意图交还给 GameFlow。</summary>
    public sealed class SettlementSceneRoot : MonoBehaviour, ISceneModule<SettlementRequest, SettlementResult>
    {
        private enum FinishedQuality
        {
            Defective,
            Ordinary,
            Good,
            Superior,
            Treasure,
            Masterpiece
        }

        [Serializable]
        private sealed class FinishedInkstoneData
        {
            public string FinishedInkstoneId;
            public string InkstoneName;
            public string DesignDraftName;
            public string MineDisplayName;
            public string StoneGrade;
            public float StoneScore;
            public float ValueMultiplier;
            public float CarveRawScore;
            public float GrindRawScore;
            public float WaxRawScore;
            public string FinishedVisualId;
            public string Description;
        }

        private readonly struct SettlementCalculation
        {
            public readonly float CraftRawScore;
            public readonly float CraftContribution;
            public readonly float FinalScore;
            public readonly FinishedQuality Quality;
            public readonly int QualityBasePrice;
            public readonly int FinalNormalPrice;
            public readonly int DisplayedFinalScore;

            public SettlementCalculation(
                float craftRawScore,
                float craftContribution,
                float finalScore,
                FinishedQuality quality,
                int qualityBasePrice,
                int finalNormalPrice,
                int displayedFinalScore)
            {
                CraftRawScore = craftRawScore;
                CraftContribution = craftContribution;
                FinalScore = finalScore;
                Quality = quality;
                QualityBasePrice = qualityBasePrice;
                FinalNormalPrice = finalNormalPrice;
                DisplayedFinalScore = displayedFinalScore;
            }
        }

        private const float CraftContributionRate = .8f;

        [Header("成品信息")]
        [SerializeField] private Text inkstoneNameText;
        [SerializeField] private Text qualityBadgeText;
        [SerializeField] private Text descriptionText;
        [SerializeField] private Text draftNameText;
        [SerializeField] private Text mineNameText;
        [SerializeField] private Text stoneGradeText;
        [SerializeField] private Text valueMultiplierText;

        [Header("工艺与总评")]
        [SerializeField] private Text carveScoreText;
        [SerializeField] private Text grindScoreText;
        [SerializeField] private Text waxScoreText;
        [SerializeField] private Image carveScoreFill;
        [SerializeField] private Image grindScoreFill;
        [SerializeField] private Image waxScoreFill;
        [SerializeField] private Text craftRawScoreText;
        [SerializeField] private Text craftContributionText;
        [SerializeField] private Text stoneContributionText;
        [SerializeField] private Text finalScoreText;

        [Header("普通出售估价")]
        [SerializeField] private Text basePriceText;
        [SerializeField] private Text priceMultiplierText;
        [SerializeField] private Text finalNormalPriceText;

        [Header("操作与黑盒提示")]
        [SerializeField] private Button storeButton;
        [SerializeField] private CanvasGroup feedbackPanel;
        [SerializeField] private Text feedbackText;
        [SerializeField] private Button feedbackCloseButton;

        private FinishedInkstoneData demoData;
        private SettlementCalculation calculation;
        private Font runtimeChineseFont;
        private bool settlementAcknowledged;
        private readonly TaskCompletionSource<SettlementResult> completion =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private SceneModuleContext context;
        private SettlementRequest request;
        private CancellationTokenRegistration cancellationRegistration;

        public SceneId Id => SettlementSceneId.Value;
        public Task<SettlementResult> Completion => completion.Task;

        public void Initialize(SceneModuleContext sceneContext)
        {
            context = sceneContext ?? throw new ArgumentNullException(nameof(sceneContext));
            if (context.SceneId != Id) throw new ArgumentException("Settlement scene id does not match its navigation context.", nameof(sceneContext));
        }

        public void Initialize(SceneModuleContext sceneContext, SettlementRequest sceneRequest)
        {
            if (!ReferenceEquals(context, sceneContext)) throw new InvalidOperationException("Initialize(context) must run before request initialization.");
            request = sceneRequest ?? throw new ArgumentNullException(nameof(sceneRequest));
        }

        void ISceneModule.Start()
        {
            if (context == null || request == null) throw new InvalidOperationException("Settlement must receive a request before it starts.");
            demoData = CreateRequestData(request);
            calculation = Calculate(demoData);
            RefreshView();
            cancellationRegistration = context.CancellationToken.Register(() => completion.TrySetResult(SettlementResult.Cancelled()));
        }

        private void Awake()
        {
            ReplaceFontsForChineseText();
            demoData = CreateDemoData();
            calculation = Calculate(demoData);
            RefreshView();

            storeButton.onClick.AddListener(ShowStoreFeedback);
            feedbackCloseButton.onClick.AddListener(HideFeedback);
            SetFeedbackVisible(false);
        }

        private static FinishedInkstoneData CreateDemoData()
        {
            return new FinishedInkstoneData
            {
                FinishedInkstoneId = "finished-classic-demo-001",
                InkstoneName = "经典矩形端砚",
                DesignDraftName = "经典矩形端砚",
                MineDisplayName = "端溪 · 老坑",
                StoneGrade = "上质石",
                StoneScore = 16f,
                ValueMultiplier = 1.35f,
                CarveRawScore = 36f,
                GrindRawScore = 31f,
                WaxRawScore = 22f,
                FinishedVisualId = "classic-rectangle-finished",
                Description = "砚面平整，边饰清晰，墨池温润。"
            };
        }

        private static FinishedInkstoneData CreateRequestData(SettlementRequest source)
        {
            float Score(ProductionStep step) => source.ProcessScores.FirstOrDefault(item => item.Step == step)?.Score ?? 0f;
            return new FinishedInkstoneData
            {
                FinishedInkstoneId = source.ProductionId,
                InkstoneName = source.DesignDisplayName,
                DesignDraftName = source.DesignDisplayName,
                MineDisplayName = source.SourceStone.MaterialDisplayName,
                StoneGrade = source.SourceStone.GradeDisplayName,
                StoneScore = source.SourceStone.BaseScore,
                ValueMultiplier = 1f,
                CarveRawScore = Score(ProductionStep.Carving),
                GrindRawScore = Score(ProductionStep.Polishing),
                WaxRawScore = Score(ProductionStep.Waxing),
                FinishedVisualId = source.DesignId,
                Description = "根据本次采石、设计与工序评分生成的端砚成品。"
            };
        }

        private static SettlementCalculation Calculate(FinishedInkstoneData data)
        {
            var carveRawScore = Mathf.Clamp(data.CarveRawScore, 0f, 40f);
            var grindRawScore = Mathf.Clamp(data.GrindRawScore, 0f, 35f);
            var waxRawScore = Mathf.Clamp(data.WaxRawScore, 0f, 25f);
            var stoneScore = Mathf.Clamp(data.StoneScore, 0f, 20f);

            var craftRawScore = carveRawScore + grindRawScore + waxRawScore;
            var craftContribution = craftRawScore * CraftContributionRate;
            var finalScore = Mathf.Clamp(stoneScore + craftContribution, 0f, 100f);

            // 品质必须使用未四舍五入的 FinalScore 判定。
            var quality = DetermineQuality(finalScore);
            var qualityBasePrice = GetQualityBasePrice(quality);
            var finalNormalPrice = Mathf.RoundToInt(qualityBasePrice * Mathf.Max(0f, data.ValueMultiplier));

            // 显示分最后计算，且只用于 UI；不得反向影响品质和售价。
            var displayedFinalScore = Mathf.RoundToInt(finalScore);
            return new SettlementCalculation(
                craftRawScore,
                craftContribution,
                finalScore,
                quality,
                qualityBasePrice,
                finalNormalPrice,
                displayedFinalScore);
        }

        private static FinishedQuality DetermineQuality(float finalScore)
        {
            if (finalScore < 60f) return FinishedQuality.Defective;
            if (finalScore < 70f) return FinishedQuality.Ordinary;
            if (finalScore < 80f) return FinishedQuality.Good;
            if (finalScore < 90f) return FinishedQuality.Superior;
            if (finalScore < 95f) return FinishedQuality.Treasure;
            return FinishedQuality.Masterpiece;
        }

        private static int GetQualityBasePrice(FinishedQuality quality)
        {
            switch (quality)
            {
                case FinishedQuality.Defective: return 150;
                case FinishedQuality.Ordinary: return 240;
                case FinishedQuality.Good: return 360;
                case FinishedQuality.Superior: return 560;
                case FinishedQuality.Treasure: return 850;
                case FinishedQuality.Masterpiece: return 1300;
                default: throw new ArgumentOutOfRangeException(nameof(quality), quality, null);
            }
        }

        private static string GetQualityDisplayName(FinishedQuality quality)
        {
            switch (quality)
            {
                case FinishedQuality.Defective: return "残品";
                case FinishedQuality.Ordinary: return "凡品";
                case FinishedQuality.Good: return "良品";
                case FinishedQuality.Superior: return "上品";
                case FinishedQuality.Treasure: return "珍品";
                case FinishedQuality.Masterpiece: return "绝品";
                default: throw new ArgumentOutOfRangeException(nameof(quality), quality, null);
            }
        }

        private void RefreshView()
        {
            var qualityName = GetQualityDisplayName(calculation.Quality);
            inkstoneNameText.text = demoData.InkstoneName;
            qualityBadgeText.text = qualityName;
            descriptionText.text = demoData.Description;
            draftNameText.text = demoData.DesignDraftName;
            mineNameText.text = demoData.MineDisplayName;
            stoneGradeText.text = demoData.StoneGrade;
            valueMultiplierText.text = $"×{demoData.ValueMultiplier:0.00}";

            carveScoreText.text = $"{demoData.CarveRawScore:0.#} / 40";
            grindScoreText.text = $"{demoData.GrindRawScore:0.#} / 35";
            waxScoreText.text = $"{demoData.WaxRawScore:0.#} / 25";
            carveScoreFill.fillAmount = Mathf.Clamp01(demoData.CarveRawScore / 40f);
            grindScoreFill.fillAmount = Mathf.Clamp01(demoData.GrindRawScore / 35f);
            waxScoreFill.fillAmount = Mathf.Clamp01(demoData.WaxRawScore / 25f);

            craftRawScoreText.text = $"{calculation.CraftRawScore:0.#} / 100";
            craftContributionText.text = $"{calculation.CraftRawScore:0.#} × 0.8 = {calculation.CraftContribution:0.#} / 80";
            stoneContributionText.text = $"{demoData.StoneScore:0.#} / 20";
            finalScoreText.text = $"{calculation.DisplayedFinalScore} / 100";

            basePriceText.text = $"{qualityName}基础售价：{calculation.QualityBasePrice} 铜钱";
            priceMultiplierText.text = $"{demoData.StoneGrade}倍率：×{demoData.ValueMultiplier:0.00}";
            finalNormalPriceText.text = $"最终售价：{calculation.FinalNormalPrice} 铜钱";
        }

        private void ShowStoreFeedback()
        {
            if (settlementAcknowledged)
            {
                completion.TrySetResult(SettlementResult.Confirmed());
                return;
            }

            settlementAcknowledged = true;
            var qualityName = GetQualityDisplayName(calculation.Quality);
            feedbackText.text =
                "已完成端砚结算。\n" +
                $"砚名：{demoData.InkstoneName}。\n" +
                $"成品品质：{qualityName}。\n" +
                $"最终总评分：{calculation.DisplayedFinalScore} / 100。\n" +
                $"普通出售估价：{calculation.FinalNormalPrice} 铜钱。\n" +
                "关闭此说明后，再点击“确认入库”将成品放入仓库。";
            var buttonText = storeButton.GetComponentInChildren<Text>();
            if (buttonText != null) buttonText.text = "确认入库";
            SetFeedbackVisible(true);
        }

        private void HideFeedback()
        {
            SetFeedbackVisible(false);
        }

        private void SetFeedbackVisible(bool visible)
        {
            feedbackPanel.alpha = visible ? 1f : 0f;
            feedbackPanel.interactable = visible;
            feedbackPanel.blocksRaycasts = visible;
            feedbackPanel.gameObject.SetActive(visible);
        }

        private void ReplaceFontsForChineseText()
        {
            runtimeChineseFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Microsoft YaHei", "SimHei", "Arial Unicode MS" }, 30);
            if (runtimeChineseFont == null) return;
            foreach (var text in GetComponentsInChildren<Text>(true)) text.font = runtimeChineseFont;
        }

        private void OnDestroy()
        {
            Dispose();
            if (storeButton != null) storeButton.onClick.RemoveListener(ShowStoreFeedback);
            if (feedbackCloseButton != null) feedbackCloseButton.onClick.RemoveListener(HideFeedback);
            if (runtimeChineseFont != null) Destroy(runtimeChineseFont);
        }

        public void Dispose()
        {
            cancellationRegistration.Dispose();
            completion.TrySetResult(SettlementResult.Cancelled());
        }
    }
}
