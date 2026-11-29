using System;
using System.Threading.Tasks;
using InkStone.GameContent.Art;
using InkStone.Global.Contracts.Navigation;
using InkStone.Global.Contracts.Feedback;
using InkStone.SceneModules.Contracts.Common;
using InkStone.SceneModules.CraftPresentation;
using InkStone.SceneModules.MaterialSelection.Contracts;
using InkStone.Shared;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.MaterialSelection
{
    /// <summary>Binds snapshots to the authored selection presentation and completes one intent.</summary>
    public sealed class MaterialSelectionSceneRoot : MonoBehaviour, ISceneModule<MaterialSelectionRequest, MaterialSelectionResult>
    {
        [SerializeField] private EllipticalStoneCarousel stoneCarousel;
        [SerializeField] private Text selectedName;
        [SerializeField] private Text selectedQuality;
        [SerializeField] private Text selectedScore;
        [SerializeField] private Text selectedDescription;
        [SerializeField] private Text feedbackText;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button backButton;
        [SerializeField] private Button continueButton;
        [SerializeField] private ArtSpriteCatalog artCatalog;
        [SerializeField] private MaterialSelectionStoneDescriptionCatalog descriptionCatalog;

        private readonly SceneModuleSession<MaterialSelectionRequest, MaterialSelectionResult> _session =
            new(MaterialSelectionSceneId.Value, MaterialSelectionResult.Cancelled);
        private int _selectedIndex = -1;
        private bool _locked;
        private bool _carouselMoving;

        public SceneId Id => MaterialSelectionSceneId.Value;
        public Task<MaterialSelectionResult> Completion => _session.Completion;
        private ISceneFeedback _feedback = NullSceneFeedback.Instance;
        public void Initialize(SceneModuleContext context)
        {
            _session.Initialize(context);
            _feedback = context.Feedback;
        }
        public void Initialize(SceneModuleContext context, MaterialSelectionRequest request) => _session.Initialize(context, request);
        public void Dispose() => _session.Dispose();

        void ISceneModule.Start()
        {
            _session.Start();
            SceneModuleViewport.EnsureCamera(gameObject.scene);
            SceneModuleViewport.EnsureCover(gameObject.scene, "Background");
            Bind();
            PresentRequest();
        }

        private void OnDestroy()
        {
            Dispose();
            if (stoneCarousel != null)
            {
                stoneCarousel.SelectionSettled -= Select;
                stoneCarousel.InteractionChanged -= SetCarouselMoving;
            }
            if (confirmButton != null) confirmButton.onClick.RemoveListener(Confirm);
            if (backButton != null) backButton.onClick.RemoveListener(Cancel);
            if (continueButton != null) continueButton.onClick.RemoveListener(OpenInProgress);
        }

        private void Bind()
        {
            if (stoneCarousel != null)
            {
                stoneCarousel.SelectionSettled += Select;
                stoneCarousel.InteractionChanged += SetCarouselMoving;
            }
            if (confirmButton != null) confirmButton.onClick.AddListener(Confirm);
            if (backButton != null) backButton.onClick.AddListener(Cancel);
            if (continueButton != null) continueButton.onClick.AddListener(OpenInProgress);
        }

        private void PresentRequest()
        {
            var request = _session.Request;
            if (request == null)
            {
                ClearSelection();
                RefreshButtons();
                return;
            }

            if (request.Items.Count == 0)
            {
                ClearSelection();
                stoneCarousel?.Clear();
                SetFeedback("仓库中暂无可选原石。", true);
                RefreshButtons();
                return;
            }

            if (stoneCarousel == null)
            {
                ClearSelection();
                SetFeedback("选石轨道未绑定。", true);
                RefreshButtons();
                return;
            }

            var focus = 0;
            for (var index = 0; index < request.Items.Count; index++)
            {
                if (!string.Equals(request.Items[index].StoneId, request.FocusStoneId, StringComparison.Ordinal)) continue;
                focus = index;
                break;
            }

            stoneCarousel.Present(request.Items, focus, ResolveSprite);
            RefreshButtons();
        }

        private Sprite ResolveSprite(MaterialSelectionItemSnapshot item)
        {
            return artCatalog != null && artCatalog.TryGetExact(ArtAssetKey.RawStone(item.RawStoneContentId), out var sprite)
                ? sprite
                : null;
        }

        private void Select(int index)
        {
            if (_locked || _session.Request == null || index < 0 || index >= _session.Request.Items.Count) return;
            if (_selectedIndex >= 0 && _selectedIndex != index) _feedback.Play(FeedbackCue.Selection);
            _selectedIndex = index;
            var item = _session.Request.Items[index];
            var hasSprite = ResolveSprite(item) != null;
            if (selectedName != null) InkStone.Shared.LocalizedText.Set(selectedName, item.DisplayName);
            if (selectedQuality != null) InkStone.Shared.LocalizedText.Set(selectedQuality, item.GradeDisplayName);
            if (selectedScore != null) InkStone.Shared.LocalizedText.Set(selectedScore, "基础分 {0}", item.BaseScore);
            if (selectedDescription != null)
                InkStone.Shared.LocalizedText.Set(selectedDescription, descriptionCatalog != null
                    ? descriptionCatalog.GetDescriptionOrEmpty(item.RawStoneContentId)
                    : string.Empty);
            SetFeedback(string.Empty, !hasSprite);
            if (!hasSprite) LocalizedText.Set(feedbackText, "原石资源缺失：{0}", item.RawStoneContentId);
            RefreshButtons();
        }

        private void SetCarouselMoving(bool moving)
        {
            _carouselMoving = moving;
            RefreshButtons();
        }

        private void Confirm()
        {
            if (_locked || _carouselMoving || _selectedIndex < 0 || !HasSelectedSprite()) return;
            _locked = true;
            RefreshButtons();
            _session.Complete(MaterialSelectionResult.Selected(_session.Request.Items[_selectedIndex].StoneId));
        }

        private void Cancel()
        {
            if (_locked) return;
            _locked = true;
            RefreshButtons();
            _session.Complete(MaterialSelectionResult.Cancelled());
        }

        private void OpenInProgress()
        {
            if (_locked) return;
            _locked = true;
            RefreshButtons();
            _session.Complete(MaterialSelectionResult.OpenInProgressWarehouse());
        }

        private bool HasSelectedSprite() =>
            _selectedIndex >= 0 && _session.Request != null && _selectedIndex < _session.Request.Items.Count &&
            ResolveSprite(_session.Request.Items[_selectedIndex]) != null;

        private void RefreshButtons()
        {
            if (_locked) stoneCarousel?.SetInputEnabled(false);
            if (confirmButton != null) confirmButton.interactable = !_locked && !_carouselMoving && HasSelectedSprite();
            if (backButton != null) backButton.interactable = !_locked;
            if (continueButton != null) continueButton.interactable = !_locked;
        }

        private void ClearSelection()
        {
            _selectedIndex = -1;
            if (selectedName != null) InkStone.Shared.LocalizedText.Set(selectedName, string.Empty);
            if (selectedQuality != null) InkStone.Shared.LocalizedText.Set(selectedQuality, string.Empty);
            if (selectedScore != null) InkStone.Shared.LocalizedText.Set(selectedScore, string.Empty);
            if (selectedDescription != null) InkStone.Shared.LocalizedText.Set(selectedDescription, string.Empty);
        }

        private void SetFeedback(string value, bool error)
        {
            if (feedbackText == null) return;
            InkStone.Shared.LocalizedText.Set(feedbackText, value);
            feedbackText.color = error ? new Color(.58f, .12f, .1f) : Color.white;
        }
    }
}
