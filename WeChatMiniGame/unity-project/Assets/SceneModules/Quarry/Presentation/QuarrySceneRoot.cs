using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InkStone.GameContent.Art;
using InkStone.Global.Contracts.Navigation;
using InkStone.Global.Contracts.Feedback;
using InkStone.SceneModules.Contracts.Common;
using InkStone.SceneModules.Quarry.Contracts;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

using InkStone.SceneModules.CraftPresentation;
using InkStone.Shared;
namespace InkStone.SceneModules.Quarry
{
    public enum MiningSwingState
    {
        Idle,
        Charging,
        Striking,
    }

    public sealed class QuarrySceneRoot : MonoBehaviour, ISceneModule<QuarryRequest, QuarryResult>
    {
        [Header("Refs")]
        [SerializeField] Transform pickaxePivot;
        [SerializeField] Transform stone;
        [SerializeField] MiningProgressBar progressBar;
        [SerializeField] MiningChargeBar chargeBar;
        [SerializeField] MiningRawStoneDropPresenter rawStoneDropPresenter;
        [SerializeField] MiningCompletionActionView completionActionView;
        [SerializeField] StaminaStatusView staminaStatusView;
        [SerializeField] Button staminaButton;
        [SerializeField] StaminaPurchaseConfirmationView staminaPurchaseDialog;
        [SerializeField] ArtSpriteCatalog artCatalog;

        [Header("Background")]
        [SerializeField] LocationCatalog locationCatalog;
        [SerializeField] QuarryFullscreenComposition quarryComposition;
        [SerializeField] SpriteRenderer backgroundRenderer;
        // Kept only to preserve the authored scene's editor preview during migration. Normal
        // gameplay always resolves the request LocationId through LocationCatalog.
        [SerializeField] Sprite quarryBackground;
        [SerializeField] Camera presentationCamera;

        [Header("Charge")]
        [Tooltip("蓄力进度增加速度（%/秒）")]
        [SerializeField] float chargeRatePercentPerSecond = 50f;
        [Tooltip("可有效激发的最低蓄力（%）")]
        [SerializeField] float minChargePercent = 30f;
        [Tooltip("蓄力满值（%）")]
        [SerializeField] float maxChargePercent = 100f;
        [Tooltip("触发高倍率采石的最低蓄力（%）")]
        [SerializeField] float highChargePercent = 90f;
        [Tooltip("达到高蓄力阈值时的采石倍率")]
        [SerializeField] float highChargeMultiplier = 3f;
        [SerializeField] float miningProgressPerStrike = 10f;

        [Header("Swing Motion")]
        [SerializeField] float swingArc = 70f;
        [Tooltip("下落角加速度（度/秒²）。按 sin(距静止角) 施加，模拟重力")]
        [SerializeField] float strikeAngularGravity = 4200f;
        [Tooltip("下落最大角速度（度/秒）")]
        [SerializeField] float strikeMaxAngularSpeed = 3600f;
        [Tooltip("松手时的初始角速度（度/秒），避免从静止起步发软")]
        [SerializeField] float strikeInitialAngularSpeed = 900f;
        [Tooltip("接近静止角多少度时吸附到位")]
        [SerializeField] float strikeSnapDegrees = 2.5f;
        [SerializeField] float shakeAmplitude = 0.12f;
        [SerializeField] float shakeDuration = 0.14f;

        [Header("Finish")]
        [SerializeField] int fragmentCount = 12;
        [SerializeField] float explodeDuration = 0.85f;
        [SerializeField] float explodeSpeed = 4.5f;
        [SerializeField] float explodeSpin = 540f;
        [SerializeField] float postExplodeDelay = 0.25f;

        readonly SceneModuleSession<QuarryRequest, QuarryResult> _session =
            new(QuarrySceneId.Value, QuarryResult.Cancelled);
        bool _warehouseActionCreated;
        bool _presentationReady;
        SpriteRenderer _stoneRenderer;

