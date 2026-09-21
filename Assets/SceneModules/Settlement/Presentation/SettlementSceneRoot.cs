using System;
using System.Collections;
using System.Threading;
using System.Threading.Tasks;
using InkStone.GameContent.Art;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Settlement.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Settlement
{
/// <summary>展示已经由领域层确定的结算结果，并仅返回确认或取消意图。</summary>
public sealed class SettlementSceneRoot : MonoBehaviour, ISceneModule<SettlementRequest, SettlementResult>
{
    [Header("Result")]
    [SerializeField] private Text inkstoneNameText;
    [SerializeField] private Text qualityText;
    [SerializeField] private Text scoreText;
    [SerializeField] private Text valueText;
    [SerializeField] private Text detailText;
    [SerializeField] private Image finishedVisual;
    [SerializeField] private ArtSpriteCatalog artCatalog;

    [Header("Actions")]
    [SerializeField] private Button returnButton;
    [SerializeField] private Button warehouseButton;
    [SerializeField] private CanvasGroup feedbackPanel;
    [SerializeField] private Text feedbackText;

    private readonly TaskCompletionSource<SettlementResult> _completion =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private SceneModuleContext _context;
    private SettlementRequest _request;
    private CancellationTokenRegistration _cancellationRegistration;
    private Font _runtimeChineseFont;
    private bool _submitted;
    private bool _completed;

    public SceneId Id => SettlementSceneId.Value;
    public Task<SettlementResult> Completion => _completion.Task;

    public void Initialize(SceneModuleContext sceneContext)
    {
        _context = sceneContext ?? throw new ArgumentNullException(nameof(sceneContext));
        if (_context.SceneId != Id) throw new ArgumentException("Settlement scene id does not match its navigation context.", nameof(sceneContext));
    }

    public void Initialize(SceneModuleContext sceneContext, SettlementRequest sceneRequest)
    {
        if (!ReferenceEquals(_context, sceneContext)) throw new InvalidOperationException("Initialize(context) must run before request initialization.");
        _request = sceneRequest ?? throw new ArgumentNullException(nameof(sceneRequest));
    }

    void ISceneModule.Start()
    {
        if (_context == null || _request == null) throw new InvalidOperationException("Settlement must receive a request before it starts.");
        RefreshView();
        _cancellationRegistration = _context.CancellationToken.Register(Cancel);
    }

    private void Awake()
    {
        ReplaceFontsForChineseText();
        returnButton.onClick.AddListener(Cancel);
        warehouseButton.onClick.AddListener(ConfirmStore);
        SetFeedback(false);
    }

    private void Update()
    {
        if (!_submitted && (Input.GetKeyDown(KeyCode.Escape))) Cancel();
    }

    public void ConfirmStore()
    {
        if (_submitted || _completed) return;
        _submitted = true;
        returnButton.interactable = false;
        warehouseButton.interactable = false;
        feedbackText.text = "结算完成，正在入库";
        SetFeedback(true);
        StartCoroutine(CompleteStoreAfterFeedback());
    }

    public void Cancel()
    {
        if (_submitted || _completed) return;
        Complete(SettlementResult.Cancelled());
    }

    private IEnumerator CompleteStoreAfterFeedback()
    {
        yield return new WaitForSecondsRealtime(.6f);
        Complete(SettlementResult.Confirmed());
    }

    private void Complete(SettlementResult result)
    {
        if (_completed) return;
        _completed = true;
        _cancellationRegistration.Dispose();
        _completion.TrySetResult(result);
    }

    private void RefreshView()
    {
        inkstoneNameText.text = _request.DesignDisplayName;
        qualityText.text = _request.QualityDisplayName;
        scoreText.text = $"{_request.TotalScore} / 100";
        valueText.text = $"{_request.Value} 铜钱";
        detailText.text = $"原石：{_request.SourceStone.MaterialDisplayName} · {_request.SourceStone.GradeDisplayName}";
        ResolveFinishedVisual();
    }

    private void ResolveFinishedVisual()
    {
        if (artCatalog == null || finishedVisual == null) return;
        var key = ArtAssetKey.Finished(_request.SourceStone.RawStoneContentId, _request.DesignId, FinishedSpriteRole.Main);
        if (artCatalog.TryResolve(key, out var sprite)) finishedVisual.sprite = sprite;
    }

    private void SetFeedback(bool visible)
    {
        if (feedbackPanel == null) return;
        feedbackPanel.alpha = visible ? 1f : 0f;
        feedbackPanel.interactable = visible;
        feedbackPanel.blocksRaycasts = visible;
        feedbackPanel.gameObject.SetActive(visible);
    }

    private void ReplaceFontsForChineseText()
    {
        _runtimeChineseFont = Font.CreateDynamicFontFromOSFont(
            new[] { "Microsoft YaHei", "Noto Sans CJK SC", "Droid Sans Fallback", "PingFang SC" }, 30);
        if (_runtimeChineseFont == null) return;
        foreach (var text in GetComponentsInChildren<Text>(true)) text.font = _runtimeChineseFont;
    }

    public void Dispose() => Cancel();

    private void OnDestroy()
    {
        _cancellationRegistration.Dispose();
        if (!_completed) _completion.TrySetResult(SettlementResult.Cancelled());
        if (returnButton != null) returnButton.onClick.RemoveListener(Cancel);
        if (warehouseButton != null) warehouseButton.onClick.RemoveListener(ConfirmStore);
        if (_runtimeChineseFont != null) Destroy(_runtimeChineseFont);
    }
}
}
