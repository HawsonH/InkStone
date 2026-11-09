using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InkStone.GameContent.Art;
using InkStone.Global.Contracts.Navigation;
using InkStone.Shared;
using InkStone.SceneModules.Map.Contracts;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace InkStone.SceneModules.Map
{
    /// <summary>
    /// Zhaoqing map presentation adapted to the existing Map scene-module lifecycle.
    /// </summary>
    public sealed class MapSceneRoot : MonoBehaviour, ISceneModule<MapRequest, MapResult>
    {
        [System.Serializable]
        private sealed class RegionData
        {
            public string Name;
            public string Description;
            public LocationCatalogEntry Presentation;

            public RegionData(string name, string description, LocationCatalogEntry presentation)
            {
                Name = name;
                Description = description;
                Presentation = presentation;
            }
        }

        private sealed class MarkerBinding
        {
            public MarkerBinding(int regionIndex, MapLocationMarkerView view, bool ownsInstance)
            {
                RegionIndex = regionIndex;
                View = view;
                OwnsInstance = ownsInstance;
            }

            public int RegionIndex { get; }
            public MapLocationMarkerView View { get; }
            public bool OwnsInstance { get; }
        }

        [Header("Location content")]
        [SerializeField] private LocationCatalog locationCatalog;
        [SerializeField] private Image mapOverviewImage;
        [SerializeField] private RectTransform mapMarkerContainer;
        [SerializeField] private MapLocationMarkerView mapLocationMarkerPrefab;
        [SerializeField] private MapLocationMarkerView[] authoredLocationMarkers;

        [Header("Map page")]
        [SerializeField] private CanvasGroup mapPage;
        [FormerlySerializedAs("regionButtons")]
        [SerializeField] private Button[] legacyRegionButtons;
        [FormerlySerializedAs("regionMarks")]
        [SerializeField] private Image[] legacyRegionMarks;
        [SerializeField] private Text mapDescriptionText;
        [SerializeField] private Text mapStatusText;
        [FormerlySerializedAs("openMinesButton")]
        [SerializeField] private Button enterQuarryButton;
        [SerializeField] private Text enterQuarryButtonText;
        [SerializeField] private Button returnButton;

        [Header("Feedback")]
        [SerializeField] private CanvasGroup feedbackPanel;
        [SerializeField] private Text feedbackText;
        [SerializeField] private Button feedbackCloseButton;

        private readonly List<Sprite> runtimeArtSprites = new List<Sprite>();
        private readonly List<MarkerBinding> markerBindings = new List<MarkerBinding>();

        private RegionData[] regions;
        private int selectedRegionIndex = -1;
        private bool isNavigationProcessing;
        private Coroutine feedbackRoutine;
        private Font runtimeChineseFont;
        private readonly TaskCompletionSource<MapResult> completion =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private SceneModuleContext context;
        private MapRequest request;
        private CancellationTokenRegistration cancellationRegistration;
        private bool initialized;
        private bool started;
        private bool disposed;
        private Rect lastOverviewRect = new(float.NaN, float.NaN, float.NaN, float.NaN);
        private Rect lastMarkerContainerRect = new(float.NaN, float.NaN, float.NaN, float.NaN);
        private Sprite lastOverviewSprite;
        private bool markerLayoutDirty;

        public SceneId Id => MapSceneId.Value;

        public Task<MapResult> Completion => completion.Task;

        public int SelectedRegionIndex => selectedRegionIndex;
        public bool IsMapPageVisible => mapPage != null && mapPage.gameObject.activeSelf && mapPage.alpha > 0.99f;
        public bool CanEnterQuarry => enterQuarryButton != null && enterQuarryButton.interactable;
        public string MapDescription => mapDescriptionText == null ? string.Empty : mapDescriptionText.text;
        public string CurrentRegionLabel => selectedRegionIndex >= 0 && regions != null && selectedRegionIndex < regions.Length
            ? regions[selectedRegionIndex].Name : string.Empty;
        public string FeedbackMessage => feedbackText == null ? string.Empty : feedbackText.text;
        public bool IsFeedbackVisible => feedbackPanel != null && feedbackPanel.gameObject.activeSelf;

        private void Awake()
        {
            isNavigationProcessing = false;
            ApplyChineseFontFallback();
            BindInteractions();
            BindMapOverview();
            ShowInitialState();
        }

        public void Initialize(SceneModuleContext sceneContext)
        {
            ThrowIfDisposed();
            context = sceneContext ?? throw new ArgumentNullException(nameof(sceneContext));
            if (context.SceneId != Id)
            {
                throw new ArgumentException(
                    $"Expected scene id '{Id}', but received '{context.SceneId}'.",
                    nameof(sceneContext));
            }
        }

        public void Initialize(SceneModuleContext sceneContext, MapRequest mapRequest)
        {
            ThrowIfDisposed();
            if (!ReferenceEquals(context, sceneContext))
            {
                throw new InvalidOperationException("Initialize(context) must run before request initialization.");
            }

            request = mapRequest ?? throw new ArgumentNullException(nameof(mapRequest));
            initialized = true;
        }

        void ISceneModule.Start()
        {
            ThrowIfDisposed();
            if (!initialized)
            {
                throw new InvalidOperationException("The map scene must be initialized before it starts.");
            }

            if (started)
            {
                throw new InvalidOperationException("The map scene can only be started once.");
            }

            started = true;
            SceneModuleViewport.EnsureCamera(gameObject.scene);
            BuildRequestData();
            SceneModuleViewport.EnsureCover(mapOverviewImage);
            ShowInitialState();
            markerLayoutDirty = true;
            cancellationRegistration = context.CancellationToken.Register(Dispose);
        }

        private void LateUpdate() => RefreshLayoutIfNeeded();

        public void RefreshLayoutIfNeeded()
        {
            if (!started || mapOverviewImage == null || mapMarkerContainer == null)
            {
                return;
            }

            var overviewRect = mapOverviewImage.rectTransform.rect;
            var markerContainerRect = mapMarkerContainer.rect;
            var overviewSprite = mapOverviewImage.sprite;
            if (!markerLayoutDirty && overviewRect == lastOverviewRect && markerContainerRect == lastMarkerContainerRect &&
                overviewSprite == lastOverviewSprite)
            {
                return;
            }

            RefreshMarkerPositions();
        }
        private void OnDestroy()
        {
            Dispose();

            foreach (var sprite in runtimeArtSprites)
            {
                if (sprite != null)
                {
                    Destroy(sprite);
                }
            }

            runtimeArtSprites.Clear();
            ClearMarkers();
        }

        private void BuildRequestData()
        {
            BindMapOverview();
            markerLayoutDirty = true;
            ClearMarkers();
            HideAuthoredMarkers();
            regions = new RegionData[request.Locations.Count];
            for (var index = 0; index < request.Locations.Count; index++)
            {
                var location = request.Locations[index];
                var description = location.IsUnlocked
                    ? $"{location.Description}\n石材：{location.MaterialDisplayName} · 体力消耗：{location.StaminaCost}"
                    : $"{location.Description}\n{location.LockReason}";
                LocationCatalogEntry presentation = null;
                if (locationCatalog != null)
                {
                    locationCatalog.TryGetLocation(location.LocationId, out presentation);
                }
                regions[index] = new RegionData(
                    location.DisplayName,
                    description,
                    presentation);

                if (TryGetPresentationIssue(location.LocationId, presentation, out _))
                {
                    continue;
                }

                CreateMarker(index, location.LocationId, presentation);
            }

            foreach (var button in legacyRegionButtons)
            {
                if (button != null) button.gameObject.SetActive(false);
            }

            foreach (var mark in legacyRegionMarks)
            {
                if (mark != null) mark.gameObject.SetActive(false);
            }
        }

        private void BindMapOverview()
        {
            if (locationCatalog == null || locationCatalog.MapOverview == null || mapOverviewImage == null)
            {
                return;
            }

            mapOverviewImage.sprite = locationCatalog.MapOverview;
            mapOverviewImage.color = Color.white;
            mapOverviewImage.preserveAspect = true;
        }

        private bool TryGetPresentationIssue(
            string locationId,
            LocationCatalogEntry presentation,
            out string issue)
        {
            if (locationCatalog == null)
            {
                issue = "地点汇总表未配置。";
                return true;
            }

            if (locationCatalog.MapOverview == null || mapOverviewImage == null)
            {
                issue = $"总地图 '{locationCatalog.MapId}' 缺少 Overview 图。";
                return true;
            }

            if (presentation == null)
            {
                issue = $"地点 '{locationId}' 未登记在 LocationCatalog 中。";
                return true;
            }

            if (presentation.MapPin == null)
            {
                issue = $"地点 '{locationId}' 缺少地图图标。";
                return true;
            }

            if (presentation.Assets == null || presentation.Assets.Background == null || presentation.Assets.Stone == null)
            {
                issue = $"地点 '{locationId}' 缺少完整矿场资产包。";
                return true;
            }

            if (mapMarkerContainer == null || mapLocationMarkerPrefab == null)
            {
                issue = "地图地点标记 Prefab 或容器未配置。";
                return true;
            }

            issue = string.Empty;
            return false;
        }

        private void CreateMarker(int regionIndex, string locationId, LocationCatalogEntry presentation)
        {
            var marker = FindAuthoredMarker(locationId);
            var ownsInstance = marker == null;
            if (marker == null)
            {
                marker = Instantiate(mapLocationMarkerPrefab, mapMarkerContainer);
                marker.name = $"LocationMarker.{presentation.LocationId}";
            }
            marker.gameObject.SetActive(true);
            marker.Bind(presentation.MapPin, true, () => SelectRegion(regionIndex));
            markerBindings.Add(new MarkerBinding(regionIndex, marker, ownsInstance));
        }

        private MapLocationMarkerView FindAuthoredMarker(string locationId)
        {
            foreach (var marker in authoredLocationMarkers ?? Array.Empty<MapLocationMarkerView>())
            {
                if (marker != null && marker.MatchesLocation(locationId)) return marker;
            }

            return null;
        }

        private void HideAuthoredMarkers()
        {
            foreach (var marker in authoredLocationMarkers ?? Array.Empty<MapLocationMarkerView>())
            {
                if (marker != null) marker.gameObject.SetActive(false);
            }
        }

        private void ClearMarkers()
        {
            foreach (var binding in markerBindings)
            {
                if (binding.View == null) continue;
                binding.View.Dispose();
                if (binding.OwnsInstance)
                {
                    if (Application.isPlaying) Destroy(binding.View.gameObject);
                    else DestroyImmediate(binding.View.gameObject);
                }
                else binding.View.gameObject.SetActive(false);
            }

            markerBindings.Clear();
        }

        private void RefreshMarkerPositions()
        {
            if (mapOverviewImage == null || mapMarkerContainer == null || mapOverviewImage.sprite == null) return;
            lastOverviewRect = mapOverviewImage.rectTransform.rect;
            lastMarkerContainerRect = mapMarkerContainer.rect;
            lastOverviewSprite = mapOverviewImage.sprite;
            markerLayoutDirty = false;
            var rect = GetOverviewContentRect(mapOverviewImage, locationCatalog.MapContentNormalizedRect);
            foreach (var binding in markerBindings)
            {
                if (binding.View == null || binding.RegionIndex < 0 || binding.RegionIndex >= regions.Length) continue;
                var normalized = regions[binding.RegionIndex].Presentation.NormalizedMapPosition;
                var imagePoint = new Vector2(
                    rect.xMin + normalized.x * rect.width,
                    rect.yMin + (1f - normalized.y) * rect.height);
                var worldPoint = mapOverviewImage.rectTransform.TransformPoint(imagePoint);
                binding.View.RectTransform.localPosition = mapMarkerContainer.InverseTransformPoint(worldPoint);
                binding.View.transform.SetAsLastSibling();
            }
        }

        private static Rect GetOverviewContentRect(Image image, Rect normalizedContentRect)
        {
            var rect = image.rectTransform.rect;
            if (image.preserveAspect && image.sprite != null && rect.height > 0f)
            {
                var spriteAspect = image.sprite.rect.width / image.sprite.rect.height;
                var rectAspect = rect.width / rect.height;
                if (rectAspect > spriteAspect)
                {
                    var width = rect.height * spriteAspect;
                    rect = new Rect(rect.center.x - width * .5f, rect.yMin, width, rect.height);
                }
                else
                {
                    var height = rect.width / spriteAspect;
                    rect = new Rect(rect.xMin, rect.center.y - height * .5f, rect.width, height);
                }
            }

            return new Rect(
                rect.xMin + normalizedContentRect.xMin * rect.width,
                rect.yMin + normalizedContentRect.yMin * rect.height,
                normalizedContentRect.width * rect.width,
                normalizedContentRect.height * rect.height);
        }

        private void OnRectTransformDimensionsChange()
        {
            if (started) markerLayoutDirty = true;
        }
        private void ApplyChineseFontFallback()
        {
            runtimeChineseFont = InkStone.Shared.UI.UiTheme.SharedFont;

            foreach (var label in FindObjectsByType<Text>(FindObjectsInactive.Include))
            {
                if (label.gameObject.scene != gameObject.scene) continue;
                label.font = runtimeChineseFont;
            }
        }

        private void BindInteractions()
        {
            if (enterQuarryButton != null) enterQuarryButton.onClick.AddListener(EnterQuarry);
            if (returnButton != null) returnButton.onClick.AddListener(ReturnToEntrance);
            if (feedbackCloseButton != null) feedbackCloseButton.onClick.AddListener(HideFeedback);
        }

        private void ShowInitialState()
        {
            if (mapPage != null)
            {
                mapPage.gameObject.SetActive(true);
                mapPage.alpha = 1f;
                mapPage.interactable = true;
                mapPage.blocksRaycasts = true;
            }
            if (feedbackPanel != null) feedbackPanel.gameObject.SetActive(false);
            if (enterQuarryButton != null) enterQuarryButton.interactable = false;
            if (mapDescriptionText != null) InkStone.Shared.LocalizedText.Set(mapDescriptionText, "请选择肇庆府的一处采石地点，查看石材与体力消耗。");
            if (mapStatusText != null)
            {
                InkStone.Shared.LocalizedText.Set(mapStatusText, locationCatalog != null && locationCatalog.MapOverview != null
                    ? "肇庆府 · 端石有灵"
                    : "总地图资源未配置");
            }
            ResetRegionVisuals();
        }

        public void SelectRegion(int index)
        {
            if (index < 0 || index >= regions.Length)
            {
                return;
            }

            if (TryGetPresentationIssue(request.Locations[index].LocationId, regions[index].Presentation, out var presentationIssue))
            {
                ShowFeedback(presentationIssue);
                return;
            }

            selectedRegionIndex = index;
            var location = request.Locations[index];
            InkStone.Shared.LocalizedText.Set(mapDescriptionText, regions[index].Description);
            var canEnter = location.IsUnlocked && request.CurrentStamina >= location.StaminaCost;
            if (canEnter)
                LocalizedText.Set(mapStatusText, "已选择地点：{0}", regions[index].Name);
            else if (location.IsUnlocked)
                LocalizedText.Set(mapStatusText, "体力不足：进入需要 {0} 点体力", location.StaminaCost);
            else
                LocalizedText.Set(mapStatusText, string.IsNullOrWhiteSpace(location.LockReason) ? "该地点暂未解锁" : location.LockReason);
            if (enterQuarryButton != null) enterQuarryButton.interactable = canEnter && !isNavigationProcessing;
            RefreshDirectEnterButtonLabel(canEnter);
            UpdateRegionVisuals();
            foreach (var binding in markerBindings)
            {
                if (binding.RegionIndex == index)
                {
                    Pulse(binding.View.transform, 1.12f);
                    Press(binding.View.transform);
                }
            }
        }

        public void EnterQuarry()
        {
            if (isNavigationProcessing)
            {
                return;
            }

            isNavigationProcessing = true;
            RefreshEnterQuarryButton();

            if (selectedRegionIndex < 0 || selectedRegionIndex >= request.Locations.Count)
            {
                ShowFeedback("请先选择一处采石地点。");
                isNavigationProcessing = false;
                RefreshEnterQuarryButton();
                return;
            }

            var location = request.Locations[selectedRegionIndex];
            if (TryGetPresentationIssue(location.LocationId, regions[selectedRegionIndex].Presentation, out var presentationIssue))
            {
                ShowFeedback(presentationIssue);
                isNavigationProcessing = false;
                RefreshEnterQuarryButton();
                return;
            }
            if (!location.IsUnlocked)
            {
                ShowFeedback(string.IsNullOrWhiteSpace(location.LockReason) ? "该地点暂未解锁。" : location.LockReason);
                isNavigationProcessing = false;
                RefreshEnterQuarryButton();
                return;
            }

            if (request.CurrentStamina < location.StaminaCost)
            {
                ShowFeedback($"体力不足：进入 {location.DisplayName} 需要 {location.StaminaCost} 点体力。");
                isNavigationProcessing = false;
                RefreshEnterQuarryButton();
                return;
            }

            Press(enterQuarryButton != null ? enterQuarryButton.transform : transform);

            Complete(MapResult.TravelRequested(location.LocationId));
        }

        public void ReturnToEntrance()
        {
            if (isNavigationProcessing)
            {
                return;
            }

            isNavigationProcessing = true;
            if (enterQuarryButton != null) enterQuarryButton.interactable = false;
            if (returnButton != null) returnButton.interactable = false;
            Complete(MapResult.Cancelled());
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            cancellationRegistration.Dispose();
        }

        private void Complete(MapResult result)
        {
            if (!started || disposed)
            {
                return;
            }

            completion.TrySetResult(result);
        }

        private void ThrowIfDisposed()
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(MapSceneRoot));
            }
        }

        private void RefreshEnterQuarryButton()
        {
            var location = selectedRegionIndex >= 0 && request != null && selectedRegionIndex < request.Locations.Count
                ? request.Locations[selectedRegionIndex]
                : null;
            var hasPresentation = location != null && !TryGetPresentationIssue(
                location.LocationId,
                regions[selectedRegionIndex].Presentation,
                out _);
            var canEnter = hasPresentation && location.IsUnlocked && request.CurrentStamina >= location.StaminaCost && !isNavigationProcessing;
            if (enterQuarryButton != null) enterQuarryButton.interactable = canEnter;
            RefreshDirectEnterButtonLabel(canEnter);
        }

        private void RefreshDirectEnterButtonLabel(bool canEnter)
        {
            if (enterQuarryButtonText == null)
            {
                return;
            }

            enterQuarryButtonText.enabled = true;
            InkStone.Shared.LocalizedText.Set(enterQuarryButtonText, selectedRegionIndex < 0 ? "选择地点" : canEnter ? "进入采石" : "暂不可进入");
        }

        private void ResetRegionVisuals()
        {
            selectedRegionIndex = -1;
            UpdateRegionVisuals();
        }

        private void UpdateRegionVisuals()
        {
            foreach (var binding in markerBindings)
            {
                if (binding.View != null) binding.View.SetSelected(binding.RegionIndex == selectedRegionIndex);
            }
        }

        private void ShowFeedback(string message)
        {
            if (feedbackRoutine != null)
            {
                StopCoroutine(feedbackRoutine);
            }

            InkStone.Shared.LocalizedText.Set(feedbackText, message);
            feedbackPanel.gameObject.SetActive(true);
            if (!isActiveAndEnabled)
            {
                feedbackPanel.alpha = 1f;
                feedbackPanel.transform.localScale = Vector3.one;
                return;
            }

            feedbackRoutine = StartCoroutine(AnimateFeedback());
        }

        private IEnumerator AnimateFeedback()
        {
            feedbackPanel.alpha = 0f;
            feedbackPanel.transform.localScale = Vector3.one * 0.88f;
            for (var time = 0f; time < 0.25f; time += Time.unscaledDeltaTime)
            {
                var t = time / 0.25f;
                feedbackPanel.alpha = t;
                feedbackPanel.transform.localScale = Vector3.Lerp(Vector3.one * 0.88f, Vector3.one, t);
                yield return null;
            }

            feedbackPanel.alpha = 1f;
            feedbackPanel.transform.localScale = Vector3.one;
            feedbackRoutine = null;
        }

        public void HideFeedback()
        {
            isNavigationProcessing = false;
            RefreshEnterQuarryButton();

            if (!isActiveAndEnabled)
            {
                feedbackPanel.gameObject.SetActive(false);
                return;
            }

            if (feedbackRoutine != null)
            {
                StopCoroutine(feedbackRoutine);
            }

            feedbackRoutine = StartCoroutine(FadeFeedbackOut());
        }

        private IEnumerator FadeFeedbackOut()
        {
            var start = feedbackPanel.alpha;
            for (var time = 0f; time < 0.2f; time += Time.unscaledDeltaTime)
            {
                feedbackPanel.alpha = Mathf.Lerp(start, 0f, time / 0.2f);
                yield return null;
            }

            feedbackPanel.gameObject.SetActive(false);
            feedbackRoutine = null;
        }

        private void Pulse(Transform target, float scale)
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            StartCoroutine(PulseRoutine(target, scale));
        }

        private IEnumerator PulseRoutine(Transform target, float scale)
        {
            var restingScale = target.localScale;
            for (var time = 0f; time < 0.12f; time += Time.unscaledDeltaTime)
            {
                target.localScale = Vector3.Lerp(restingScale, Vector3.one * scale, time / 0.12f);
                yield return null;
            }

            for (var time = 0f; time < 0.16f; time += Time.unscaledDeltaTime)
            {
                target.localScale = Vector3.Lerp(Vector3.one * scale, restingScale, time / 0.16f);
                yield return null;
            }

            target.localScale = restingScale;
        }

        private void Press(Transform target)
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            StartCoroutine(PressRoutine(target));
        }

        private IEnumerator PressRoutine(Transform target)
        {
            var restingScale = target.localScale;
            target.localScale = restingScale * 0.96f;
            yield return new WaitForSecondsRealtime(0.08f);
            target.localScale = restingScale;
        }
    }
}