        public SceneId Id => QuarrySceneId.Value;
        public Task<QuarryResult> Completion => _session.Completion;
        ISceneFeedback _feedback = NullSceneFeedback.Instance;
        public void Initialize(SceneModuleContext context)
        {
            _session.Initialize(context);
            _feedback = context.Feedback;
        }
        public void Initialize(SceneModuleContext context, QuarryRequest request) => _session.Initialize(context, request);
        void ISceneModule.Start()
        {
            _session.Start();
            CraftSceneUi.CreateBackButton(transform, TryCancel);
            BindLocationPresentation(_session.Request);
            if (_session.Request != null)
            {
                _currentStamina = _session.Request.CurrentStamina;
                _maximumStamina = _session.Request.MaximumStamina;
                _coins = _session.Request.Coins;
                RefreshStaminaStatus();
            }
        }
        public void Dispose() => _session.Dispose();
        void OnDestroy()
        {
            if (staminaButton != null)
                staminaButton.onClick.RemoveListener(OpenStaminaPurchase);
            if (staminaPurchaseDialog != null) staminaPurchaseDialog.Hide();
            Dispose();
        }

        float _displayAngle;
        float _chargeProgressPercent;
        MiningSwingState _state = MiningSwingState.Idle;
        bool _finished;
        Vector3 _stoneRestPos;
        Vector3 _stoneRestScale;
        Quaternion _stoneRestRotation;
        Color _stoneRestColor = Color.white;
        bool _stoneRendererWasEnabled;
        Coroutine _strikeRoutine;
        Coroutine _shakeRoutine;
        Coroutine _finishRoutine;
        float _strikePerformanceSum;
        int _strikePerformanceCount;
        int _currentStamina;
        int _maximumStamina;
        int _coins;
        bool _purchasingStamina;
        bool _savingRound;
        string _pendingRoundId;
        IReadOnlyList<QuarriedStoneRewardSnapshot> _lastRewards = System.Array.Empty<QuarriedStoneRewardSnapshot>();

        public MiningSwingState State => _state;
        public float ChargeProgressPercent => _chargeProgressPercent;
        public float NormalizedCharge =>
            maxChargePercent <= 0f ? 0f : Mathf.Clamp01(_chargeProgressPercent / maxChargePercent);
        public bool IsChargeValid => _chargeProgressPercent >= minChargePercent;
        public bool IsChargeMaxed => _chargeProgressPercent >= maxChargePercent;
        public bool IsHighCharge => _chargeProgressPercent >= highChargePercent;

        public float ChargeRatePercentPerSecond
        {
            get => chargeRatePercentPerSecond;
            set => chargeRatePercentPerSecond = Mathf.Max(0f, value);
        }

        public float MinChargePercent
        {
            get => minChargePercent;
            set => minChargePercent = Mathf.Clamp(value, 0f, maxChargePercent);
        }

        public float HighChargeMultiplier
        {
            get => highChargeMultiplier;
            set => highChargeMultiplier = Mathf.Max(0f, value);
        }

        void Awake()
        {
            ResolvePresentationReferences();
            ResolvePickaxePivot();

            if (stone != null)
            {
                _stoneRestPos = stone.localPosition;
                _stoneRestScale = stone.localScale;
                _stoneRestRotation = stone.localRotation;
                _stoneRenderer = stone.GetComponent<SpriteRenderer>();
                if (_stoneRenderer != null)
                {
                    _stoneRestColor = _stoneRenderer.color;
                    _stoneRendererWasEnabled = _stoneRenderer.enabled;
                }
            }

            SetLocationPresentationVisible(false);

            if (completionActionView == null)
                completionActionView = GetComponent<MiningCompletionActionView>() ?? gameObject.AddComponent<MiningCompletionActionView>();
            completionActionView.Hide();

            CacheDisplayAngleFromTransform();
            ApplyDisplayAngle();
            ResolveChargeBar();
            ResolveRawStoneDropPresenter();
            if (staminaStatusView == null)
                staminaStatusView = GetComponentInChildren<StaminaStatusView>(true);
            BindStaminaPurchase();
            RefreshChargeBar();
        }

        void BindStaminaPurchase()
        {
            if (staminaButton == null && staminaStatusView != null)
                staminaButton = staminaStatusView.GetComponent<Button>() ?? staminaStatusView.gameObject.AddComponent<Button>();
            if (staminaButton != null)
            {
                staminaButton.onClick.RemoveListener(OpenStaminaPurchase);
                staminaButton.onClick.AddListener(OpenStaminaPurchase);
            }
            if (staminaPurchaseDialog == null)
                staminaPurchaseDialog = StaminaPurchaseConfirmationView.GetOrCreate(this);
        }

