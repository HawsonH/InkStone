using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Order.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Order
{
    /// <summary>订单场景根节点；交付选择作为 Result 交回给 GameFlow 校验。</summary>
    public sealed class OrderSceneRoot : MonoBehaviour, ISceneModule<OrderRequest, OrderResult>
    {
        private enum DemoOrderType { Ordinary, Advanced, SpecialCollection }
        private enum DemoStoneRank { Ordinary = 1, Fine = 2, Superior = 3, Rare = 4, Supreme = 5 }

        [Serializable]
        private sealed class DemoOrderData
        {
            public string Id;
            public DemoOrderType Type;
            public DemoStoneRank RequiredRank;
            public int MinimumScore;
            public decimal Multiplier;
            public DateTime AcceptedAtUtc;
            public DateTime ExpiresAtUtc;
            public bool Accepted;
        }

        [Serializable]
        private sealed class DemoFinishedWorkData
        {
            public string Id;
            public string Name;
            public DemoStoneRank StoneRank;
            public int FinalScore;
            public int FinalNormalPrice;
            public DateTime ObtainedAtUtc;
            public bool IsAppraised;
            public bool IsWarehouseFinished;
            public bool IsInShop;
            public bool IsBoundToOtherOrder;
            public bool IsSettled;
            public bool IsDelivered;
        }

        private readonly struct WeightedValue<T>
        {
            public readonly T Value;
            public readonly int Weight;

            public WeightedValue(T value, int weight)
            {
                Value = value;
                Weight = weight;
            }
        }

        private const int AcceptedCapacity = 3;
        private const int CandidateCapacity = 6;
        private const int InitialDemoCoins = 2000;
        private const int DailyFreeRefreshCount = 3;
        private const int BusinessDayResetHour = 4;
        private const int DurationHours = 72;

        [Header("黑盒配置（不向玩家显示）")]
        [SerializeField] private bool specialCollectionOrderEnabled = false;

        [Header("页面状态")]
        [SerializeField] private Text demoCoinText;
        [SerializeField] private Text acceptedHeaderText;
        [SerializeField] private Text refreshStatusText;
        [SerializeField] private Button refreshButton;
        [SerializeField] private Text refreshButtonText;

        [Header("已接取订单卡")]
        [SerializeField] private GameObject[] acceptedCardObjects;
        [SerializeField] private Button[] acceptedCardButtons;
        [SerializeField] private Text[] acceptedTypeTexts;
        [SerializeField] private Text[] acceptedRequirementTexts;
        [SerializeField] private Text[] acceptedMultiplierTexts;
        [SerializeField] private Text[] acceptedTimeTexts;
        [SerializeField] private Text[] acceptedMatchTexts;
        [SerializeField] private Button[] deliverButtons;
        [SerializeField] private Button[] abandonButtons;

        [Header("候选订单卡")]
        [SerializeField] private GameObject[] candidateCardObjects;
        [SerializeField] private Text[] candidateTypeTexts;
        [SerializeField] private Text[] candidateRequirementTexts;
        [SerializeField] private Text[] candidateMultiplierTexts;
        [SerializeField] private Button[] acceptButtons;
        [SerializeField] private Text[] acceptButtonTexts;

        [Header("订单详情")]
        [SerializeField] private CanvasGroup detailWindow;
        [SerializeField] private Text detailTitleText;
        [SerializeField] private Text detailBodyText;
        [SerializeField] private Button detailCloseButton;

        [Header("匹配作品")]
        [SerializeField] private CanvasGroup matchingWindow;
        [SerializeField] private Text matchingTitleText;
        [SerializeField] private GameObject[] matchingRowObjects;
        [SerializeField] private Button[] matchingRowButtons;
        [SerializeField] private Text[] matchingRowTexts;
        [SerializeField] private Text selectedRewardText;
        [SerializeField] private Button submitButton;
        [SerializeField] private Button matchingCloseButton;

        [Header("放弃确认")]
        [SerializeField] private CanvasGroup abandonWindow;
        [SerializeField] private Text abandonBodyText;
        [SerializeField] private Button abandonConfirmButton;
        [SerializeField] private Button abandonCancelButton;

        [Header("结果提示")]
        [SerializeField] private CanvasGroup feedbackWindow;
        [SerializeField] private Text feedbackText;
        [SerializeField] private Button feedbackCloseButton;

        private readonly List<DemoOrderData> acceptedOrders = new List<DemoOrderData>();
        private readonly DemoOrderData[] candidateSlots = new DemoOrderData[CandidateCapacity];
        private readonly List<DemoFinishedWorkData> works = new List<DemoFinishedWorkData>();
        private readonly List<DemoFinishedWorkData> visibleMatches = new List<DemoFinishedWorkData>();

        private int demoCoins;
        private int freeRefreshRemaining;
        private int paidRefreshCount;
        private int poolRevision;
        private int nextOrderSequence;
        private DateTime currentBusinessDay;
        private float nextClockRefresh;
        private bool refreshHandling;
        private bool submitHandling;
        private readonly bool[] acceptHandling = new bool[CandidateCapacity];
        private DemoOrderData detailOrder;
        private DemoOrderData matchingOrder;
        private DemoOrderData abandonOrder;
        private DemoFinishedWorkData selectedWork;
        private Font runtimeChineseFont;
        private readonly TaskCompletionSource<OrderResult> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private SceneModuleContext context;
        private OrderRequest request;
        private CancellationTokenRegistration cancellationRegistration;
        private bool initialized;
        private bool started;
        private bool disposed;

        public SceneId Id => OrderSceneId.Value;
        public Task<OrderResult> Completion => completion.Task;

        private void Awake()
        {
            ReplaceFontsForChineseText();
            CreateDemoWorks();
            RegisterListeners();
            ResetSessionState();
            SetWindowImmediate(detailWindow, false);
            SetWindowImmediate(matchingWindow, false);
            SetWindowImmediate(abandonWindow, false);
            SetWindowImmediate(feedbackWindow, false);
            RefreshAllViews();
            BindLegacyReturnButton();
        }

        public void Initialize(SceneModuleContext sceneContext)
        {
            ThrowIfDisposed();
            context = sceneContext ?? throw new ArgumentNullException(nameof(sceneContext));
            if (context.SceneId != Id) throw new ArgumentException("Order scene id does not match its navigation context.", nameof(sceneContext));
        }

        public void Initialize(SceneModuleContext sceneContext, OrderRequest orderRequest)
        {
            ThrowIfDisposed();
            if (!ReferenceEquals(context, sceneContext)) throw new InvalidOperationException("Initialize(context) must run before request initialization.");
            request = orderRequest ?? throw new ArgumentNullException(nameof(orderRequest));
            initialized = true;
        }

        void ISceneModule.Start()
        {
            ThrowIfDisposed();
            if (!initialized || context == null || request == null) throw new InvalidOperationException("The order scene must be initialized before Start().");
            if (started) throw new InvalidOperationException("The order scene can only be started once.");
            started = true;
            cancellationRegistration = context.CancellationToken.Register(Dispose);
        }

        private void Update()
        {
            if (Time.unscaledTime < nextClockRefresh) return;
            nextClockRefresh = Time.unscaledTime + 1f;
            HandleBusinessDayChange();
            HandleExpiredOrders();
            RefreshAcceptedViews();
        }

        private void ResetSessionState()
        {
            demoCoins = InitialDemoCoins;
            freeRefreshRemaining = DailyFreeRefreshCount;
            paidRefreshCount = 0;
            poolRevision = 1;
            nextOrderSequence = 1;
            currentBusinessDay = GetBusinessDay(DateTime.Now);
            acceptedOrders.Clear();
            Array.Clear(candidateSlots, 0, candidateSlots.Length);

            var now = DateTime.UtcNow;
            acceptedOrders.Add(new DemoOrderData
            {
                Id = NextOrderId(), Type = DemoOrderType.Advanced, RequiredRank = DemoStoneRank.Superior,
                MinimumScore = 80, Multiplier = 1.50m, Accepted = true,
                AcceptedAtUtc = now.AddMinutes(-24), ExpiresAtUtc = now.AddHours(DurationHours).AddMinutes(-24)
            });
            GenerateCandidatePool();
        }

        private void CreateDemoWorks()
        {
            var now = DateTime.UtcNow;
            works.Add(NewWork("work-exact-001", "青云方池砚", DemoStoneRank.Superior, 80, 756, now.AddDays(-8)));
            works.Add(NewWork("work-score-001", "松风抄手砚", DemoStoneRank.Superior, 84, 810, now.AddDays(-6)));
            works.Add(NewWork("work-rank-001", "云龙淌池砚", DemoStoneRank.Rare, 83, 1445, now.AddDays(-10)));
            works.Add(NewWork("work-premium-001", "翡翠平板砚", DemoStoneRank.Supreme, 96, 2860, now.AddDays(-2)));
            works.Add(NewWork("work-low-rank", "紫云素池砚", DemoStoneRank.Fine, 91, 935, now.AddDays(-4)));
            works.Add(NewWork("work-low-score", "金线云纹砚", DemoStoneRank.Rare, 79, 1210, now.AddDays(-3)));

            var unappraised = NewWork("work-unappraised", "未鉴定蕉叶砚", DemoStoneRank.Rare, 90, 1500, now.AddDays(-1));
            unappraised.IsAppraised = false;
            works.Add(unappraised);
            var inShop = NewWork("work-shop", "在售荷叶砚", DemoStoneRank.Rare, 92, 1580, now.AddDays(-5));
            inShop.IsInShop = true;
            works.Add(inShop);
            var bound = NewWork("work-bound", "已绑定兽面砚", DemoStoneRank.Supreme, 95, 2700, now.AddDays(-7));
            bound.IsBoundToOtherOrder = true;
            works.Add(bound);
            var settled = NewWork("work-settled", "已结算随形砚", DemoStoneRank.Rare, 88, 1390, now.AddDays(-9));
            settled.IsSettled = true;
            works.Add(settled);
        }

        private static DemoFinishedWorkData NewWork(string id, string name, DemoStoneRank rank, int score, int price, DateTime obtainedAt)
        {
            return new DemoFinishedWorkData
            {
                Id = id, Name = name, StoneRank = rank, FinalScore = score, FinalNormalPrice = price,
                ObtainedAtUtc = obtainedAt, IsAppraised = true, IsWarehouseFinished = true
            };
        }

        private void RegisterListeners()
        {
            refreshButton.onClick.AddListener(RefreshCandidatePool);
            for (var i = 0; i < AcceptedCapacity; i++)
            {
                var index = i;
                acceptedCardButtons[i].onClick.AddListener(() => OpenAcceptedDetail(index));
                deliverButtons[i].onClick.AddListener(() => OpenMatches(index));
                abandonButtons[i].onClick.AddListener(() => OpenAbandonConfirmation(index));
            }
            for (var i = 0; i < CandidateCapacity; i++)
            {
                var index = i;
                acceptButtons[i].onClick.AddListener(() => AcceptCandidate(index));
            }
            for (var i = 0; i < matchingRowButtons.Length; i++)
            {
                var index = i;
                matchingRowButtons[i].onClick.AddListener(() => SelectMatchingWork(index));
            }
            detailCloseButton.onClick.AddListener(() => SetWindowImmediate(detailWindow, false));
            matchingCloseButton.onClick.AddListener(CloseMatchingWindow);
            submitButton.onClick.AddListener(SubmitSelectedWork);
            abandonConfirmButton.onClick.AddListener(ConfirmAbandon);
            abandonCancelButton.onClick.AddListener(CloseAbandonWindow);
            feedbackCloseButton.onClick.AddListener(() => SetWindowImmediate(feedbackWindow, false));
        }

        private void AcceptCandidate(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= CandidateCapacity || acceptHandling[slotIndex]) return;
            if (candidateSlots[slotIndex] == null) return;
            if (acceptedOrders.Count >= AcceptedCapacity)
            {
                ShowFeedback("订单栏已满，请先完成或放弃现有订单。");
                return;
            }

            acceptHandling[slotIndex] = true;
            var order = candidateSlots[slotIndex];
            candidateSlots[slotIndex] = null;
            order.Accepted = true;
            order.AcceptedAtUtc = DateTime.UtcNow;
            order.ExpiresAtUtc = order.AcceptedAtUtc.AddHours(DurationHours);
            acceptedOrders.Add(order);
            RefreshAllViews();
            ShowFeedback($"已接取{GetTypeName(order.Type)}。\n期限从现在起 72 小时；候选原位置不会自动补单。");
            StartCoroutine(ReleaseAcceptLockNextFrame(slotIndex));
        }

        private IEnumerator ReleaseAcceptLockNextFrame(int slotIndex)
        {
            yield return null;
            acceptHandling[slotIndex] = false;
        }

        private void RefreshCandidatePool()
        {
            if (refreshHandling) return;
            var cost = GetNextRefreshCost();
            if (cost > demoCoins)
            {
                ShowFeedback($"铜钱不足，无法支付本次刷新所需的 {cost} 铜钱。");
                return;
            }

            refreshHandling = true;
            if (freeRefreshRemaining > 0) freeRefreshRemaining--;
            else
            {
                demoCoins -= cost;
                paidRefreshCount++;
            }
            poolRevision++;
            GenerateCandidatePool();
            RefreshAllViews();
            ShowFeedback(cost == 0
                ? $"免费刷新成功。今日还可免费刷新 {freeRefreshRemaining} 次。"
                : $"付费刷新成功，扣除 {cost} 铜钱。当前演示铜钱：{demoCoins}。");
            StartCoroutine(ReleaseRefreshLockNextFrame());
        }

        private IEnumerator ReleaseRefreshLockNextFrame()
        {
            yield return null;
            refreshHandling = false;
            RefreshRefreshView();
        }

        private void GenerateCandidatePool()
        {
            var random = new System.Random(104729 + poolRevision * 7919);
            var generated = new List<DemoOrderData>(CandidateCapacity);
            for (var i = 0; i < CandidateCapacity; i++) generated.Add(GenerateUniqueOrder(random, generated, null));

            if (!ContainsType(generated, DemoOrderType.Advanced))
                generated[CandidateCapacity - 1] = GenerateUniqueOrder(random, generated, DemoOrderType.Advanced, CandidateCapacity - 1);

            var capableCount = 0;
            foreach (var order in generated) if (IsWithinHistoricalAbility(order)) capableCount++;
            for (var i = 0; capableCount < 2 && i < generated.Count; i++)
            {
                if (IsWithinHistoricalAbility(generated[i])) continue;
                generated[i] = GenerateAbilitySafeOrder(random, generated, i);
                capableCount++;
            }

            for (var i = 0; i < CandidateCapacity; i++) candidateSlots[i] = generated[i];
        }

        private DemoOrderData GenerateUniqueOrder(System.Random random, List<DemoOrderData> existing, DemoOrderType? forcedType, int ignoredIndex = -1)
        {
            DemoOrderData order = null;
            for (var attempt = 0; attempt < 10; attempt++)
            {
                order = GenerateOrder(random, forcedType);
                if (!HasDuplicateSignature(order, existing, ignoredIndex)) return order;
            }

            var scoreOptions = GetScoreOptions(order.Type);
            var currentIndex = Array.IndexOf(scoreOptions, order.MinimumScore);
            for (var offset = 1; offset < scoreOptions.Length; offset++)
            {
                var up = currentIndex + offset;
                if (up < scoreOptions.Length)
                {
                    order.MinimumScore = scoreOptions[up];
                    if (!HasDuplicateSignature(order, existing, ignoredIndex)) return order;
                }
                var down = currentIndex - offset;
                if (down >= 0)
                {
                    order.MinimumScore = scoreOptions[down];
                    if (!HasDuplicateSignature(order, existing, ignoredIndex)) return order;
                }
            }
            return order;
        }

        private DemoOrderData GenerateOrder(System.Random random, DemoOrderType? forcedType)
        {
            var type = forcedType ?? DrawOrderType(random);
            var rank = DrawRank(random, type);
            var score = DrawScore(random, type);
            return new DemoOrderData
            {
                Id = NextOrderId(), Type = type, RequiredRank = rank, MinimumScore = score,
                Multiplier = DrawMultiplier(random, type)
            };
        }

        private DemoOrderData GenerateAbilitySafeOrder(System.Random random, List<DemoOrderData> existing, int ignoredIndex)
        {
            for (var attempt = 0; attempt < 20; attempt++)
            {
                var order = GenerateOrder(random, random.Next(100) < 70 ? DemoOrderType.Ordinary : DemoOrderType.Advanced);
                if (!IsWithinHistoricalAbility(order) || HasDuplicateSignature(order, existing, ignoredIndex)) continue;
                return order;
            }
            var fallback = new DemoOrderData
            {
                Id = NextOrderId(), Type = DemoOrderType.Ordinary, RequiredRank = DemoStoneRank.Fine,
                MinimumScore = 60, Multiplier = 1.25m
            };
            while (HasDuplicateSignature(fallback, existing, ignoredIndex)) fallback.MinimumScore += 5;
            return fallback;
        }

        private DemoOrderType DrawOrderType(System.Random random)
        {
            var values = new List<WeightedValue<DemoOrderType>>
            {
                new WeightedValue<DemoOrderType>(DemoOrderType.Ordinary, 7200),
                new WeightedValue<DemoOrderType>(DemoOrderType.Advanced, 2500)
            };
            if (specialCollectionOrderEnabled)
                values.Add(new WeightedValue<DemoOrderType>(DemoOrderType.SpecialCollection, 300));
            return DrawWeighted(random, values);
        }

        private DemoStoneRank DrawRank(System.Random random, DemoOrderType type)
        {
            var maxVisibleRank = Mathf.Min(GetHistoricalBestRank() + 1, (int)DemoStoneRank.Supreme);
            var source = new List<WeightedValue<DemoStoneRank>>();
            switch (type)
            {
                case DemoOrderType.Ordinary:
                    source.Add(new WeightedValue<DemoStoneRank>(DemoStoneRank.Ordinary, 50));
                    source.Add(new WeightedValue<DemoStoneRank>(DemoStoneRank.Fine, 30));
                    source.Add(new WeightedValue<DemoStoneRank>(DemoStoneRank.Superior, 15));
                    source.Add(new WeightedValue<DemoStoneRank>(DemoStoneRank.Rare, 5));
                    break;
                case DemoOrderType.Advanced:
                    source.Add(new WeightedValue<DemoStoneRank>(DemoStoneRank.Fine, 25));
                    source.Add(new WeightedValue<DemoStoneRank>(DemoStoneRank.Superior, 45));
                    source.Add(new WeightedValue<DemoStoneRank>(DemoStoneRank.Rare, 25));
                    source.Add(new WeightedValue<DemoStoneRank>(DemoStoneRank.Supreme, 5));
                    break;
                case DemoOrderType.SpecialCollection:
                    source.Add(new WeightedValue<DemoStoneRank>(DemoStoneRank.Superior, 20));
                    source.Add(new WeightedValue<DemoStoneRank>(DemoStoneRank.Rare, 50));
                    source.Add(new WeightedValue<DemoStoneRank>(DemoStoneRank.Supreme, 30));
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(type), type, null);
            }
            source.RemoveAll(value => (int)value.Value > maxVisibleRank);
            return DrawWeighted(random, source);
        }

        private int DrawScore(System.Random random, DemoOrderType type)
        {
            var maxVisibleScore = Mathf.Clamp(GetRecentBestScore() + 5, 65, 95);
            var values = new List<WeightedValue<int>>();
            switch (type)
            {
                case DemoOrderType.Ordinary:
                    values.Add(new WeightedValue<int>(60, 40)); values.Add(new WeightedValue<int>(65, 35));
                    values.Add(new WeightedValue<int>(70, 20)); values.Add(new WeightedValue<int>(75, 5));
                    break;
                case DemoOrderType.Advanced:
                    values.Add(new WeightedValue<int>(70, 20)); values.Add(new WeightedValue<int>(75, 35));
                    values.Add(new WeightedValue<int>(80, 30)); values.Add(new WeightedValue<int>(85, 15));
                    break;
                case DemoOrderType.SpecialCollection:
                    values.Add(new WeightedValue<int>(85, 30)); values.Add(new WeightedValue<int>(90, 50));
                    values.Add(new WeightedValue<int>(95, 20));
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(type), type, null);
            }
            values.RemoveAll(value => value.Value > maxVisibleScore);
            return DrawWeighted(random, values);
        }

        private static decimal DrawMultiplier(System.Random random, DemoOrderType type)
        {
            if (type == DemoOrderType.Ordinary) return 1.25m;
            if (type == DemoOrderType.Advanced) return 1.50m;
            return DrawWeighted(random, new List<WeightedValue<decimal>>
            {
                new WeightedValue<decimal>(1.75m, 50), new WeightedValue<decimal>(1.85m, 35),
                new WeightedValue<decimal>(2.00m, 15)
            });
        }

        private static T DrawWeighted<T>(System.Random random, List<WeightedValue<T>> values)
        {
            var total = 0;
            foreach (var value in values) total += value.Weight;
            if (total <= 0) throw new InvalidOperationException("没有可抽取的订单权重。");
            var roll = random.Next(total);
            foreach (var value in values)
            {
                if (roll < value.Weight) return value.Value;
                roll -= value.Weight;
            }
            return values[values.Count - 1].Value;
        }

        private static bool ContainsType(List<DemoOrderData> orders, DemoOrderType type)
        {
            foreach (var order in orders) if (order.Type == type) return true;
            return false;
        }

        private static bool HasDuplicateSignature(DemoOrderData candidate, List<DemoOrderData> orders, int ignoredIndex)
        {
            for (var i = 0; i < orders.Count; i++)
            {
                if (i == ignoredIndex) continue;
                var existing = orders[i];
                if (existing.Type == candidate.Type && existing.RequiredRank == candidate.RequiredRank &&
                    existing.MinimumScore == candidate.MinimumScore && existing.Multiplier == candidate.Multiplier) return true;
            }
            return false;
        }

        private bool IsWithinHistoricalAbility(DemoOrderData order)
        {
            return (int)order.RequiredRank <= GetHistoricalBestRank() && order.MinimumScore <= GetRecentBestScore();
        }

        private int GetHistoricalBestRank()
        {
            var best = 2;
            foreach (var work in works)
                if (work.IsAppraised && (int)work.StoneRank > best) best = (int)work.StoneRank;
            return best;
        }

        private int GetRecentBestScore()
        {
            var scores = new List<DemoFinishedWorkData>(works);
            scores.Sort((a, b) => b.ObtainedAtUtc.CompareTo(a.ObtainedAtUtc));
            var best = 65;
            for (var i = 0; i < scores.Count && i < 20; i++)
                if (scores[i].IsAppraised && scores[i].FinalScore > best) best = scores[i].FinalScore;
            return best;
        }

        private void OpenAcceptedDetail(int index)
        {
            if (!TryGetAccepted(index, out var order)) return;
            detailOrder = order;
            detailTitleText.text = GetTypeName(order.Type) + " · 订单详情";
            detailBodyText.text =
                $"最低原石品级：{GetRankName(order.RequiredRank)}\n" +
                $"最低最终得分：{order.MinimumScore} 分\n" +
                $"奖励倍率：×{order.Multiplier:0.00}\n" +
                $"失败罚款：{GetPenalty(order.Type)} 铜钱\n" +
                $"接取时间：{order.AcceptedAtUtc.ToLocalTime():MM-dd HH:mm}\n" +
                $"截止时间：{order.ExpiresAtUtc.ToLocalTime():MM-dd HH:mm}\n" +
                $"当前状态：{(GetMatchingWorks(order).Count > 0 ? "可交付" : "缺少符合砚台")}\n\n" +
                "仅同时满足品级与最终得分，且处于有效仓库成品状态的已鉴定作品可以交付。";
            SetWindowImmediate(detailWindow, true);
        }

        private void OpenMatches(int index)
        {
            if (!TryGetAccepted(index, out var order)) return;
            if (DateTime.UtcNow >= order.ExpiresAtUtc)
            {
                HandleExpiredOrders();
                return;
            }
            matchingOrder = order;
            selectedWork = null;
            visibleMatches.Clear();
            visibleMatches.AddRange(GetMatchingWorks(order));
            matchingTitleText.text = $"匹配作品 · {GetTypeName(order.Type)}";
            for (var i = 0; i < matchingRowObjects.Length; i++)
            {
                var visible = i < visibleMatches.Count;
                matchingRowObjects[i].SetActive(visible);
                if (!visible) continue;
                var work = visibleMatches[i];
                matchingRowTexts[i].text = $"{work.Name}\n{GetRankName(work.StoneRank)} · {work.FinalScore}分 · 普通售价 {work.FinalNormalPrice}";
            }
            selectedRewardText.text = visibleMatches.Count == 0 ? "暂无符合要求的砚台" : "请选择一件作品查看准确奖励";
            submitButton.interactable = false;
            SetWindowImmediate(matchingWindow, true);
        }

        private List<DemoFinishedWorkData> GetMatchingWorks(DemoOrderData order)
        {
            var result = new List<DemoFinishedWorkData>();
            foreach (var work in works) if (CanDeliver(work, order)) result.Add(work);
            result.Sort((a, b) => CompareWaste(a, b, order));
            return result;
        }

        private static bool CanDeliver(DemoFinishedWorkData work, DemoOrderData order)
        {
            return work.IsAppraised && work.IsWarehouseFinished && !work.IsInShop && !work.IsBoundToOtherOrder &&
                   !work.IsSettled && !work.IsDelivered && (int)work.StoneRank >= (int)order.RequiredRank &&
                   work.FinalScore >= order.MinimumScore;
        }

        private static int CompareWaste(DemoFinishedWorkData a, DemoFinishedWorkData b, DemoOrderData order)
        {
            var comparison = ((int)a.StoneRank - (int)order.RequiredRank).CompareTo((int)b.StoneRank - (int)order.RequiredRank);
            if (comparison != 0) return comparison;
            comparison = (a.FinalScore - order.MinimumScore).CompareTo(b.FinalScore - order.MinimumScore);
            if (comparison != 0) return comparison;
            comparison = a.FinalNormalPrice.CompareTo(b.FinalNormalPrice);
            return comparison != 0 ? comparison : a.ObtainedAtUtc.CompareTo(b.ObtainedAtUtc);
        }

        private void SelectMatchingWork(int index)
        {
            if (index < 0 || index >= visibleMatches.Count || matchingOrder == null) return;
            selectedWork = visibleMatches[index];
            var reward = CalculateReward(selectedWork.FinalNormalPrice, matchingOrder.Multiplier);
            selectedRewardText.text =
                $"已选：{selectedWork.Name}\n{selectedWork.FinalNormalPrice} × {matchingOrder.Multiplier:0.00} = {reward} 铜钱";
            submitButton.interactable = true;
        }

        private void SubmitSelectedWork()
        {
            if (submitHandling || matchingOrder == null || selectedWork == null) return;
            submitHandling = true;
            if (!acceptedOrders.Contains(matchingOrder))
            {
                FinishSubmitAttempt("订单状态已经变化，无法重复交付。");
                return;
            }
            if (DateTime.UtcNow >= matchingOrder.ExpiresAtUtc)
            {
                CloseMatchingWindow();
                submitHandling = false;
                HandleExpiredOrders();
                return;
            }
            if (!CanDeliver(selectedWork, matchingOrder))
            {
                FinishSubmitAttempt("作品状态或条件已经变化，当前无法交付。");
                return;
            }

            var reward = CalculateReward(selectedWork.FinalNormalPrice, matchingOrder.Multiplier);
            selectedWork.IsDelivered = true;
            selectedWork.IsWarehouseFinished = false;
            acceptedOrders.Remove(matchingOrder);
            demoCoins += reward;
            var workName = selectedWork.Name;
            var orderId = matchingOrder.Id;
            var workId = selectedWork.Id;
            CloseMatchingWindow();
            submitHandling = false;
            RefreshAllViews();
            ShowFeedback($"交付成功：{workName}\n奖励 {reward} 铜钱；演示铜钱现为 {demoCoins}。\n奖励未写入真实货币或存档。");
            completion.TrySetResult(OrderResult.DeliveryRequested(orderId, workId));
        }

        private void FinishSubmitAttempt(string message)
        {
            submitHandling = false;
            RefreshAllViews();
            ShowFeedback(message);
        }

        private static int CalculateReward(int normalPrice, decimal multiplier)
        {
            return decimal.ToInt32(decimal.Round(normalPrice * multiplier, 0, MidpointRounding.AwayFromZero));
        }

        private void OpenAbandonConfirmation(int index)
        {
            if (!TryGetAccepted(index, out var order)) return;
            abandonOrder = order;
            abandonBodyText.text =
                $"确定放弃{GetTypeName(order.Type)}吗？\n\n" +
                $"将扣除 {GetPenalty(order.Type)} 铜钱，与超时罚款相同。\n订单不会返回下方订单池。";
            SetWindowImmediate(abandonWindow, true);
        }

        private void ConfirmAbandon()
        {
            if (abandonOrder == null || !acceptedOrders.Contains(abandonOrder))
            {
                CloseAbandonWindow();
                return;
            }
            var typeName = GetTypeName(abandonOrder.Type);
            var expected = GetPenalty(abandonOrder.Type);
            var actual = Mathf.Min(demoCoins, expected);
            demoCoins -= actual;
            acceptedOrders.Remove(abandonOrder);
            CloseAbandonWindow();
            RefreshAllViews();
            ShowFeedback($"已放弃{typeName}。\n应扣 {expected}，实际扣除 {actual} 铜钱；演示铜钱现为 {demoCoins}。");
        }

        private void CloseAbandonWindow()
        {
            abandonOrder = null;
            SetWindowImmediate(abandonWindow, false);
        }

        private void HandleExpiredOrders()
        {
            var now = DateTime.UtcNow;
            var messages = new List<string>();
            for (var i = acceptedOrders.Count - 1; i >= 0; i--)
            {
                var order = acceptedOrders[i];
                if (now < order.ExpiresAtUtc) continue;
                var expected = GetPenalty(order.Type);
                var actual = Mathf.Min(demoCoins, expected);
                demoCoins -= actual;
                acceptedOrders.RemoveAt(i);
                messages.Add($"{GetTypeName(order.Type)}已超时：应扣 {expected}，实际扣除 {actual} 铜钱");
            }
            if (messages.Count == 0) return;
            RefreshAllViews();
            ShowFeedback(string.Join("\n", messages) + $"\n演示铜钱现为 {demoCoins}。");
        }

        private void HandleBusinessDayChange()
        {
            var businessDay = GetBusinessDay(DateTime.Now);
            if (businessDay == currentBusinessDay) return;
            currentBusinessDay = businessDay;
            freeRefreshRemaining = DailyFreeRefreshCount;
            paidRefreshCount = 0;
            poolRevision++;
            GenerateCandidatePool();
            RefreshAllViews();
            ShowFeedback("已跨过 04:00 业务日：免费刷新恢复为 3 次，下方候选池已替换，已接订单不受影响。");
        }

        private static DateTime GetBusinessDay(DateTime localNow)
        {
            return localNow.Hour < BusinessDayResetHour ? localNow.Date.AddDays(-1) : localNow.Date;
        }

        private void RefreshAllViews()
        {
            demoCoinText.text = $"演示铜钱  {demoCoins}";
            RefreshAcceptedViews();
            RefreshCandidateViews();
            RefreshRefreshView();
        }

        private void RefreshAcceptedViews()
        {
            acceptedHeaderText.text = $"已接取订单 · {acceptedOrders.Count} / {AcceptedCapacity}";
            for (var i = 0; i < AcceptedCapacity; i++)
            {
                var occupied = i < acceptedOrders.Count;
                acceptedCardObjects[i].SetActive(true);
                acceptedCardButtons[i].interactable = occupied;
                deliverButtons[i].gameObject.SetActive(occupied);
                abandonButtons[i].gameObject.SetActive(occupied);
                if (!occupied)
                {
                    acceptedTypeTexts[i].text = "空订单槽位";
                    acceptedRequirementTexts[i].text = "从下方候选订单中接取后显示于此";
                    acceptedMultiplierTexts[i].text = "等待接取";
                    acceptedTimeTexts[i].text = "—";
                    acceptedMatchTexts[i].text = "空闲";
                    continue;
                }
                var order = acceptedOrders[i];
                acceptedTypeTexts[i].text = GetTypeName(order.Type);
                acceptedRequirementTexts[i].text = $"最低 {GetRankName(order.RequiredRank)}  ·  最终得分 ≥ {order.MinimumScore}";
                acceptedMultiplierTexts[i].text = $"奖励 ×{order.Multiplier:0.00}";
                acceptedTimeTexts[i].text = "剩余 " + FormatRemaining(order.ExpiresAtUtc - DateTime.UtcNow);
                var matchCount = GetMatchingWorks(order).Count;
                acceptedMatchTexts[i].text = matchCount > 0 ? $"可交付 · {matchCount} 件匹配" : "缺少符合砚台";
                deliverButtons[i].interactable = matchCount > 0 && DateTime.UtcNow < order.ExpiresAtUtc;
            }
            RefreshCandidateButtonAvailability();
        }

        private void RefreshCandidateViews()
        {
            for (var i = 0; i < CandidateCapacity; i++)
            {
                var order = candidateSlots[i];
                if (order == null)
                {
                    candidateTypeTexts[i].text = "已接取";
                    candidateRequirementTexts[i].text = "此位置不会自动补充新订单";
                    candidateMultiplierTexts[i].text = "刷新订单池后恢复";
                    acceptButtonTexts[i].text = "已接取";
                    acceptButtons[i].interactable = false;
                    continue;
                }
                candidateTypeTexts[i].text = GetTypeName(order.Type);
                candidateRequirementTexts[i].text = $"最低 {GetRankName(order.RequiredRank)}  ·  最终得分 ≥ {order.MinimumScore}";
                candidateMultiplierTexts[i].text = $"奖励 ×{order.Multiplier:0.00}  ·  接取后 72 小时";
                acceptButtonTexts[i].text = "接取";
            }
            RefreshCandidateButtonAvailability();
        }

        private void RefreshCandidateButtonAvailability()
        {
            var hasCapacity = acceptedOrders.Count < AcceptedCapacity;
            for (var i = 0; i < CandidateCapacity; i++)
                acceptButtons[i].interactable = hasCapacity && candidateSlots[i] != null && !acceptHandling[i];
        }

        private void RefreshRefreshView()
        {
            refreshStatusText.text = $"今日免费刷新：{freeRefreshRemaining} / {DailyFreeRefreshCount}";
            var cost = GetNextRefreshCost();
            refreshButtonText.text = cost == 0 ? "免费刷新订单池" : $"刷新：{cost} 铜钱";
            refreshButton.interactable = !refreshHandling && (cost == 0 || demoCoins >= cost);
        }

        private int GetNextRefreshCost()
        {
            return freeRefreshRemaining > 0 ? 0 : Mathf.Min(100 * (paidRefreshCount + 1), 500);
        }

        private static string FormatRemaining(TimeSpan remaining)
        {
            if (remaining <= TimeSpan.Zero) return "00:00:00";
            return $"{(int)remaining.TotalHours:00}:{remaining.Minutes:00}:{remaining.Seconds:00}";
        }

        private bool TryGetAccepted(int index, out DemoOrderData order)
        {
            order = index >= 0 && index < acceptedOrders.Count ? acceptedOrders[index] : null;
            return order != null;
        }

        private string NextOrderId()
        {
            return $"demo-order-{poolRevision:000}-{nextOrderSequence++:000}";
        }

        private static int[] GetScoreOptions(DemoOrderType type)
        {
            switch (type)
            {
                case DemoOrderType.Ordinary: return new[] { 60, 65, 70, 75 };
                case DemoOrderType.Advanced: return new[] { 70, 75, 80, 85 };
                case DemoOrderType.SpecialCollection: return new[] { 85, 90, 95 };
                default: throw new ArgumentOutOfRangeException(nameof(type), type, null);
            }
        }

        private static int GetPenalty(DemoOrderType type)
        {
            switch (type)
            {
                case DemoOrderType.Ordinary: return 100;
                case DemoOrderType.Advanced: return 250;
                case DemoOrderType.SpecialCollection: return 500;
                default: throw new ArgumentOutOfRangeException(nameof(type), type, null);
            }
        }

        private static string GetTypeName(DemoOrderType type)
        {
            switch (type)
            {
                case DemoOrderType.Ordinary: return "普通订单";
                case DemoOrderType.Advanced: return "高级订单";
                case DemoOrderType.SpecialCollection: return "特殊收藏订单";
                default: throw new ArgumentOutOfRangeException(nameof(type), type, null);
            }
        }

        private static string GetRankName(DemoStoneRank rank)
        {
            switch (rank)
            {
                case DemoStoneRank.Ordinary: return "普通石";
                case DemoStoneRank.Fine: return "良质石";
                case DemoStoneRank.Superior: return "上质石";
                case DemoStoneRank.Rare: return "珍稀石";
                case DemoStoneRank.Supreme: return "极品石";
                default: throw new ArgumentOutOfRangeException(nameof(rank), rank, null);
            }
        }

        private void CloseMatchingWindow()
        {
            matchingOrder = null;
            selectedWork = null;
            visibleMatches.Clear();
            SetWindowImmediate(matchingWindow, false);
        }

        private void ShowFeedback(string message)
        {
            feedbackText.text = message;
            SetWindowImmediate(feedbackWindow, true);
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

        private void CreateReturnButton()
        {
            var owner = new GameObject("ReturnHomeButton", typeof(RectTransform), typeof(Image), typeof(Button));
            owner.transform.SetParent(transform, false);
            var rect = owner.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(.035f, .91f);
            rect.anchorMax = new Vector2(.235f, .965f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var image = owner.GetComponent<Image>();
            image.color = new Color(.55f, .16f, .12f, 1f);
            var button = owner.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(ReturnHome);

            var label = new GameObject("Label", typeof(RectTransform), typeof(Text));
            label.transform.SetParent(owner.transform, false);
            var labelRect = label.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            var text = label.GetComponent<Text>();
            text.font = runtimeChineseFont ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = "返回作坊";
            text.fontSize = 28;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(.98f, .94f, .84f, 1f);
        }

        private void ReturnHome()
        {
            if (started)
            {
                completion.TrySetResult(OrderResult.Cancelled());
                return;
            }

            completion.TrySetResult(OrderResult.Cancelled());
        }

        private void BindLegacyReturnButton()
        {
            foreach (var button in GetComponentsInChildren<Button>(true))
            {
                if (button.name == "ReturnButton")
                {
                    button.onClick.AddListener(ReturnHome);
                    return;
                }
            }
        }

        private void OnDestroy()
        {
            Dispose();
            if (runtimeChineseFont != null) Destroy(runtimeChineseFont);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            cancellationRegistration.Dispose();
        }

        private void ThrowIfDisposed()
        {
            if (disposed) throw new ObjectDisposedException(nameof(OrderSceneRoot));
        }
    }
}
