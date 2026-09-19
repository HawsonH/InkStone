using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Map.Contracts;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace InkStone.SceneModules.Map
{
    /// <summary>
    /// Zhaoqing map presentation adapted to the existing Map scene-module lifecycle.
    /// </summary>
    public sealed class ZhaoqingMapBlackBoxController : MonoBehaviour, ISceneModule<MapRequest, MapResult>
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

        private readonly Color idleRegionColor = new Color(0.13f, 0.29f, 0.27f, 1f);
        private readonly Color selectedColor = new Color(0.67f, 0.14f, 0.11f, 1f);
        private readonly Color idleMineColor = new Color(0.88f, 0.84f, 0.72f, 0.97f);
        private readonly Color selectedMineColor = new Color(0.78f, 0.66f, 0.43f, 1f);

        private const int InitialDemoCopper = 2000;
        private const int QuarryCost = 100;

        private RegionData[] regions;
        private int selectedRegionIndex = -1;
        private int selectedMineIndex = -1;
        private int demoCopper;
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
            demoCopper = InitialDemoCopper;
            isEnterMineProcessing = false;
            BuildLocalData();
            ApplyChineseFontFallback();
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

            if (demoCopper < QuarryCost)
            {
                ShowFeedback("铜钱不足，无法开始采石。\n开始采石需要 100 铜钱。");
                return;
            }

            demoCopper -= QuarryCost;
            RefreshDemoCopperText();
            var mine = regions[selectedRegionIndex].Mines[selectedMineIndex];
            ShowFeedback($"已支付 100 铜钱。\n即将进入 {mine.Name} 开始采石。\n当前尚未接入正式采石场景。");
            Pulse(mineButtons[selectedMineIndex].transform, 1.08f);
            Press(enterMineButton.transform);

            if (started)
            {
                Complete(MapResult.Selected(request.Locations[Mathf.Clamp(selectedRegionIndex, 0, request.Locations.Count - 1)]));
                return;
            }

            SceneManager.LoadScene("Assets/SceneModules/Quarry/Scenes/Quarry.unity", LoadSceneMode.Single);
        }

        public void ReturnToMap()
        {
            ResetMineSelection();
            Press(returnMapButton.transform);
            StartPageTransition(minePage, mapPage);
        }

        public void ReturnToEntrance()
        {
            if (started)
            {
                Complete(MapResult.Cancelled());
                return;
            }

            SceneManager.LoadScene("Assets/SceneModules/Home/Scenes/Home.unity", LoadSceneMode.Single);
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
                throw new ObjectDisposedException(nameof(ZhaoqingMapBlackBoxController));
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
                demoCopperText.text = $"演示铜钱：{demoCopper} 铜钱";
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
                enterMineButtonText.text = hasSelection ? "开始采石 · 100 铜钱" : "请选择矿坑";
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
                regionMarks[i].color = selected ? selectedColor : idleRegionColor;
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
                mineCardImages[i].color = selected ? selectedMineColor : idleMineColor;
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