        void RefreshStaminaStatus()
        {
            staminaStatusView?.SetValue(_currentStamina, _maximumStamina);
            if (staminaButton != null)
                staminaButton.interactable = !_savingRound && !_purchasingStamina &&
                    _currentStamina < _maximumStamina;
        }

        void OpenStaminaPurchase()
        {
            if (_savingRound || _purchasingStamina || _session.Request == null || staminaPurchaseDialog == null)
                return;
            if (_currentStamina >= _maximumStamina)
            {
                staminaPurchaseDialog.Show("体力已满。", false, null, staminaPurchaseDialog.Hide);
                return;
            }
            if (_coins < StaminaPurchaseDefinition.CoinCost)
            {
                staminaPurchaseDialog.Show("银两不足，无法购买体力。", false, null, staminaPurchaseDialog.Hide);
                return;
            }
            staminaPurchaseDialog.Show(
                $"花费{StaminaPurchaseDefinition.CoinCost}银两，恢复{StaminaPurchaseDefinition.StaminaGain}点体力？",
                true,
                BeginStaminaPurchase,
                staminaPurchaseDialog.Hide);
        }

        void BeginStaminaPurchase()
        {
            if (_savingRound || _purchasingStamina || _session.Request == null)
                return;
            _purchasingStamina = true;
            RefreshStaminaStatus();
            staminaPurchaseDialog.SetBusy("正在恢复体力...");
            StartCoroutine(PurchaseStaminaRoutine());
        }

        IEnumerator PurchaseStaminaRoutine()
        {
            var purchase = _session.Request.StaminaPurchase.PurchaseAsync(CancellationToken.None);
            while (!purchase.IsCompleted)
                yield return null;

            _purchasingStamina = false;
            if (purchase.IsFaulted || purchase.IsCanceled)
            {
                staminaPurchaseDialog.Show("体力购买失败，请重试。", false, null, staminaPurchaseDialog.Hide);
                RefreshStaminaStatus();
                yield break;
            }

            var receipt = purchase.Result;
            _currentStamina = receipt.CurrentStamina;
            _maximumStamina = receipt.MaximumStamina;
            _coins = receipt.Coins;
            RefreshStaminaStatus();
            if (receipt.Succeeded)
                staminaPurchaseDialog.Hide();
            else
                staminaPurchaseDialog.Show(receipt.Message ?? "体力购买失败。", false, null, staminaPurchaseDialog.Hide);
        }

        void ResolvePresentationReferences()
        {
            if (backgroundRenderer == null)
            {
                var background = GameObject.Find("Background");
                if (background != null)
                    backgroundRenderer = background.GetComponent<SpriteRenderer>();
            }

            if (presentationCamera == null)
                presentationCamera = Camera.main;

            if (stone != null && _stoneRenderer == null)
                _stoneRenderer = stone.GetComponent<SpriteRenderer>();

            if (quarryComposition == null && stone != null)
                quarryComposition = stone.GetComponentInParent<QuarryFullscreenComposition>();

            quarryComposition?.Configure(presentationCamera, backgroundRenderer, stone);
        }

        bool BindLocationPresentation(QuarryRequest request)
        {
            _presentationReady = false;
            SetLocationPresentationVisible(false);
            ResolvePresentationReferences();

            if (request == null)
                return ReportLocationFailure("采石请求缺失，无法绑定地点资产。");
            if (locationCatalog == null)
                return ReportLocationFailure($"地点 '{request.LocationId}' 无法进入：LocationCatalog 未配置。");
            if (!locationCatalog.TryGetLocation(request.LocationId, out var location))
                return ReportLocationFailure($"地点 '{request.LocationId}' 未登记在 LocationCatalog 中。");
            if (location.Assets == null)
                return ReportLocationFailure($"地点 '{request.LocationId}' 缺少地点资产包。");
            if (location.Assets.Background == null)
                return ReportLocationFailure($"地点 '{request.LocationId}' 缺少矿场背景图。");
            if (location.Assets.Stone == null)
                return ReportLocationFailure($"地点 '{request.LocationId}' 缺少可敲击矿石图。");
            if (!ValidateDropPresentation(location))
                return false;
            if (backgroundRenderer == null || _stoneRenderer == null || quarryComposition == null)
                return ReportLocationFailure($"地点 '{request.LocationId}' 的场景缺少背景或矿石渲染器。");

            backgroundRenderer.sprite = location.Assets.Background;
            backgroundRenderer.color = Color.white;
            backgroundRenderer.sortingOrder = -100;
            HandmakeSpriteUtil.EnsureUnlit(backgroundRenderer);

            _stoneRenderer.sprite = location.Assets.Stone;
            _stoneRenderer.color = _stoneRestColor;
            quarryComposition.NormalizeStoneSprite(location.Assets.Stone);
            _stoneRestScale = stone.localScale;
            _stoneRendererWasEnabled = true;
            SetLocationPresentationVisible(true);
            quarryComposition.Refresh(force: true);
            _presentationReady = true;
            return true;
        }

