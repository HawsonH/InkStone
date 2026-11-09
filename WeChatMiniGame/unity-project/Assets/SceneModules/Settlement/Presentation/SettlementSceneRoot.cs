using System;
using System.Collections;
using System.Threading;
using System.Threading.Tasks;
using InkStone.GameContent.Art;
using InkStone.Global.Contracts.Navigation;
using InkStone.Shared;
using InkStone.SceneModules.Settlement.Contracts;
using UnityEngine;
using UnityEngine.InputSystem;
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
        SceneModuleViewport.EnsureCamera(gameObject.scene);
        SceneModuleViewport.EnsureCover(gameObject.scene, "Background");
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
        if (!_submitted && Keyboard.current?.escapeKey.wasPressedThisFrame == true) Cancel();
    }

    public void ConfirmStore()
    {
        if (_submitted || _completed) return;
        _submitted = true;
        returnButton.interactable = false;
        warehouseButton.interactable = false;
        InkStone.Shared.LocalizedText.Set(feedbackText, "成品已保存，正在打开仓库");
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
        InkStone.Shared.LocalizedText.Set(inkstoneNameText, _request.DesignDisplayName);
        if (scoreText != null) scoreText.gameObject.SetActive(false);
        InkStone.Shared.LocalizedText.Set(qualityText, "评价：{0}", _request.QualityDisplayName);
        InkStone.Shared.LocalizedText.Set(valueText, "价值：{0} 银两", _request.Value);
        InkStone.Shared.LocalizedText.Set(detailText, "材质：{0} · {1}\n纹样：{2}",
            _request.SourceStone.MaterialDisplayName, _request.SourceStone.GradeDisplayName, _request.DesignDisplayName);
        if (!string.IsNullOrWhiteSpace(_request.FeedbackMessage))
        {
            InkStone.Shared.LocalizedText.Set(feedbackText, _request.FeedbackMessage);
            SetFeedback(true);
        }
        ResolveFinishedVisual();
    }

    private void ResolveFinishedVisual()
    {
        if (artCatalog == null || finishedVisual == null) return;
        var key = ArtAssetKey.Finished(_request.SourceStone.RawStoneContentId, _request.DesignId, FinishedSpriteRole.Main);
        if (artCatalog.TryGetExact(key, out var sprite)) finishedVisual.sprite = sprite;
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
        _runtimeChineseFont = InkStone.Shared.UI.UiTheme.SharedFont;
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
    }
}
}
