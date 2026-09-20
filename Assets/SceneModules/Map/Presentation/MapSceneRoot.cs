using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Map.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Map
{
    /// <summary>
    /// Zhaoqing map presentation adapted to the existing Map scene-module lifecycle.
    /// </summary>
    public sealed class MapSceneRoot : MonoBehaviour, ISceneModule<MapRequest, MapResult>
    {
        [System.Serializable]
        private sealed class MineData
        {
            public string Name;
            public string Description;

            public MineData(string name, string description)
            {
                Name = name;
                Description = description;
            }
        }

        [System.Serializable]
        private sealed class RegionData
        {
            public string Name;
            public string Description;
            public MineData[] Mines;

            public RegionData(string name, string description, params MineData[] mines)
            {
                Name = name;
                Description = description;
                Mines = mines;
            }
        }

        [Header("Pages")]
        [SerializeField] private CanvasGroup mapPage;
        [SerializeField] private CanvasGroup minePage;

        [Header("Map page")]
        [SerializeField] private Button[] regionButtons;
        [SerializeField] private Image[] regionMarks;
        [SerializeField] private Text mapDescriptionText;
        [SerializeField] private Text mapStatusText;
        [SerializeField] private Button openMinesButton;
        [SerializeField] private Button returnButton;

        [Header("Mine page")]
        [SerializeField] private Text currentRegionText;
        [SerializeField] private Text demoCopperText;
        [SerializeField] private GameObject[] mineCards;
        [SerializeField] private Button[] mineButtons;
        [SerializeField] private Image[] mineCardImages;
        [SerializeField] private Text[] mineNameTexts;
        [SerializeField] private Text mineDescriptionText;
        [SerializeField] private Text mineStatusText;
        [SerializeField] private Button enterMineButton;
        [SerializeField] private Text enterMineButtonText;
        [SerializeField] private Button returnMapButton;

        [Header("Feedback")]
        [SerializeField] private CanvasGroup feedbackPanel;
        [SerializeField] private Text feedbackText;
        [SerializeField] private Button feedbackCloseButton;

        private readonly Color selectedColor = new Color(0.67f, 0.14f, 0.11f, 1f);
        private readonly List<Sprite> runtimeArtSprites = new List<Sprite>();

        private RegionData[] regions;
        private int selectedRegionIndex = -1;
        private int selectedMineIndex = -1;
        private bool isEnterMineProcessing;
        private Coroutine transitionRoutine;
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

        public SceneId Id => MapSceneId.Value;

        public Task<MapResult> Completion => completion.Task;

        public int SelectedRegionIndex => selectedRegionIndex;
        public int SelectedMineIndex => selectedMineIndex;
        public bool IsMapPageVisible => mapPage != null && mapPage.gameObject.activeSelf && mapPage.alpha > 0.99f;
        public bool IsMinePageVisible => minePage != null && minePage.gameObject.activeSelf && minePage.alpha > 0.99f;
        public bool CanOpenMines => openMinesButton != null && openMinesButton.interactable;
        public bool CanEnterMine => enterMineButton != null && enterMineButton.interactable;
        public string MapDescription => mapDescriptionText == null ? string.Empty : mapDescriptionText.text;
        public string MineDescription => mineDescriptionText == null ? string.Empty : mineDescriptionText.text;
        public string CurrentRegionLabel => currentRegionText == null ? string.Empty : currentRegionText.text;
        public string FeedbackMessage => feedbackText == null ? string.Empty : feedbackText.text;
        public bool IsFeedbackVisible => feedbackPanel != null && feedbackPanel.gameObject.activeSelf;

        private void Awake()
        {
            isEnterMineProcessing = false;
            BuildLocalData();
            ApplyChineseFontFallback();
            ApplyStaticUiArt();
            BindInteractions();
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
            if (!initialized || context == null || request == null)
            {
                throw new InvalidOperationException("The map scene must be fully initialized before Start().");
            }

            if (started)
            {
                throw new InvalidOperationException("The map scene can only be started once.");
            }

            started = true;
            cancellationRegistration = context.CancellationToken.Register(Dispose);
        }

        private void OnDestroy()
        {
            Dispose();
            if (runtimeChineseFont != null)
            {
                Destroy(runtimeChineseFont);
            }

            foreach (var sprite in runtimeArtSprites)
            {
                if (sprite != null)
                {
                    Destroy(sprite);
                }
            }

            runtimeArtSprites.Clear();
        }

        private void BuildLocalData()
        {
            regions = new[]
            {
                new RegionData(
                    "七星岩",
                    "七星岩一带山水环抱，岩层纹理清晰，适合寻找质地稳定的端石。",
                    new MineData("七星浅坑", "靠近湖岸的浅层采区，石料较易开采，适合初步探索。"),
                    new MineData("七星深坑", "位于岩层深处，石材纹理更丰富，但需要更谨慎地进行采掘。")),
                new RegionData(
                    "北岭",
                    "北岭地势较高，矿层分布在山岭之间，石材常带有自然层理。",
                    new MineData("北岭东坑", "朝向东侧山谷的矿坑，日照充足，适合观察岩层走向。"),
                    new MineData("北岭西坑", "位于背阴岩壁附近，矿层更紧密，适合寻找细腻石材。")),
                new RegionData(
                    "端溪",
                    "端溪是端砚石的重要产地，溪谷与岩壁之间蕴藏着多种优质端石。",
                    new MineData("老坑", "历史悠久的矿坑，石材细腻温润，是端砚制作的重要来源。"),
                    new MineData("麻子坑", "矿层纹理多变，石材常具有独特的自然质感。"),
                    new MineData("坑仔岩", "岩层较为稳定，适合寻找形状完整、便于设计的石料。"))
            };
        }

        private void ApplyChineseFontFallback()
        {
            runtimeChineseFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "Arial Unicode MS", "Arial" }, 30);
            if (runtimeChineseFont == null)
            {
                return;
            }

            foreach (var label in FindObjectsByType<Text>(FindObjectsInactive.Include))
            {
                label.font = runtimeChineseFont;
            }
        }

        private void ApplyStaticUiArt()
        {
            ApplyImageArt("InkBackground", "MapBackground");
            HideMapPaperIllustrations();
            ApplyFramedPanel("MapDescriptionPanel", "MapUI/MapOverview/cards/card_back_landscape");
            ApplyFramedPanel("MineField", "MapUI/MapOverview/cards/card_back_landscape");
            ApplyFramedPanel("MineDescriptionPanel", "MapUI/MapOverview/cards/card_back_landscape");
            foreach (var mineCard in mineCardImages)
            {
                ApplyFramedPanel(mineCard, "MapUI/MapOverview/cards/card_back_landscape");
            }

            ApplyTitleFrames();

            ApplyButtonArt(regionButtons, new[]
            {
                "MapUI/MapOverview/buttons/btn_qixingyan",
                "MapUI/MapOverview/buttons/btn_beiling",
                "MapUI/MapOverview/buttons/btn_duanxi"
            });
            ApplyButtonArt(openMinesButton, "MapUI/MapOverview/buttons/btn_enter");
            ApplyButtonArt(returnButton, "MapUI/MapOverview/buttons/btn_return");
            ApplyButtonArt(returnMapButton, "MapUI/MapOverview/buttons/btn_return");
            ApplyButtonArt(enterMineButton, "MapUI/MapOverview/buttons/btn_enter");
        }

        private void ApplyTitleFrames()
        {
            foreach (var titleArea in FindObjectsByType<RectTransform>(FindObjectsInactive.Include))
            {
                if (titleArea.name != "TitleArea")
                {
                    continue;
                }

                var frame = titleArea.GetComponent<Image>();
                if (frame == null)
                {
                    frame = titleArea.gameObject.AddComponent<Image>();
                }

                frame.raycastTarget = false;
                ApplySprite(frame, "MapUI/MapOverview/cards/card_back_landscape", false, true);
                foreach (var label in titleArea.GetComponentsInChildren<Text>(true))
                {
                    label.color = label.name == "Title"
                        ? new Color(.20f, .14f, .09f, 1f)
                        : new Color(.48f, .30f, .12f, 1f);
                }
            }
        }

        private void HideMapPaperIllustrations()
        {
            var mapPaper = FindDescendant(mapPage == null ? null : mapPage.transform, "MapPaper");
            if (mapPaper == null)
            {
                return;
            }

            var paperImage = mapPaper.GetComponent<Image>();
            if (paperImage != null)
            {
                paperImage.enabled = false;
            }

            for (var i = 0; i < mapPaper.childCount; i++)
            {
                var child = mapPaper.GetChild(i);
                if (child.name.EndsWith("RegionButton", StringComparison.Ordinal))
                {
                    continue;
                }

                child.gameObject.SetActive(false);
            }
        }

        private static Transform FindDescendant(Transform parent, string objectName)
        {
            if (parent == null)
            {
                return null;
            }

            if (parent.name == objectName)
            {
                return parent;
            }

            for (var i = 0; i < parent.childCount; i++)
            {
                var found = FindDescendant(parent.GetChild(i), objectName);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private void ApplyButtonArt(Button[] buttons, string[] resourcePaths)
        {
            var count = Mathf.Min(buttons.Length, resourcePaths.Length);
            for (var i = 0; i < count; i++)
            {
                ApplyButtonArt(buttons[i], resourcePaths[i]);
            }
        }

        private void ApplyButtonArt(Button button, string resourcePath)
        {
            if (button == null)
            {
                return;
            }

            ApplySprite(button.GetComponent<Image>(), resourcePath, true, false);
            foreach (var label in button.GetComponentsInChildren<Text>(true))
            {
                label.enabled = false;
            }
        }

        private void ApplyImageArt(string objectName, string resourcePath)
        {
            foreach (var image in FindObjectsByType<Image>(FindObjectsInactive.Include))
            {
                if (image.name == objectName)
                {
                    ApplySprite(image, resourcePath, false, true);
                    return;
                }
            }
        }

        private void ApplyFramedPanel(string objectName, string resourcePath)
        {
            foreach (var image in FindObjectsByType<Image>(FindObjectsInactive.Include))
            {
                if (image.name == objectName)
                {
                    ApplyFramedPanel(image, resourcePath);
                    return;
                }
            }
        }

        private void ApplyFramedPanel(Image image, string resourcePath)
        {
            ApplySprite(image, resourcePath, false, true);
            // The artwork itself supplies the parchment centre; remove only the legacy solid overlay.
            image.fillCenter = true;
            HideSolidSurfaceChildren(image.transform);
        }

        private static void HideSolidSurfaceChildren(Transform root)
        {
            foreach (var image in root.GetComponentsInChildren<Image>(true))
            {
                if (image.transform != root && image.name == "Surface")
                {
                    image.gameObject.SetActive(false);
                }
            }
        }

        private void ApplySprite(Image image, string resourcePath, bool preserveAspect, bool sliced)
        {
            if (image == null)
            {
                return;
            }

            var texture = Resources.Load<Texture2D>(resourcePath);
            if (texture == null)
            {
                Debug.LogWarning($"Map UI art was not found: {resourcePath}");
                return;
            }

            var sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(.5f, .5f),
                100f,
                0u,
                SpriteMeshType.FullRect,
                GetFrameBorder(resourcePath));
            runtimeArtSprites.Add(sprite);
            image.sprite = sprite;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.preserveAspect = preserveAspect;
            image.color = Color.white;
        }

        private static Vector4 GetFrameBorder(string resourcePath)
        {
            return resourcePath.Contains("card_frame_portrait", StringComparison.Ordinal)
                ? new Vector4(108f, 108f, 108f, 108f)
                : new Vector4(130f, 130f, 130f, 130f);
        }

        private void BindInteractions()
        {
            for (var i = 0; i < regionButtons.Length; i++)
            {
                var index = i;
                regionButtons[i].onClick.AddListener(() => SelectRegion(index));
            }

            for (var i = 0; i < mineButtons.Length; i++)
            {
                var index = i;
                mineButtons[i].onClick.AddListener(() => SelectMine(index));
            }

            openMinesButton.onClick.AddListener(OpenMinePage);
            returnMapButton.onClick.AddListener(ReturnToMap);
            enterMineButton.onClick.AddListener(EnterMine);
            returnButton.onClick.AddListener(ReturnToEntrance);
            feedbackCloseButton.onClick.AddListener(HideFeedback);
        }

        private void ShowInitialState()
        {
            mapPage.gameObject.SetActive(true);
            mapPage.alpha = 1f;
            mapPage.interactable = true;
            mapPage.blocksRaycasts = true;
            minePage.gameObject.SetActive(false);
            feedbackPanel.gameObject.SetActive(false);
            openMinesButton.interactable = false;
            mapDescriptionText.text = "请选择一处采石区域，查看可进入的矿坑。";
            mapStatusText.text = "山水有迹 · 端石有灵";
            RefreshDemoCopperText();
            ResetRegionVisuals();
            ResetMineSelection();
        }

        public void SelectRegion(int index)
        {
            if (index < 0 || index >= regions.Length)
            {
                return;
            }

            selectedRegionIndex = index;
            mapDescriptionText.text = regions[index].Description;
            mapStatusText.text = $"已选择区域：{regions[index].Name}";
            openMinesButton.interactable = true;
            UpdateRegionVisuals();
            Pulse(regionButtons[index].transform, 1.12f);
            Press(regionButtons[index].transform);
        }

        public void OpenMinePage()
        {
            if (selectedRegionIndex < 0)
            {
                return;
            }

            PopulateMines();
            Press(openMinesButton.transform);
            StartPageTransition(mapPage, minePage);
        }

        private void PopulateMines()
        {
            var region = regions[selectedRegionIndex];
            currentRegionText.text = $"当前区域：{region.Name}";
            for (var i = 0; i < mineCards.Length; i++)
            {
                var active = i < region.Mines.Length;
                mineCards[i].SetActive(active);
                if (active)
                {
                    mineNameTexts[i].text = region.Mines[i].Name;
                }
            }

            ResetMineSelection();
        }

        public void SelectMine(int index)
        {
            if (selectedRegionIndex < 0 || index < 0 || index >= regions[selectedRegionIndex].Mines.Length)
            {
                return;
            }

            selectedMineIndex = index;
            var mine = regions[selectedRegionIndex].Mines[index];
            mineDescriptionText.text = $"{mine.Name}\n{mine.Description}";
            mineStatusText.text = $"已选择矿坑：{mine.Name}";
            RefreshEnterMineButton();
            UpdateMineVisuals();
            Pulse(mineButtons[index].transform, 1.08f);
            Press(mineButtons[index].transform);
        }

        public void EnterMine()
        {
            if (isEnterMineProcessing)
            {
                return;
            }

            isEnterMineProcessing = true;
            RefreshEnterMineButton();

            if (!HasValidMineSelection())
            {
                isEnterMineProcessing = false;
                RefreshEnterMineButton();
                return;
            }

            var mine = regions[selectedRegionIndex].Mines[selectedMineIndex];
            ShowFeedback($"即将进入 {mine.Name} 开始采石。\n体力消耗与原石入库将由正式流程结算。");
            Pulse(mineButtons[selectedMineIndex].transform, 1.08f);
            Press(enterMineButton.transform);

            if (request.Locations.Count > 0)
            {
                var location = request.Locations[Mathf.Clamp(selectedRegionIndex, 0, request.Locations.Count - 1)];
                Complete(MapResult.TravelRequested(location.LocationId));
            }
        }

        public void ReturnToMap()
        {
            ResetMineSelection();
            Press(returnMapButton.transform);
            StartPageTransition(minePage, mapPage);
        }

        public void ReturnToEntrance()
        {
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

        private void ResetMineSelection()
        {
            selectedMineIndex = -1;
            RefreshEnterMineButton();

            if (mineDescriptionText != null)
            {
                mineDescriptionText.text = "请选择一个矿坑，查看端石矿层简介。";
            }

            if (mineStatusText != null)
            {
                mineStatusText.text = "循岩脉而行 · 择一坑探石";
            }

            UpdateMineVisuals();
        }

        private bool HasValidMineSelection()
        {
            return selectedRegionIndex >= 0 &&
                   selectedRegionIndex < regions.Length &&
                   selectedMineIndex >= 0 &&
                   selectedMineIndex < regions[selectedRegionIndex].Mines.Length;
        }

        private void RefreshDemoCopperText()
        {
            if (demoCopperText != null)
            {
                demoCopperText.gameObject.SetActive(false);
            }
        }

        private void RefreshEnterMineButton()
        {
            if (enterMineButton == null)
            {
                return;
            }

            var hasSelection = HasValidMineSelection();
            enterMineButton.interactable = hasSelection && !isEnterMineProcessing;
            if (enterMineButtonText != null)
            {
                enterMineButtonText.text = hasSelection ? "进入采石" : "请选择矿坑";
            }
        }

        private void ResetRegionVisuals()
        {
            selectedRegionIndex = -1;
            UpdateRegionVisuals();
        }

        private void UpdateRegionVisuals()
        {
            for (var i = 0; i < regionMarks.Length; i++)
            {
                var selected = i == selectedRegionIndex;
                regionMarks[i].color = selected ? new Color(1f, .82f, .78f, 1f) : Color.white;
                regionButtons[i].transform.localScale = selected ? Vector3.one * 1.08f : Vector3.one;
                var outline = regionMarks[i].GetComponent<Outline>();
                if (outline != null)
                {
                    outline.effectColor = selected ? new Color(0.95f, 0.66f, 0.42f, 1f) : new Color(0.74f, 0.64f, 0.45f, 0.7f);
                    outline.effectDistance = selected ? new Vector2(5f, -5f) : new Vector2(2f, -2f);
                }
            }
        }

        private void UpdateMineVisuals()
        {
            if (mineCardImages == null)
            {
                return;
            }

            for (var i = 0; i < mineCardImages.Length; i++)
            {
                var selected = i == selectedMineIndex;
                mineCardImages[i].color = selected ? new Color(1f, .86f, .76f, 1f) : Color.white;
                mineButtons[i].transform.localScale = selected ? Vector3.one * 1.05f : Vector3.one;
                var outline = mineCardImages[i].GetComponent<Outline>();
                if (outline != null)
                {
                    outline.effectColor = selected ? selectedColor : new Color(0.15f, 0.25f, 0.22f, 0.55f);
                    outline.effectDistance = selected ? new Vector2(5f, -5f) : new Vector2(2f, -2f);
                }
            }
        }

        private void StartPageTransition(CanvasGroup from, CanvasGroup to)
        {
            if (!isActiveAndEnabled)
            {
                from.alpha = 0f;
                from.interactable = false;
                from.blocksRaycasts = false;
                from.gameObject.SetActive(false);
                to.gameObject.SetActive(true);
                to.alpha = 1f;
                to.interactable = true;
                to.blocksRaycasts = true;
                return;
            }

            if (transitionRoutine != null)
            {
                StopCoroutine(transitionRoutine);
            }

            transitionRoutine = StartCoroutine(FadePages(from, to));
        }

        private IEnumerator FadePages(CanvasGroup from, CanvasGroup to)
        {
            from.interactable = false;
            from.blocksRaycasts = false;
            for (var time = 0f; time < 0.22f; time += Time.unscaledDeltaTime)
            {
                from.alpha = 1f - time / 0.22f;
                yield return null;
            }

            from.alpha = 0f;
            from.gameObject.SetActive(false);
            to.gameObject.SetActive(true);
            to.alpha = 0f;
            for (var time = 0f; time < 0.28f; time += Time.unscaledDeltaTime)
            {
                to.alpha = time / 0.28f;
                yield return null;
            }

            to.alpha = 1f;
            to.interactable = true;
            to.blocksRaycasts = true;
            transitionRoutine = null;
        }

        private void ShowFeedback(string message)
        {
            if (feedbackRoutine != null)
            {
                StopCoroutine(feedbackRoutine);
            }

            feedbackText.text = message;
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
            isEnterMineProcessing = false;
            RefreshEnterMineButton();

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