        bool ValidateDropPresentation(LocationCatalogEntry location)
        {
            if (location.DropTable == null)
                return ReportLocationFailure($"地点 '{location.LocationId}' 缺少原石掉落表。");
            if (artCatalog == null)
                return ReportLocationFailure($"地点 '{location.LocationId}' 缺少 ArtSpriteCatalog，无法展示原石掉落。");
            foreach (var candidate in location.DropTable.RawStones)
            {
                if (candidate == null || string.IsNullOrWhiteSpace(candidate.RawStoneContentId) ||
                    !artCatalog.TryGetExact(ArtAssetKey.RawStone(candidate.RawStoneContentId), out var sprite) || sprite == null)
                {
                    var id = candidate?.RawStoneContentId ?? "<empty>";
                    return ReportLocationFailure($"地点 '{location.LocationId}' 的掉落原石图缺失：{id}。");
                }
            }
            return true;
        }

        bool ReportLocationFailure(string message)
        {
            Debug.LogError(message, this);
            return false;
        }

        void SetLocationPresentationVisible(bool visible)
        {
            if (backgroundRenderer != null) backgroundRenderer.enabled = visible;
            if (_stoneRenderer != null) _stoneRenderer.enabled = visible;
        }

        void ResolvePickaxePivot()
        {
            // 层级约定：
            //   PickaxeAnchor（旋转中心；编辑器可拖拽改位置，运行时不被脚本移动/旋转）
            //     └─ PickaxePivot（脚本只旋转此节点，镐子绕 Anchor 公转）
            //          └─ Pickaxe
            if (pickaxePivot != null && pickaxePivot.name == "PickaxePivot")
                return;

            var pivotGo = GameObject.Find("PickaxePivot");
            if (pivotGo != null)
                pickaxePivot = pivotGo.transform;
        }

        void ResolveChargeBar()
        {
            if (chargeBar == null)
                chargeBar = GetComponent<MiningChargeBar>() ?? gameObject.AddComponent<MiningChargeBar>();

            // 上方信息区按“力度 → 开采进度”垂直排列，底部完整留给挥镐操作。
            progressBar?.PlaceBelow(chargeBar.ScreenY);
        }

        void RefreshChargeBar()
        {
            if (chargeBar == null)
                return;

            var threshold = maxChargePercent <= 0f ? 0f : minChargePercent / maxChargePercent;
            chargeBar.SetCharge(NormalizedCharge, threshold);
        }

        void ResolveRawStoneDropPresenter()
        {
            if (rawStoneDropPresenter == null)
                rawStoneDropPresenter = GetComponent<MiningRawStoneDropPresenter>() ?? gameObject.AddComponent<MiningRawStoneDropPresenter>();
        }

        void OnEnable()
        {
            if (progressBar != null)
                progressBar.Completed += OnMiningCompleted;
        }

