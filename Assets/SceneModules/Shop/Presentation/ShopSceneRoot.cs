using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Shop.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Shop
{
    /// <summary>商店场景根节点；售出请求由 GameFlow 在权威仓库与货币系统中提交。</summary>
    public sealed class ShopSceneRoot : MonoBehaviour, ISceneModule<ShopRequest, ShopResult>
    {
        private enum DemoWorkState
        {
            RawStone,
            InProgress,
            StorageFinished,
            ShopListed,
            ShopSoldPending,
            SoldSettled,
            OrderBound
        }

        private enum DemoStoneQuality { Ordinary, Fine, Superior, Rare, Supreme }
        private enum DemoProductGrade { Defective, Ordinary, Good, Superior, Treasure, Masterpiece }

        [Serializable]
        private sealed class DemoWorkData
        {
            public string WorkId;
            public string Name;
            public string DesignName;
            public string StoneColor;
            public string SourceMine;
            public DemoStoneQuality StoneQuality;
            public DemoProductGrade ProductGrade;
            public int FinalScore;
            public int FinalNormalPrice;
            public bool IsFinished;
            public bool IsAppraised;
            public bool IsOrderBound;
            public bool IsSold;
            public bool SettlementIssued;
            public DemoWorkState WorkState;
            public DateTime? ListedAtUtc;
            public DateTime? SellFinishAtUtc;
            public DateTime? SoldAtUtc;
            public DateTime? SettledAtUtc;
        }

        private sealed class DemoSaleRecord
        {
            public string WorkId;
            public string Name;
            public DemoProductGrade Grade;
            public int Price;
            public DateTime ListedAtUtc;
            public DateTime SoldAtUtc;
            public DateTime SettledAtUtc;
        }

        public const int DemoSaleDurationSeconds = 0;
        private const int ShelfCapacity = 3;
        private const int InitialDemoCoins = 2000;
        private const int SelectionCapacity = 8;
        private const int HistoryCapacity = 4;

        [Header("顶部与货架状态")]
        [SerializeField] private Text demoCoinText;
        [SerializeField] private Text shelfUsageText;
        [SerializeField] private Text pendingSettlementText;

        [Header("三个货架")]
        [SerializeField] private Button[] shelfButtons;
        [SerializeField] private Text[] shelfNameTexts;
        [SerializeField] private Text[] shelfGradeTexts;
        [SerializeField] private Text[] shelfPriceTexts;
        [SerializeField] private Text[] shelfStateTexts;
        [SerializeField] private Image[] shelfVisuals;

        [Header("选择上架作品")]
        [SerializeField] private CanvasGroup selectionWindow;
        [SerializeField] private Text selectionSummaryText;
        [SerializeField] private GameObject[] selectionRowObjects;
        [SerializeField] private Button[] selectionRowButtons;
        [SerializeField] private Image[] selectionRowBackgrounds;
        [SerializeField] private Text[] selectionNameTexts;
        [SerializeField] private Text[] selectionInfoTexts;
        [SerializeField] private Text[] selectionReasonTexts;
        [SerializeField] private Button selectionCloseButton;

        [Header("销售详情")]
        [SerializeField] private CanvasGroup detailWindow;
        [SerializeField] private Text detailTitleText;
        [SerializeField] private Text detailBodyText;
        [SerializeField] private Button unlistButton;
        [SerializeField] private Text unlistButtonText;
        [SerializeField] private Button settleButton;
        [SerializeField] private Text settleButtonText;
        [SerializeField] private Button detailCloseButton;

        [Header("销售历史")]
        [SerializeField] private GameObject[] historyRowObjects;
        [SerializeField] private Text[] historyRowTexts;
        [SerializeField] private Text historyEmptyText;

        [Header("交互入口与提示")]
        [SerializeField] private Button warehouseButton;
        [SerializeField] private Button returnWorkshopButton;
        [SerializeField] private CanvasGroup feedbackWindow;
        [SerializeField] private Text feedbackText;
        [SerializeField] private Button feedbackCloseButton;

        private readonly List<DemoWorkData> works = new List<DemoWorkData>();
        private readonly List<DemoWorkData> visibleSelectionWorks = new List<DemoWorkData>();
        private readonly List<DemoSaleRecord> saleHistory = new List<DemoSaleRecord>();
        private readonly DemoWorkData[] shelves = new DemoWorkData[ShelfCapacity];
        private int demoCoins;
        private int selectedShelfIndex = -1;
        private int detailShelfIndex = -1;
        private bool settlementHandling;
        private Font runtimeChineseFont;
        private readonly TaskCompletionSource<ShopResult> completion =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private SceneModuleContext context;
        private ShopRequest request;
        private CancellationTokenRegistration cancellationRegistration;

        public SceneId Id => ShopSceneId.Value;
        public Task<ShopResult> Completion => completion.Task;

        public void Initialize(SceneModuleContext sceneContext)
        {
            context = sceneContext ?? throw new ArgumentNullException(nameof(sceneContext));
            if (context.SceneId != Id) throw new ArgumentException("Shop scene id does not match its navigation context.", nameof(sceneContext));
        }

        public void Initialize(SceneModuleContext sceneContext, ShopRequest sceneRequest)
        {
            if (!ReferenceEquals(context, sceneContext)) throw new InvalidOperationException("Initialize(context) must run before request initialization.");
            request = sceneRequest ?? throw new ArgumentNullException(nameof(sceneRequest));
        }

        void ISceneModule.Start()
        {
            if (context == null || request == null) throw new InvalidOperationException("Shop must receive a request before it starts.");
            works.Clear();
            foreach (var item in request.SellableInkstones)
            {
                var stone = item.Inkstone.SourceStone;
                works.Add(CreateFinishedWork(
                    item.Inkstone.InkstoneId,
                    item.Inkstone.DisplayName,
                    item.Inkstone.DesignDisplayName,
                    DemoStoneQuality.Superior,
                    ToProductGrade(item.Inkstone.TotalScore),
                    item.Inkstone.TotalScore,
                    item.SalePrice,
                    stone.MaterialDisplayName,
                    stone.MaterialDisplayName));
            }
            demoCoins = request.CurrentCoins;
            RefreshAllViews();
            cancellationRegistration = context.CancellationToken.Register(() => completion.TrySetResult(ShopResult.Cancelled()));
        }

        private static readonly Color EmptyVisual = new Color(.24f, .35f, .32f, 1f);
        private static readonly Color SuperiorVisual = new Color(.24f, .48f, .45f, 1f);
        private static readonly Color RareVisual = new Color(.39f, .27f, .48f, 1f);
        private static readonly Color AvailableRow = new Color(.90f, .87f, .76f, 1f);
        private static readonly Color DisabledRow = new Color(.48f, .49f, .45f, 1f);

        private void Awake()
        {
            ReplaceFontsForChineseText();
            CreateDemoWorks();
            RegisterListeners();
            demoCoins = InitialDemoCoins;
            SetWindowImmediate(selectionWindow, false);
            SetWindowImmediate(detailWindow, false);
            SetWindowImmediate(feedbackWindow, false);
            RefreshAllViews();
        }

        private void CreateDemoWorks()
        {
            works.Clear();
            works.Add(CreateFinishedWork("shop-work-001", "经典矩形端砚", "经典矩形", DemoStoneQuality.Superior, DemoProductGrade.Superior, 87, 756, "紫青", "端溪 · 老坑"));
            works.Add(CreateFinishedWork("shop-work-002", "云龙淌池砚", "云龙淌池", DemoStoneQuality.Rare, DemoProductGrade.Treasure, 93, 1445, "青紫", "端溪 · 坑仔岩"));
            works.Add(CreateFinishedWork("shop-work-003", "荷叶随形砚", "荷叶随形", DemoStoneQuality.Fine, DemoProductGrade.Good, 78, 414, "青灰", "端溪 · 宋坑"));
            works.Add(CreateFinishedWork("shop-work-004", "祥云方池砚", "祥云方池", DemoStoneQuality.Ordinary, DemoProductGrade.Superior, 84, 560, "灰青", "斧柯东"));

            works.Add(new DemoWorkData
            {
                WorkId = "shop-disabled-raw", Name = "紫云坑原石", DesignName = "尚未选稿", StoneColor = "紫青", SourceMine = "紫云坑",
                StoneQuality = DemoStoneQuality.Fine, ProductGrade = DemoProductGrade.Defective, FinalScore = 0, FinalNormalPrice = 0,
                IsFinished = false, IsAppraised = false, WorkState = DemoWorkState.RawStone
            });
            works.Add(new DemoWorkData
            {
                WorkId = "shop-disabled-progress", Name = "金线云纹砚坯", DesignName = "金线云纹", StoneColor = "青褐", SourceMine = "端溪 · 宋坑",
                StoneQuality = DemoStoneQuality.Superior, ProductGrade = DemoProductGrade.Good, FinalScore = 73, FinalNormalPrice = 486,
                IsFinished = false, IsAppraised = false, WorkState = DemoWorkState.InProgress
            });
            var orderBound = CreateFinishedWork("shop-disabled-order", "兰亭雅砚", "兰亭雅集", DemoStoneQuality.Rare, DemoProductGrade.Superior, 88, 952, "青紫", "端溪 · 麻子坑");
            orderBound.IsOrderBound = true;
            orderBound.WorkState = DemoWorkState.OrderBound;
            works.Add(orderBound);
            var unappraised = CreateFinishedWork("shop-disabled-appraisal", "素月平板砚", "素月平板", DemoStoneQuality.Fine, DemoProductGrade.Good, 76, 414, "青灰", "端溪 · 宋坑");
            unappraised.IsAppraised = false;
            works.Add(unappraised);
        }

        private static DemoWorkData CreateFinishedWork(string id, string name, string designName, DemoStoneQuality stoneQuality,
            DemoProductGrade productGrade, int finalScore, int finalNormalPrice, string stoneColor, string sourceMine)
        {
            return new DemoWorkData
            {
                WorkId = id, Name = name, DesignName = designName, StoneQuality = stoneQuality, ProductGrade = productGrade,
                FinalScore = finalScore, FinalNormalPrice = finalNormalPrice, StoneColor = stoneColor, SourceMine = sourceMine,
                IsFinished = true, IsAppraised = true, IsOrderBound = false, IsSold = false,
                SettlementIssued = false, WorkState = DemoWorkState.StorageFinished
            };
        }

        private void RegisterListeners()
        {
            for (var i = 0; i < ShelfCapacity; i++)
            {
                var index = i;
                shelfButtons[i].onClick.AddListener(() => OpenShelf(index));
            }
            for (var i = 0; i < SelectionCapacity; i++)
            {
                var index = i;
                selectionRowButtons[i].onClick.AddListener(() => TryListVisibleWork(index));
            }
            selectionCloseButton.onClick.AddListener(CloseSelection);
            detailCloseButton.onClick.AddListener(CloseDetail);
            unlistButton.onClick.AddListener(TryUnlistDetailedWork);
            settleButton.onClick.AddListener(TrySettleDetailedWork);
            warehouseButton.onClick.AddListener(ShowWarehouseBoundary);
            returnWorkshopButton.onClick.AddListener(ShowWorkshopBoundary);
            feedbackCloseButton.onClick.AddListener(CloseFeedback);
        }

        private void OpenShelf(int shelfIndex)
        {
            if (shelfIndex < 0 || shelfIndex >= ShelfCapacity) return;
            var work = shelves[shelfIndex];
            if (work == null)
            {
                selectedShelfIndex = shelfIndex;
                OpenSelection();
                return;
            }
            detailShelfIndex = shelfIndex;
            RefreshDetailView();
            SetWindowImmediate(detailWindow, true);
        }

        private void OpenSelection()
        {
            RefreshSelectionView();
            SetWindowImmediate(selectionWindow, true);
        }

        private void RefreshSelectionView()
        {
            visibleSelectionWorks.Clear();
            visibleSelectionWorks.AddRange(works);
            var hasEmptyShelf = FindEmptyShelfIndex() >= 0;
            selectionSummaryText.text = hasEmptyShelf
                ? "只允许已完成、已鉴定、未绑定订单且售价有效的仓库成品上架。"
                : "货架已满，请先结算或在成交前下架作品。";

            for (var i = 0; i < SelectionCapacity; i++)
            {
                var visible = i < visibleSelectionWorks.Count;
                selectionRowObjects[i].SetActive(visible);
                if (!visible) continue;
                var work = visibleSelectionWorks[i];
                var reason = GetListingFailureReason(work, hasEmptyShelf);
                var eligible = string.IsNullOrEmpty(reason);
                selectionNameTexts[i].text = work.Name;
                selectionInfoTexts[i].text = BuildSelectionInfo(work);
                selectionReasonTexts[i].text = eligible ? "可上架 · 点击加入货架" : reason;
                selectionReasonTexts[i].color = eligible ? new Color(.10f, .35f, .22f, 1f) : new Color(.35f, .10f, .08f, 1f);
                selectionRowBackgrounds[i].color = eligible ? AvailableRow : DisabledRow;
                selectionRowButtons[i].interactable = eligible;
            }
        }

        private void TryListVisibleWork(int visibleIndex)
        {
            if (visibleIndex < 0 || visibleIndex >= visibleSelectionWorks.Count) return;
            var work = visibleSelectionWorks[visibleIndex];
            var emptyShelf = FindEmptyShelfIndex();
            var reason = GetListingFailureReason(work, emptyShelf >= 0);
            if (!string.IsNullOrEmpty(reason))
            {
                ShowFeedback(reason);
                return;
            }

            var targetShelf = selectedShelfIndex >= 0 && selectedShelfIndex < ShelfCapacity && shelves[selectedShelfIndex] == null
                ? selectedShelfIndex
                : emptyShelf;
            if (targetShelf < 0)
            {
                ShowFeedback("货架已满，请先结算或在成交前下架作品。");
                return;
            }

            var now = DateTime.UtcNow;
            work.WorkState = DemoWorkState.ShopListed;
            work.ListedAtUtc = now;
            work.SellFinishAtUtc = now.AddSeconds(DemoSaleDurationSeconds);
            shelves[targetShelf] = work;
            PromoteToPendingIfDue(work, now);
            selectedShelfIndex = -1;
            SetWindowImmediate(selectionWindow, false);
            RefreshAllViews();
            ShowFeedback($"《{work.Name}》已上架。\n演示销售时长为 0 秒，作品已成交并进入待结算。\n请手动点击货架并领取铜钱。");
        }

        private static void PromoteToPendingIfDue(DemoWorkData work, DateTime now)
        {
            if (work == null || work.WorkState != DemoWorkState.ShopListed || !work.SellFinishAtUtc.HasValue || now < work.SellFinishAtUtc.Value) return;
            work.WorkState = DemoWorkState.ShopSoldPending;
            work.IsSold = true;
            work.SoldAtUtc = work.SellFinishAtUtc.Value;
        }

        private void TryUnlistDetailedWork()
        {
            var work = GetDetailedWork();
            if (work == null) return;
            if (work.WorkState != DemoWorkState.ShopListed)
            {
                ShowFeedback("作品已经售出，无法下架；请领取铜钱完成结算。");
                return;
            }
            work.WorkState = DemoWorkState.StorageFinished;
            work.ListedAtUtc = null;
            work.SellFinishAtUtc = null;
            shelves[detailShelfIndex] = null;
            CloseDetail();
            RefreshAllViews();
            ShowFeedback($"《{work.Name}》已下架并恢复为本地演示仓库成品。");
        }

        private void TrySettleDetailedWork()
        {
            if (settlementHandling) return;
            var work = GetDetailedWork();
            if (work == null) return;
            if (work.WorkState != DemoWorkState.ShopSoldPending)
            {
                ShowFeedback(work.SettlementIssued ? "该作品已完成结算，不重复发放铜钱。" : "作品尚未成交，当前不能结算。");
                return;
            }
            if (work.SettlementIssued || ContainsSaleRecord(work.WorkId))
            {
                ShowFeedback("该作品已完成结算，不重复发放铜钱。");
                return;
            }

            settlementHandling = true;
            var settledAt = DateTime.UtcNow;
            work.SettlementIssued = true;
            demoCoins += work.FinalNormalPrice;
            work.WorkState = DemoWorkState.SoldSettled;
            work.SettledAtUtc = settledAt;
            saleHistory.Insert(0, new DemoSaleRecord
            {
                WorkId = work.WorkId, Name = work.Name, Grade = work.ProductGrade, Price = work.FinalNormalPrice,
                ListedAtUtc = work.ListedAtUtc ?? settledAt, SoldAtUtc = work.SoldAtUtc ?? settledAt, SettledAtUtc = settledAt
            });
            shelves[detailShelfIndex] = null;
            CloseDetail();
            RefreshAllViews();
            ShowFeedback($"结算完成：获得 {work.FinalNormalPrice} 铜钱。\n货架已释放，《{work.Name}》已从可操作库存移除。\n同一作品不会重复发放铜钱。");
            completion.TrySetResult(ShopResult.SaleRequested(work.WorkId));
            settlementHandling = false;
        }

        private bool ContainsSaleRecord(string workId)
        {
            for (var i = 0; i < saleHistory.Count; i++)
                if (saleHistory[i].WorkId == workId) return true;
            return false;
        }

        private DemoWorkData GetDetailedWork()
        {
            return detailShelfIndex >= 0 && detailShelfIndex < ShelfCapacity ? shelves[detailShelfIndex] : null;
        }

        private string GetListingFailureReason(DemoWorkData work, bool hasEmptyShelf)
        {
            if (work == null) return "作品实例不存在";
            if (!work.IsFinished)
                return work.WorkState == DemoWorkState.RawStone ? "原石尚未加工为端砚成品" : "作品仍在加工中";
            if (!work.IsAppraised) return "完成鉴定后才能上架";
            if (work.IsOrderBound || work.WorkState == DemoWorkState.OrderBound) return "作品已绑定订单，不能同时上架";
            if (work.IsSold || work.WorkState == DemoWorkState.ShopSoldPending || work.WorkState == DemoWorkState.SoldSettled) return "已售出作品不能上架";
            if (work.WorkState == DemoWorkState.ShopListed) return "该作品已在商店出售中";
            if (work.WorkState != DemoWorkState.StorageFinished) return "作品不是可上架的仓库成品";
            if (work.FinalNormalPrice <= 0) return "普通售价必须大于 0";
            if (work.FinalNormalPrice != CalculateExpectedNormalPrice(work)) return "售价与鉴定结果不一致";
            if (!hasEmptyShelf) return "当前没有空货架";
            return string.Empty;
        }

        private static int CalculateExpectedNormalPrice(DemoWorkData work)
        {
            return Mathf.RoundToInt(GetGradeBasePrice(work.ProductGrade) * GetStoneMultiplier(work.StoneQuality));
        }

        private static int GetGradeBasePrice(DemoProductGrade grade)
        {
            switch (grade)
            {
                case DemoProductGrade.Defective: return 150;
                case DemoProductGrade.Ordinary: return 240;
                case DemoProductGrade.Good: return 360;
                case DemoProductGrade.Superior: return 560;
                case DemoProductGrade.Treasure: return 850;
                case DemoProductGrade.Masterpiece: return 1300;
                default: throw new ArgumentOutOfRangeException(nameof(grade), grade, null);
            }
        }

        private static float GetStoneMultiplier(DemoStoneQuality quality)
        {
            switch (quality)
            {
                case DemoStoneQuality.Ordinary: return 1f;
                case DemoStoneQuality.Fine: return 1.15f;
                case DemoStoneQuality.Superior: return 1.35f;
                case DemoStoneQuality.Rare: return 1.70f;
                case DemoStoneQuality.Supreme: return 2.20f;
                default: throw new ArgumentOutOfRangeException(nameof(quality), quality, null);
            }
        }

        private int FindEmptyShelfIndex()
        {
            for (var i = 0; i < shelves.Length; i++) if (shelves[i] == null) return i;
            return -1;
        }

        private void RefreshAllViews()
        {
            demoCoinText.text = $"铜钱  {demoCoins}";
            var used = 0;
            var pending = 0;
            for (var i = 0; i < shelves.Length; i++)
            {
                if (shelves[i] != null) used++;
                if (shelves[i] != null && shelves[i].WorkState == DemoWorkState.ShopSoldPending) pending++;
                RefreshShelf(i);
            }
            shelfUsageText.text = $"货架 {used} / {ShelfCapacity}";
            pendingSettlementText.text = pending > 0 ? $"待领取 {pending} 件" : "暂无待结算";
            RefreshHistoryView();
        }

        private void RefreshShelf(int index)
        {
            var work = shelves[index];
            if (work == null)
            {
                shelfNameTexts[index].text = $"空货架 {index + 1}";
                shelfGradeTexts[index].text = "点击选择上架作品";
                shelfPriceTexts[index].text = "仅售已鉴定端砚成品";
                shelfStateTexts[index].text = "+ 上架";
                shelfVisuals[index].color = EmptyVisual;
                return;
            }
            shelfNameTexts[index].text = work.Name;
            shelfGradeTexts[index].text = $"{GetStoneQualityName(work.StoneQuality)} · {GetGradeName(work.ProductGrade)} · {work.FinalScore} 分";
            shelfPriceTexts[index].text = $"{work.FinalNormalPrice} 铜钱";
            shelfStateTexts[index].text = work.WorkState == DemoWorkState.ShopSoldPending ? "已成交 · 待领取" : "在售 · 可下架";
            shelfVisuals[index].color = work.StoneQuality == DemoStoneQuality.Rare ? RareVisual : SuperiorVisual;
        }

        private void RefreshDetailView()
        {
            var work = GetDetailedWork();
            if (work == null) return;
            detailTitleText.text = work.Name;
            detailBodyText.text =
                $"作品 ID：{work.WorkId}\n设计：{work.DesignName}\n石料：{GetStoneQualityName(work.StoneQuality)} · {work.StoneColor}\n来源：{work.SourceMine}\n" +
                $"品质：{GetGradeName(work.ProductGrade)}\n最终总评分：{work.FinalScore}\n普通售价：{work.FinalNormalPrice} 铜钱\n" +
                $"上架时间：{FormatTime(work.ListedAtUtc)}\n成交时间：{FormatTime(work.SoldAtUtc)}\n状态：{GetStateName(work.WorkState)}";
            var listed = work.WorkState == DemoWorkState.ShopListed;
            var pending = work.WorkState == DemoWorkState.ShopSoldPending;
            unlistButton.interactable = listed;
            unlistButtonText.text = listed ? "下架" : "成交后不可下架";
            settleButton.interactable = pending && !work.SettlementIssued;
            settleButtonText.text = pending ? $"领取 {work.FinalNormalPrice} 铜钱" : "尚未成交";
        }

        private void RefreshHistoryView()
        {
            historyEmptyText.gameObject.SetActive(saleHistory.Count == 0);
            for (var i = 0; i < HistoryCapacity; i++)
            {
                var visible = i < saleHistory.Count;
                historyRowObjects[i].SetActive(visible);
                if (!visible) continue;
                var record = saleHistory[i];
                historyRowTexts[i].text = $"{record.Name}  ·  {GetGradeName(record.Grade)}  ·  {record.Price} 铜钱\nID {record.WorkId}  |  上架 {record.ListedAtUtc:HH:mm:ss}  成交 {record.SoldAtUtc:HH:mm:ss}  结算 {record.SettledAtUtc:HH:mm:ss}";
            }
        }

        private static string BuildSelectionInfo(DemoWorkData work)
        {
            if (!work.IsFinished) return work.WorkState == DemoWorkState.RawStone ? $"{GetStoneQualityName(work.StoneQuality)} · 原石" : $"{GetStoneQualityName(work.StoneQuality)} · 加工中";
            return $"{GetStoneQualityName(work.StoneQuality)} · {GetGradeName(work.ProductGrade)} · {work.FinalScore} 分 · {work.FinalNormalPrice} 铜钱";
        }

        private static string GetStoneQualityName(DemoStoneQuality quality)
        {
            switch (quality)
            {
                case DemoStoneQuality.Ordinary: return "普通石";
                case DemoStoneQuality.Fine: return "良质石";
                case DemoStoneQuality.Superior: return "上质石";
                case DemoStoneQuality.Rare: return "珍稀石";
                case DemoStoneQuality.Supreme: return "极品石";
                default: throw new ArgumentOutOfRangeException(nameof(quality), quality, null);
            }
        }

        private static string GetGradeName(DemoProductGrade grade)
        {
            switch (grade)
            {
                case DemoProductGrade.Defective: return "残品";
                case DemoProductGrade.Ordinary: return "凡品";
                case DemoProductGrade.Good: return "良品";
                case DemoProductGrade.Superior: return "上品";
                case DemoProductGrade.Treasure: return "珍品";
                case DemoProductGrade.Masterpiece: return "绝品";
                default: throw new ArgumentOutOfRangeException(nameof(grade), grade, null);
            }
        }

        private static string GetStateName(DemoWorkState state)
        {
            switch (state)
            {
                case DemoWorkState.StorageFinished: return "仓库成品";
                case DemoWorkState.ShopListed: return "在售";
                case DemoWorkState.ShopSoldPending: return "待结算";
                case DemoWorkState.SoldSettled: return "已结算";
                case DemoWorkState.OrderBound: return "订单占用";
                case DemoWorkState.RawStone: return "原石";
                case DemoWorkState.InProgress: return "加工中";
                default: return state.ToString();
            }
        }

        private static string FormatTime(DateTime? time)
        {
            return time.HasValue ? time.Value.ToLocalTime().ToString("HH:mm:ss") : "—";
        }

        private void ShowWarehouseBoundary()
        {
            completion.TrySetResult(ShopResult.Cancelled());
        }
        private void ShowWorkshopBoundary()
        {
            completion.TrySetResult(ShopResult.Cancelled());
        }
        private void ShowFeedback(string message) { feedbackText.text = message; SetWindowImmediate(feedbackWindow, true); }
        private void CloseFeedback() { SetWindowImmediate(feedbackWindow, false); }
        private void CloseSelection() { selectedShelfIndex = -1; SetWindowImmediate(selectionWindow, false); }
        private void CloseDetail() { detailShelfIndex = -1; SetWindowImmediate(detailWindow, false); }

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
            completion.TrySetResult(ShopResult.Cancelled());
        }

        private static DemoProductGrade ToProductGrade(int score)
        {
            if (score < 60) return DemoProductGrade.Defective;
            if (score < 70) return DemoProductGrade.Ordinary;
            if (score < 80) return DemoProductGrade.Good;
            if (score < 90) return DemoProductGrade.Superior;
            if (score < 95) return DemoProductGrade.Treasure;
            return DemoProductGrade.Masterpiece;
        }
    }
}
