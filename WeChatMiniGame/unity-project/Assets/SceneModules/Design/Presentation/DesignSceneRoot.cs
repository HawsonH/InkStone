using System.Collections.Generic;
using System.Threading.Tasks;
using InkStone.GameContent.Art;
using InkStone.Global.Contracts.Navigation;
using InkStone.Global.Contracts.Feedback;
using InkStone.Shared;
using InkStone.SceneModules.Design.Contracts;
using UnityEngine;
using UnityEngine.UI;

using InkStone.SceneModules.CraftPresentation;
namespace InkStone.SceneModules.Design
{
    /// <summary>设计页：背景、叠放卡牌模板与确定操作。</summary>
    public sealed class DesignSceneRoot : MonoBehaviour, ISceneModule<DesignRequest, DesignResult>
    {
        [Header("Background")]
        [SerializeField] SpriteRenderer backgroundRenderer;
        [SerializeField] Sprite backgroundSprite;
        [SerializeField] float backgroundWorldScale = 1.171875f;
        [SerializeField] Color backgroundTint = new Color(0.93f, 0.93f, 0.95f, 1f);

        [Header("Card Stack")]
        [SerializeField] DesignCardStack cardStack;
        [SerializeField] DuanInkstoneTemplateTable templateTable;
        [SerializeField] ArtSpriteCatalog artCatalog;
        [SerializeField] CarvingPathLibrary carvingPathLibrary;
        [SerializeField] Sprite paperSprite;
        [SerializeField] int initialTemplateIndex;

        [Header("Confirm")]
        [SerializeField] Button confirmButton;
        [SerializeField] Button returnButton;
        [SerializeField] Text instructionText;
        [SerializeField] DesignInstructionHeader instructionHeader;
        [SerializeField] Text feedbackText;
        [SerializeField] string nextSceneName = "Carving";

        readonly SceneModuleSession<DesignRequest, DesignResult> _session =
            new(DesignSceneId.Value, DesignResult.Cancelled);
        public SceneId Id => DesignSceneId.Value;
        public Task<DesignResult> Completion => _session.Completion;
        ISceneFeedback _feedback = NullSceneFeedback.Instance;
        int _lastFeedbackSelection = -1;
        bool _feedbackInitialized;
        public void Initialize(SceneModuleContext context)
        {
            _session.Initialize(context);
            _feedback = context.Feedback;
        }
        public void Initialize(SceneModuleContext context, DesignRequest request) => _session.Initialize(context, request);
        public void Dispose() => _session.Dispose();

        bool _confirmBound;
        bool _returnBound;
        bool _cardStackBound;
        bool _artReady = true;
        bool _resultSubmitted;
        string _artError;
        Camera _backgroundCamera;
        int _backgroundScreenWidth = -1;
        int _backgroundScreenHeight = -1;
        float _backgroundCameraAspect = -1f;
        float _backgroundCameraOrthoSize = -1f;
        Sprite _backgroundSprite;

        public DesignCardStack CardStack => cardStack;
        public int SelectedTemplateIndex => cardStack != null ? cardStack.SelectedIndex : -1;

        void Awake()
        {
            ConfigureWorldSpriteCamera();
            AutoBind();
            ApplyBackground();
        }

        void OnEnable()
        {
            AutoBind();
            BindConfirm();
            BindReturn();
            BindCardStack();
        }

        void LateUpdate() => RefreshBackgroundCover();

        void ISceneModule.Start()
        {
            ConfigureWorldSpriteCamera();
            _session.Start();
            ConfigureCards();
            UpdateInstructionHeader(_session.Request);
            _lastFeedbackSelection = cardStack == null ? -1 : cardStack.SelectedIndex;
            _feedbackInitialized = true;
        }

        void OnDisable()
        {
            UnbindConfirm();
            UnbindReturn();
            UnbindCardStack();
        }