        void OnDisable()
        {
            if (progressBar != null)
                progressBar.Completed -= OnMiningCompleted;
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            chargeRatePercentPerSecond = Mathf.Max(0f, chargeRatePercentPerSecond);
            maxChargePercent = Mathf.Max(1f, maxChargePercent);
            minChargePercent = Mathf.Clamp(minChargePercent, 0f, maxChargePercent);
            highChargePercent = Mathf.Clamp(highChargePercent, minChargePercent, maxChargePercent);
            highChargeMultiplier = Mathf.Max(0f, highChargeMultiplier);
            miningProgressPerStrike = Mathf.Max(0f, miningProgressPerStrike);
            strikeAngularGravity = Mathf.Max(0f, strikeAngularGravity);
            strikeMaxAngularSpeed = Mathf.Max(1f, strikeMaxAngularSpeed);
            strikeInitialAngularSpeed = Mathf.Max(0f, strikeInitialAngularSpeed);
            strikeSnapDegrees = Mathf.Max(0.01f, strikeSnapDegrees);

            if (pickaxePivot != null && !Application.isPlaying)
                CacheDisplayAngleFromTransform();
        }
#endif

        void CacheDisplayAngleFromTransform()
        {
            if (pickaxePivot == null)
                return;

            _displayAngle = pickaxePivot.localEulerAngles.z;
        }

        void ApplyDisplayAngle()
        {
            if (pickaxePivot == null)
                return;

            pickaxePivot.localEulerAngles = new Vector3(0f, 0f, _displayAngle);
        }

        float WindUpAngle => _displayAngle - swingArc;

        void Update()
        {
            if (!_presentationReady || _finished || _session.Request == null)
                return;
            if (_savingRound || _purchasingStamina || (staminaPurchaseDialog != null && staminaPurchaseDialog.IsVisible) || _currentStamina < _session.Request.StaminaCost)
                return;

            var pointer = Pointer.current;
            if (pointer == null)
                return;

            if (_state == MiningSwingState.Idle && pointer.press.wasPressedThisFrame)
                BeginCharge();

            if (_state == MiningSwingState.Charging)
            {
                TickCharge(Time.deltaTime);
                ApplyChargeRotation();
                RefreshChargeBar();

                if (pointer.press.wasReleasedThisFrame)
                    BeginStrike();
            }
        }

        void BeginCharge()
        {
            if (_finished || progressBar != null && progressBar.IsCompleted)
                return;

            if (_state != MiningSwingState.Idle)
                return;

            _state = MiningSwingState.Charging;
            _chargeProgressPercent = 0f;
            ApplyChargeRotation();
            RefreshChargeBar();
        }

        void TickCharge(float deltaTime)
        {
            if (chargeRatePercentPerSecond <= 0f)
                return;

            _chargeProgressPercent = Mathf.Min(
                maxChargePercent,
                _chargeProgressPercent + chargeRatePercentPerSecond * deltaTime);
        }

        void ApplyChargeRotation()
        {
            if (pickaxePivot == null)
                return;

            // 蓄力角度随进度靠近 WindUp；ease-out 使角速度逐渐减小（加速度减少）
            var t = EaseOutCubic(NormalizedCharge);
            var angle = _displayAngle + Mathf.DeltaAngle(_displayAngle, WindUpAngle) * t;
            pickaxePivot.localEulerAngles = new Vector3(0f, 0f, angle);
        }

        void BeginStrike()
        {
            if (_state != MiningSwingState.Charging)
                return;

            RecordStrikePerformance();

            if (_strikeRoutine != null)
                StopCoroutine(_strikeRoutine);

            _state = MiningSwingState.Striking;
            _strikeRoutine = StartCoroutine(StrikeRoutine());
        }

        IEnumerator StrikeRoutine()
        {
            var validHit = IsChargeValid;
            var multiplier = IsHighCharge ? highChargeMultiplier : 1f;

            yield return StrikeWithGravity();

            if (!_finished && validHit)
            {
                _feedback.Play(multiplier > 1f ? FeedbackCue.MiningHeavyHit : FeedbackCue.MiningHit);
                progressBar?.AddProgress(miningProgressPerStrike * multiplier);
                TriggerStoneShake();
            }

            _chargeProgressPercent = 0f;
            _state = MiningSwingState.Idle;
            RefreshChargeBar();
            _strikeRoutine = null;
            ApplyDisplayAngle();
        }

