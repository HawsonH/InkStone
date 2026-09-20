using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Contracts.Common;
using InkStone.SceneModules.Warehouse.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Warehouse
{
    /// <summary>仓库场景根节点；选中的物品只作为 Result 交还给 GameFlow。</summary>
    public sealed class WarehouseSceneRoot : MonoBehaviour, ISceneModule<WarehouseRequest, WarehouseResult>
    {
        private enum ItemType { RawStone, InProgressInkstone, FinishedInkstone }
        private enum StoneGrade { Ordinary, Fine, Superior, Rare, Supreme }
        private enum ProcessState { RawStone, DraftSelected, Carving, PolishingAndWaxing, Finished, Settlement }
        private enum PrimaryCategory { All, ByGrade, ByProcess, FinishedGoods }

        [Serializable]
        private sealed class WarehouseItemData
        {
            public string ItemId;
            public string DisplayName;
            public ItemType ItemType;
            public StoneGrade StoneGrade;
            public float StoneScore;
            public string StoneColor;
            public string MineDisplayName;
            public string Description;
            public ProcessState ProcessState;
            public string DesignDraftName;
            public bool IsFinished;
            public bool IsAppraised;
            public string FinishedVisualId;
            public float CarveRawScore;
            public float GrindRawScore;
            public float WaxRawScore;
            public float CraftRawScore;
            public float CraftContribution;
            public float FinalScore;
            public int DisplayedFinalScore;
            public string Quality;
            public int QualityBasePrice;
            public float ValueMultiplier;
            public int FinalNormalPrice;
        }

        [Header("一级与二级分类")]
        [SerializeField] private Button[] primaryButtons;
        [SerializeField] private Button[] gradeButtons;
        [SerializeField] private Button[] processButtons;
        [SerializeField] private GameObject gradeFilterBar;
        [SerializeField] private GameObject processFilterBar;
        [SerializeField] private Text currentCategoryText;

        [Header("卡片网格")]
        [SerializeField] private ScrollRect itemScrollRect;
        [SerializeField] private GameObject[] cardObjects;
        [SerializeField] private Button[] cardButtons;
        [SerializeField] private Image[] cardBackgrounds;
        [SerializeField] private Image[] cardVisuals;
        [SerializeField] private Text[] cardNameTexts;
        [SerializeField] private Text[] cardGradeTexts;
        [SerializeField] private Text[] cardStateTexts;
        [SerializeField] private Text[] cardFinishedTexts;
        [SerializeField] private Text emptyCategoryText;

        [Header("主页面操作")]
        [SerializeField] private Button returnButton;

        [Header("详情弹窗")]
        [SerializeField] private CanvasGroup detailWindow;
        [SerializeField] private ScrollRect detailScrollRect;
        [SerializeField] private Button detailCloseButton;
        [SerializeField] private Image detailVisual;
        [SerializeField] private Text detailTitleText;
        [SerializeField] private Text detailCommonText;
        [SerializeField] private GameObject finishedDetailsSection;
        [SerializeField] private Text finishedDetailsText;
        [SerializeField] private Button productionButton;
        [SerializeField] private Text productionButtonText;

        [Header("状态提示")]
        [SerializeField] private CanvasGroup feedbackWindow;
        [SerializeField] private Text feedbackText;
        [SerializeField] private Button feedbackCloseButton;

        private readonly List<WarehouseItemData> items = new List<WarehouseItemData>();
        private readonly List<WarehouseItemData> visibleItems = new List<WarehouseItemData>();
        private PrimaryCategory category = PrimaryCategory.All;
        private StoneGrade selectedGrade = StoneGrade.Ordinary;
        private ProcessState selectedProcess = ProcessState.RawStone;
        private WarehouseItemData selectedItem;
        private Font runtimeChineseFont;
        private readonly TaskCompletionSource<WarehouseResult> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private SceneModuleContext context;
        private WarehouseRequest request;
        private CancellationTokenRegistration cancellationRegistration;
        private bool initialized;
        private bool started;
        private bool disposed;

        public SceneId Id => WarehouseSceneId.Value;
        public Task<WarehouseResult> Completion => completion.Task;

        private static readonly Color SelectedTab = new Color(.70f, .22f, .14f, 1f);
        private static readonly Color NormalTab = new Color(.16f, .25f, .23f, 1f);
        private static readonly Color SelectedFilter = new Color(.65f, .52f, .27f, 1f);
        private static readonly Color NormalFilter = new Color(.22f, .31f, .29f, 1f);

        private void Awake()
        {
            ReplaceFontsForChineseText();
            RegisterListeners();
            SetWindowImmediate(detailWindow, false);
            SetWindowImmediate(feedbackWindow, false);
            SelectPrimaryCategory(PrimaryCategory.All);
        }

        public void Initialize(SceneModuleContext sceneContext)
        {
            ThrowIfDisposed();
            context = sceneContext ?? throw new ArgumentNullException(nameof(sceneContext));
            if (context.SceneId != Id) throw new ArgumentException("Warehouse scene id does not match its navigation context.", nameof(sceneContext));
        }

        public void Initialize(SceneModuleContext sceneContext, WarehouseRequest warehouseRequest)
        {
            ThrowIfDisposed();
            if (!ReferenceEquals(context, sceneContext)) throw new InvalidOperationException("Initialize(context) must run before request initialization.");
            request = warehouseRequest ?? throw new ArgumentNullException(nameof(warehouseRequest));
            initialized = true;
        }

        void ISceneModule.Start()
        {
            ThrowIfDisposed();
            if (!initialized || context == null || request == null) throw new InvalidOperationException("The warehouse scene must be initialized before Start().");
            if (started) throw new InvalidOperationException("The warehouse scene can only be started once.");
            started = true;
            PopulateFromRequest();
            SelectPrimaryCategory(PrimaryCategory.All);
            cancellationRegistration = context.CancellationToken.Register(Dispose);
        }

        private void PopulateFromRequest()
        {
            items.Clear();
            selectedItem = null;

            foreach (var source in request.Items)
            {
                items.Add(CreateRequestItem(source));
            }
        }

        private static WarehouseItemData CreateRequestItem(WarehouseItemSnapshot source)
        {
            var process = source.Kind switch
            {
                WarehouseItemKind.Stone => ProcessState.RawStone,
                WarehouseItemKind.FinishedInkstone => ProcessState.Finished,
                WarehouseItemKind.InProgressInkstone => ToProcessState(source.CurrentStep.Value),
                _ => throw new ArgumentOutOfRangeException(nameof(source.Kind), source.Kind, null)
            };

            var isFinished = source.Kind == WarehouseItemKind.FinishedInkstone;
            var score = source.TotalScore.GetValueOrDefault();
            return new WarehouseItemData
            {
                ItemId = source.ItemId,
                DisplayName = source.DisplayName,
                ItemType = ToItemType(source.Kind),
                StoneGrade = StoneGrade.Fine,
                StoneScore = 0f,
                StoneColor = "待鉴定",
                MineDisplayName = "正式仓库记录",
                Description = isFinished
                    ? "已完成结算的端砚成品，可交付订单或在集市出售。"
                    : "该物品由正式流程管理；选择后可继续对应工序。",
                ProcessState = process,
                DesignDraftName = process == ProcessState.RawStone ? "尚未选择" : "流程已记录",
                IsFinished = isFinished,
                IsAppraised = isFinished,
                FinishedVisualId = source.ItemId,
                FinalScore = score,
                DisplayedFinalScore = score,
                Quality = isFinished ? GetQualityName(score) : string.Empty,
                QualityBasePrice = isFinished ? GetQualityBasePrice(score) : 0,
                ValueMultiplier = 1f,
                FinalNormalPrice = score
            };
        }

        private static ItemType ToItemType(WarehouseItemKind kind) => kind switch
        {
            WarehouseItemKind.Stone => ItemType.RawStone,
            WarehouseItemKind.InProgressInkstone => ItemType.InProgressInkstone,
            WarehouseItemKind.FinishedInkstone => ItemType.FinishedInkstone,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
        };

        private static ProcessState ToProcessState(ProductionStep step) => step switch
        {
            ProductionStep.Design => ProcessState.RawStone,
            ProductionStep.Carving => ProcessState.DraftSelected,
            ProductionStep.Polishing => ProcessState.PolishingAndWaxing,
            ProductionStep.Waxing => ProcessState.PolishingAndWaxing,
            ProductionStep.Settlement => ProcessState.Settlement,
            _ => throw new ArgumentOutOfRangeException(nameof(step), step, null)
        };

        private void CreateDemoItems()
        {
            items.Add(new WarehouseItemData
            {
                ItemId = "finished-cloud-dragon-001", DisplayName = "云龙淌池砚", ItemType = ItemType.FinishedInkstone,
                StoneGrade = StoneGrade.Rare, StoneScore = 18f, StoneColor = "紫青色", MineDisplayName = "端溪 · 坑仔岩",
                Description = "砚堂开阔，云龙纹饰清晰，石色沉静，发墨细腻。", ProcessState = ProcessState.Finished,
                DesignDraftName = "云龙淌池式", IsFinished = true, IsAppraised = true, FinishedVisualId = "cloud-dragon-finished",
                CarveRawScore = 38f, GrindRawScore = 33f, WaxRawScore = 23f, CraftRawScore = 94f,
                CraftContribution = 75.2f, FinalScore = 93.2f, DisplayedFinalScore = 93, Quality = "珍品",
                QualityBasePrice = 850, ValueMultiplier = 1.70f, FinalNormalPrice = 1445
            });
            items.Add(new WarehouseItemData
            {
                ItemId = "finished-classic-001", DisplayName = "经典矩形端砚", ItemType = ItemType.FinishedInkstone,
                StoneGrade = StoneGrade.Superior, StoneScore = 16f, StoneColor = "青紫色", MineDisplayName = "端溪 · 老坑",
                Description = "砚面平整，边饰清晰，墨池温润。", ProcessState = ProcessState.Finished,
                DesignDraftName = "经典矩形式", IsFinished = true, IsAppraised = true, FinishedVisualId = "classic-rectangle-finished",
                CarveRawScore = 36f, GrindRawScore = 31f, WaxRawScore = 22f, CraftRawScore = 89f,
                CraftContribution = 71.2f, FinalScore = 87.2f, DisplayedFinalScore = 87, Quality = "上品",
                QualityBasePrice = 560, ValueMultiplier = 1.35f, FinalNormalPrice = 756
            });
            items.Add(new WarehouseItemData
            {
                ItemId = "wip-jade-tablet-001", DisplayName = "翡翠平板砚坯", ItemType = ItemType.InProgressInkstone,
                StoneGrade = StoneGrade.Supreme, StoneScore = 20f, StoneColor = "翠绿色", MineDisplayName = "端溪 · 水岩",
                Description = "石质极细，主体雕刻已经完成，正在进行砚面打磨与上蜡。", ProcessState = ProcessState.PolishingAndWaxing,
                DesignDraftName = "平板砚式", IsFinished = false, IsAppraised = false, FinishedVisualId = "jade-tablet-wip", ValueMultiplier = 2.20f
            });
            items.Add(new WarehouseItemData
            {
                ItemId = "wip-gold-cloud-001", DisplayName = "金线云纹砚坯", ItemType = ItemType.InProgressInkstone,
                StoneGrade = StoneGrade.Rare, StoneScore = 18f, StoneColor = "紫褐色带金线", MineDisplayName = "端溪 · 麻子坑",
                Description = "天然金线纹理沿砚侧展开，云纹轮廓正在雕刻。", ProcessState = ProcessState.Carving,
                DesignDraftName = "金线云纹式", IsFinished = false, IsAppraised = false, FinishedVisualId = "gold-cloud-wip", ValueMultiplier = 1.70f
            });
            items.Add(new WarehouseItemData
            {
                ItemId = "wip-blue-flower-001", DisplayName = "青花方池砚坯", ItemType = ItemType.InProgressInkstone,
                StoneGrade = StoneGrade.Superior, StoneScore = 16f, StoneColor = "青灰色带青花", MineDisplayName = "端溪 · 宋坑",
                Description = "青花纹理集中在砚首，已经选定方池设计稿，尚未开始雕刻。", ProcessState = ProcessState.DraftSelected,
                DesignDraftName = "青花方池式", IsFinished = false, IsAppraised = false, FinishedVisualId = "blue-flower-draft", ValueMultiplier = 1.35f
            });
            items.Add(new WarehouseItemData
            {
                ItemId = "stone-purple-cloud-001", DisplayName = "紫云坑原石", ItemType = ItemType.RawStone,
                StoneGrade = StoneGrade.Fine, StoneScore = 14f, StoneColor = "紫灰色", MineDisplayName = "端溪 · 宣德岩",
                Description = "石皮完整，局部可见柔和紫晕，适合中型砚式。", ProcessState = ProcessState.RawStone,
                DesignDraftName = "尚未选择", IsFinished = false, IsAppraised = false, FinishedVisualId = "purple-cloud-raw", ValueMultiplier = 1.15f
            });
            items.Add(new WarehouseItemData
            {
                ItemId = "stone-grey-stream-001", DisplayName = "青灰溪石", ItemType = ItemType.RawStone,
                StoneGrade = StoneGrade.Ordinary, StoneScore = 12f, StoneColor = "青灰色", MineDisplayName = "端溪 · 溪涧料场",
                Description = "常见端溪石料，形制规整，可用于练习基础设计与雕刻。", ProcessState = ProcessState.RawStone,
                DesignDraftName = "尚未选择", IsFinished = false, IsAppraised = false, FinishedVisualId = "grey-stream-raw", ValueMultiplier = 1.00f
            });

            AddCurrentProductionItem();
        }

        private void AddCurrentProductionItem()
        {
            // 正式仓库内容由 Gateway 的 WarehouseRequest 提供，禁止读取静态 Session。
        }

        private void RegisterListeners()
        {
            for (var i = 0; i < primaryButtons.Length; i++)
            {
                var index = i;
                primaryButtons[i].onClick.AddListener(() => SelectPrimaryCategory((PrimaryCategory)index));
            }
            for (var i = 0; i < gradeButtons.Length; i++)
            {
                var index = i;
                gradeButtons[i].onClick.AddListener(() => SelectGrade((StoneGrade)index));
            }
            for (var i = 0; i < processButtons.Length; i++)
            {
                var index = i;
                processButtons[i].onClick.AddListener(() => SelectProcess((ProcessState)index));
            }
            for (var i = 0; i < cardButtons.Length; i++)
            {
                var index = i;
                cardButtons[i].onClick.AddListener(() => OpenCardAt(index));
            }
            detailCloseButton.onClick.AddListener(CloseDetail);
            productionButton.onClick.AddListener(ContinueProduction);
            feedbackCloseButton.onClick.AddListener(CloseFeedback);
            returnButton.onClick.AddListener(ShowReturnFeedback);
        }

        private void SelectPrimaryCategory(PrimaryCategory value)
        {
            category = value;
            gradeFilterBar.SetActive(value == PrimaryCategory.ByGrade);
            processFilterBar.SetActive(value == PrimaryCategory.ByProcess);
            RefreshSelectionColors();
            RefreshCards(true);
        }

        private void SelectGrade(StoneGrade value)
        {
            selectedGrade = value;
            RefreshSelectionColors();
            RefreshCards(true);
        }

        private void SelectProcess(ProcessState value)
        {
            selectedProcess = value;
            RefreshSelectionColors();
            RefreshCards(true);
        }

        private void RefreshCards(bool resetScroll)
        {
            visibleItems.Clear();
            foreach (var item in items)
            {
                if (MatchesCurrentFilter(item)) visibleItems.Add(item);
            }

            for (var i = 0; i < cardObjects.Length; i++)
            {
                var visible = i < visibleItems.Count;
                cardObjects[i].SetActive(visible);
                if (visible) BindCard(i, visibleItems[i]);
            }
            emptyCategoryText.gameObject.SetActive(visibleItems.Count == 0);
            currentCategoryText.text = $"{GetCurrentCategoryName()} · {visibleItems.Count} 件";
            if (resetScroll)
            {
                Canvas.ForceUpdateCanvases();
                itemScrollRect.verticalNormalizedPosition = 1f;
            }
        }

        private bool MatchesCurrentFilter(WarehouseItemData item)
        {
            switch (category)
            {
                case PrimaryCategory.All: return true;
                case PrimaryCategory.ByGrade: return item.StoneGrade == selectedGrade;
                case PrimaryCategory.ByProcess: return item.ProcessState == selectedProcess;
                case PrimaryCategory.FinishedGoods: return item.IsFinished && item.IsAppraised;
                default: throw new ArgumentOutOfRangeException();
            }
        }

        private void BindCard(int index, WarehouseItemData item)
        {
            cardNameTexts[index].text = item.DisplayName;
            cardGradeTexts[index].text = GetGradeName(item.StoneGrade);
            cardStateTexts[index].text = GetProcessName(item.ProcessState);
            cardVisuals[index].color = GetStoneColor(item.StoneGrade);
            cardBackgrounds[index].color = item.IsFinished ? new Color(.19f, .28f, .25f, 1f) : new Color(.12f, .19f, .18f, 1f);
            cardFinishedTexts[index].gameObject.SetActive(item.IsFinished);
            cardFinishedTexts[index].text = item.IsFinished
                ? category == PrimaryCategory.FinishedGoods
                    ? $"{item.Quality} · {item.DisplayedFinalScore} 分\n估价 {item.FinalNormalPrice} 铜钱"
                    : $"{item.Quality} · 最终分 {item.DisplayedFinalScore}"
                : string.Empty;
        }

        private void OpenCardAt(int index)
        {
            if (index < 0 || index >= visibleItems.Count) return;
            selectedItem = visibleItems[index];
            detailTitleText.text = selectedItem.DisplayName;
            detailVisual.color = GetStoneColor(selectedItem.StoneGrade);
            detailCommonText.text =
                $"品级：{GetGradeName(selectedItem.StoneGrade)}\n" +
                $"石质分：{selectedItem.StoneScore:0.#} / 20\n" +
                $"石头颜色：{selectedItem.StoneColor}\n" +
                $"出处矿坑：{selectedItem.MineDisplayName}\n" +
                $"当前工序：{GetProcessName(selectedItem.ProcessState)}\n" +
                $"设计稿名称：{selectedItem.DesignDraftName}\n\n" +
                $"信息介绍：{selectedItem.Description}";

            finishedDetailsSection.SetActive(selectedItem.IsFinished);
            productionButton.gameObject.SetActive(!selectedItem.IsFinished);
            if (selectedItem.IsFinished)
            {
                finishedDetailsText.text =
                    $"雕刻原始分：{selectedItem.CarveRawScore:0.#} / 40\n" +
                    $"打磨原始分：{selectedItem.GrindRawScore:0.#} / 35\n" +
                    $"上蜡原始分：{selectedItem.WaxRawScore:0.#} / 25\n" +
                    $"工艺原始分：{selectedItem.CraftRawScore:0.#} / 100\n" +
                    $"工艺贡献：{selectedItem.CraftContribution:0.#} / 80\n" +
                    $"石质分：{selectedItem.StoneScore:0.#} / 20\n" +
                    $"最终总评分：{selectedItem.DisplayedFinalScore} / 100（结算值 {selectedItem.FinalScore:0.#}）\n" +
                    $"成品品质：{selectedItem.Quality}\n" +
                    $"普通出售估价：{selectedItem.FinalNormalPrice} 铜钱";
            }
            else
            {
                productionButtonText.text = GetProductionButtonLabel(selectedItem.ProcessState);
            }

            detailScrollRect.verticalNormalizedPosition = 1f;
            SetWindowImmediate(detailWindow, true);
            detailWindow.transform.SetAsLastSibling();
        }

        private void CloseDetail()
        {
            SetWindowImmediate(detailWindow, false);
            selectedItem = null;
        }

        private void ContinueProduction()
        {
            if (selectedItem == null || selectedItem.IsFinished) return;
            CloseDetail();
            completion.TrySetResult(WarehouseResult.ItemSelected(selectedItem.ItemId, ToResultKind(selectedItem.ItemType)));
        }

        private void ShowReturnFeedback()
        {
            if (started)
            {
                completion.TrySetResult(WarehouseResult.Cancelled());
                return;
            }

            completion.TrySetResult(WarehouseResult.Cancelled());
        }

        private void OpenFeedback()
        {
            SetWindowImmediate(feedbackWindow, true);
            feedbackWindow.transform.SetAsLastSibling();
        }

        private void CloseFeedback()
        {
            SetWindowImmediate(feedbackWindow, false);
        }

        private void RefreshSelectionColors()
        {
            for (var i = 0; i < primaryButtons.Length; i++) primaryButtons[i].targetGraphic.color = i == (int)category ? SelectedTab : NormalTab;
            for (var i = 0; i < gradeButtons.Length; i++) gradeButtons[i].targetGraphic.color = i == (int)selectedGrade ? SelectedFilter : NormalFilter;
            for (var i = 0; i < processButtons.Length; i++) processButtons[i].targetGraphic.color = i == (int)selectedProcess ? SelectedFilter : NormalFilter;
        }

        private string GetCurrentCategoryName()
        {
            switch (category)
            {
                case PrimaryCategory.All: return "全部";
                case PrimaryCategory.ByGrade: return $"按品级 · {GetGradeName(selectedGrade)}";
                case PrimaryCategory.ByProcess: return $"按工序 · {GetProcessName(selectedProcess)}";
                case PrimaryCategory.FinishedGoods: return "成品商品";
                default: throw new ArgumentOutOfRangeException();
            }
        }

        private static string GetGradeName(StoneGrade grade)
        {
            switch (grade)
            {
                case StoneGrade.Ordinary: return "普通石";
                case StoneGrade.Fine: return "良质石";
                case StoneGrade.Superior: return "上质石";
                case StoneGrade.Rare: return "珍稀石";
                case StoneGrade.Supreme: return "极品石";
                default: throw new ArgumentOutOfRangeException(nameof(grade), grade, null);
            }
        }

        private static string GetProcessName(ProcessState state)
        {
            switch (state)
            {
                case ProcessState.RawStone: return "原石";
                case ProcessState.DraftSelected: return "已选设计稿";
                case ProcessState.Carving: return "雕刻中";
                case ProcessState.PolishingAndWaxing: return "打磨与上蜡中";
                case ProcessState.Settlement: return "等待结算";
                case ProcessState.Finished: return "已完成";
                default: throw new ArgumentOutOfRangeException(nameof(state), state, null);
            }
        }

        private static string GetProductionButtonLabel(ProcessState state)
        {
            switch (state)
            {
                case ProcessState.RawStone: return "开始设计";
                case ProcessState.DraftSelected: return "开始雕刻";
                case ProcessState.Carving: return "继续雕刻";
                case ProcessState.PolishingAndWaxing: return "继续打磨与上蜡";
                case ProcessState.Settlement: return "进行结算";
                default: return string.Empty;
            }
        }

        private static string GetTargetProcessName(ProcessState state)
        {
            switch (state)
            {
                case ProcessState.RawStone: return "设计工序";
                case ProcessState.DraftSelected:
                case ProcessState.Carving: return "雕刻工序";
                case ProcessState.PolishingAndWaxing: return "打磨与上蜡工序";
                default: return "对应工序";
            }
        }

        private static Color GetStoneColor(StoneGrade grade)
        {
            switch (grade)
            {
                case StoneGrade.Ordinary: return new Color(.34f, .43f, .42f, 1f);
                case StoneGrade.Fine: return new Color(.40f, .35f, .49f, 1f);
                case StoneGrade.Superior: return new Color(.24f, .42f, .43f, 1f);
                case StoneGrade.Rare: return new Color(.35f, .25f, .45f, 1f);
                case StoneGrade.Supreme: return new Color(.20f, .50f, .39f, 1f);
                default: return Color.gray;
            }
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

        private static string GetTargetScene(ProcessState state)
        {
            switch (state)
            {
                case ProcessState.RawStone:
                    return "Assets/SceneModules/Design/Scenes/Design.unity";
                case ProcessState.DraftSelected:
                case ProcessState.Carving:
                    return "Assets/SceneModules/Carving/Scenes/Carving.unity";
                case ProcessState.PolishingAndWaxing:
                    return "Assets/SceneModules/PolishingWaxing/Scenes/PolishingWaxing.unity";
                default:
                    return null;
            }
        }

        private static WarehouseItemKind ToResultKind(ItemType itemType) => itemType switch
        {
            ItemType.RawStone => WarehouseItemKind.Stone,
            ItemType.InProgressInkstone => WarehouseItemKind.InProgressInkstone,
            ItemType.FinishedInkstone => WarehouseItemKind.FinishedInkstone,
            _ => throw new ArgumentOutOfRangeException(nameof(itemType), itemType, null)
        };

        private static string GetDesignGrade(StoneGrade grade)
        {
            switch (grade)
            {
                case StoneGrade.Rare:
                case StoneGrade.Supreme:
                    return "特级";
                case StoneGrade.Fine:
                case StoneGrade.Superior:
                    return "一级";
                default:
                    return "二级";
            }
        }

        private static void LoadSelectedItemIntoSession(WarehouseItemData item)
        {
            // 正式流程不写静态跨场景状态。
        }

        private static StoneGrade GetSessionStoneGrade(string grade)
        {
            switch (grade)
            {
                case "极品石": return StoneGrade.Supreme;
                case "珍稀石": return StoneGrade.Rare;
                case "上质石": return StoneGrade.Superior;
                case "良质石": return StoneGrade.Fine;
                default: return StoneGrade.Ordinary;
            }
        }

        private static ProcessState GetSessionProcessState(string stage)
        {
            switch (stage)
            {
                case "Carving": return ProcessState.Carving;
                case "PolishingAndWaxing": return ProcessState.PolishingAndWaxing;
                case "Finished": return ProcessState.Finished;
                case "RawStone": return ProcessState.RawStone;
                default: return ProcessState.DraftSelected;
            }
        }

        private static string GetQualityName(float finalScore)
        {
            if (finalScore < 60f) return "残品";
            if (finalScore < 70f) return "凡品";
            if (finalScore < 80f) return "良品";
            if (finalScore < 90f) return "上品";
            if (finalScore < 95f) return "珍品";
            return "绝品";
        }

        private static int GetQualityBasePrice(float finalScore)
        {
            if (finalScore < 60f) return 150;
            if (finalScore < 70f) return 240;
            if (finalScore < 80f) return 360;
            if (finalScore < 90f) return 560;
            if (finalScore < 95f) return 850;
            return 1300;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            cancellationRegistration.Dispose();
        }

        private void ThrowIfDisposed()
        {
            if (disposed) throw new ObjectDisposedException(nameof(WarehouseSceneRoot));
        }
    }
}