        void OnDestroy()
        {
            Dispose();
            UnbindConfirm();
            UnbindCardStack();
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            if (!isActiveAndEnabled)
                return;

            AutoBind();
            ApplyBackground();
        }
#endif

        public void Configure(DesignCardStack stack, DuanInkstoneTemplateTable table, Sprite paper, Button button)
        {
            cardStack = stack != null ? stack : cardStack;
            templateTable = table != null ? table : templateTable;
            paperSprite = paper != null ? paper : paperSprite;
            confirmButton = button != null ? button : confirmButton;
            BindConfirm();
            BindCardStack();
            ConfigureCards();
        }

        public void ConfirmSelection()
        {
            var request = _session.Request;
            if (request == null || cardStack == null || cardStack.SelectedIndex < 0 || cardStack.IsInteracting) return;
            var template = cardStack.SelectedTemplate;
            var designId = ResolveDesignId(template);
            if (designId == null) return;
            var available = false;
            foreach (var option in request.AvailableDesigns)
                if (option.DesignId == designId) available = true;
            if (!available) return;

            if (!HasCompleteProcessPackage(request.Stone.RawStoneContentId, designId, out var error))
            {
                Debug.LogError("DesignSceneRoot: " + error, this);
                ShowInstructionError(error);
                return;
            }
            CompleteOnce(DesignResult.Confirmed(designId,
                Mathf.Clamp(75 + cardStack.SelectedIndex * 5, 0, 100)));
        }

        void UpdateInstructionHeader(DesignRequest request)
        {
            if (request != null && _artReady)
                PresentSelectedInstruction();
        }

        void AutoBind()
        {
            if (backgroundRenderer == null)
                backgroundRenderer = GetComponent<SpriteRenderer>();
            if (cardStack == null)
                cardStack = CraftSceneUi.FindInScene<DesignCardStack>(this);
            if (confirmButton == null)
            {
                foreach (var button in FindObjectsByType<Button>(FindObjectsInactive.Include))
                    if (button.name == "ConfirmButton") { confirmButton = button; break; }
            }
            if (returnButton == null)
            {
                foreach (var button in FindObjectsByType<Button>(FindObjectsInactive.Include))
                    if (button.name == "ReturnButton") { returnButton = button; break; }
            }
            if (instructionText == null)
            {
                foreach (var label in FindObjectsByType<Text>(FindObjectsInactive.Include))
                    if (label.name == "InstructionText") { instructionText = label; break; }
            }
            if (feedbackText == null)
            {
                foreach (var label in FindObjectsByType<Text>(FindObjectsInactive.Include))
                    if (label.name == "DesignFeedbackText") { feedbackText = label; break; }
            }
            if (instructionHeader == null)
                instructionHeader = GetComponentInChildren<DesignInstructionHeader>(true);
            if (instructionHeader != null)
                instructionHeader.Configure(instructionText, feedbackText);
            if (carvingPathLibrary == null)
                carvingPathLibrary = CarvingPathLibrary.Load();
        }

        void ConfigureCards()
        {
            if (_session.Request == null || cardStack == null || templateTable == null) return;
            _artReady = true;
            _artError = null;
            var cards = new List<DuanInkstoneTemplateEntry>();
            foreach (var template in templateTable.Templates)
            {
                var id = ResolveDesignId(template);
                foreach (var option in _session.Request.AvailableDesigns)
                {
                    if (id == option.DesignId)
                    {
                        cards.Add(ResolveTemplateArt(template, id));
                        break;
                    }
                }
            }
            if (cards.Count == 0)
                throw new System.InvalidOperationException("No old design cards match the current content catalog.");
            cardStack.SetTemplates(cards, paperSprite, initialTemplateIndex);
            foreach (var sheet in cardStack.GetComponentsInChildren<DesignDrawingSheet>(true))
                sheet.NormalizePresentation();
            RefreshConfirmState();
            cardStack.SetInputEnabled(_artReady && !_resultSubmitted);
            if (_artReady)
            {
                instructionHeader?.ClearFeedback();
                PresentSelectedInstruction();
            }
            else
            {
                ShowInstructionError(_artError);
            }
        }