        /// <summary>
        /// 绕 Anchor 下落：角加速度 α = g · sin(Δθ)，角速度积分，模拟重力加速下砸。
        /// </summary>
        IEnumerator StrikeWithGravity()
        {
            if (pickaxePivot == null)
                yield break;

            // 只有达到最低蓄力才带初速度；蓄力不足时从静止开始，仍受重力自然下落。
            var toRest0 = Mathf.DeltaAngle(pickaxePivot.localEulerAngles.z, _displayAngle);
            var initialSpeed = IsChargeValid ? strikeInitialAngularSpeed : 0f;
            var omega = Mathf.Sign(toRest0) * initialSpeed;

            while (!_finished)
            {
                var current = pickaxePivot.localEulerAngles.z;
                var toRest = Mathf.DeltaAngle(current, _displayAngle);

                if (Mathf.Abs(toRest) <= strikeSnapDegrees)
                {
                    ApplyDisplayAngle();
                    yield break;
                }

                // 重力把镐子往静止角拉；抬得越高 |sin| 越大，加速感越强
                var alpha = strikeAngularGravity * Mathf.Sin(toRest * Mathf.Deg2Rad);
                omega += alpha * Time.deltaTime;
                omega = Mathf.Clamp(omega, -strikeMaxAngularSpeed, strikeMaxAngularSpeed);

                var step = omega * Time.deltaTime;

                // 本帧会越过静止角则直接到位，避免抖动
                if (Mathf.Abs(step) >= Mathf.Abs(toRest) && Mathf.Sign(step) == Mathf.Sign(toRest))
                {
                    ApplyDisplayAngle();
                    yield break;
                }

                // 已冲过目标且速度仍向外时，刹住吸附
                if (Mathf.Sign(toRest) != Mathf.Sign(omega) && Mathf.Abs(toRest) < swingArc * 0.25f)
                {
                    ApplyDisplayAngle();
                    yield break;
                }

                pickaxePivot.localEulerAngles = new Vector3(0f, 0f, current + step);
                yield return null;
            }
        }

        static float EaseOutCubic(float t)
        {
            var u = 1f - Mathf.Clamp01(t);
            return 1f - u * u * u;
        }

        void TriggerStoneShake()
        {
            if (stone == null || _finished)
                return;

            if (_shakeRoutine != null)
                StopCoroutine(_shakeRoutine);

            _shakeRoutine = StartCoroutine(ShakeStoneRoutine());
        }

        IEnumerator ShakeStoneRoutine()
        {
            var elapsed = 0f;

            while (elapsed < shakeDuration)
            {
                elapsed += Time.deltaTime;
                var decay = 1f - Mathf.Clamp01(elapsed / shakeDuration);
                var offset = Random.insideUnitCircle * (shakeAmplitude * decay);
                stone.localPosition = _stoneRestPos + new Vector3(offset.x, offset.y, 0f);
                yield return null;
            }

            stone.localPosition = _stoneRestPos;
            _shakeRoutine = null;
        }

        void OnMiningCompleted()
        {
            if (!_presentationReady || _finished)
                return;

            _finished = true;
            _state = MiningSwingState.Idle;
            _chargeProgressPercent = 0f;
            RefreshChargeBar();

            if (_strikeRoutine != null)
            {
                StopCoroutine(_strikeRoutine);
                _strikeRoutine = null;
            }

            if (_finishRoutine != null)
                StopCoroutine(_finishRoutine);

            _finishRoutine = StartCoroutine(FinishMiningRoutine());
        }

        IEnumerator FinishMiningRoutine()
        {
            var request = _session.Request;
            if (request == null) yield break;
            _savingRound = true;
            RefreshStaminaStatus();
            _pendingRoundId = System.Guid.NewGuid().ToString("N");
            var submit = request.RoundSubmission.SubmitAsync(_pendingRoundId, CancellationToken.None);
            while (!submit.IsCompleted) yield return null;
            if (submit.IsFaulted)
            {
                Debug.LogException(submit.Exception, this);
                _savingRound = false;
                RefreshStaminaStatus();
                ResetMiningRound();
                yield break;
            }

            var receipt = submit.Result;
            ApplyRoundReceipt(receipt);
            if (receipt.Rewards.Count == 0)
            {
                _savingRound = false;
                RefreshStaminaStatus();
                ResetMiningRound();
                yield break;
            }

            if (!receipt.Saved)
            {
                _finishRoutine = null;
                completionActionView?.Show("重试保存", RetryPendingSave);
                yield break;
            }

            yield return PlayCommittedRound(receipt);
        }

        void RetryPendingSave()
        {
            if (string.IsNullOrWhiteSpace(_pendingRoundId) || _finishRoutine != null)
                return;
            _finishRoutine = StartCoroutine(RetryPendingSaveRoutine(_pendingRoundId));
        }

        IEnumerator RetryPendingSaveRoutine(string roundId)
        {
            var retry = _session.Request.RoundSubmission.RetrySaveAsync(roundId, CancellationToken.None);
            while (!retry.IsCompleted) yield return null;
            if (retry.IsFaulted)
            {
                Debug.LogException(retry.Exception, this);
                _finishRoutine = null;
                yield break;
            }
            var receipt = retry.Result;
            ApplyRoundReceipt(receipt);
            if (!receipt.Saved)
            {
                completionActionView?.Show("重试保存", RetryPendingSave);
                _finishRoutine = null;
                yield break;
            }
            yield return PlayCommittedRound(receipt);
        }

        IEnumerator PlayCommittedRound(QuarryRoundReceipt receipt)
        {
            completionActionView?.Hide();
            _feedback.Play(FeedbackCue.MiningBreak);
            progressBar?.TriggerScreenShake();
            var dropOrigin = stone != null ? stone.position : transform.position;
            yield return ExplodeAndShowDropsRoutine(dropOrigin, ResolveDropSprites(receipt.Rewards));
            _lastRewards = receipt.Rewards;
            _savingRound = false;
            RefreshStaminaStatus();
            _pendingRoundId = null;
            completionActionView?.Show("前往选料", () => CompleteQuarry(QuarryCompletionAction.OpenDesign));
            ResetMiningRound();
        }

        void ApplyRoundReceipt(QuarryRoundReceipt receipt)
        {
            _currentStamina = receipt.CurrentStamina;
            _maximumStamina = receipt.MaximumStamina;
            RefreshStaminaStatus();
        }

        IReadOnlyList<Sprite> ResolveDropSprites(IReadOnlyList<QuarriedStoneRewardSnapshot> rewards)
        {
            var sprites = new List<Sprite>(rewards.Count);
            foreach (var reward in rewards)
            {
                if (artCatalog != null && artCatalog.TryGetExact(ArtAssetKey.RawStone(reward.Stone.RawStoneContentId), out var sprite) && sprite != null)
                    sprites.Add(sprite);
                else
                    Debug.LogError($"采石掉落缺少原石图：{reward.Stone.RawStoneContentId}", this);
            }
            return sprites;
        }

        void CompleteQuarry(QuarryCompletionAction action)
        {
            if (!_presentationReady || _savingRound || _lastRewards.Count == 0) return;
            _savingRound = true;
            _session.Complete(QuarryResult.Succeeded(action, _lastRewards[0].StoneId));
        }

        void TryCancel()
        {
            if (_savingRound || _purchasingStamina || (staminaPurchaseDialog != null && staminaPurchaseDialog.IsVisible)) return;
            _session.Complete(QuarryResult.Cancelled());
        }

        void ResetMiningRound()
        {
            if (stone != null)
            {
                stone.gameObject.SetActive(true);
                stone.localPosition = _stoneRestPos;
                stone.localScale = _stoneRestScale;
                stone.localRotation = _stoneRestRotation;
                var stoneRenderer = stone.GetComponent<SpriteRenderer>();
                if (stoneRenderer != null)
                {
                    stoneRenderer.color = _stoneRestColor;
                    stoneRenderer.enabled = _stoneRendererWasEnabled;
                }
            }

            progressBar?.ResetProgress();
            _strikePerformanceSum = 0f;
            _strikePerformanceCount = 0;
            _chargeProgressPercent = 0f;
            _state = MiningSwingState.Idle;
            RefreshChargeBar();
            _finished = false;
            ApplyDisplayAngle();
            _finishRoutine = null;
        }

        void RecordStrikePerformance()
        {
            var span = Mathf.Max(0.01f, maxChargePercent - minChargePercent);
            var effective = _chargeProgressPercent < minChargePercent
                ? 0f
                : Mathf.Clamp01((_chargeProgressPercent - minChargePercent) / span);
            _strikePerformanceSum += effective;
            _strikePerformanceCount++;
        }