        DuanInkstoneTemplateEntry ResolveTemplateArt(DuanInkstoneTemplateEntry template, string designId)
        {
            if (artCatalog == null)
            {
                MarkMissingArt("设计内容目录未绑定。");
                return template;
            }

            var rawStoneId = _session.Request.Stone.RawStoneContentId;
            if (artCatalog.TryGetExact(
                    ArtAssetKey.Draft(rawStoneId, designId, DraftSpriteRole.Main),
                    out var main) && main != null)
                template.overlayPattern = main;
            else
                MarkMissingArt($"缺少 {designId} 的主纹样图。");

            // The orbit only renders Draft/Main, but Thumbnail remains part of the established
            // design package contract and must still be present for other catalog consumers.
            if (artCatalog.TryGetExact(
                    ArtAssetKey.Draft(rawStoneId, designId, DraftSpriteRole.Thumbnail),
                    out var thumbnail) && thumbnail != null)
                template.thumbnail = thumbnail;
            else
                MarkMissingArt($"缺少 {designId} 的缩略纹样图。");

            return template;
        }

        static string ResolveDesignId(DuanInkstoneTemplateEntry template) =>
            !string.IsNullOrWhiteSpace(template.designId)
                ? template.designId.Trim()
                : CraftContent.ToDesignId(template.templateId);

        void MarkMissingArt(string message)
        {
            _artReady = false;
            _artError = string.IsNullOrEmpty(_artError) ? message : _artError + "\n" + message;
            Debug.LogError("DesignSceneRoot: " + message, this);
        }

        bool HasCompleteProcessPackage(string rawStoneContentId, string designId, out string error)
        {
            return AuthoredProcessArt.TryValidateDesignPackage(
                artCatalog,
                carvingPathLibrary,
                rawStoneContentId,
                designId,
                out error);
        }

        void BindConfirm()
        {
            if (confirmButton == null || _confirmBound)
                return;

            confirmButton.onClick.AddListener(ConfirmSelection);
            _confirmBound = true;
        }

        void UnbindConfirm()
        {
            if (!_confirmBound || confirmButton == null)
                return;

            confirmButton.onClick.RemoveListener(ConfirmSelection);
            _confirmBound = false;
        }

        void BindReturn()
        {
            if (returnButton == null || _returnBound) return;
            returnButton.onClick.AddListener(Cancel);
            _returnBound = true;
        }

        void UnbindReturn()
        {
            if (returnButton == null || !_returnBound) return;
            returnButton.onClick.RemoveListener(Cancel);
            _returnBound = false;
        }

        void BindCardStack()
        {
            if (cardStack == null || _cardStackBound)
                return;

            cardStack.SelectionChanged += OnCardSelectionChanged;
            cardStack.InteractionChanged += OnCardInteractionChanged;
            _cardStackBound = true;
        }

        void UnbindCardStack()
        {
            if (cardStack == null || !_cardStackBound)
                return;

            cardStack.SelectionChanged -= OnCardSelectionChanged;
            cardStack.InteractionChanged -= OnCardInteractionChanged;
            _cardStackBound = false;
        }

        void OnCardSelectionChanged(int index)
        {
            if (_feedbackInitialized && _lastFeedbackSelection >= 0 && _lastFeedbackSelection != index)
                _feedback.Play(FeedbackCue.Selection);
            _lastFeedbackSelection = index;
            PresentSelectedInstruction();
        }

        void OnCardInteractionChanged(bool _) => RefreshConfirmState();

        void PresentSelectedInstruction()
        {
            var request = _session.Request;
            if (request == null || cardStack == null || !_artReady)
                return;

            var designId = ResolveDesignId(cardStack.SelectedTemplate);
            if (string.IsNullOrWhiteSpace(designId))
                return;

            foreach (var option in request.AvailableDesigns)
            {
                if (option.DesignId != designId)
                    continue;

                if (instructionHeader != null)
                    instructionHeader.Present(option, request.Stone);
                else if (instructionText != null)
                    InkStone.Shared.LocalizedText.Set(instructionText, "{0}\n{1}\n石料：{2} · {3} · {4}",
                        option.DisplayName, option.Description, request.Stone.MaterialDisplayName,
                        request.Stone.ShapeDisplayName, request.Stone.GradeDisplayName);
                return;
            }
        }

        void RefreshConfirmState()
        {
            if (confirmButton != null)
                confirmButton.interactable = _artReady && !_resultSubmitted && (cardStack == null || !cardStack.IsInteracting);
        }

        void Cancel() => CompleteOnce(DesignResult.Cancelled());

        void CompleteOnce(DesignResult result)
        {
            if (_resultSubmitted)
                return;

            _resultSubmitted = true;
            RefreshConfirmState();
            if (returnButton != null)
                returnButton.interactable = false;
            cardStack?.SetInputEnabled(false);
            _session.Complete(result);
        }

        void ShowInstructionError(string error)
        {
            _artReady = false;
            _artError = error;
            if (instructionHeader != null)
                instructionHeader.ShowFeedback(error);
            else if (feedbackText != null)
                InkStone.Shared.LocalizedText.Set(feedbackText, error);
            RefreshConfirmState();
        }

        // Design keeps its authored background and card stack as world-space SpriteRenderers.
        // The generic viewport helper defaults to a UI-only camera, which would otherwise cull them all.
        void ConfigureWorldSpriteCamera()
        {
            var scene = gameObject.scene;
            if (!scene.IsValid() || !scene.isLoaded)
                return;

            _backgroundCamera = SceneModuleViewport.EnsureCamera(scene);
            _backgroundCamera.cullingMask = ~0;
            ConfigureFullscreenPortraitCamera();
            RefreshBackgroundCover(true);
        }

        void ApplyBackground()
        {
            if (backgroundRenderer == null)
                return;

            if (backgroundSprite != null)
                backgroundRenderer.sprite = backgroundSprite;

            backgroundRenderer.sortingOrder = 0;
            backgroundRenderer.transform.localScale = Vector3.one * backgroundWorldScale;
            backgroundRenderer.color = backgroundTint;

            HandmakeSpriteUtil.EnsureUnlit(backgroundRenderer);
            RefreshBackgroundCover(true);
        }

        void RefreshBackgroundCover(bool force = false)
        {
            if (backgroundRenderer == null || backgroundRenderer.sprite == null)
                return;

            if (_backgroundCamera == null)
                _backgroundCamera = Camera.main;
            if (_backgroundCamera == null || !_backgroundCamera.orthographic)
                return;

            ConfigureFullscreenPortraitCamera();

            if (!force &&
                _backgroundScreenWidth == Screen.width &&
                _backgroundScreenHeight == Screen.height &&
                Mathf.Approximately(_backgroundCameraAspect, _backgroundCamera.aspect) &&
                Mathf.Approximately(_backgroundCameraOrthoSize, _backgroundCamera.orthographicSize) &&
                _backgroundSprite == backgroundRenderer.sprite)
                return;

            HandmakeSpriteUtil.ScaleToCoverCamera(backgroundRenderer, _backgroundCamera);
            _backgroundScreenWidth = Screen.width;
            _backgroundScreenHeight = Screen.height;
            _backgroundCameraAspect = _backgroundCamera.aspect;
            _backgroundCameraOrthoSize = _backgroundCamera.orthographicSize;
            _backgroundSprite = backgroundRenderer.sprite;
        }

        void ConfigureFullscreenPortraitCamera()
        {
            if (_backgroundCamera == null)
                return;

            Screen.orientation = ScreenOrientation.Portrait;
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = false;
            Screen.autorotateToLandscapeRight = false;
            _backgroundCamera.rect = new Rect(0f, 0f, 1f, 1f);
        }
    }
}