        int CalculateRawStoneReward()
        {
            var average = _strikePerformanceCount <= 0 ? 0f : _strikePerformanceSum / _strikePerformanceCount;
            if (average >= 0.8f)
                return 3;
            return average >= 0.45f ? 2 : 1;
        }

        float CalculateMiningScore()
        {
            var average = _strikePerformanceCount <= 0 ? 0f : _strikePerformanceSum / _strikePerformanceCount;
            return Mathf.Clamp01(average) * 100f;
        }

        IEnumerator ExplodeAndShowDropsRoutine(Vector3 dropOrigin, IReadOnlyList<Sprite> rewardSprites)
        {
            if (stone == null)
                yield break;

            if (_shakeRoutine != null)
            {
                StopCoroutine(_shakeRoutine);
                _shakeRoutine = null;
            }

            var stoneRenderer = stone.GetComponent<SpriteRenderer>();
            var sourceSprite = stoneRenderer != null ? stoneRenderer.sprite : null;
            var sourceColor = stoneRenderer != null ? stoneRenderer.color : Color.white;
            var fragmentSortingOrder = stoneRenderer != null ? stoneRenderer.sortingOrder + 1 : 20;
            var origin = stone.position;
            var baseScale = stone.lossyScale;

            if (stoneRenderer != null)
                stoneRenderer.enabled = false;

            var count = Mathf.Max(6, fragmentCount);
            var fragments = new Transform[count];
            var velocities = new Vector2[count];
            var spins = new float[count];
            var renderers = new SpriteRenderer[count];

            for (var i = 0; i < count; i++)
            {
                var go = new GameObject("StoneFragment_" + i);
                go.transform.position = origin + (Vector3)(Random.insideUnitCircle * 0.12f);
                go.transform.localScale = baseScale * Random.Range(0.18f, 0.42f);
                go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sourceSprite != null ? sourceSprite : RuntimeWhiteSprite.Get();
                sr.color = sourceColor;
                sr.sortingOrder = fragmentSortingOrder;
                HandmakeSpriteUtil.EnsureUnlit(sr);

                var angle = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.25f, 0.25f);
                var speed = explodeSpeed * Random.Range(0.65f, 1.25f);
                velocities[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
                spins[i] = Random.Range(-explodeSpin, explodeSpin);
                fragments[i] = go.transform;
                renderers[i] = sr;
            }

            MiningRawStoneDropPresenter.DropPlayback dropPlayback = default;
            var hasDrops = rawStoneDropPresenter != null
                && rewardSprites != null
                && rawStoneDropPresenter.TryBeginDrops(dropOrigin, rewardSprites, out dropPlayback);

            var dropDuration = hasDrops ? dropPlayback.duration : 0f;
            var totalDuration = Mathf.Max(explodeDuration, dropDuration);
            var elapsed = 0f;
            var fragmentsActive = true;
            while (elapsed < totalDuration)
            {
                elapsed += Time.deltaTime;

                if (fragmentsActive)
                {
                    if (elapsed >= explodeDuration)
                    {
                        for (var i = 0; i < count; i++)
                        {
                            if (fragments[i] != null)
                                Destroy(fragments[i].gameObject);
                        }
                        fragmentsActive = false;
                    }
                    else
                    {
                        var t = Mathf.Clamp01(elapsed / explodeDuration);
                        var fade = 1f - t * t;
                        for (var i = 0; i < count; i++)
                        {
                            var tr = fragments[i];
                            if (tr == null)
                                continue;

                            velocities[i] += Physics2D.gravity * 0.35f * Time.deltaTime;
                            tr.position += (Vector3)(velocities[i] * Time.deltaTime);
                            tr.Rotate(0f, 0f, spins[i] * Time.deltaTime);

                            var c = renderers[i].color;
                            c.a = sourceColor.a * fade;
                            renderers[i].color = c;
                        }
                    }
                }

                if (hasDrops && elapsed <= dropDuration)
                    rawStoneDropPresenter.TickDrops(dropPlayback, elapsed);

                yield return null;
            }

            if (hasDrops)
                rawStoneDropPresenter.EndDrops(dropPlayback);

            stone.gameObject.SetActive(false);
        }
    }
}
